//
// LayersListView.cs
//
// Author:
//       Jonathan Pobst <monkey@jpobst.com>
//       Greg Lowe <greg@vis.net.nz>
//
// Copyright (c) 2010 Jonathan Pobst
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Pinta.Core;

namespace Pinta.Gui.Widgets;

[GObject.Subclass<Gtk.ScrolledWindow>]
public sealed partial class LayersListView
{
	private Gio.ListStore list_model;          // root model: one row per layer
	private Gtk.TreeListModel tree_model;       // wraps root, exposes each layer's objects as children
	private Gtk.SingleSelection selection_model;
	private Gtk.ListView list_view;
	private Document? active_document;
	private bool changing_selection = false;

	// Per-layer child model of object rows, kept so history changes can repopulate it in place
	// (returning the same instance from the create func lets the tree update live).
	private readonly Dictionary<UserLayer, Gio.ListStore> child_models = [];

	// Per-folder child model: the layer rows under a folder row. Rebuilt with the root rows.
	private readonly Dictionary<LayerFolder, Gio.ListStore> folder_models = [];

	// The object sub-row the user last selected, as (layer, index in layer.Objects). Remembered
	// separately from the GTK selection because the row rebuilds that follow a tool commit drop the
	// selection: clicking a text row starts a text edit, and committing that edit before Move
	// Up/Down runs would otherwise leave the command with nothing selected to move.
	private (UserLayer Layer, int Index)? last_object_row;

	// Impasto: the row shape, recomputed from the thumbnail slider and the list's own width.
	// thumbnail_width is the slider's size shrunk to what fits the list, so the biggest steps fill
	// the pad; label_below stacks the layer name under the thumbnail once a name beside it would
	// not be readable.
	private int thumbnail_width = LayerThumbnailScale.Width;
	private bool label_below;

	// Row space the thumbnail does not get: the tree expander's indent, the visibility check button,
	// box spacing, margins and row padding.
	internal const int RowChromeWidth = 76;

	// Narrower than this and a layer name beside the thumbnail is not worth showing.
	private const int MinLabelWidth = 90;

	public static new LayersListView New ()
		=> NewWithProperties ([]);

	[MemberNotNull (nameof (list_model))]
	[MemberNotNull (nameof (tree_model))]
	[MemberNotNull (nameof (selection_model))]
	[MemberNotNull (nameof (list_view))]
	partial void Initialize ()
	{
		// --- Control creaton

		Gio.ListStore listModel = Gio.ListStore.New (LayersListViewItem.GetGType ());

		// Wrap the flat layer list so each layer can expand to show its re-editable objects.
		// Collapsed by default (autoexpand: false) to save space.
		Gtk.TreeListModel treeModel = Gtk.TreeListModel.New (listModel, passthrough: false, autoexpand: false, CreateChildModel);

		Gtk.SingleSelection selectionModel = Gtk.SingleSelection.New (treeModel);
		// Collapsing a folder (or a layer) hides its selected row. With autoselect on, GTK would
		// select whatever row slid into its place, making some other layer current; off, the
		// selection just empties and the current layer stays put.
		selectionModel.Autoselect = false;
		selectionModel.OnSelectionChanged += HandleSelectionChanged;

		Gtk.SignalListItemFactory factory = Gtk.SignalListItemFactory.New ();
		factory.OnSetup += HandleFactorySetup;
		factory.OnBind += HandleFactoryBind;

		Gtk.ListView listView = Gtk.ListView.New (selectionModel, factory);
		listView.CanFocus = false;
		listView.OnActivate += HandleRowActivated;

		// --- Initialization (Gtk.Widget)

		CanFocus = false;
		SetSizeRequest (200, 200);

		// --- Initialization (Gtk.ScrolledWindow)

		SetPolicy (Gtk.PolicyType.Automatic, Gtk.PolicyType.Automatic);
		SetChild (listView);

		// --- References to keep

		list_model = listModel;
		tree_model = treeModel;
		selection_model = selectionModel;
		list_view = listView;

		// --- Other initialization (TODO: remove references to PintaCore)

		PintaCore.Workspace.ActiveDocumentChanged += HandleActiveDocumentChanged;

		// Object lists can change without a history push (the text tool creates its object on click
		// and only pushes on commit), so refresh sub-rows on that seam too.
		LayerObjectSelection.ObjectsChanged += RefreshObjectRows;

		// Canvas editing selects an object (a shape's point clicked, a text edit started):
		// highlight its sub-row, the reverse of clicking a row to edit it.
		LayerObjectSelection.ObjectEditSelected += HandleObjectEditSelected;

		// Lets Move Layer Up/Down reorder the selected object sub-row instead of the layer.
		LayerObjectSelection.MoveSelectedObject = MoveSelectedObjectRow;

		// Impasto: the thumbnail slider (layers pad menu) and the pad's own width both decide the
		// row shape, so react to each of them.
		LayerThumbnailScale.Changed += (_, _) => {
			UpdateRowShape ();
			ApplyRowLayout ();
		};

		Hadjustment!.OnNotify += (_, args) => {
			if (args.Pspec.GetName () != "page-size")
				return;
			if (!UpdateRowShape ())
				return;
			ApplyRowLayout ();
		};
	}

