//
// LayersListViewItemWidget.cs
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
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cairo;
using GObject;
using Pinta.Core;

namespace Pinta.Gui.Widgets;

// GObject subclass for use with Gio.ListStore
[GObject.Subclass<GObject.Object>]
public sealed partial class LayersListViewItem
{
	private CanvasRenderer? canvas_renderer;

	// NRT - GObject requires a parameterless constructor, and these don't have simple defaults
	private Document? document;
	public UserLayer? UserLayer { get; private set; }
	public Document? Document => document;

	// When set, this row represents a re-editable object (shape or text) nested under UserLayer,
	// rather than the layer itself. Object rows support select, show/hide, rename and reorder.
	public ShapeObject? ShapeObject { get; private set; }
	public TextObject? TextObject { get; private set; }
	// A modifier node (adjustment/effect/transform) nested under UserLayer. Unlike a shape or text
	// row, it applies to every row beneath it, which the label marks so the ordering reads correctly.
	public ILayerModifierNode? ModifierNode { get; private set; }
	// A mask row stands for the layer's mask slot (see UserLayer.Mask). It is displayed like an
	// object sub-row (no thumbnail, tinted, badge) but is not a z-ordered object: it applies to the
	// whole layer, is not draggable, and has no opacity/blend/property editor.
	public bool IsMaskRow { get; private set; }
	public bool IsObjectRow => ShapeObject is not null || TextObject is not null || ModifierNode is not null;

	// A folder row heads a run of layer rows (see LayerFolder). It has no layer of its own:
	// UserLayer is null, and the layer-only operations skip it.
	public LayerFolder? Folder { get; private set; }
	public bool IsFolderRow => Folder is not null;

	// Index of this object within its layer's ShapeObjects/TextObjects list. Used to select the shape
	// by position rather than by reference, because ShapeEngineCollection.Store rebuilds ShapeObjects
	// with new instances on every persist (a held reference goes stale, but the ordering is stable).
	public int ObjectIndex { get; private set; }

	// Set only on the copy a non-modal window holds (see NewPinnedToObject): it resolves its object by
	// reference, so reordering or deleting objects under the window never retargets it onto another.
	private ILayerObject? pinned_object;

	public static LayersListViewItem New (Document doc, UserLayer userLayer)
	{
		LayersListViewItem item = NewWithProperties ([]);
		item.document = doc;
		item.UserLayer = userLayer;
		return item;
	}

	public static LayersListViewItem NewShapeObject (Document doc, UserLayer userLayer, ShapeObject shape, int index)
	{
		LayersListViewItem item = NewWithProperties ([]);
		item.document = doc;
		item.UserLayer = userLayer;
		item.ShapeObject = shape;
		item.ObjectIndex = index;
		return item;
	}

	public static LayersListViewItem NewTextObject (Document doc, UserLayer userLayer, TextObject text, int index)
	{
		LayersListViewItem item = NewWithProperties ([]);
		item.document = doc;
		item.UserLayer = userLayer;
		item.TextObject = text;
		item.ObjectIndex = index;
		return item;
	}

	public static LayersListViewItem NewModifierNode (Document doc, UserLayer userLayer, ILayerModifierNode node, int index)
	{
		LayersListViewItem item = NewWithProperties ([]);
		item.document = doc;
		item.UserLayer = userLayer;
		item.ModifierNode = node;
		item.ObjectIndex = index;
		return item;
	}

	public static LayersListViewItem NewMaskRow (Document doc, UserLayer userLayer)
	{
		LayersListViewItem item = NewWithProperties ([]);
		item.document = doc;
		item.UserLayer = userLayer;
		item.IsMaskRow = true;
		item.ObjectIndex = -1;
		return item;
	}

	public static LayersListViewItem NewFolderRow (Document doc, LayerFolder folder)
	{
		LayersListViewItem item = NewWithProperties ([]);
		item.document = doc;
		item.Folder = folder;
		item.ObjectIndex = -1;
		return item;
	}

	/// <summary>
	/// A copy of the object <paramref name="row"/> stands for that keeps addressing the same object
	/// however the layer's objects are reordered or deleted afterwards — for windows that stay open
	/// while the dock changes. Once the object leaves the layer (or is replaced by a persist), the
	/// copy's object reads as gone and its edits and history pushes are skipped.
	/// </summary>
	public static LayersListViewItem NewPinnedToObject (LayersListViewItem row)
	{
		LayersListViewItem item = NewWithProperties ([]);
		item.document = row.document;
		item.UserLayer = row.UserLayer;
		item.ShapeObject = row.ShapeObject;
		item.TextObject = row.TextObject;
		item.ModifierNode = row.ModifierNode;
		item.ObjectIndex = -1; // Never addressed by position, even if the object was already gone.
		item.pinned_object = row.LiveObject;
		return item;
	}

	/// <summary>Whether the mask this row stands for is hidden (disabled).</summary>
	public bool MaskHidden => UserLayer?.Mask?.Hidden ?? false;

	public string Label {
		get {
			if (Folder is not null)
				return Folder.Name;
			if (IsMaskRow)
				return Translations.GetString ("Layer Mask");
			if (ModifierNode is not null)
				// Translators: a layer modifier row in the layers dock; it applies to everything below it.
				return Translations.GetString ("▼ {0}", ModifierNode.DisplayName);
			if (ShapeObject is not null)
				return string.IsNullOrEmpty (ObjectName) ? ShapeTypeName (ShapeObject.ShapeType) : ObjectName;
			if (TextObject is not null)
				return string.IsNullOrEmpty (ObjectName) ? Translations.GetString ("Text") : ObjectName;
			return UserLayer?.Name ?? string.Empty;
		}
	}

	private static string ShapeTypeName (ShapeObjectType type) => type switch {
		ShapeObjectType.Ellipse => Translations.GetString ("Ellipse"),
		ShapeObjectType.RoundedLineSeries => Translations.GetString ("Rounded Rectangle"),
		ShapeObjectType.Triangle => Translations.GetString ("Triangle"),
		ShapeObjectType.OpenLineCurveSeries => Translations.GetString ("Line/Curve"),
		_ => Translations.GetString ("Shape"),
	};

	public bool Visible => IsFolderRow ? !Folder!.Hidden : IsObjectRow ? !ObjectHidden : IsMaskRow ? !MaskHidden : !UserLayer?.Hidden ?? false;

	/// <summary>Whether this row's layer is hidden by the folder it sits in.</summary>
	public bool InHiddenFolder => UserLayer?.Folder?.Hidden ?? false;

	/// <summary>
	/// Whether this object row is the bottom one under its layer, which ends the hierarchy line with
	/// an elbow instead of carrying it on down. Object rows are listed top-first, so the bottom row is
	/// the one at index 0 of the layer's object list.
	/// ponytail: index 0 may be a rasterize-on-finalize shape or text object that gets no row, in
	/// which case the line runs one row too far; give the row its position in the child model if that
	/// ever shows.
	/// </summary>
	public bool IsLastObjectRow
		=> IsObjectRow
			? ObjectIndex == 0
			: IsMaskRow && !(UserLayer?.HasObjectSubNodes ?? false);

	public string TooltipText {
		get {
			if (UserLayer is null)
				return string.Empty;
			string blend = UserBlendOps.GetBlendModeName (UserLayer.BlendMode);
			int opacity = (int) Math.Round (UserLayer.Opacity * 100);
			return Translations.GetString ("Blend Mode: {0}", blend) + "\n"
				+ Translations.GetString ("Opacity: {0}%", opacity) + "\n\n"
				+ Translations.GetString ("Double-click for Layer Properties") + "\n"
				+ Translations.GetString ("Drag and drop to reorder");
		}
	}

	public ImageSurface BuildThumbnail (
		int widthRequest,
		int heightRequest)
	{
		if (document is null || UserLayer is null)
			throw new InvalidOperationException ($"{nameof (LayersListViewItem)} is not initialized");

		List<Layer> layers = UserLayer.GetLayersToPaint ().ToList ();
		// For the current layer, show the selection layer too (e.g. when moving the selection's contents).
		if (UserLayer == document.Layers.CurrentUserLayer && document.Layers.ShowSelectionLayer)
			layers.Add (document.Layers.SelectionLayer);

		// Directly use the layer's surface if there isn't any blending required.
		if (layers.Count == 1)
			return layers[0].Surface;

		// The renderer scales by width alone, so a surface with the row's shape rather than the
		// image's would show an empty band (or crop) that the image itself does not have.
		Size fitted = FitInside (document.ImageSize, widthRequest, heightRequest);
		ImageSurface surface = CairoExtensions.CreateImageSurface (Format.Argb32, fitted.Width, fitted.Height);

		canvas_renderer ??= new CanvasRenderer (
			PintaCore.LivePreview,
			PintaCore.Workspace,
			enableLivePreview: false,
			enableBackgroundPattern: true);
		canvas_renderer.Initialize (document.ImageSize, fitted);
		canvas_renderer.Render (layers, surface, PointI.Zero);

		return surface;
	}

