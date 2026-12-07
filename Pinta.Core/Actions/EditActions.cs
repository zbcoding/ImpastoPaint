//
// EditActions.cs
//
// Author:
//       Jonathan Pobst <monkey@jpobst.com>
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
using System.Linq;
using Cairo;

namespace Pinta.Core;

public sealed class EditActions
{
	public Command Undo { get; }
	public Command Redo { get; }
	public Command Cut { get; }
	public Command Copy { get; }
	public Command CopyMerged { get; }
	public Command Paste { get; }
	public Command PasteAlternate { get; }
	public Command PasteIntoNewImage { get; }
	public Command EraseSelection { get; }
	public Command FillSelection { get; }
	public Command InvertSelection { get; }
	public Command OffsetSelection { get; }
	public Command SelectAll { get; }
	public Command Deselect { get; }
	// Escape-to-deselect. Credit: Sam-Gledhill, PR #2205
	// (https://github.com/PintaProject/Pinta/pull/2205).
	public Command DeselectSelection { get; }
	public Command LoadPalette { get; }
	public Command SavePalette { get; }
	public Command ResetPalette { get; }
	public Command ResizePalette { get; }
	// Impasto: application preferences (default canvas size, etc.).
	public Command Preferences { get; }

	/// <summary>
	/// Where the image Impasto last copied came from, while the clipboard still holds it.
	/// </summary>
	public CopiedRegionTracker CopiedRegions { get; } = new ();

	private Gio.File? last_palette_dir = null;
	private Document? active_document = null;

	private readonly ChromeManager chrome;
	private readonly PaletteFormatManager palette_formats;
	private readonly PaletteManager palette;
	private readonly ToolManager tools;
	private readonly WorkspaceManager workspace;
	public EditActions (
		ChromeManager chrome,
		PaletteFormatManager paletteFormats,
		PaletteManager palette,
		ToolManager tools,
		WorkspaceManager workspace)
	{
		Undo = new Command (
			"undo",
			Translations.GetString ("Undo"),
			null,
			Resources.StandardIcons.EditUndo,
			shortcuts: ["<Primary>Z"]);

		Redo = new Command (
			"redo",
			Translations.GetString ("Redo"),
			null,
			Resources.StandardIcons.EditRedo,
			shortcuts: ["<Primary><Shift>Z", "<Ctrl>Y"]);

		Cut = new Command (
			"cut",
			Translations.GetString ("Cut"),
			null,
			Resources.StandardIcons.EditCut,
			shortcuts: ["<Primary>X"]);

		Copy = new Command (
			"copy",
			Translations.GetString ("Copy"),
			null,
			Resources.StandardIcons.EditCopy,
			shortcuts: ["<Primary>C"]);

		CopyMerged = new Command (
			"copymerged",
			Translations.GetString ("Copy Merged"),
			null,
			Resources.StandardIcons.EditCopy,
			shortcuts: ["<Primary><Shift>C"]);

		Paste = new Command (
			"paste",
			Translations.GetString ("Paste"),
			null,
			Resources.StandardIcons.EditPaste,
			shortcuts: ["<Primary>V"]);

		PasteAlternate = new Command (
			"pastealternate",
			Translations.GetString ("Paste Alternate"),
			null,
			Resources.StandardIcons.EditPaste,
			shortcuts: ["<Primary><Shift>V"]);

		// Note: <Ctrl><Alt>V shortcut doesn't seem to work on Windows & macOS (bug 2047921).
		PasteIntoNewImage = new Command (
			"pasteintonewimage",
			Translations.GetString ("Paste Into New Image"),
			null,
			Resources.StandardIcons.EditPaste,
			shortcuts: ["<Shift>V", "<Primary><Alt>V"]);

		EraseSelection = new Command (
			"eraseselection",
			Translations.GetString ("Erase Selection"),
			null,
			Resources.Icons.EditSelectionErase,
			shortcuts: ["Delete"]);

		FillSelection = new Command (
			"fillselection",
			Translations.GetString ("Fill Selection"),
			null,
			Resources.Icons.EditSelectionFill,
			shortcuts: ["BackSpace"]);

		InvertSelection = new Command (
			"invertselection",
			Translations.GetString ("Invert Selection"),
			null,
			Resources.Icons.EditSelectionFill,
			shortcuts: ["<Primary>I"]);

		OffsetSelection = new Command (
			"offsetselection",
			Translations.GetString ("Offset Selection"),
			null,
			Resources.Icons.EditSelectionOffset,
			shortcuts: ["<Primary><Shift>O"]);

		SelectAll = new Command (
			"selectall",
			Translations.GetString ("Select All"),
			null,
			Resources.StandardIcons.EditSelectAll,
			shortcuts: ["<Primary>A"]);

		Deselect = new Command (
			"deselect",
			Translations.GetString ("Deselect All"),
			null,
			Resources.Icons.EditSelectionNone,
			shortcuts: ["<Primary><Shift>A", "<Ctrl>D"]);

		DeselectSelection = new Command (
			"deselect-on-escape",
			Translations.GetString ("Deselect All (Quick)"),
			null,
			Resources.Icons.EditSelectionNone,
			shortcuts: ["Escape"]);

		LoadPalette = new Command (
			"loadpalette",
			Translations.GetString ("Open..."),
			null,
			Resources.StandardIcons.DocumentOpen);

		SavePalette = new Command (
			"savepalette",
			Translations.GetString ("Save As..."),
			null,
			Resources.StandardIcons.DocumentSave);

		ResetPalette = new Command (
			"resetpalette",
			Translations.GetString ("Reset to Default"),
			null,
			Resources.StandardIcons.DocumentRevert);

		ResizePalette = new Command (
			"resizepalette",
			Translations.GetString ("Set Number of Colors"),
			null,
			Resources.Icons.ImageResize);

		Preferences = new Command (
			"preferences",
			Translations.GetString ("Settings..."),
			null,
			Resources.StandardIcons.KeyboardShortcuts);

		Undo.Sensitive = false;
		Redo.Sensitive = false;

		this.chrome = chrome;
		palette_formats = paletteFormats;
		this.palette = palette;
		this.tools = tools;
		this.workspace = workspace;
	}