	/// <summary>
	/// The slider's thumbnail width, shrunk so a row's chrome and thumbnail fit the viewport. A
	/// viewport of 0 has not been measured yet, so the slider's width stands.
	/// </summary>
	internal static int ThumbnailWidthForViewport (double viewportWidth)
	{
		int requested = LayerThumbnailScale.Width;
		if (requested == 0 || viewportWidth <= 0)
			return requested;

		return Math.Clamp ((int) viewportWidth - RowChromeWidth, 1, requested);
	}

	/// <summary>
	/// Whether the layer name has to move under the thumbnail: a row keeps it beside the thumbnail
	/// only while the viewport has room for the chrome, the thumbnail and a readable name.
	/// </summary>
	internal static bool LabelBelowForViewport (double viewportWidth)
		=> LayerThumbnailScale.Enabled
			&& viewportWidth > 0
			&& viewportWidth < ThumbnailWidthForViewport (viewportWidth) + MinLabelWidth + RowChromeWidth;

	/// <summary>Recomputes the row shape for the current viewport; true when it changed.</summary>
	private bool UpdateRowShape ()
	{
		double viewportWidth = RowLayoutWidth ();
		int width = ThumbnailWidthForViewport (viewportWidth);
		bool below = LabelBelowForViewport (viewportWidth);
		if (width == thumbnail_width && below == label_below)
			return false;

		thumbnail_width = width;
		label_below = below;
		return true;
	}

	/// <summary>
	/// The pad's width less any room a vertical scrollbar takes, whether or not one shows right
	/// now. Sized to the viewport alone, rows shrunk when the scrollbar appeared, which could make
	/// the list fit and the scrollbar go away again, flickering between the two.
	/// </summary>
	private double RowLayoutWidth ()
	{
		int padWidth = GetWidth ();
		if (padWidth <= 0)
			return 0;

		// Overlay scrollbars float over the rows and take no room.
		Gtk.Widget scrollbar = GetVscrollbar ();
		if (scrollbar.HasCssClass ("overlay-indicator"))
			return padWidth;

		scrollbar.Measure (Gtk.Orientation.Horizontal, -1, out _, out int scrollbarWidth, out _, out _);
		return padWidth - scrollbarWidth;
	}

	/// <summary>
	/// Pushes the current thumbnail size and row shape onto the rows that already exist. Rows
	/// created later pick it up in the factory's setup/bind handlers.
	/// </summary>
	private void ApplyRowLayout ()
	{
		for (Gtk.Widget? row = list_view.GetFirstChild (); row is not null; row = row.GetNextSibling ())
			foreach (LayersListViewItemWidget widget in RowItemWidgets (row))
				widget.ApplyThumbnailLayout (thumbnail_width, label_below);
	}

	private static IEnumerable<LayersListViewItemWidget> RowItemWidgets (Gtk.Widget parent)
	{
		for (Gtk.Widget? child = parent.GetFirstChild (); child is not null; child = child.GetNextSibling ()) {
			if (child is LayersListViewItemWidget widget) {
				yield return widget;
				continue;
			}

			foreach (LayersListViewItemWidget descendant in RowItemWidgets (child))
				yield return descendant;
		}
	}

	// Returns the (cached, live) child model for a row: a folder's layer rows, or a layer's object
	// rows. Null for object rows (no grandchildren) and layers with no objects (no expander shown).
	private Gio.ListModel? CreateChildModel (GObject.Object obj)
	{
		if (active_document is null || obj is not LayersListViewItem item)
			return null;

		if (item.Folder is { } folder)
			return folder_models.GetValueOrDefault (folder);

		if (item.UserLayer is null || item.IsObjectRow)
			return null;

		UserLayer layer = item.UserLayer;
		if (!HasSubRows (layer))
			return null;

		// A cached store is already current (RefreshRow and RebuildRows keep it so) and may already
		// be in the tree. Refilling it here, inside GTK's own row creation, makes the tree rebind
		// rows, which asks for child models again — recursing until the stack overflows.
		if (child_models.TryGetValue (layer, out Gio.ListStore? store))
			return store;

		store = Gio.ListStore.New (LayersListViewItem.GetGType ());
		child_models[layer] = store;
		PopulateChildModel (store, layer);
		return store;
	}