	/// <summary>The largest size with <paramref name="image"/>'s aspect ratio that fits the box.</summary>
	private static Size FitInside (Size image, int boxWidth, int boxHeight)
	{
		double scale = Math.Min (boxWidth / (double) image.Width, boxHeight / (double) image.Height);
		return new Size (
			Math.Max (1, (int) Math.Round (image.Width * scale)),
			Math.Max (1, (int) Math.Round (image.Height * scale)));
	}

	public void HandleVisibilityToggled (bool visible)
	{
		if (Folder is not null) {
			SetFolderProperties (
				LayerFolderProperties.Of (Folder) with { Hidden = !visible },
				visible ? Translations.GetString ("Show Folder") : Translations.GetString ("Hide Folder"));
			return;
		}

		if (document is null || UserLayer is null)
			throw new InvalidOperationException ($"{nameof (LayersListViewItem)} is not initialized");

		if (Visible == visible)
			return;

		if (IsObjectRow) {
			SetObjectHidden (!visible);
			return;
		}

		if (IsMaskRow) {
			SetMaskHidden (!visible);
			return;
		}

		Document doc = PintaCore.Workspace.ActiveDocument;

		LayerProperties initial = new (UserLayer.Name, visible, UserLayer.Opacity, UserLayer.BlendMode);
		LayerProperties updated = new (UserLayer.Name, !visible, UserLayer.Opacity, UserLayer.BlendMode);

		UpdateLayerPropertiesHistoryItem historyItem = new (
			visible ? Resources.StandardIcons.ViewReveal : Resources.StandardIcons.ViewConceal,
			visible ? Translations.GetString ("Show Layer") : Translations.GetString ("Hide Layer"),
			doc.Layers.IndexOf (UserLayer),
			initial,
			updated);

		doc.History.PushNewItem (historyItem);

		historyItem.Redo ();
	}

	public void RenameFolder (string name)
	{
		if (Folder is null || string.IsNullOrWhiteSpace (name))
			return;

		SetFolderProperties (LayerFolderProperties.Of (Folder) with { Name = name.Trim () }, Translations.GetString ("Rename Folder"));
	}

	/// <summary>Dissolves this row's folder; its layers stay where they are.</summary>
	public void RemoveFolder ()
	{
		if (document is null || Folder is not { } folder)
			return;

		PintaCore.Actions.Layers.Rearrange (
			document,
			Resources.StandardIcons.Folder,
			Translations.GetString ("Remove Folder"),
			slots => LayerFolders.RemoveFolder (slots, folder));
	}

	private void SetFolderProperties (LayerFolderProperties after, string text)
	{
		if (document is null || Folder is null || LayerFolderProperties.Of (Folder) == after)
			return;

		LayerFolderPropertiesHistoryItem historyItem = new (
			Resources.StandardIcons.Folder,
			text,
			Folder,
			LayerFolderProperties.Of (Folder),
			after);

		// Applied before the push: the push is what refreshes the panel's rows, so a change made
		// after it (a rename, the faded look of a hidden folder's layers) would not show until the
		// next rebuild.
		Folder.Name = after.Name;
		Folder.Hidden = after.Hidden;
		document.History.PushNewItem (historyItem);
		document.Workspace.Invalidate ();
	}

	/// <summary>
	/// The live object this row stands for, resolved by index rather than through the held reference
	/// (which goes stale when the object lists are rebuilt on persist) — except on a pinned copy, which
	/// looks its object up by reference. Null when this is a layer row or the object is gone (e.g.
	/// rasterized).
	/// </summary>
	private ILayerObject? LiveObject
		=> IsObjectRow ? UserLayer?.FindObjectAt (LiveObjectIndex) : null;

	/// <summary>Where this row's object is looked up in its layer's object list right now.</summary>
	private int LiveObjectIndex
		=> pinned_object is null
			? ObjectIndex
			: UserLayer?.Objects.FindIndex (o => ReferenceEquals (o, pinned_object)) ?? -1;

	/// <summary>Whether this row's object is still on its layer (false once it is deleted or baked).</summary>
	public bool ObjectExists => LiveObject is not null;

	/// <summary>
	/// Bakes just this row's object into its layer's base raster (the per-object counterpart of the
	/// layer menu's "Rasterize All Objects"), prompting first. The object stops being editable.
	/// </summary>
	public void RasterizeObject ()
	{
		if (document is null || UserLayer is null || LiveObject is not { } obj)
			return;

		// A modifier node's pixels are not separable from the objects beneath it once the accumulator
		// has run, so rasterizing one bakes the layer's whole stack. Say so before doing it.
		if (obj is ILayerModifierNode) {
			if (!ObjectRasterizer.Confirm (
				PintaCore.Chrome,
				[Translations.GetString ("every effect and object on this layer")]))
				return;

			ObjectRasterizer.RasterizeModifierStack (
				document,
				PintaCore.Workspace,
				PintaCore.Chrome,
				UserLayer,
				icon: Resources.Icons.LayerMergeDown);
			return;
		}

		bool isText = obj is TextObject;
		int kindIndex = UserLayer.UserLayerIndexOfKind (UserLayer, isText, ObjectIndex);
		if (kindIndex < 0)
			return;

		if (!ObjectRasterizer.Confirm (PintaCore.Chrome, [Label]))
			return;

		ObjectRasterizer.RasterizeSubset (
			document,
			PintaCore.Workspace,
			PintaCore.Chrome,
			UserLayer,
			isText ? [] : [kindIndex],
			isText ? [kindIndex] : []);
	}

	/// <summary>
	/// Removes this row's object from its layer entirely, as one undoable step. Reuses the rasterize
	/// history item, which is a plain swap of the base surface, the object surface and the object
	/// list — exactly what a delete has to restore.
	/// </summary>
	public void DeleteObject ()
	{
		if (document is null || UserLayer is null || LiveObject is not { } obj)
			return;

		ObjectRasterizer.RemoveObject (
			document,
			PintaCore.Workspace,
			PintaCore.Chrome,
			UserLayer,
			obj,
			Resources.Icons.LayerDelete,
			Translations.GetString ("Delete Object"));

		// The object's on-canvas editing chrome (handles, re-edit rectangles) lives on the overlay
		// layer and would otherwise hover over an object that no longer exists.
		document.Layers.OverlayLayer.Clear ();
		LayerObjectSelection.RaiseObjectsChanged ();
	}

	/// <summary>
	/// Removes this layer's mask entirely, as one undoable step. Ends mask editing (the mask row is
	/// gone, so the paint tools return to the layer raster).
	/// </summary>
	public void DeleteMask ()
	{
		if (UserLayer is null || !UserLayer.HasMask)
			return;

		UserLayer layer = UserLayer;
		LayerMask mask = layer.Mask!;

		LayerMaskHistoryItem hist = new (
			PintaCore.Workspace,
			Resources.Icons.LayerDelete,
			Translations.GetString ("Delete Layer Mask"),
			layer,
			beforeSurface: mask.Surface.Clone (),
			afterSurface: null,
			beforeHidden: mask.Hidden);

		layer.DropMask ();

		Pinta.Core.ObjectOpacity.RefreshLayer (PintaCore.Workspace, PintaCore.Chrome, layer);
		document?.History.PushNewItem (hist);

		LayerObjectSelection.RaiseObjectsChanged ();
	}

	/// <summary>Current opacity (0..1) of the object this row represents.</summary>
	public double ObjectOpacity
		=> LiveObject?.Opacity ?? 1.0;

	/// <summary>Whether the object this row represents is hidden from every render path.</summary>
	public bool ObjectHidden
		=> LiveObject?.Hidden ?? false;

	/// <summary>The object's user-given name, or empty when it still uses the type default.</summary>
	public string ObjectName
		=> LiveObject?.Name ?? string.Empty;

	/// <summary>Current blend mode of the object this row represents.</summary>
	public BlendMode ObjectBlendMode
		=> LiveObject?.BlendMode ?? BlendMode.Normal;