	public void RegisterActions (Gtk.Application app, Gio.Menu menu)
	{
		Gio.Menu paste_section = Gio.Menu.New ();
		paste_section.AppendItem (Cut.CreateMenuItem ());
		paste_section.AppendItem (Copy.CreateMenuItem ());
		paste_section.AppendItem (CopyMerged.CreateMenuItem ());
		paste_section.AppendItem (Paste.CreateMenuItem ());
		paste_section.AppendItem (PasteAlternate.CreateMenuItem ());
		paste_section.AppendItem (PasteIntoNewImage.CreateMenuItem ());

		Gio.Menu sel_section = Gio.Menu.New ();
		sel_section.AppendItem (SelectAll.CreateMenuItem ());
		sel_section.AppendItem (Deselect.CreateMenuItem ());

		Gio.Menu edit_sel_section = Gio.Menu.New ();
		edit_sel_section.AppendItem (EraseSelection.CreateMenuItem ());
		edit_sel_section.AppendItem (FillSelection.CreateMenuItem ());
		edit_sel_section.AppendItem (InvertSelection.CreateMenuItem ());
		edit_sel_section.AppendItem (OffsetSelection.CreateMenuItem ());

		Gio.Menu palette_section = Gio.Menu.New ();

		Gio.Menu palette_menu = Gio.Menu.New ();
		palette_menu.AppendItem (LoadPalette.CreateMenuItem ());
		palette_menu.AppendItem (SavePalette.CreateMenuItem ());
		palette_menu.AppendItem (ResetPalette.CreateMenuItem ());
		palette_menu.AppendItem (ResizePalette.CreateMenuItem ());

		menu.AppendItem (Undo.CreateMenuItem ());
		menu.AppendItem (Redo.CreateMenuItem ());
		menu.AppendSection (null, paste_section);
		menu.AppendSection (null, sel_section);
		menu.AppendSection (null, edit_sel_section);
		menu.AppendSection (null, palette_section);
		menu.AppendSubmenu (Translations.GetString ("Palette"), palette_menu);

		Gio.Menu prefs_section = Gio.Menu.New ();
		prefs_section.AppendItem (Preferences.CreateMenuItem ());
		menu.AppendSection (null, prefs_section);

		app.AddCommands ([

			Undo,
			Redo,

			Cut,
			Copy,
			CopyMerged,
			Paste,
			PasteAlternate,
			PasteIntoNewImage,

			SelectAll,
			Deselect,
			DeselectSelection,

			EraseSelection,
			FillSelection,
			InvertSelection,
			OffsetSelection,
			LoadPalette,
			SavePalette,
			ResetPalette,
			ResizePalette,
			Preferences]);
	}