	private void PopulateChildModel (Gio.ListStore store, UserLayer layer)
	{
		if (active_document is null)
			return;

		store.RemoveMultiple (0, store.GetNItems ());

		// The mask row comes first: the mask applies last (on top of everything, in this top-first
		// list). It is a slot on the layer, not a z-ordered object, so it has no position among them.
		if (layer.HasMask)
			store.Append (LayersListViewItem.NewMaskRow (active_document, layer));

		// The unified z-ordered object list — shapes and text interleaved. Skip Rasterize-on-finalize
		// shapes/text (see UserLayer.GetsSubRow): they are transient and fuse the moment you move on;
		// showing them as a sub-node that then vanishes is confusing. ObjectIndex is the position in
		// layer.Objects so cross-kind DnD reorder (text under shapes) maps straight onto the list.
		//
		// Walked back to front, so the object drawn on top is the FIRST row — the same convention the
		// layer rows use. Listing them in list order instead put the topmost object at the bottom of
		// the sub-list, so dragging a row to the top of the group sent it to the back of the z-order:
		// the canvas was right and the list was upside down.
		for (int i = layer.Objects.Count - 1; i >= 0; --i) {
			if (!UserLayer.GetsSubRow (layer.Objects[i]))
				continue;
			if (layer.Objects[i] is TextObject text)
				store.Append (LayersListViewItem.NewTextObject (active_document, layer, text, i));
			else if (layer.Objects[i] is ShapeObject shape)
				store.Append (LayersListViewItem.NewShapeObject (active_document, layer, shape, i));
			else if (layer.Objects[i] is ILayerModifierNode node)
				store.Append (LayersListViewItem.NewModifierNode (active_document, layer, node, i));
		}
	}

	private void HandleFactorySetup (
		Gtk.SignalListItemFactory factory,
		Gtk.SignalListItemFactory.SetupSignalArgs args)
	{
		var item = (Gtk.ListItem) args.Object;
		// A TreeExpander supplies the expand/collapse arrow and indentation; it wraps the row widget.
		Gtk.TreeExpander expander = Gtk.TreeExpander.New ();
		LayersListViewItemWidget widget = LayersListViewItemWidget.New ();
		widget.ApplyThumbnailLayout (thumbnail_width, label_below);
		expander.SetChild (widget);
		item.SetChild (expander);

		// Select the row at press (see SelectRowOnPress for why).
		Gtk.GestureClick pressSelect = Gtk.GestureClick.New ();
		pressSelect.SetButton (Gdk.Constants.BUTTON_PRIMARY);
		pressSelect.OnPressed += (_, _) => SelectRowOnPress (widget, pressSelect.GetCurrentEventState ());
		widget.AddController (pressSelect);
	}

	private void HandleFactoryBind (
		Gtk.SignalListItemFactory factory,
		Gtk.SignalListItemFactory.BindSignalArgs args)
	{
		var list_item = (Gtk.ListItem) args.Object;
		var row = (Gtk.TreeListRow) list_item.GetItem ()!;
		var model_item = (LayersListViewItem) row.GetItem ()!;
		var expander = (Gtk.TreeExpander) list_item.GetChild ()!;
		expander.SetListRow (row);
		var widget = (LayersListViewItemWidget) expander.GetChild ()!;
		widget.SetItem (model_item);
		widget.ApplyThumbnailLayout (thumbnail_width, label_below);
		// A folder row only heads its layers; the current layer is always a layer.
		list_item.SetSelectable (!model_item.IsFolderRow);
	}

	// A layer expands to a tree of sub-rows when it holds editable objects (shapes/text/modifiers)
	// or a mask — either one is worth a row under the layer.
	private static bool HasSubRows (UserLayer layer)
		=> layer.HasObjectSubNodes || layer.HasMask;

	// The item at a flattened tree position, or null if out of range.
	private LayersListViewItem? ItemAt (uint position)
	{
		Gtk.TreeListRow? row = tree_model.GetRow (position);
		return row?.GetItem () as LayersListViewItem;
	}

	// Selects the pressed row immediately, before GTK's own release-time selection can be
	// swallowed: every row carries a Gtk.DragSource, and a press that drifts past the drag
	// threshold claims the sequence and cancels the row's click gesture, so the release never
	// arrives as a selection (pinned by LayerRowPressSelectTest). Selecting at press runs before
	// any drag can start. The sequence is deliberately left unclaimed — drag-to-reorder and
	// double-click activation keep working — so the release-time selection still runs afterwards,
	// but re-selecting the same position is a no-op in GtkSingleSelection, so nothing double-fires.
	//
	// Modifier presses are left entirely to the native release path, which implements the toggle
	// (Ctrl) and extend (Shift) semantics; handling them here too would toggle twice.
	internal void SelectRowOnPress (LayersListViewItemWidget row, Gdk.ModifierType modifiers)
	{
		if (active_document is null)
			return;

		if ((modifiers & (Gdk.ModifierType.ControlMask | Gdk.ModifierType.ShiftMask)) != 0)
			return;

		if (row.BoundItem is not { } target || target.IsFolderRow)
			return;

		uint n = tree_model.GetNItems ();
		for (uint i = 0; i < n; ++i) {
			if (ItemAt (i) is not { } item || !SameRow (item, target))
				continue;

			selection_model.SelectItem (i, unselectRest: true);
			return;
		}
	}

	// Whether two row items stand for the same row. Compared by layer and row kind rather than
	// reference, so a row widget bound to a fresh wrapper of the same row still matches.
	private static bool SameRow (LayersListViewItem a, LayersListViewItem b)
	{
		if (a.UserLayer != b.UserLayer)
			return false;
		if (a.IsMaskRow || b.IsMaskRow)
			return a.IsMaskRow && b.IsMaskRow;
		if (a.IsObjectRow || b.IsObjectRow)
			return a.IsObjectRow && b.IsObjectRow && a.ObjectIndex == b.ObjectIndex;
		return true;
	}