	/// <summary>
	/// Toggles the mask this row represents between hidden (disabled) and active, as one undoable
	/// step. A hidden mask lets the layer render unmasked without deleting the mask.
	/// </summary>
	public void SetMaskHidden (bool hidden)
	{
		if (UserLayer is null || UserLayer.Mask is null)
			return;

		if (UserLayer.Mask.Hidden == hidden)
			return;

		// The mask visibility is a plain one-field swap: Undo applies the opposite state.
		UserLayer.Mask.Hidden = hidden;

		Pinta.Core.ObjectOpacity.RefreshLayer (PintaCore.Workspace, PintaCore.Chrome, UserLayer);

		document?.History.PushNewItem (
			new LayerMaskVisibleHistoryItem (
				PintaCore.Workspace,
				Resources.Icons.LayerProperties,
				hidden ? Translations.GetString ("Hide Layer Mask") : Translations.GetString ("Show Layer Mask"),
				UserLayer, hidden));
	}

	/// <summary>
	/// Applies an opacity to this row's object and re-renders, with no history item — used for the
	/// live drag of the opacity slider. <see cref="PushObjectOpacityHistory"/> records the whole
	/// drag as one undoable step once the slider is dismissed.
	/// </summary>
	public void SetObjectOpacity (double opacity)
	{
		if (UserLayer is null || LiveObject is not { } obj)
			return;

		obj.Opacity = opacity;
		Pinta.Core.ObjectOpacity.RefreshLayer (PintaCore.Workspace, PintaCore.Chrome, UserLayer);
	}

	public void PushObjectOpacityHistory (double previousOpacity)
		=> PushObjectProperty (
			Translations.GetString ("Object Opacity"),
			o => o.Opacity,
			(o, v) => o.Opacity = v,
			previousOpacity);

	/// <summary>
	/// Applies a blend mode to this row's object and re-renders, with no history item — used for the
	/// live dropdown in the popover. <see cref="PushObjectBlendModeHistory"/> records the change as
	/// one undoable step once the popover closes.
	/// </summary>
	public void SetObjectBlendMode (BlendMode mode)
	{
		if (UserLayer is null || LiveObject is not { } obj || obj.BlendMode == mode)
			return;

		obj.BlendMode = mode;
		Pinta.Core.ObjectOpacity.RefreshLayer (PintaCore.Workspace, PintaCore.Chrome, UserLayer);
	}

	public void PushObjectBlendModeHistory (BlendMode previousMode)
		=> PushObjectProperty (
			Translations.GetString ("Object Blend Mode"),
			o => o.BlendMode,
			(o, v) => o.BlendMode = v,
			previousMode);

	public void SetObjectHidden (bool hidden)
	{
		if (LiveObject is not { } obj || obj.Hidden == hidden)
			return;

		bool before = obj.Hidden;
		SetObjectHiddenLive (hidden);
		PushObjectHiddenHistory (before);
	}

	/// <summary>
	/// Applies visibility to this row's object and re-renders, with no history item — the object
	/// properties dialog's live checkbox, which records one step when the dialog is accepted.
	/// </summary>
	public void SetObjectHiddenLive (bool hidden)
	{
		if (UserLayer is null || LiveObject is not { } obj || obj.Hidden == hidden)
			return;

		obj.Hidden = hidden;
		Pinta.Core.ObjectOpacity.RefreshLayer (PintaCore.Workspace, PintaCore.Chrome, UserLayer);
	}

	public void PushObjectHiddenHistory (bool previousHidden)
		=> PushObjectProperty (
			previousHidden ? Translations.GetString ("Show Object") : Translations.GetString ("Hide Object"),
			o => o.Hidden,
			(o, v) => o.Hidden = v,
			previousHidden);

	public void RenameObject (string name)
	{
		if (LiveObject is not { } obj || obj.Name == name)
			return;

		string before = obj.Name;
		obj.Name = name;
		PushObjectProperty (
			Translations.GetString ("Rename Object"),
			o => o.Name,
			(o, v) => o.Name = v,
			before);

		// The row label reads the object, so ask the dock to rebuild its object rows.
		LayerObjectSelection.RaiseObjectsChanged ();
	}

	/// <summary>
	/// Moves the object to <paramref name="index"/> in its layer's unified object list — its
	/// z-order, since the list is rendered in order. Driven by dragging the row onto another object
	/// row; works across kinds (a text can be dragged beneath a shape).
	/// </summary>
	public void MoveObjectTo (int index)
	{
		if (UserLayer is null || document is null || !IsObjectRow)
			return;

		ObjectReorderHistoryItem historyItem = new (
			PintaCore.Workspace,
			PintaCore.Chrome,
			Resources.Icons.LayerProperties,
			Translations.GetString ("Reorder Object"),
			UserLayer,
			ObjectIndex,
			index);

		if (!UserLayer.MoveObjectAt (ObjectIndex, index))
			return;

		Pinta.Core.ObjectOpacity.RefreshLayer (PintaCore.Workspace, PintaCore.Chrome, UserLayer);
		document.History.PushNewItem (historyItem);
		LayerObjectSelection.RaiseObjectsChanged ();
	}

	/// <summary>Whether this row's object can be dragged onto another layer at all: shapes and text
	/// can, a modifier node cannot (see <see cref="UserLayer.CanMoveBetweenLayers"/>).</summary>
	public bool IsMovableBetweenLayers
		=> IsObjectRow && LiveObject is { } obj && UserLayer.CanMoveBetweenLayers (obj);

	/// <summary>
	/// Moves this row's object off its layer and onto <paramref name="destination"/>, at
	/// <paramref name="destinationIndex"/> in that layer's z-order — or, when the index is null, at
	/// the position an object created there would take. One undoable step. Driven by dragging the
	/// row onto another layer's row or in between its object rows.
	/// </summary>
	public void MoveObjectToLayer (UserLayer destination, int? destinationIndex)
	{
		if (UserLayer is null || document is null || !IsMovableBetweenLayers)
			return;

		UserLayer source = UserLayer;
		if (ReferenceEquals (source, destination) || document.Layers.IndexOf (destination) < 0)
			return;

		// Address the row by sub-row ordinal across the commit below: committing bakes the layer's
		// rasterize-on-finalize objects into its raster and drops them from the list, which shifts
		// the raw indices of everything above them but not the ordinals (a baked object had no row).
		int ordinal = source.SubRowOrdinalAt (ObjectIndex);
		if (ordinal < 0)
			return;

		// Making the destination current commits the active tool first. Clicking an object row
		// starts editing that object, so the row being dragged is usually the one under edit: left
		// uncommitted, the text tool would keep writing into the layer the object just left, and the
		// shape engines — bound to a layer by position, never by identity — would persist their
		// stale list over the spliced one. It also leaves the object editable where it lands, which
		// is what selecting an object row means everywhere else in the dock.
		document.Layers.SetCurrentUserLayer (destination);

		int from = source.ObjectIndexOfSubRow (ordinal);
		if (source.FindObjectAt (from) is not { } obj)
			return;

		int to = destinationIndex ?? destination.InsertIndexFor (obj);

		ObjectTransferHistoryItem historyItem = new (
			PintaCore.Workspace,
			PintaCore.Chrome,
			Resources.Icons.LayerProperties,
			Translations.GetString ("Move Object to Layer"),
			source,
			from,
			destination,
			to);

		if (!source.TransferObjectTo (from, destination, to))
			return;

		Pinta.Core.ObjectOpacity.RefreshLayer (PintaCore.Workspace, PintaCore.Chrome, source);
		Pinta.Core.ObjectOpacity.RefreshLayer (PintaCore.Workspace, PintaCore.Chrome, destination);

		// The object's on-canvas editing chrome (handles, re-edit rectangles, badges) was drawn for
		// the layer it just left.
		document.Layers.OverlayLayer.Clear ();

		document.History.PushNewItem (historyItem);
		LayerObjectSelection.RaiseObjectsChanged ();

		// Keep the dock highlight — and with it the Move Up/Down target — on the object the user
		// just moved, under its new layer, instead of on whatever now sits at its old index.
		LayerObjectSelection.RaiseObjectEditSelected (destination, to);
	}

	/// <summary>
	/// Pushes an already-applied per-object property change as one undoable step. The value is set
	/// first (so the canvas updates immediately) and the item carries the value to go back to.
	/// </summary>
	private void PushObjectProperty<T> (string label, Func<ILayerObject, T> get, Action<ILayerObject, T> set, T previousValue)
	{
		int index = LiveObjectIndex;
		if (UserLayer is null || document is null || UserLayer.FindObjectAt (index) is null)
			return;

		Pinta.Core.ObjectOpacity.RefreshLayer (PintaCore.Workspace, PintaCore.Chrome, UserLayer);

		document.History.PushNewItem (
			new ObjectPropertyHistoryItem<T> (
				PintaCore.Workspace,
				PintaCore.Chrome,
				Resources.Icons.LayerProperties,
				label,
				UserLayer,
				index,
				get,
				set,
				previousValue));
	}