	public void CreateHistoryWindowToolBar (Gtk.Box toolbar)
	{
		toolbar.Append (Undo.CreateToolBarItem ());
		toolbar.Append (Redo.CreateToolBarItem ());
	}

	public void RegisterHandlers ()
	{
		Deselect.Activated += HandlePintaCoreActionsEditDeselectActivated;
		DeselectSelection.Activated += HandlePintaCoreActionsEditDeselectSelectionActivated;
		EraseSelection.Activated += HandlePintaCoreActionsEditEraseSelectionActivated;
		SelectAll.Activated += HandlePintaCoreActionsEditSelectAllActivated;
		FillSelection.Activated += HandlePintaCoreActionsEditFillSelectionActivated;
		Copy.Activated += HandlerPintaCoreActionsEditCopyActivated;
		CopyMerged.Activated += HandlerPintaCoreActionsEditCopyMergedActivated;
		Undo.Activated += HandlerPintaCoreActionsEditUndoActivated;
		Redo.Activated += HandlerPintaCoreActionsEditRedoActivated;
		Cut.Activated += HandlerPintaCoreActionsEditCutActivated;
		LoadPalette.Activated += HandlerPintaCoreActionsEditLoadPaletteActivated;
		SavePalette.Activated += HandlerPintaCoreActionsEditSavePaletteActivated;
		ResetPalette.Activated += HandlerPintaCoreActionsEditResetPaletteActivated;
		InvertSelection.Activated += HandleInvertSelectionActivated;

		workspace.ActiveDocumentChanged += WorkspaceActiveDocumentChanged;

		workspace.SelectionChanged += (o, _) => {
			var visible = false;
			if (workspace.HasOpenDocuments)
				visible = workspace.ActiveDocument.Selection.Visible;

			Deselect.Sensitive = visible;
			EraseSelection.Sensitive = visible;
			FillSelection.Sensitive = visible;
			InvertSelection.Sensitive = visible;
			OffsetSelection.Sensitive = visible;
		};
	}

	#region Action Handlers
	private void HandlePintaCoreActionsEditFillSelectionActivated (object sender, EventArgs e)
	{
		Document doc = workspace.ActiveDocument;

		tools.Commit ();

		// Paint the surface the user is actually editing: the layer's raster, or its mask while the
		// mask row is the dock's edit target. Reading Surface directly sent the fill to the colour
		// raster of a layer whose mask the user was painting.
		bool maskIsTarget = doc.Layers.CurrentMaskIsTarget;
		ImageSurface target = doc.Layers.CurrentPaintSurface;
		ImageSurface old = target.Clone ();

		using Context g = new (target);

		g.AppendPath (doc.Selection.SelectionPath);
		g.FillRule = FillRule.EvenOdd;

		g.SetSourceColor (palette.PrimaryColor);
		g.Fill ();

		doc.Workspace.Invalidate ();
		doc.History.PushNewItem (
			new SimpleHistoryItem (
				Resources.Icons.EditSelectionFill,
				Translations.GetString ("Fill Selection"),
				old,
				doc.Layers.CurrentUserLayerIndex,
				maskIsTarget
			)
		);
	}