	private void HandleSelectionChanged (
		Gtk.SelectionModel sender,
		EventArgs e)
	{
		ArgumentNullException.ThrowIfNull (active_document);

		// If changing the current layer causes a history item to be added, ensure we
		// don't end up in an infinite loop when HandleHistoryChanged updates the
		// selection (see bug #1463)
		if (changing_selection)
			return;

		try {
			changing_selection = true;

			uint sel = selection_model.Selected;
			// GTK_INVALID_LIST_POSITION is uint.MaxValue.
			if (sel == uint.MaxValue)
				return;

			// Selecting a layer row or any of its object rows makes that layer current.
			LayersListViewItem? item = ItemAt (sel);
			if (item?.UserLayer is not { } layer)
				return;

			// Selecting the mask row makes the mask the paint target; anything else (a layer row, an
			// object row, a different layer) sends painting back to the layer raster.
			LayerMaskSelection.SetActiveMaskLayer (item.IsMaskRow ? layer : null);

			last_object_row = item.IsObjectRow ? (layer, item.ObjectIndex) : null;

			int doc_idx = active_document.Layers.IndexOf (layer);
			if (doc_idx >= 0 && active_document.Layers.CurrentUserLayerIndex != doc_idx)
				active_document.Layers.SetCurrentUserLayer (doc_idx);

			// Clicking a shape object row selects that shape in the editor and shows its control points.
			// Select by stored index, not by reference: Store() rebuilds ShapeObjects on every persist.
			if (item.ShapeObject is not null)
				LayerObjectSelection.RequestShapeSelect (layer, UserLayer.UserLayerIndexOfKind (layer, isText: false, item.ObjectIndex));
			// Clicking a text object row activates the Text tool and starts editing it (shows its handles).
			else if (item.TextObject is not null)
				LayerObjectSelection.RequestTextSelect (layer, UserLayer.UserLayerIndexOfKind (layer, isText: true, item.ObjectIndex));
			// A layer row, a mask row or a modifier row: nothing on the canvas is being edited any
			// more, so the tools drop the editing chrome they drew for whatever was. Without this,
			// clicking a text object's row and then its layer's row left the dashed re-edit
			// rectangle and the "Obj." badge sitting on the canvas with nothing selected.
			else
				LayerObjectSelection.RaiseObjectDeselected ();
		} finally {
			changing_selection = false;
			// Move Up/Down retarget between layer and object depending on what is selected.
			LayerObjectSelection.RaiseObjectSelectionChanged ();
		}
	}

	private void HandleRowActivated (
		Gtk.ListView sender,
		Gtk.ListView.ActivateSignalArgs args)
	{
		// Double-click opens Layer Properties — but only for a layer row. Object sub-rows are already
		// selected on single-click (HandleSelectionChanged); they have no properties dialog yet, so a
		// double-click on one must NOT open (and thereby rename via) the parent layer's properties.
		// A folder row renames its folder.
		LayersListViewItem? item = ItemAt (args.Position);
		if (item?.IsFolderRow == true) {
			LayersListViewItemWidget.ShowRenameFolderDialog (item);
			return;
		}

		if (item?.IsObjectRow == true)
			return;

		PintaCore.Actions.Layers.Properties.Activate ();
	}

	private void HandleActiveDocumentChanged (object? sender, EventArgs e)
	{
		Document? doc =
			PintaCore.Workspace.HasOpenDocuments
			? PintaCore.Workspace.ActiveDocument
			: null;

		if (active_document == doc)
			return;

		if (active_document != null) {
			active_document.History.HistoryItemAdded -= HandleHistoryChanged;
			active_document.History.ActionUndone -= HandleHistoryChanged;
			active_document.History.ActionRedone -= HandleHistoryChanged;
			active_document.Layers.LayerAdded -= HandleLayerAdded;
			active_document.Layers.LayerRemoved -= HandleLayerRemoved;
			active_document.Layers.SelectedLayerChanged -= HandleSelectedLayerChanged;
			active_document.Layers.LayerPropertyChanged -= HandleLayerPropertyChanged;
			active_document.Layers.LayersRearranged -= HandleLayersRearranged;
		}

		// Clear out old items and rebuild.
		list_model.RemoveMultiple (0, list_model.GetNItems ());
		child_models.Clear ();

		// Mask editing belongs to a document's dock selection; a stale mask target from the previous
		// document would redirect paint strokes to a layer that is no longer on screen.
		LayerMaskSelection.SetActiveMaskLayer (null);

		active_document = doc;
		if (doc is null)
			return;

		PopulateLayerRows (doc);

		doc.History.HistoryItemAdded += HandleHistoryChanged;
		doc.History.ActionUndone += HandleHistoryChanged;
		doc.History.ActionRedone += HandleHistoryChanged;
		doc.Layers.LayerAdded += HandleLayerAdded;
		doc.Layers.LayerRemoved += HandleLayerRemoved;
		doc.Layers.SelectedLayerChanged += HandleSelectedLayerChanged;
		doc.Layers.LayerPropertyChanged += HandleLayerPropertyChanged;
		doc.Layers.LayersRearranged += HandleLayersRearranged;
	}