	public event EventHandler? LayerModified;

	/// <summary>
	/// Signal that the layer has been modified.
	/// In the future this should be replaced by GObject properties and bindings.
	/// </summary>
	public void NotifyLayerModified ()
	{
		LayerModified?.Invoke (this, EventArgs.Empty);
	}
}

[GObject.Subclass<Gtk.Box>]
public sealed partial class LayersListViewItemWidget
{
	private static readonly Pattern transparent_pattern = CairoExtensions.CreateTransparentBackgroundPattern (8);

	private LayersListViewItem? item;
	private ImageSurface? thumbnail_surface;
	private bool label_below;

	private Gtk.DrawingArea item_thumbnail;
	private Gtk.Label item_label;
	private Gtk.Box content_box;
	private Gtk.CheckButton visible_button;
	private Gtk.DrawingArea object_badge;
	private Gtk.DrawingArea tree_line;
	private Gtk.Image folder_icon;

	// A layer row inside a folder sits one tree indent further right than a loose one; its
	// thumbnail gives up that much width so the row still fits the pad.
	private const int FolderIndentWidth = 16;

	// Which badge the current row shows: "Obj." for a shape/text, "Fx" for a layer effect.
	private string badge_label = EditableObjectBadge.ObjectLabel;

	// The row the in-flight drag started from, or null when no drag is running. GTK picks the drag
	// cursor from whether a target accepts the drag as it enters, and that runs before the drop's
	// transferred value can be read, so the source row is remembered here rather than unpacked from
	// the Gdk.Drop. These drags are local to the process and there is only ever one at a time.
	private static LayersListViewItem? dragged_row;

	public static LayersListViewItemWidget New ()
		=> NewWithProperties ([]);

	[MemberNotNull (nameof (item_thumbnail))]
	[MemberNotNull (nameof (item_label))]
	[MemberNotNull (nameof (visible_button))]
	[MemberNotNull (nameof (object_badge))]
	[MemberNotNull (nameof (content_box))]
	[MemberNotNull (nameof (tree_line))]
	[MemberNotNull (nameof (folder_icon))]
	partial void Initialize ()
	{
		Gtk.DrawingArea itemThumbnail = Gtk.DrawingArea.New ();
		itemThumbnail.SetDrawFunc ((area, context, width, height) => DrawThumbnail (context, width, height));
		itemThumbnail.WidthRequest = LayerThumbnailScale.Width;
		itemThumbnail.HeightRequest = LayerThumbnailScale.Height;

		Gtk.Label itemLabel = Gtk.Label.New (string.Empty);
		itemLabel.Halign = Gtk.Align.Start;
		itemLabel.Hexpand = true;
		itemLabel.Ellipsize = Pango.EllipsizeMode.End;

		Gtk.CheckButton visibleButton = Gtk.CheckButton.New ();
		visibleButton.Halign = Gtk.Align.End;
		visibleButton.Hexpand = false;
		visibleButton.OnToggled += (_, _) => item?.HandleVisibilityToggled (visibleButton.Active);

		// Leading badge marking a live, re-editable shape/text object row. Drawn with the
		// same Cairo "Obj." badge as the canvas (not an icon-theme image), so it can't fall
		// back to a bare square when the theme SVG text doesn't render.
		Gtk.DrawingArea objectBadge = Gtk.DrawingArea.New ();
		objectBadge.SetDrawFunc ((area, context, width, height) => DrawObjectBadge (context, width, height));
		objectBadge.WidthRequest = (int) EditableObjectBadge.Width;
		objectBadge.HeightRequest = (int) EditableObjectBadge.Height;
		objectBadge.Halign = Gtk.Align.Start;
		objectBadge.Visible = false;

		// Hierarchy line, shown only on object rows: it runs down from the parent layer row and turns
		// in towards this row's badge, so a sub-row reads as belonging to the layer above it. The
		// TreeExpander's indentation is to the left of this, so the line sits between the two.
		Gtk.DrawingArea treeLine = Gtk.DrawingArea.New ();
		treeLine.SetDrawFunc ((area, context, width, height) => DrawTreeLine (context, width, height));
		treeLine.WidthRequest = 10;
		treeLine.Visible = false;

		Gtk.Image folderIcon = Gtk.Image.NewFromIconName (Resources.StandardIcons.Folder);
		folderIcon.Visible = false;

		Gtk.GestureClick menuGesture = Gtk.GestureClick.New ();
		menuGesture.SetButton (Gdk.Constants.BUTTON_SECONDARY);
		menuGesture.OnPressed += MenuGesture_OnPressed;

		// Drag and drop to reorder layers. The dragged LayersListViewItem (a GObject)
		// is carried directly as the content, so the drop handler gets it back typed.
		Gtk.DragSource dragSource = Gtk.DragSource.New ();
		dragSource.SetActions (Gdk.DragAction.Move);
		dragSource.OnPrepare += DragSource_OnPrepare;
		// The remembered source row is what every row's accept handler reads, so it lives exactly as
		// long as the drag does — whether the drag ends in a drop or is cancelled.
		dragSource.OnDragEnd += (_, _) => dragged_row = null;
		dragSource.OnDragCancel += (_, _) => {
			dragged_row = null;
			return false;
		};
		this.AddController (dragSource);

		// Accept the base object GType: the transferred GObject.Value reports G_TYPE_OBJECT,
		// so requiring the specific subclass here would make the formats never intersect and
		// the drop would be silently rejected. We re-check the concrete type in the handler.
		Gtk.DropTarget dropTarget = Gtk.DropTarget.New (GObject.Type.Object, Gdk.DragAction.Move);
		// Decide while the pointer is over the row, not when the button is released: a row that
		// would refuse the drop has to refuse the drag too, or GTK goes on showing the "move"
		// cursor over a row that will silently do nothing. Refusing here is what makes the drag
		// show the platform's no-drop cursor instead.
		dropTarget.OnAccept += DropTarget_OnAccept;
		dropTarget.OnDrop += DropTarget_OnDrop;
		this.AddController (dropTarget);

		// --- Initialization (Gtk.Widget)

		this.SetAllMargins (2);
		this.AddController (menuGesture);

		// --- Initialization (Gtk.Box)

		Spacing = 6;

		SetOrientation (Gtk.Orientation.Horizontal);

		Append (treeLine);
		Append (visibleButton);
		Append (folderIcon);
		Append (objectBadge);
		// The label and thumbnail share a box so the row can reflow: side by side at the usual
		// sizes, thumbnail over label once a large thumbnail would leave the name no room.
		Gtk.Box contentBox = Gtk.Box.New (Gtk.Orientation.Horizontal, 6);
		contentBox.Hexpand = true;
		contentBox.Append (itemLabel);
		contentBox.Append (itemThumbnail);
		Append (contentBox);

		// --- References to keep

		item_thumbnail = itemThumbnail;
		item_label = itemLabel;
		visible_button = visibleButton;
		object_badge = objectBadge;
		content_box = contentBox;
		tree_line = treeLine;
		folder_icon = folderIcon;
	}

	// A row is "bound" when it is showing a layer of an open document. Layer-only operations
	// (context menu, drag/drop reorder) additionally exclude object sub-rows.
	private static bool IsBoundRow ([NotNullWhen (true)] LayersListViewItem? row)
		=> row?.UserLayer is not null && PintaCore.Workspace.HasOpenDocuments;

	private static bool IsLayerRow ([NotNullWhen (true)] LayersListViewItem? row)
		=> IsBoundRow (row) && !row.IsObjectRow && !row.IsMaskRow;

	private static bool IsBoundFolderRow ([NotNullWhen (true)] LayersListViewItem? row)
		=> row is { IsFolderRow: true } && PintaCore.Workspace.HasOpenDocuments;

	/// <summary>
	/// Makes this row's layer the document's current layer. A no-op when it already is, or when the
	/// row is not showing a layer of an open document.
	/// </summary>
	internal void MakeRowLayerCurrent ()
	{
		if (!IsBoundRow (item))
			return;

		UserLayer rowLayer = item.UserLayer!;
		Document doc = PintaCore.Workspace.ActiveDocument;
		if (doc.Layers.CurrentUserLayer != rowLayer)
			doc.Layers.SetCurrentUserLayer (rowLayer);
	}