	private void HandlePintaCoreActionsEditSelectAllActivated (object sender, EventArgs e)
	{
		Document doc = workspace.ActiveDocument;

		tools.Commit ();

		SelectionHistoryItem hist = new (
			workspace,
			Resources.StandardIcons.EditSelectAll,
			Translations.GetString ("Select All"));

		hist.TakeSnapshot ();

		doc.ResetSelectionPaths ();
		doc.Selection.Visible = true;

		doc.History.PushNewItem (hist);
		doc.Workspace.Invalidate ();
	}

	private void HandlePintaCoreActionsEditEraseSelectionActivated (object sender, EventArgs e)
	{
		Document doc = workspace.ActiveDocument;

		tools.Commit ();

		// Object-mode shapes/text live in the layer's object surfaces, not its base raster, so a
		// raster erase/cut would miss them entirely. Bake only the objects the selection overlaps into
		// the base raster first (its own undoable step), after asking the user. Objects the selection
		// doesn't touch stay editable. Cancelling the prompt aborts the whole op. Covers Cut too.
		// Skipped while a mask is the target: the objects are not what is being erased, so there is
		// nothing to bake and no reason to prompt (the paint tools skip them for the same reason).
		bool maskIsTarget = doc.Layers.CurrentMaskIsTarget;
		if (!maskIsTarget && !RasterizeSelectionObjects (doc))
			return;

		// Erase from the surface the user is editing — the layer's mask when its mask row is the
		// dock's edit target, otherwise its raster.
		ImageSurface target = doc.Layers.CurrentPaintSurface;
		ImageSurface old = target.Clone ();

		using Context g = new (target);

		g.AppendPath (doc.Selection.SelectionPath);
		g.FillRule = FillRule.EvenOdd;

		g.Operator = Cairo.Operator.Clear;
		g.Fill ();

		doc.Workspace.Invalidate ();

		doc.History.PushNewItem (
			sender switch {
				string and "Cut" => new SimpleHistoryItem (Resources.StandardIcons.EditCut, Translations.GetString ("Cut"), old, doc.Layers.CurrentUserLayerIndex, maskIsTarget),
				_ => new SimpleHistoryItem (Resources.Icons.EditSelectionErase, Translations.GetString ("Erase Selection"), old, doc.Layers.CurrentUserLayerIndex, maskIsTarget),
			}
		);
	}

	// Bakes whatever the selection overlaps that does not live in the base raster, so the following
	// destructive raster op (cut/erase) acts on the pixels the user can see. Returns false only if the
	// user cancels the prompt, in which case the caller must abort the op.
	private bool RasterizeSelectionObjects (Document doc)
		=> ObjectRasterizer.PrepareForSelectionRasterOp (
			doc, workspace, chrome,
			doc.Layers.CurrentUserLayer,
			doc.Selection);

	private void HandlePintaCoreActionsEditDeselectActivated (object sender, EventArgs e)
	{
		Document doc = workspace.ActiveDocument;

		tools.Commit ();

		// Clearing the selection fuses any Object-mode shape drawn clipped partly outside it. Ask the
		// user before that happens; cancelling aborts the deselect and leaves the selection intact.
		if (!ConfirmDeselectRasterize (doc))
			return;

		// Bundle the deselect and any clipped-shape bakes into one compound so a single undo restores
		// both the selection and the editable shapes (instead of one step per baked layer).
		CompoundHistoryItem group = new (
			Resources.Icons.EditSelectionNone,
			Translations.GetString ("Deselect"));

		SelectionHistoryItem hist = new (
			workspace,
			Resources.Icons.EditSelectionNone,
			Translations.GetString ("Deselect"));

		hist.TakeSnapshot ();

		doc.ResetSelectionPaths ();

		group.Push (hist);
		doc.Workspace.Invalidate ();

		// Now that the selection is gone, let the shape tool fuse any shape that was drawn clipped to
		// it (so it doesn't linger as an object with an invisible clip boundary). The fuse steps go
		// into the same compound, which is then pushed as one history item.
		LayerObjectSelection.RaiseSelectionCleared (group);

		doc.History.PushNewItem (group);
	}