	private void HandleHistoryChanged (object? sender, EventArgs e)
	{
		ArgumentNullException.ThrowIfNull (active_document);

		// Update the list view items to refresh their corresponding widgets.
		// This update should ideally be done through gobject property bindings instead, but we don't have the ability to add custom properties yet
		foreach ((_, _, LayersListViewItem item) in LayerAndFolderRows ().ToList ())
			item.NotifyLayerModified ();

		// The shape-creation history item is pushed *before* the engine's ShapeObjects are persisted
		// (same synchronous gesture), so reading them now would lag one shape behind. Defer to idle so
		// the refresh runs after the gesture returns to the main loop and ShapeObjects is current.
		// ponytail: idle-deferred read; the alternative is cross-assembly persist notifications.
		GLib.Functions.IdleAdd (GLib.Constants.PRIORITY_DEFAULT, () => {
			RefreshObjectRows ();
			return false;
		});
	}

	// Keep each layer's object sub-rows in sync with its ShapeObjects/TextObjects after edits.
	// Layers that already show children are repopulated in place (keeps expand state, no collapse
	// on every point edit); layers that gained/lost their first object have their root row replaced
	// so the tree re-evaluates expandability.
	private void RefreshObjectRows ()
	{
		if (active_document is null)
			return;

		// Prune child models for layers no longer in the document.
		foreach (UserLayer stale in child_models.Keys.Where (l => active_document.Layers.IndexOf (l) < 0).ToList ())
			child_models.Remove (stale);

		bool replacedRow = false;
		foreach ((Gio.ListStore rows, uint position, LayersListViewItem item) in LayerAndFolderRows ().ToList ())
			if (item.UserLayer is { } layer)
				replacedRow |= RefreshRow (rows, position, layer);

		// Replacing a root row makes the SingleSelection drop its selection (often snapping the dock
		// highlight to another layer), even though the document's current layer is unchanged — e.g.
		// drawing the first shape on a new layer leaves the highlight on Background. Re-sync the dock
		// selection to the current layer; the handler no-ops if selection already sits on it or one of
		// its object rows. (object-layer BUG 2)
		if (replacedRow)
			HandleSelectedLayerChanged (this, EventArgs.Empty);

		// Repopulating a child model replaces the sub-row objects, so a selected object row loses its
		// highlight even when its object is still there (e.g. the text tool re-rendering while you
		// edit). Put it back.
		RestoreObjectRowSelection ();
	}

	// Brings one layer's row and its object sub-rows up to date. Returns true if the root row had to
	// be replaced (which loses the dock selection — see the caller).
	private bool RefreshRow (Gio.ListStore rows, uint position, UserLayer layer)
	{
		if (!HasSubRows (layer))
			return DropChildModel (rows, position, layer);

		bool isFirstObject = !child_models.TryGetValue (layer, out Gio.ListStore? store);

		// A visibility toggle mutates objects in place - the set of rows is unchanged. Repopulating
		// the child store would recreate every row widget and bounce the list's scroll position,
		// so skip it entirely when the row layout is identical; the NotifyLayerModified pass above
		// already refreshed each row's visible state.
		if (!isFirstObject && ChildLayoutMatches (store!, layer)) {
			for (uint c = 0; c < store!.GetNItems (); ++c)
				if (store.GetObject (c) is LayersListViewItem child)
					child.NotifyLayerModified ();
			return false;
		}

		// A layer that had no child model yet was not expandable, so the tree must re-run the child
		// create func — that needs the root row replaced. Once it has one, every later add/remove is
		// an in-place store update: the row (and the user's expansion) survives, so adding a
		// second/third object doesn't collapse the layer.
		if (isFirstObject) {
			store = Gio.ListStore.New (LayersListViewItem.GetGType ());
			child_models[layer] = store;
		}

		// Populate before touching the root row, so when the tree asks for children it gets a ready model.
		PopulateChildModel (store!, layer);

		if (!isFirstObject)
			return false;

		LayersListViewItem replacement = ReplaceRow (rows, position, layer);
		// Expand it so the object that just appeared is visible without a manual click.
		ExpandRowFor (replacement);
		return true;
	}

	// True when the store already holds one row per visible object/mask slot, in the same order and
	// bound to the same underlying object, as a fresh populate would produce — i.e. repopulating
	// would change nothing structural. Walks layer.Objects the same way PopulateChildModel does
	// (skipping objects that get no row) so store position i is compared against the object that
	// actually produced it, not against whatever sits at raw index i in the unfiltered list — an
	// earlier version compared by raw position, which drifted out of alignment the moment any
	// object in the middle of the list had no row (e.g. a rasterize-on-finalize shape or text), and
	// compared only kind rather than identity, so a store row could go on pointing at a stale
	// object of the same kind (e.g. text A swapped for text B at the same slot) without being
	// caught here.
	private static bool ChildLayoutMatches (Gio.ListStore store, UserLayer layer)
	{
		uint i = 0;

		if (layer.HasMask) {
			if (i >= store.GetNItems () || store.GetObject (i) is not LayersListViewItem { IsMaskRow: true })
				return false;
			i++;
		}

		for (int oi = layer.Objects.Count - 1; oi >= 0; --oi) {
			ILayerObject obj = layer.Objects[oi];
			if (!UserLayer.GetsSubRow (obj))
				continue;

			if (i >= store.GetNItems ())
				return false;

			LayersListViewItem? existing = store.GetObject (i) as LayersListViewItem;
			// Text and modifier nodes keep their own identity across a rebuild, so compare by
			// reference. Shapes don't: ShapeEngineCollection.Store rebuilds ShapeObjects with new
			// instances on every persist (see LayersListViewItem.ObjectIndex), so a live drag would
			// force a full repopulate - and the widget-recreation/scroll-bounce this check exists to
			// avoid - on every mouse-move if shapes were compared by identity too. Kind is the best
			// available check for them.
			bool matches = obj switch {
				TextObject text => ReferenceEquals (existing?.TextObject, text),
				ShapeObject shape => existing?.ShapeObject is not null,
				ILayerModifierNode node => ReferenceEquals (existing?.ModifierNode, node),
				_ => false,
			};
			if (!matches)
				return false;

			i++;
		}

		return i == store.GetNItems ();
	}