	private void MenuGesture_OnPressed (
		Gtk.GestureClick _,
		Gtk.GestureClick.PressedSignalArgs args)
	{
		if (IsBoundFolderRow (item)) {
			ShowFolderPopover (item);
			return;
		}

		if (!IsBoundRow (item))
			return;

		// Object sub-rows get their own small editor popover instead of the layer menu.
		if (item.IsObjectRow) {
			ShowObjectPopover (item);
			return;
		}

		// A mask sub-row gets its own minimal popover (delete; the mask has no blend/opacity).
		if (item.IsMaskRow) {
			ShowMaskPopover (item);
			return;
		}

		// The menu's actions apply to the current layer, so this row has to be it first.
		MakeRowLayerCurrent ();

		LayerActions actions = PintaCore.Actions.Layers;

		Gio.Menu visibilitySection = Gio.Menu.New ();
		visibilitySection.AppendItem (actions.CreateSoloLayerMenuItem (item.UserLayer!));

		Gio.Menu operationsSection = Gio.Menu.New ();
		operationsSection.AppendItem (actions.DeleteLayer.CreateMenuItem ());
		operationsSection.AppendItem (actions.DuplicateLayer.CreateMenuItem ());
		operationsSection.AppendItem (actions.MergeLayerDown.CreateMenuItem ());
		operationsSection.AppendItem (actions.MoveLayerUp.CreateMenuItem ());
		operationsSection.AppendItem (actions.MoveLayerDown.CreateMenuItem ());

		Gio.Menu folderSection = Gio.Menu.New ();
		folderSection.AppendItem (actions.AddToNewFolder.CreateMenuItem ());
		if (item.UserLayer!.Folder is not null)
			folderSection.AppendItem (actions.RemoveFromFolder.CreateMenuItem ());

		Gio.Menu flipSection = Gio.Menu.New ();
		flipSection.AppendItem (actions.FlipHorizontal.CreateMenuItem ());
		flipSection.AppendItem (actions.FlipVertical.CreateMenuItem ());
		flipSection.AppendItem (actions.RotateZoom.CreateMenuItem ());

		Gio.Menu propertiesSection = Gio.Menu.New ();
		// Rename reuses the Layer Properties dialog (which contains the name field).
		propertiesSection.AppendItem (Gio.MenuItem.New (Translations.GetString ("Rename Layer..."), actions.Properties.FullName));
		propertiesSection.AppendItem (actions.Properties.CreateMenuItem ());

		Gio.Menu menu = Gio.Menu.New ();
		menu.AppendSection (null, visibilitySection);
		menu.AppendSection (null, operationsSection);
		menu.AppendSection (null, folderSection);
		menu.AppendSection (null, flipSection);

		// Only offer "Rasterize All Objects" for layers that actually hold editable objects.
		if (item.UserLayer!.HasObjectSubNodes) {
			Gio.Menu objectsSection = Gio.Menu.New ();
			objectsSection.AppendItem (actions.RasterizeAllObjects.CreateMenuItem ());
			menu.AppendSection (null, objectsSection);
		}

		// A layer with no mask yet can gain one here; once it has one, the mask sub-row handles it.
		if (!item.UserLayer!.HasMask) {
			Gio.Menu maskSection = Gio.Menu.New ();
			maskSection.AppendItem (actions.AddLayerMask.CreateMenuItem ());
			menu.AppendSection (null, maskSection);
		}

		menu.AppendSection (null, propertiesSection);

		Gtk.PopoverMenu popover = Gtk.PopoverMenu.NewFromModel (menu);
		popover.SetParent (this);
		popover.Popup ();
	}

	// Right-clicking an object sub-row opens its quick editor: blend mode and opacity (z-order is drag
	// and drop). A popover of plain widgets rather than a Gio.Menu, since these need slider controls
	// and would otherwise each have to be registered as an application action.
	//
	// Deliberately holds no text entry: an entry inside the popover has to grab keyboard focus (the
	// main window forwards key presses to the focus widget before its tool shortcuts, so without the
	// grab, typing switches tools) — and that grab also stopped a click outside from dismissing the
	// popover. Renaming, and every other per-object setting, lives in the object properties window
	// reached from the button at the bottom.
	private void ShowObjectPopover (LayersListViewItem row)
	{
		Gtk.Box box = Gtk.Box.New (Gtk.Orientation.Vertical, 6);
		box.SetAllMargins (6);

		Gtk.Popover popover = Gtk.Popover.New ();

		// --- Blend mode. Matches the layer properties dialog dropdown; a non-Normal mode composites
		// the object against the pixels beneath it on the layer. One history item on close.
		BlendMode beforeBlend = row.ObjectBlendMode;

		// An inline scrolling list, not a dropdown. Any control that opens its own popup — ComboBoxText
		// (a separate toplevel) and DropDown (a nested popover) alike — takes a grab that this popover
		// never gets back when the popup closes, leaving it dismissable only with Escape. A list that
		// is simply part of the popover has no popup to take a grab, so click-outside keeps working.
		string[] blendNames = [.. UserBlendOps.GetAllBlendModeNames ()];

		Gtk.ListBox blendList = Gtk.ListBox.New ();
		blendList.SelectionMode = Gtk.SelectionMode.Single;
		foreach (string blendName in blendNames) {
			Gtk.Label label = Gtk.Label.New (blendName);
			label.Halign = Gtk.Align.Start;
			label.Xalign = 0;
			label.SetAllMargins (4);
			blendList.Append (label);
		}

		int selectedBlend = Array.IndexOf (blendNames, UserBlendOps.GetBlendModeName (beforeBlend));
		if (blendList.GetRowAtIndex (Math.Max (0, selectedBlend)) is { } selectedRow)
			blendList.SelectRow (selectedRow);

		blendList.OnRowActivated += (_, args) => {
			int index = args.Row.GetIndex ();
			if (index >= 0 && index < blendNames.Length)
				row.SetObjectBlendMode (UserBlendOps.GetBlendModeByName (blendNames[index]));
		};

		// Tall enough to show a few modes at a time; the rest scroll. The list is the popover's bulk,
		// so keep it from growing with the number of blend modes.
		Gtk.ScrolledWindow blendScroll = Gtk.ScrolledWindow.New ();
		blendScroll.SetPolicy (Gtk.PolicyType.Never, Gtk.PolicyType.Automatic);
		blendScroll.HeightRequest = 140;
		blendScroll.WidthRequest = 180;
		blendScroll.SetChild (blendList);

		// A modifier has no pixels of its own, so its blend mode mixes the effect's result back into
		// the unmodified input — the same control, a different thing being blended.
		bool isModifier = row.ModifierNode is not null;

		Gtk.Label blendLabel = Gtk.Label.New (Translations.GetString ("Blend Mode:"));
		blendLabel.Halign = Gtk.Align.Start;
		if (isModifier)
			blendLabel.SetTooltipText (Translations.GetString ("How the effect's result is mixed back into the image it was applied to."));
		box.Append (blendLabel);
		box.Append (blendScroll);

		// --- Opacity. The drag updates the canvas live; a single history item is pushed when the
		// popover closes, so one undo restores the value the drag started from.
		double beforeOpacity = row.ObjectOpacity;

		Gtk.Scale scale = Gtk.Scale.NewWithRange (Gtk.Orientation.Horizontal, 0, 100, 1);
		scale.WidthRequest = 150;
		scale.DrawValue = true;
		scale.SetValue (beforeOpacity * 100);
		scale.OnValueChanged += (_, _) => row.SetObjectOpacity (scale.GetValue () / 100.0);

		Gtk.Box opacityBox = Gtk.Box.New (Gtk.Orientation.Horizontal, 6);
		// On a modifier the same value is effect strength: 0 leaves the image untouched.
		Gtk.Label opacityLabel = Gtk.Label.New (
			isModifier ? Translations.GetString ("Strength:") : Translations.GetString ("Opacity:"));
		if (isModifier)
			opacityLabel.SetTooltipText (Translations.GetString ("How much of the effect is applied. At 0 the layer looks as it did before."));
		opacityBox.Append (opacityLabel);
		opacityBox.Append (scale);
		box.Append (opacityBox);

		// --- The operations, below a separator: the settings above act on the object in place, these
		// three take you elsewhere or end the object's life, which is the split the layer row's menu
		// draws with its own section lines.
		box.Append (Gtk.Separator.New (Gtk.Orientation.Horizontal));

		// A modifier row reopens its own configuration dialog: a transform through the numeric
		// dialog, an effect through its effect dialog. Editing settings in place is the whole point
		// of a non-destructive node, so it goes above Rasterize.
		if (row.ModifierNode is ILayerModifierNode modifier) {
			UserLayer nodeLayer = row.UserLayer!;
			if (modifier is LayerTransformNode transform) {
				box.Append (MenuOption (
					Translations.GetString ("Transform Settings..."),
					Translations.GetString ("Change this transform's settings; the layer re-renders with the new values."),
					async () => { popover.Popdown (); await TransformNodeDialog.Edit (PintaCore.Chrome, PintaCore.Workspace, nodeLayer, transform, Resources.Icons.LayerRotateZoom); }));
			} else if (modifier is EffectModifierNode effect && effect.Effect.IsConfigurable) {
				box.Append (MenuOption (
					Translations.GetString ("Effect Settings..."),
					Translations.GetString ("Change this effect's settings; the layer re-renders with the new values."),
					() => { popover.Popdown (); ReconfigureModifier (nodeLayer, effect); }));
			}
		}

		// Each closes the popover first; the OnClosed handler below skips its property history when the
		// object is gone.
		box.Append (MenuOption (
			Translations.GetString ("Rasterize"),
			isModifier
				? Translations.GetString ("Bake this layer's effects and objects into its pixels; they stop being editable.")
				: Translations.GetString ("Bake this object into the layer's pixels; it stops being editable."),
			() => { popover.Popdown (); row.RasterizeObject (); }));

		box.Append (MenuOption (
			Translations.GetString ("Properties..."),
			null,
			() => { popover.Popdown (); ObjectPropertiesDialog.Show (PintaCore.Chrome.MainWindow, row); }));

		box.Append (MenuOption (
			Translations.GetString ("Delete"),
			null,
			() => { popover.Popdown (); row.DeleteObject (); }));

		popover.SetChild (box);
		popover.SetParent (this);
		popover.OnClosed += (_, _) => {
			// Nothing to record once the object is gone — and reading its "current" opacity/blend would
			// give the defaults, so an object that had been faded would push a bogus history item.
			if (!row.ObjectExists)
				return;

			if (row.ObjectOpacity != beforeOpacity)
				row.PushObjectOpacityHistory (beforeOpacity);
			if (row.ObjectBlendMode != beforeBlend)
				row.PushObjectBlendModeHistory (beforeBlend);
		};
		popover.Popup ();
	}