	// True unless the user cancels a prompt about objects that deselecting would rasterize. After
	// tools.Commit() the active layer's ShapeObjects are persisted and every other layer's list is
	// already current, so they match exactly what the selection-clear fuse step will bake — no dialog
	// when there is nothing to fuse.
	private bool ConfirmDeselectRasterize (Document doc)
	{
		List<string> labels = [];
		foreach (UserLayer layer in doc.Layers.UserLayers) {
			List<int> shapeIndices = ObjectRasterizer.FindClippedShapesOnDeselect (layer);
			if (shapeIndices.Count > 0)
				labels.AddRange (ObjectRasterizer.Describe (layer, shapeIndices, []));
		}

		if (labels.Count == 0)
			return true;

		return ObjectRasterizer.Confirm (chrome, labels);
	}

	// Escape clears the current editing state no matter which tool is active. It first
	// finalizes any in-progress shape or text edit through the active tool's commit (baking
	// a half-drawn Raster-mode shape or half-typed text onto the layer, and persisting an
	// Object-mode shape/text as an editable object), then clears any visible selection, so a
	// selection still outlined after switching to another tool can still be dismissed. Tools
	// that bind Escape themselves (Lasso cancel, Text stop-editing) consume it first while the
	// pointer is on the canvas. Credit: Sam-Gledhill, PR #2205.
	private void HandlePintaCoreActionsEditDeselectSelectionActivated (object sender, EventArgs e)
	{
		Document? doc = workspace.ActiveDocumentOrDefault;
		if (doc is null)
			return;

		// Commit any in-progress shape/text edit (Object or raster) so it finalizes cleanly.
		tools.Commit ();

		// Deselect whatever selection is still outlined, whatever tool is now active.
		if (doc.Selection.Visible)
			HandlePintaCoreActionsEditDeselectActivated (sender, e);
	}

	private void HandlerPintaCoreActionsEditCopyActivated (object sender, EventArgs e)
	{
		Document doc = workspace.ActiveDocument;
		Gdk.Clipboard cb = GdkExtensions.GetDefaultClipboard ();
		if (tools.CurrentTool?.DoHandleCopy (doc, cb) == true)
			return;

		tools.Commit ();

		// Copy what the user is editing. With the mask row selected that is the mask's own surface,
		// not the layer's composite — otherwise Cut would put the colour pixels on the clipboard and
		// then erase the mask. A plain Layer over the mask surface is the copy path's existing shape
		// (opaque, Normal, untransformed), so the region is clipped and copied exactly as drawn.
		IEnumerable<Layer> source =
			doc.Layers.CurrentMaskIsTarget && doc.Layers.CurrentUserLayer.Mask is { } mask
			? [new Layer (mask.Surface)]
			: doc.Layers.CurrentUserLayer.GetLayersToPaint ();

		CopyLayersToClipboard (doc, source, cb);
	}

	private void HandlerPintaCoreActionsEditCopyMergedActivated (object sender, EventArgs e)
	{
		tools.Commit ();

		Document doc = workspace.ActiveDocument;
		Gdk.Clipboard cb = GdkExtensions.GetDefaultClipboard ();
		CopyLayersToClipboard (doc, doc.Layers.GetLayersToPaint (), cb);
	}

	private void CopyLayersToClipboard (Document doc, IEnumerable<Layer> layers, Gdk.Clipboard clipboard)
	{
		RectangleI rect = doc.GetSelectedBounds (true);
		if (rect.IsEmpty)
			return;

		using ImageSurface dest = CairoExtensions.CreateImageSurface (Format.Argb32, rect.Width, rect.Height);
		using Context g = new (dest);

		// Move the selected region to the upper left of the target surface, and clip to the original selection.
		g.Translate (-rect.X, -rect.Y);
		doc.Selection.Clip (g);

		foreach (Layer layer in layers) {
			layer.Draw (g);
		}

		clipboard.SetImage (dest);
		CopiedRegions.Remember (clipboard, new CopiedRegion (doc.Selection, rect));
	}