	// The layer holds no objects: drop its child model and replace the row so it stops being
	// expandable. No-op (and no row replacement) if it never had one.
	private bool DropChildModel (Gio.ListStore rows, uint position, UserLayer layer)
	{
		if (!child_models.Remove (layer))
			return false;

		ReplaceRow (rows, position, layer);
		return true;
	}

	private LayersListViewItem ReplaceRow (Gio.ListStore rows, uint position, UserLayer layer)
	{
		LayersListViewItem replacement = LayersListViewItem.New (active_document!, layer);
		rows.Remove (position);
		rows.Insert (position, replacement);
		return replacement;
	}

	// Every folder row and layer row, with the store holding it and its position there: the root
	// rows, then each folder's layer rows. Object and mask sub-rows are not included.
	private IEnumerable<(Gio.ListStore Rows, uint Position, LayersListViewItem Item)> LayerAndFolderRows ()
	{
		foreach (Gio.ListStore rows in folder_models.Values.Prepend (list_model))
			for (uint i = 0; i < rows.GetNItems (); ++i)
				if (rows.GetObject (i) is LayersListViewItem item)
					yield return (rows, i, item);
	}

	// Expands the tree row holding the given item, if it is currently in the tree.
	private void ExpandRowFor (LayersListViewItem item)
	{
		uint n = tree_model.GetNItems ();
		for (uint i = 0; i < n; ++i) {
			Gtk.TreeListRow? row = tree_model.GetRow (i);
			if (row?.GetItem () == item) {
				row.SetExpanded (true);
				return;
			}
		}
	}

	private void ExpandFolderRow (LayerFolder folder)
	{
		for (uint i = 0; i < tree_model.GetNItems (); ++i) {
			Gtk.TreeListRow? row = tree_model.GetRow (i);
			if (row?.GetItem () is LayersListViewItem item && item.Folder == folder) {
				row.SetExpanded (true);
				return;
			}
		}
	}

	// Expands every folder and layer row matching shouldExpand, children of newly expanded rows
	// included (the row count is re-read as rows open).
	private void ExpandRows (Func<LayersListViewItem, bool> shouldExpand)
	{
		for (uint i = 0; i < tree_model.GetNItems (); ++i) {
			Gtk.TreeListRow? row = tree_model.GetRow (i);
			if (row?.GetItem () is LayersListViewItem item && !item.IsObjectRow && !item.IsMaskRow && shouldExpand (item))
				row.SetExpanded (true);
		}
	}

	// What an expandable row stands for, across a rebuild that replaces the row objects.
	private static object? RowKey (LayersListViewItem item)
		=> item.Folder ?? (object?) item.UserLayer;

	private HashSet<object> ExpandedRowKeys ()
	{
		HashSet<object> keys = [];
		for (uint i = 0; i < tree_model.GetNItems (); ++i) {
			Gtk.TreeListRow? row = tree_model.GetRow (i);
			if (row is not null && row.GetExpanded () && row.GetItem () is LayersListViewItem item && RowKey (item) is { } key)
				keys.Add (key);
		}
		return keys;
	}

	// Moves the selected object sub-row one step up (+1) or down (-1) in its layer's z-order, for
	// the Move Layer Up/Down commands. With probe, only reports whether the move is possible.
	// Returns false for a plain layer row, so the caller moves the layer instead.
	// ponytail: steps by one position in layer.Objects, which may be a transient
	// rasterize-on-finalize shape that has no row; skip those here if that ever shows up.
	private bool MoveSelectedObjectRow (int direction, bool probe)
	{
		if (active_document is null || last_object_row is not { } sel)
			return false;

		UserLayer layer = sel.Layer;
		int target = sel.Index + direction;
		if (active_document.Layers.IndexOf (layer) < 0 || sel.Index >= layer.Objects.Count || target < 0 || target >= layer.Objects.Count)
			return false;

		if (probe)
			return true;

		if (FindObjectItem (layer, sel.Index) is not { } item)
			return false;

		item.MoveObjectTo (target);
		last_object_row = (layer, target);
		RestoreObjectRowSelection ();

		// The move's own refresh ran against the old index, and restoring the selection is silent, so
		// tell the layer actions to re-probe: otherwise Move Up/Down keep the sensitivity they had
		// before the move and the object can only be moved once.
		LayerObjectSelection.RaiseObjectSelectionChanged ();
		return true;
	}