	// Right-clicking a mask sub-row: delete the mask (the only operation a mask has beyond painting
	// and show/hide). A mask is an alpha channel, not an object with blend/opacity/properties, so it
	// gets a one-button popover instead of the object editor.
	private void ShowMaskPopover (LayersListViewItem row)
	{
		Gtk.Box box = Gtk.Box.New (Gtk.Orientation.Vertical, 6);
		box.SetAllMargins (6);

		Gtk.Label hint = Gtk.Label.New (Translations.GetString (
			"Paint on the canvas to reveal the layer; erase to hide it. Right-click the row again for options."));
		hint.Wrap = true;
		hint.MaxWidthChars = 36;
		hint.Halign = Gtk.Align.Start;
		box.Append (hint);

		Gtk.Popover popover = Gtk.Popover.New ();
		popover.SetChild (box);

		box.Append (Gtk.Separator.New (Gtk.Orientation.Horizontal));
		box.Append (MenuOption (
			Translations.GetString ("Delete Mask"),
			Translations.GetString ("Remove this layer's mask; the layer renders unmasked."),
			() => { popover.Popdown (); row.DeleteMask (); }));

		popover.SetParent (this);
		popover.Popup ();
	}

	// Right-clicking a folder row: rename or dissolve the folder. Its visibility is the row's own
	// checkbox, and layers go in and out of it by drag and drop.
	private void ShowFolderPopover (LayersListViewItem row)
	{
		Gtk.Box box = Gtk.Box.New (Gtk.Orientation.Vertical, 6);
		box.SetAllMargins (6);

		Gtk.Popover popover = Gtk.Popover.New ();
		popover.SetChild (box);

		box.Append (MenuOption (
			Translations.GetString ("Rename Folder..."),
			null,
			() => { popover.Popdown (); ShowRenameFolderDialog (row); }));

		box.Append (MenuOption (
			Translations.GetString ("Remove Folder"),
			Translations.GetString ("Dissolve the folder; its layers stay where they are."),
			() => { popover.Popdown (); row.RemoveFolder (); }));

		popover.SetParent (this);
		popover.Popup ();
	}

	/// <summary>Asks for a new name for the folder <paramref name="row"/> heads.</summary>
	internal static void ShowRenameFolderDialog (LayersListViewItem row)
	{
		if (row.Folder is null)
			return;

		Gtk.Entry entry = Gtk.Entry.New ();
		entry.SetText (row.Folder.Name);
		entry.ActivatesDefault = true;
		entry.SetMaxLength (Layer.MaxNameLength);

		Gtk.Dialog dialog = Gtk.Dialog.New ();
		dialog.Title = Translations.GetString ("Rename Folder");
		dialog.TransientFor = PintaCore.Chrome.MainWindow;
		dialog.Modal = true;
		dialog.IconName = Resources.Icons.LayerProperties;
		dialog.AddCancelOkButtons ();
		dialog.SetDefaultResponse (Gtk.ResponseType.Ok);

		Gtk.Box contentArea = dialog.GetContentAreaBox ();
		contentArea.SetAllMargins (10);
		contentArea.Append (entry);

		dialog.OnResponse += (_, args) => {
			if (args.ResponseId == (int) Gtk.ResponseType.Ok)
				row.RenameFolder (entry.GetText ());
			dialog.Destroy ();
		};
		dialog.Present ();
	}

	// Reopens a modifier node's effect dialog and re-renders the layer with whatever the user leaves
	// behind. Deliberately not routed through LivePreviewManager: that path exists to add a new node,
	// so reusing it here would stack a second copy of the effect on top of this one.
	private static async void ReconfigureModifier (UserLayer layer, EffectModifierNode node)
	{
		if (!node.Effect.IsConfigurable)
			return;

		List<ILayerObject> objectsBefore = Pinta.Core.ObjectOpacity.CloneAll (layer.Objects);
		// The dialog edits the node's settings in place (some dialogs write defaults on open), so
		// Cancel has to put them back. A new reference also bumps the node's render cache.
		EffectData? dataBefore = node.Effect.EffectData?.Clone ();

		if (!await node.Effect.LaunchConfiguration ()) {
			node.Effect.EffectData = dataBefore;
			Pinta.Core.ObjectOpacity.RefreshLayer (PintaCore.Workspace, PintaCore.Chrome, layer);
			return;
		}

		Pinta.Core.ObjectOpacity.RefreshLayer (PintaCore.Workspace, PintaCore.Chrome, layer);
		PintaCore.Workspace.ActiveDocument.History.PushNewItem (
			new LayerObjectsHistoryItem (
				PintaCore.Workspace,
				PintaCore.Chrome,
				node.Effect.Icon,
				node.Effect.Name,
				layer,
				objectsBefore));
	}

	// One row of the object popover's operations section, styled to read as a menu option rather than a
	// button: flat (no frame) and left-aligned full width, which is what a Gio.Menu item looks like.
	// ponytail: plain widgets, not a real Gtk.PopoverMenu — that needs every item registered as a
	// GAction, and the settings above would each have to be a "custom" menu item anyway. Swap to a
	// PopoverMenu if these operations ever need keyboard accelerators or to appear in the main menus.
	private static Gtk.Button MenuOption (string label, string? tooltip, System.Action onActivated)
	{
		Gtk.Button button = Gtk.Button.NewWithLabel (label);
		button.AddCssClass ("flat");
		button.SetHasFrame (false);

		if (button.GetChild () is Gtk.Label buttonLabel) {
			buttonLabel.Halign = Gtk.Align.Start;
			buttonLabel.Xalign = 0;
		}

		if (tooltip is not null)
			button.SetTooltipText (tooltip);

		button.OnClicked += (_, _) => onActivated ();
		// Activate on press: the release-time click is lost when the pointer keeps moving.
		button.ActivateOnPress (onActivated);

		return button;
	}

	private Gdk.ContentProvider? DragSource_OnPrepare (
		Gtk.DragSource _,
		Gtk.DragSource.PrepareSignalArgs args)
	{
		if (!IsBoundRow (item) && !IsBoundFolderRow (item))
			return null;

		// GTK selects a list row on button *release*, but a press that drifts past the drag threshold
		// starts a DnD instead and resets the row's click gesture — so the release never arrives, the
		// selection never changes, and the layer never becomes current. Dropping back on the same row
		// is a no-op (DropLayerRow's from == target guard), so the whole gesture silently did nothing
		// and the layer the user thought they had picked was still the old one: the next Cut acted on
		// it. Make the dragged row current here, the same guarantee MenuGesture_OnPressed gives
		// right-click. Cheap when it is already current, and the drop's own reorder is still deferred.
		MakeRowLayerCurrent ();

		// Every row's accept handler reads this to decide whether it can take the drag, which is
		// what GTK turns into the drag cursor.
		dragged_row = item;

		return Gdk.ContentProvider.NewForValue (new GObject.Value ((GObject.Object) item));
	}