	private void HandlerPintaCoreActionsEditCutActivated (object sender, EventArgs e)
	{
		Document doc = workspace.ActiveDocument;

		Gdk.Clipboard cb = GdkExtensions.GetDefaultClipboard ();

		if (tools.CurrentTool?.DoHandleCut (doc, cb) == true)
			return;

		tools.Commit ();

		// Copy selection
		HandlerPintaCoreActionsEditCopyActivated (sender, e);

		// Erase selection
		HandlePintaCoreActionsEditEraseSelectionActivated ("Cut", e);
	}

	private void HandlerPintaCoreActionsEditUndoActivated (object sender, EventArgs e)
	{
		Document doc = workspace.ActiveDocument;

		// An item's Undo can pump the main loop; a repeated shortcut must not re-enter mid-undo.
		// Mid-drag, an undo that switches tools would end the stroke after its history was rewound.
		if (doc.History.IsPerformingUndoRedo || tools.IsToolDragActive)
			return;

		if (tools.CurrentTool?.DoHandleUndo (doc) == true)
			return;

		doc.History.Undo ();

		tools.CurrentTool?.DoAfterUndo (doc);
	}

	private void HandlerPintaCoreActionsEditRedoActivated (object sender, EventArgs e)
	{
		Document doc = workspace.ActiveDocument;

		if (doc.History.IsPerformingUndoRedo || tools.IsToolDragActive)
			return;

		if (tools.CurrentTool?.DoHandleRedo (doc) == true)
			return;

		doc.History.Redo ();

		tools.CurrentTool?.DoAfterRedo (doc);
	}

	private async void HandlerPintaCoreActionsEditLoadPaletteActivated (object sender, EventArgs e)
	{

		using Gtk.FileFilter palettesFilter = CreatePalettesFilter ();
		using Gtk.FileFilter catchAllFilter = CreateCatchAllFilter ();

		using Gio.ListStore filters = Gio.ListStore.New (Gtk.FileFilter.GetGType ());
		filters.Append (palettesFilter);
		filters.Append (catchAllFilter);

		using Gtk.FileDialog fileDialog = Gtk.FileDialog.New ();
		fileDialog.SetTitle (Translations.GetString ("Open Palette File"));
		fileDialog.SetFilters (filters);
		if (last_palette_dir != null)
			fileDialog.SetInitialFolder (last_palette_dir);

		var choice = await fileDialog.OpenFileAsync (chrome.MainWindow);

		if (choice is null)
			return;

		last_palette_dir = choice.GetParent ();

		try {
			palette.CurrentPalette.Load (palette_formats, choice);

		} catch (PaletteLoadException ex) {

			var parent = chrome.MainWindow;

			await chrome.ShowUnsupportedFormatDialog (
				parent,
				palette_formats.Formats,
				ex.FileName,
				Translations.GetString ("Unsupported palette format"),
				ex.Message);
		}
	}