	// The row item for an object, looked up in the layer's child model so it is found whether or not
	// the layer is currently expanded in the tree.
	private LayersListViewItem? FindObjectItem (UserLayer layer, int objectIndex)
	{
		if (!child_models.TryGetValue (layer, out Gio.ListStore? store))
			return null;

		for (uint i = 0; i < store.GetNItems (); ++i)
			if (store.GetObject (i) is LayersListViewItem item && item.ObjectIndex == objectIndex)
				return item;

		return null;
	}

	// Puts the dock highlight back on the remembered object sub-row after a rebuild replaced the row
	// objects. Silent: re-selecting must not re-fire the click behaviour (activating the tool and
	// restarting the edit), which would feed back into another rebuild.
	private void RestoreObjectRowSelection ()
	{
		if (last_object_row is not { } sel)
			return;

		uint n = tree_model.GetNItems ();
		for (uint i = 0; i < n; ++i) {
			LayersListViewItem? item = ItemAt (i);
			if (item is null || !item.IsObjectRow || item.UserLayer != sel.Layer || item.ObjectIndex != sel.Index)
				continue;

			try {
				changing_selection = true;
				selection_model.SelectItem (i, unselectRest: true);
			} finally {
				changing_selection = false;
			}
			return;
		}
	}

	// Highlights the sub-row for the object canvas editing just selected. Silent like the
	// restore path: re-selecting must not re-fire the click behaviour (activating the tool
	// and restarting the edit), which would feed back into another rebuild. Skips quietly
	// when the object has no row (e.g. a rasterize-on-finalize shape, which never gets one).
	private void HandleObjectEditSelected (UserLayer layer, int objectsIndex)
	{
		if (active_document is null || active_document.Layers.IndexOf (layer) < 0)
			return;

		// The layer may sit in a collapsed folder, and may never have been expanded, so its child
		// model may not exist yet. RefreshRow creates, populates and expands it; a no-op when
		// already current.
		if (layer.Folder is { } folder)
			ExpandFolderRow (folder);

		foreach ((Gio.ListStore rows, uint position, LayersListViewItem item) in LayerAndFolderRows ()) {
			if (item.UserLayer == layer) {
				RefreshRow (rows, position, layer);
				break;
			}
		}

		last_object_row = (layer, objectsIndex);
		RestoreObjectRowSelection ();
		list_view.ScrollToSelectedItem (selection_model);
	}

	// Selects the row for a layer (the layer's own row, not one of its object rows). With reveal,
	// a collapsed folder holding the layer is opened first; without, its row is left unselected.
	private void SelectLayerRow (UserLayer layer, bool reveal = true)
	{
		if (reveal && layer.Folder is { } folder)
			ExpandFolderRow (folder);

		uint n = tree_model.GetNItems ();
		for (uint i = 0; i < n; ++i) {
			LayersListViewItem? item = ItemAt (i);
			if (item is not null && !item.IsObjectRow && item.UserLayer == layer) {
				selection_model.SelectItem (i, unselectRest: true);
				list_view.ScrollToSelectedItem (selection_model);
				return;
			}
		}
	}

	private void HandleLayerAdded (object? sender, IndexEventArgs e)
	{
		ArgumentNullException.ThrowIfNull (active_document);

		// Root rows mirror the layers one to one only while there are no folders.
		if (ShowsFolders ()) {
			RebuildRows ();
			return;
		}

		int count = active_document.Layers.Count ();
		if (e.Index < 0 || e.Index >= count)
			return;

		int index = count - 1 - e.Index;
		if (index < 0) index = 0;
		if (index > (int) list_model.GetNItems ()) index = (int) list_model.GetNItems ();

		try {
			list_model.Insert ((uint) index, LayersListViewItem.New (active_document, active_document.Layers[e.Index]));
		} catch (Exception ex) {
			// The incremental insert assumes list_model already mirrors the document's layers; if
			// that assumption is wrong the index is off and the dock would stay desynced for the
			// rest of this document's session (nothing re-syncs it until the active document
			// changes). Rebuild the whole list from the document instead, and log so the desync
			// is diagnosable rather than silent.
			Console.Error.WriteLine ($"LayersListView: incremental layer-add failed, rebuilding from document: {ex}");
			RebuildRows ();
			return;
		}
		list_view.ScrollToSelectedItem (selection_model);
	}

	// Fill list_model from a document's layers, top layer first, with folders open, and move the
	// selection onto its active layer. Caller clears list_model / child_models first.
	private void PopulateLayerRows (Document doc)
	{
		folder_models.Clear ();
		AppendLayerRows (doc);
		ExpandRows (item => item.IsFolderRow);

		int cur = doc.Layers.CurrentUserLayerIndex;
		if (cur >= 0 && cur < doc.Layers.Count ())
			SelectLayerRow (doc.Layers[cur]);
	}