	private bool DropTarget_OnAccept (
		Gtk.DropTarget _,
		Gtk.DropTarget.AcceptSignalArgs args)
		=> dragged_row is { } source && CanAcceptDrop (source);

	/// <summary>
	/// Whether this row could take <paramref name="source"/> at all — the position-independent half
	/// of the drop rules, asked while the drag is still in flight so a row that would do nothing
	/// refuses the drag and GTK shows the no-drop cursor over it. The exact slot within the row
	/// (upper or lower half) only decides where the object lands, never whether it can.
	/// </summary>
	internal bool CanAcceptDrop (LayersListViewItem source)
	{
		// A folder being dragged: beside another folder, or beside a layer outside it.
		if (source.IsFolderRow)
			return IsBoundFolderRow (item)
				? item.Folder != source.Folder
				: IsLayerRow (item) && item.UserLayer!.Folder != source.Folder;

		// A layer dropped on a folder's row goes into the folder, or just above it.
		if (IsBoundFolderRow (item))
			return IsLayerRow (source);

		if (!IsBoundRow (item))
			return false;

		// A whole layer being dragged: only onto another layer's row, to reorder the two.
		if (!source.IsObjectRow)
			return IsLayerRow (item) && IsLayerRow (source) && !ReferenceEquals (item.UserLayer, source.UserLayer);

		// An object dragged within its own layer reorders against its sibling object rows; the
		// layer's own row and its mask row name no position among them.
		if (ReferenceEquals (source.UserLayer, item.UserLayer))
			return item.IsObjectRow;

		// Onto another layer: only content can go, never a modifier node.
		return source.IsMovableBetweenLayers;
	}

	private bool DropTarget_OnDrop (
		Gtk.DropTarget _,
		Gtk.DropTarget.DropSignalArgs args)
	{
		if (args.Value.GetObject () is not LayersListViewItem source)
			return false;

		// Rows are dropped above when the pointer is in the upper half of the target, below otherwise.
		bool dropAbove = args.Y < GetHeight () / 2.0;

		if (source.IsFolderRow || IsBoundFolderRow (item))
			return DropFolderRow (source, dropAbove);

		if (!IsBoundRow (item) || !IsBoundRow (source))
			return false;

		if (item.IsObjectRow || source.IsObjectRow)
			return DropObjectRow (source, dropAbove);

		return DropLayerRow (source, dropAbove);
	}

	// An object sub-node was dragged, or something was dragged onto one. Between two object rows of
	// the same layer it is a z-order reorder — any kind, effects included. Onto a different layer —
	// that layer's own row, its mask row, or in between its object rows — the object moves to that
	// layer, but only shapes and text may: they carry canvas-space geometry, so they land looking
	// exactly as they did and only the stack compositing them changes. A modifier node grades its
	// own layer's stack rather than carrying content, so it stays where it is (see
	// UserLayer.CanMoveBetweenLayers).
	internal bool DropObjectRow (LayersListViewItem source, bool dropAbove)
	{
		// Only an object can be dropped this way. A layer row (or a mask row, which stands for a
		// slot on the layer rather than a z-ordered object) dragged onto an object row names no
		// move at all.
		if (!IsBoundRow (item) || !source.IsObjectRow)
			return false;

		UserLayer destination = item.UserLayer!;

		if (ReferenceEquals (source.UserLayer, destination)) {
			// Dropped on its own layer's row or mask row: the object is already on that layer, and
			// such a row names no position among its objects, so there is nothing to do.
			if (!item.IsObjectRow)
				return false;

			int from = source.ObjectIndex;

			// Object rows are drawn top-first, exactly like layer rows: a higher index in
			// layer.Objects is higher up the list.
			if (RowReorder.ResolveDropIndex (from, item.ObjectIndex, dropAbove) is not int insert)
				return false;

			AfterDrop (() => source.MoveObjectTo (insert));
			return true;
		}

		if (!source.IsMovableBetweenLayers)
			return false;

		// Across layers the object leaves a different list than the one it is inserted into, so the
		// destination index takes none of the removal-shift correction RowReorder.ResolveDropIndex
		// applies to a same-list reorder. A null index means the drop named a layer rather than a
		// slot in it, and the object stacks where one created on that layer would.
		int? insertIndex = item.IsObjectRow ? (dropAbove ? item.ObjectIndex + 1 : item.ObjectIndex) : null;

		AfterDrop (() => source.MoveObjectToLayer (destination, insertIndex));
		return true;
	}

	// Runs the reorder once GTK has finished with the drop, rather than inside the drop handler.
	// Moving an object rebuilds the dock's rows — which destroys the very widget whose drop handler is
	// running, and selecting the moved row can start a text edit that pumps the main loop. GTK then
	// begins a second drop while the first is still active and aborts the process on an assertion.
	// DeferredAction.Run is the tested primitive (Pinta.Core.Tests); this is a one-line delegation to
	// it on purpose, so the only untested surface is that it does not skip the hand-off.
	private static void AfterDrop (System.Action reorder) => DeferredAction.Run (reorder);

	private bool DropLayerRow (LayersListViewItem source, bool dropAbove)
	{
		if (!IsLayerRow (item) || !IsLayerRow (source) || ReferenceEquals (item.UserLayer, source.UserLayer))
			return false;

		UserLayer layer = source.UserLayer!;
		UserLayer target = item.UserLayer!;

		// Deferred for the same reason as the object reorder above. The layer joins the folder the
		// target is in (or leaves its own, beside a loose layer), so dropping it among an expanded
		// folder's layers puts it in that folder.
		AfterDrop (() => RearrangeLayers (
			Resources.StandardIcons.LayerMoveUp,
			Translations.GetString ("Move Layer"),
			slots => LayerFolders.MoveLayerBesideLayer (slots, layer, target, dropAbove)));
		return true;
	}

	// A folder was dragged, or a layer was dropped on a folder's row. A folder moves as one block
	// beside the row it lands on (beside that row's whole folder, as folders do not nest). A layer
	// dropped on a folder's row becomes the folder's top layer, or, on the row's upper half, sits
	// just above the folder, outside it.
	private bool DropFolderRow (LayersListViewItem source, bool dropAbove)
	{
		if (!CanAcceptDrop (source))
			return false;

		UserLayer? targetLayer = item!.UserLayer;
		LayerFolder? targetFolder = item.Folder;

		if (source.Folder is not { } moving) {
			UserLayer layer = source.UserLayer!;
			AfterDrop (() => RearrangeLayers (
				Resources.StandardIcons.Folder,
				Translations.GetString ("Move Layer"),
				slots => LayerFolders.MoveLayerToFolder (slots, layer, targetFolder!, intoFolder: !dropAbove)));
			return true;
		}

		string moveFolder = Translations.GetString ("Move Folder");
		if (targetFolder is not null)
			AfterDrop (() => RearrangeLayers (Resources.StandardIcons.Folder, moveFolder, slots => LayerFolders.MoveFolderBesideFolder (slots, moving, targetFolder, dropAbove)));
		else
			AfterDrop (() => RearrangeLayers (Resources.StandardIcons.Folder, moveFolder, slots => LayerFolders.MoveFolderBesideLayer (slots, moving, targetLayer!, dropAbove)));
		return true;
	}

	private static void RearrangeLayers (string icon, string text, Func<ImmutableArray<LayerSlot>, IReadOnlyList<LayerSlot>> rearrange)
		=> PintaCore.Actions.Layers.Rearrange (PintaCore.Workspace.ActiveDocument, icon, text, rearrange);

	/// <summary>
	/// Bind the widget to a different LayersListViewItem.
	/// </summary>
	public void SetItem (LayersListViewItem newItem)
	{
		if (item != null)
			item.LayerModified -= OnLayerModified;

		item = newItem;
		item.LayerModified += OnLayerModified;
		UpdateFromLayer ();
	}

	/// <summary>The row's currently bound item, or null before the first bind.</summary>
	internal LayersListViewItem? BoundItem => item;

	/// <summary>
	/// Whether this row draws a thumbnail: only layer rows do, and only while the layer list's
	/// thumbnail slider is above its "off" step.
	/// </summary>
	private bool ShowsThumbnail
		=> LayerThumbnailScale.Enabled && item is not null && !item.IsObjectRow && !item.IsMaskRow && !item.IsFolderRow;