	private void HandlerPintaCoreActionsEditSavePaletteActivated (object sender, EventArgs e)
	{
		var fcd = Gtk.FileChooserNative.New (
			Translations.GetString ("Save Palette File"),
			chrome.MainWindow,
			Gtk.FileChooserAction.Save,
			Translations.GetString ("Save"),
			Translations.GetString ("Cancel"));

		foreach (var format in palette_formats.Formats) {

			if (format.IsReadOnly ())
				continue;

			Gtk.FileFilter fileFilter = format.Filter;
			fcd.AddFilter (fileFilter);
		}

		if (last_palette_dir != null)
			fcd.SetCurrentFolder (last_palette_dir);

		fcd.OnResponse += (_, args) => {

			Gtk.ResponseType response = (Gtk.ResponseType) args.ResponseId;

			if (response != Gtk.ResponseType.Accept)
				return;

			Gio.File file = fcd.GetFile ()!;

			// Add in the extension if necessary, based on the current selected file filter.
			// Note: on macOS, fcd.Filter doesn't seem to properly update to the current filter.
			// However, on macOS the dialog always adds the extension automatically, so this issue doesn't matter.
			string basename = file.GetParent ()!.GetRelativePath (file)!;
			string extension = System.IO.Path.GetExtension (basename);
			if (string.IsNullOrEmpty (extension)) {
				var currentFormat = palette_formats.Formats.First (f => f.Filter == fcd.Filter);
				basename += "." + currentFormat.Extensions.First ();
				file = file.GetParent ()!.GetChild (basename);
			}

			PaletteDescriptor format = palette_formats.GetFormatByFilename (basename) ?? throw new FormatException ();
			palette.CurrentPalette.Save (file, format.Saver);
			last_palette_dir = file.GetParent ();
		};

		fcd.Show ();
	}

	private Gtk.FileFilter CreatePalettesFilter ()
	{
		Gtk.FileFilter palettesFilter = Gtk.FileFilter.New ();

		palettesFilter.Name = Translations.GetString ("Palette files");

		foreach (var format in palette_formats.Formats) {

			if (format.IsWriteOnly ())
				continue;

			foreach (var ext in format.Extensions)
				palettesFilter.AddPattern ($"*.{ext}");
		}

		return palettesFilter;
	}

	private static Gtk.FileFilter CreateCatchAllFilter ()
	{
		Gtk.FileFilter catchAllFilter = Gtk.FileFilter.New ();
		catchAllFilter.Name = Translations.GetString ("All files");
		catchAllFilter.AddPattern ("*");
		return catchAllFilter;
	}

	private void HandlerPintaCoreActionsEditResetPaletteActivated (object sender, EventArgs e)
	{
		palette.CurrentPalette.LoadDefault (PintaCore.Settings.GetSetting (SettingNames.EXTENDED_PALETTE_ROWS, false));
	}

	void HandleInvertSelectionActivated (object sender, EventArgs e)
	{
		tools.Commit ();

		Document doc = workspace.ActiveDocument;

		// Clear the selection resize handles if necessary.
		doc.Layers.ToolLayer.Clear ();

		SelectionHistoryItem historyItem = new (
			workspace,
			Resources.Icons.EditSelectionInvert,
			Translations.GetString ("Invert Selection"));

		historyItem.TakeSnapshot ();

		doc.Selection.Invert (doc.ImageSize);

		doc.History.PushNewItem (historyItem);
		doc.Workspace.Invalidate ();
	}

	private void WorkspaceActiveDocumentChanged (object? sender, EventArgs e)
	{
		if (active_document != null) {
			active_document.History.HistoryItemAdded -= OnDocumentHistoryChanged;
			active_document.History.ActionRedone -= OnDocumentHistoryChanged;
			active_document.History.ActionUndone -= OnDocumentHistoryChanged;
		}

		active_document = workspace.ActiveDocumentOrDefault;

		// Register event handlers for the new document to update the undo/redo state.
		if (active_document != null) {
			active_document.History.HistoryItemAdded += OnDocumentHistoryChanged;
			active_document.History.ActionRedone += OnDocumentHistoryChanged;
			active_document.History.ActionUndone += OnDocumentHistoryChanged;
		}

		// Force an update of the undo/redo state after switching documents.
		UpdateUndoRedoActions ();
	}

	private void OnDocumentHistoryChanged (object? sender, EventArgs e)
	{
		UpdateUndoRedoActions ();
	}

	private void UpdateUndoRedoActions ()
	{
		if (active_document != null) {
			Redo.Sensitive = active_document.Workspace.History.CanRedo;
			Undo.Sensitive = active_document.Workspace.History.CanUndo;
		} else {
			Redo.Sensitive = false;
			Undo.Sensitive = false;
		}

	}

	#endregion
}