	// A run of layers in one folder becomes one folder row holding their rows.
	private void AppendLayerRows (Document doc)
	{
		foreach (UserLayer layer in doc.Layers.UserLayers.Reverse ()) {
			LayersListViewItem row = LayersListViewItem.New (doc, layer);
			if (layer.Folder is not { } folder) {
				list_model.Append (row);
				continue;
			}

			if (!folder_models.TryGetValue (folder, out Gio.ListStore? rows)) {
				rows = Gio.ListStore.New (LayersListViewItem.GetGType ());
				folder_models[folder] = rows;
				list_model.Append (LayersListViewItem.NewFolderRow (doc, folder));
			}
			rows.Append (row);
		}
	}

	private bool ShowsFolders ()
		=> folder_models.Count > 0 || active_document!.Layers.UserLayers.Any (layer => layer.Folder is not null);

	// Rebuilds every row from the document. Folders and layers keep their expansion (a folder new to
	// the panel opens, so a layer just put in one stays in view), and the selection goes back on the
	// current layer's row — or its mask row while the mask is the paint target — with the selection
	// handler muted: a rebuild must not change the current layer or end an edit.
	private void RebuildRows ()
	{
		Document doc = active_document!;
		HashSet<object> expanded = ExpandedRowKeys ();
		HashSet<LayerFolder> shownFolders = [.. folder_models.Keys];

		bool wasChangingSelection = changing_selection;
		changing_selection = true;
		try {
			list_model.RemoveMultiple (0, list_model.GetNItems ());
			folder_models.Clear ();

			// No row holds the cached object stores now, so they can be brought up to date without
			// the reentrancy CreateChildModel has to avoid.
			foreach (UserLayer layer in child_models.Keys.ToList ()) {
				if (doc.Layers.IndexOf (layer) < 0 || !HasSubRows (layer))
					child_models.Remove (layer);
				else
					PopulateChildModel (child_models[layer], layer);
			}

			AppendLayerRows (doc);
			ExpandRows (item => expanded.Contains (RowKey (item)!) || (item.Folder is { } folder && !shownFolders.Contains (folder)));
			SelectCurrentRow (doc);
		} finally {
			changing_selection = wasChangingSelection;
		}

		RestoreObjectRowSelection ();
		list_view.ScrollToSelectedItem (selection_model);
	}

	private void SelectCurrentRow (Document doc)
	{
		int cur = doc.Layers.CurrentUserLayerIndex;
		if (cur < 0 || cur >= doc.Layers.Count ())
			return;

		UserLayer layer = doc.Layers[cur];
		if (LayerMaskSelection.IsActiveMaskLayer (layer) && SelectFirstRow (item => item.IsMaskRow && item.UserLayer == layer))
			return;

		SelectFirstRow (item => !item.IsObjectRow && !item.IsMaskRow && item.UserLayer == layer);
	}

	private bool SelectFirstRow (Func<LayersListViewItem, bool> matches)
	{
		for (uint i = 0; i < tree_model.GetNItems (); ++i) {
			if (ItemAt (i) is not { } item || !matches (item))
				continue;

			selection_model.SelectItem (i, unselectRest: true);
			return true;
		}
		return false;
	}

	private void HandleLayersRearranged (object? sender, EventArgs e)
		=> RebuildRows ();

	private void HandleLayerRemoved (object? sender, IndexEventArgs e)
	{
		ArgumentNullException.ThrowIfNull (active_document);

		if (ShowsFolders ()) {
			RebuildRows ();
			return;
		}

		int count = active_document.Layers.Count (); // count after removal
							     // e.Index is the doc index that was removed.
		int modelIndex = count - e.Index;
		// Clamp to valid range; if out of range, ignore (move is handled via Added+Removed pair).
		if (modelIndex < 0 || modelIndex >= (int) list_model.GetNItems ())
			return;

		// Note: don't need to subtract 1 because the layer has already been removed from the document.
		try {
			list_model.Remove ((uint) modelIndex);
		} catch {
			// Ignore if already removed via move sequence.
		}

		// Removing the selected row empties the selection (autoselect is off), and deleting a layer
		// raises no SelectedLayerChanged of its own, so put the highlight back on the current layer.
		HandleSelectedLayerChanged (this, EventArgs.Empty);
		list_view.ScrollToSelectedItem (selection_model);
	}

	private void HandleSelectedLayerChanged (object? sender, EventArgs e)
	{
		ArgumentNullException.ThrowIfNull (active_document);

		int count = active_document.Layers.Count ();
		if (count == 0)
			return;

		int cur = active_document.Layers.CurrentUserLayerIndex;
		if (cur < 0 || cur >= count)
			return;

		UserLayer layer = active_document.Layers[cur];

		// If the selection is already on this layer's row or one of its object rows, leave it —
		// otherwise clicking an object row would immediately bounce selection up to the layer row.
		LayersListViewItem? current = ItemAt (selection_model.Selected);
		if (current?.UserLayer == layer)
			return;

		SelectLayerRow (layer);
	}

	private void HandleLayerPropertyChanged (object? sender, EventArgs e)
	{
		// Treat the same as an undo event, and update the widgets.
		HandleHistoryChanged (sender, e);
	}
}