	/// <summary>
	/// Resizes the thumbnail to <paramref name="thumbnailWidth"/> and shapes the row around it.
	/// <paramref name="labelBelow"/> stacks the label under the thumbnail instead of beside it,
	/// which is what keeps a wide thumbnail from squeezing the layer name out of the row.
	/// </summary>
	public void ApplyThumbnailLayout (int thumbnailWidth, bool labelBelow)
	{
		if (item?.UserLayer?.Folder is not null)
			thumbnailWidth = Math.Max (1, thumbnailWidth - FolderIndentWidth);

		item_thumbnail.WidthRequest = thumbnailWidth;
		item_thumbnail.HeightRequest = LayerThumbnailScale.HeightForWidth (thumbnailWidth);

		content_box.SetOrientation (labelBelow ? Gtk.Orientation.Vertical : Gtk.Orientation.Horizontal);

		// Vertical: thumbnail first, label underneath. Horizontal: label first, thumbnail trailing.
		content_box.ReorderChildAfter (item_thumbnail, labelBelow ? null : item_label);
		item_thumbnail.Halign = labelBelow ? Gtk.Align.Start : Gtk.Align.End;
		label_below = labelBelow;

		item_thumbnail.SetVisible (ShowsThumbnail);

		// The cached surface was rendered for the old size.
		thumbnail_surface = null;
		item_thumbnail.QueueDraw ();
	}

	/// <summary>
	/// Event handler for modifications to the item's layer.
	/// </summary>
	private void OnLayerModified (object? sender, EventArgs e)
	{
		UpdateFromLayer ();
	}

	/// <summary>
	/// Update the widget to reflect the current state of the item's layer.
	/// </summary>
	private void UpdateFromLayer ()
	{
		if (item is null)
			throw new InvalidOperationException ($"{nameof (item)} is null");

		item_label.SetText (item.Label);

		// A hidden folder hides its layers whatever their own checkboxes say; fade them to show it.
		content_box.SetOpacity (item.InHiddenFolder ? 0.5 : 1.0);

		folder_icon.SetVisible (item.IsFolderRow);
		if (item.IsFolderRow) {
			item_thumbnail.SetVisible (false);
			visible_button.SetActive (item.Visible);
			RemoveCssClass (ObjectRowCssClass);
			tree_line.SetVisible (false);
			object_badge.Visible = false;
			SetTooltipText (Translations.GetString ("Layer folder: keeps related layers together.")
				+ "\n" + Translations.GetString ("Drag layers onto it, or among its layers, to add them")
				+ "\n" + Translations.GetString ("Right-click to rename or remove the folder"));
			return;
		}

		// Object and mask rows get no thumbnail (the TreeExpander supplies their indentation), but
		// they do keep the visibility checkbox — it toggles the object's/mask's own Hidden flag.
		bool isObject = item.IsObjectRow || item.IsMaskRow;
		item_thumbnail.SetVisible (ShowsThumbnail);
		visible_button.SetActive (item.Visible);

		// Widgets are recycled between rows, so both states have to be set explicitly.
		if (isObject)
			AddCssClass (ObjectRowCssClass);
		else
			RemoveCssClass (ObjectRowCssClass);
		tree_line.SetVisible (isObject);
		tree_line.QueueDraw ();

		if (isObject) {
			if (item.IsMaskRow) {
				// A mask row carries the "M" badge and a mask-specific tooltip; it marks the layer's
				// alpha channel, which applies to the whole layer.
				badge_label = EditableObjectBadge.MaskLabel;
				object_badge.Visible = true;
				object_badge.QueueDraw ();
				SetTooltipText (Translations.GetString ("Layer mask: an alpha channel applied to the whole layer.")
					+ "\n" + Translations.GetString ("Select this row to paint the mask; paint reveals, erase hides")
					+ "\n" + Translations.GetString ("Right-click to delete the mask"));
				return;
			}

			// Object rows are always live/editable (rasterizing drops the object entirely), so they
			// always get a badge — "Obj." for something that contributes pixels, "Fx" for an effect,
			// "Tr" for a transform, each marking what kind of modifier the row is.
			badge_label = item.ModifierNode switch {
				LayerTransformNode => EditableObjectBadge.TransformLabel,
				not null => EditableObjectBadge.EffectLabel,
				null => EditableObjectBadge.ObjectLabel,
			};
			object_badge.Visible = true;
			object_badge.QueueDraw ();
			SetTooltipText (item.ModifierNode is not null
				? (item.ModifierNode is LayerTransformNode
					? Translations.GetString ("Layer transform: applies to everything below it on this layer, and stays editable.")
					: Translations.GetString ("Layer effect: applies to everything below it on this layer, and stays editable."))
					+ "\n" + Translations.GetString ("Right-click to change its settings, blending and strength") + "\n"
					+ Translations.GetString ("Drag and drop to reorder it on this layer")
				: Translations.GetString ("Re-editable object: a live shape or text you can keep editing until you rasterize it.")
					+ "\n" + Translations.GetString ("Right-click to set blend mode and opacity, or open its properties") + "\n"
					+ Translations.GetString ("Drag and drop to reorder, or onto another layer to move it there"));
			return;
		}

		object_badge.Visible = false;

		SetTooltipText (item.TooltipText);

		thumbnail_surface = null;
		item_thumbnail.QueueDraw ();
	}

	// Styles an object sub-row as a child of its layer (tinted background, smaller label). Defined in
	// Pinta.Resources' style.css.
	private const string ObjectRowCssClass = "layer-object-row";

	/// <summary>
	/// Draws the hierarchy line for an object row: a vertical run down the left of the row, plus a
	/// horizontal turn towards the row's content. The bottom row of a layer stops the vertical at the
	/// turn, so the group visibly ends there.
	/// </summary>
	private void DrawTreeLine (Context g, int width, int height)
	{
		if (item is null || (!item.IsObjectRow && !item.IsMaskRow))
			return;

		// Half-pixel offsets keep a 1px line crisp.
		double x = Math.Floor (width / 2.0) + 0.5;
		double mid = Math.Floor (height / 2.0) + 0.5;
		bool isLast = item.IsLastObjectRow;

		g.Save ();
		g.SetSourceColor (new Color (0.5, 0.5, 0.5, 0.8));
		g.LineWidth = 1;

		g.MoveTo (x, 0);
		g.LineTo (x, isLast ? mid : height);
		g.MoveTo (x, mid);
		g.LineTo (width, mid);
		g.Stroke ();

		g.Restore ();
	}

	/// <summary>
	/// Draws the "Obj." badge at (0,0) of the object-badge drawing area, scaled to fit.
	/// </summary>
	private void DrawObjectBadge (Context g, int width, int height)
	{
		// Scale the badge down from its natural 26x14 to fit the allocated area, so it reads at the
		// same visual size as other 16px dock markers rather than dominating the row.
		double scale = Math.Min (width / EditableObjectBadge.Width, height / EditableObjectBadge.Height);
		if (scale <= 0 || double.IsNaN (scale))
			scale = 1;
		g.Save ();
		g.Scale (scale, scale);
		// Monochrome white so the badge stands out against the dock's grey row background.
		EditableObjectBadge.Draw (g, new PointD (0, 0), new Color (1.0, 1.0, 1.0, 1.0), badge_label);
		g.Restore ();
	}

	private void DrawThumbnail (
		Context g,
		int width,
		int height)
	{
		if (item is null)
			throw new InvalidOperationException ($"{nameof (item)} is null");

		thumbnail_surface ??= item.BuildThumbnail (width, height);

		double scale;
		int draw_width;
		int draw_height;

		// The image is more constrained by height than width
		if (width / (double) thumbnail_surface.Width >= height / (double) thumbnail_surface.Height) {
			scale = height / (double) (thumbnail_surface.Height);
			draw_width = thumbnail_surface.Width * height / thumbnail_surface.Height;
			draw_height = height;
		} else {
			scale = width / (double) (thumbnail_surface.Width);
			draw_width = width;
			draw_height = thumbnail_surface.Height * width / thumbnail_surface.Width;
		}

		// Stacked, the image starts at the thumbnail's left edge so the name under it lines up with it.
		PointI offset = new (
			X: label_below ? 0 : (int) ((width - draw_width) / 2f),
			Y: (int) ((height - draw_height) / 2f)
		);

		g.Save ();

		g.Rectangle (offset.X, offset.Y, draw_width, draw_height);
		g.Clip ();

		g.SetSource (transparent_pattern);
		g.Paint ();

		g.Scale (scale, scale);
		g.SetSourceSurface (thumbnail_surface, (int) (offset.X / scale), (int) (offset.Y / scale));
		g.Paint ();

		g.Restore ();

		// TODO: scale this box correctly to match layer aspect ratio
		g.SetSourceColor (new Color (0.5, 0.5, 0.5));
		g.Rectangle (offset.X + 0.5, offset.Y + 0.5, draw_width, draw_height);
		g.LineWidth = 1;

		g.Stroke ();

		g.Dispose ();
	}
}
