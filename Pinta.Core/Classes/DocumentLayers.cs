using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cairo;

namespace Pinta.Core;

public sealed class DocumentLayers
{
	private readonly ToolManager tools;
	private readonly Document document;
	private readonly List<UserLayer> user_layers = [];

	private int layer_name_int = 2;

	// The layer for tools to use until their output is committed
	private Layer? tool_layer;

	// The layer for on-canvas UI (dashed rectangles, badges) that must stay
	// visible above the current layer's own content
	private Layer? overlay_layer;

	// The layer used for selections
	private Layer? selection_layer;

	public DocumentLayers (
		ToolManager tools,
		Document document)
	{
		this.tools = tools;
		this.document = document;
	}

	public event EventHandler<IndexEventArgs>? LayerAdded;
	public event EventHandler<IndexEventArgs>? LayerRemoved;
	public event EventHandler? SelectedLayerChanged;
	public event PropertyChangedEventHandler? LayerPropertyChanged;
	public event EventHandler? LayersRearranged;

	/// <summary>
	/// Gets the currently selected user created layer.
	/// </summary>
	public UserLayer CurrentUserLayer => user_layers[CurrentUserLayerIndex];

	/// <summary>
	/// The surface raster paint tools draw into for the current layer: its own raster, or its mask
	/// when the mask row is the active edit target (see <see cref="UserLayer.PaintSurface"/>).
	/// </summary>
	public ImageSurface CurrentPaintSurface => CurrentUserLayer.PaintSurface;

	/// <summary>Whether paint tools are currently drawing onto the current layer's mask.</summary>
	public bool CurrentMaskIsTarget => LayerMaskSelection.IsActiveMaskLayer (CurrentUserLayer);

	/// <summary>
	/// Gets the index of the currently selected user created layer.
	/// </summary>
	public int CurrentUserLayerIndex { get; private set; } = -1;

	/// <summary>
	/// Gets the layer used for drawing and managing selections.
	/// </summary>
	public Layer SelectionLayer {
		get {
			if (selection_layer is null)
				CreateSelectionLayer ();

			return selection_layer;
		}
	}

	/// <summary>
	/// Gets or sets whether the Selection layer should be shown.
	/// </summary>
	public bool ShowSelectionLayer { get; set; }

	/// <summary>
	/// Gets a scratch layer for tools to temporarily use until their content
	/// is committed to the actual layer.
	/// </summary>
	public Layer ToolLayer {
		get {
			if (tool_layer is null || tool_layer.Surface.Width != document.ImageSize.Width || tool_layer.Surface.Height != document.ImageSize.Height) {
				tool_layer = CreateLayer ("Tool Layer");
				tool_layer.Hidden = true;
			}

			return tool_layer;
		}
	}

	/// <summary>
	/// Gets a scratch layer for tools' on-canvas UI (dashed rectangles, corner
	/// handles, badges) that must stay visible above the current layer's own
	/// content, unlike <see cref="ToolLayer"/>.
	/// </summary>
	public Layer OverlayLayer {
		get {
			if (overlay_layer is null || overlay_layer.Surface.Width != document.ImageSize.Width || overlay_layer.Surface.Height != document.ImageSize.Height) {
				overlay_layer = CreateLayer ("Overlay Layer");
				overlay_layer.Hidden = true;
			}

			return overlay_layer;
		}
	}

	/// <summary>
	/// Collection of user layers.
	/// </summary>
	public IReadOnlyList<UserLayer> UserLayers => user_layers;

	/// <summary>
	/// Creates a new layer and adds it to the Layer collection after the
	/// currently selected layer, making it the new selected layer.
	/// </summary>
	public UserLayer AddNewLayer (string name)
	{
		UserLayer layer =
			string.IsNullOrEmpty (name)
			? CreateLayer ()
			: CreateLayer (name);

		// A layer added above one in a folder lands inside that folder.
		if (CurrentUserLayerIndex >= 0)
			layer.Folder = CurrentUserLayer.Folder;

		user_layers.Insert (++CurrentUserLayerIndex, layer);

		layer.PropertyChanged += RaiseLayerPropertyChangedEvent;

		LayerAdded?.Invoke (this, new IndexEventArgs (CurrentUserLayerIndex));
		SelectedLayerChanged?.Invoke (this, EventArgs.Empty);

		return layer;
	}

	// Scans past any name already in use (e.g. loaded from a file that named a layer
	// "Layer 2" itself) instead of trusting the counter alone, which could collide.
	private string NextLayerName ()
	{
		string name;
		do {
			// Translators: {0} is a unique id for new layers, e.g. "Layer 2".
			name = Translations.GetString ("Layer {0}", layer_name_int++);
		} while (user_layers.Any (l => l.Name == name));
		return name;
	}

	/// <summary>
	/// Disposes all user created and internal layers.
	/// </summary>
	internal void Close ()
	{
		user_layers.Clear ();
		CurrentUserLayerIndex = -1;

		tool_layer = null;
		overlay_layer = null;
		selection_layer = null;
	}

	/// <summary>
	/// Returns the number of user layers.
	/// </summary>
	public int Count () => user_layers.Count;

	/// <summary>
	/// Creates a new layer, but does not add it to the layer collection.
	/// </summary>
	public UserLayer CreateLayer (
		string? name = null,
		int? width = null,
		int? height = null)
	{
		name ??= NextLayerName ();
		width ??= document.ImageSize.Width;
		height ??= document.ImageSize.Height;

		ImageSurface surface = CairoExtensions.CreateImageSurface (Format.Argb32, width.Value, height.Value);
		UserLayer layer = new (surface) { Name = name };

		return layer;
	}

	/// <summary>
	/// Creates a new SelectionLayer.
	/// </summary>
	[MemberNotNull (nameof (selection_layer))]
	public void CreateSelectionLayer ()
	{
		selection_layer = CreateLayer ("Selection Layer");
	}

	/// <summary>
	/// Creates a new SelectionLayer with the specified dimensions.
	/// </summary>
	[MemberNotNull (nameof (selection_layer))]
	public void CreateSelectionLayer (int width, int height)
	{
		selection_layer = CreateLayer ("Selection Layer", width, height);
	}

	/// <summary>
	/// Deletes the current layer and removes it from the layer collection.
	/// </summary>
	public void DeleteCurrentLayer () => DeleteLayer (CurrentUserLayerIndex);

	/// <summary>
	/// Deletes the user layer at the specified index and removes it from the
	/// layer collection.
	/// </summary>
	/// <param name="index"></param>
	public void DeleteLayer (int index)
	{
		var layer = user_layers[index];

		user_layers.RemoveAt (index);

		// Only change this if this wasn't already the bottom layer
		if (CurrentUserLayerIndex > 0)
			CurrentUserLayerIndex--;

		layer.PropertyChanged -= RaiseLayerPropertyChangedEvent;

		LayerRemoved?.Invoke (this, new IndexEventArgs (index));

		document.Workspace.Invalidate ();
	}

	/// <summary>
	/// Hide and reset the SelectionLayer.
	/// </summary>
	public void DestroySelectionLayer ()
	{
		ShowSelectionLayer = false;
		SelectionLayer.Clear ();
		SelectionLayer.Transform.InitIdentity ();
	}

	/// <summary>
	/// Duplicate the currently selected user layer, adding the new
	/// layer to the layer collection after the current layer.
	/// </summary>
	public UserLayer DuplicateCurrentLayer ()
	{
		UserLayer source = CurrentUserLayer;
		UserLayer layer = CreateLayer (GenerateDuplicateName (source.Name));

		using Context g = new (layer.Surface);
		g.SetSourceSurface (source.Surface, 0, 0);
		g.Paint ();

		layer.Hidden = source.Hidden;
		layer.Opacity = source.Opacity;
		layer.Folder = source.Folder;

		// Live objects (shapes/text) are part of the layer, so a duplicate gets its own copies.
		// The caller re-renders the new layer's object surface from them.
		layer.Objects.AddRange (ObjectOpacity.CloneAll (source.Objects));

		// The mask travels with the layer as an independent copy (its own surface).
		if (source.Mask is { } sourceMask)
			layer.Mask = sourceMask.CloneSurface ();

		user_layers.Insert (++CurrentUserLayerIndex, layer);

		layer.PropertyChanged += RaiseLayerPropertyChangedEvent;

		LayerAdded?.Invoke (this, new IndexEventArgs (CurrentUserLayerIndex));
		SelectedLayerChanged?.Invoke (this, EventArgs.Empty);

		return layer;
	}

	/// <summary>
	/// Generate a unique duplicate layer name using "copy (N)" format.
	/// </summary>
	private string GenerateDuplicateName (string sourceName)
	{
		// Check existing layers for "copy (N)" pattern to find highest number
		int maxCopy = 0;
		bool hasBaseCopy = false;

		foreach (UserLayer layer in user_layers) {
			string name = layer.Name;

			// Check for "name copy (N)" pattern
			if (name.StartsWith (sourceName + " copy (")) {
				// The " copy (" suffix is 7 characters long.
				string numPart = name[(sourceName.Length + 7)..].TrimEnd (')');
				if (int.TryParse (numPart, out int n) && n > maxCopy)
					maxCopy = n;
			}
			// Check for plain "name copy"
			else if (name == sourceName + " copy") {
				hasBaseCopy = true;
			}
		}

		// Translators: {0} is the source layer name. Example: "Layer 2 copy" or "Layer 2 copy (1)".
		if (maxCopy == 0 && !hasBaseCopy)
			return Translations.GetString ("{0} copy", sourceName);
		if (maxCopy == 0 && hasBaseCopy)
			return Translations.GetString ("{0} copy (1)", sourceName);
		return Translations.GetString ("{0} copy ({1})", sourceName, maxCopy + 1);
	}

	/// <summary>
	/// Flatten all user layers to a single layer.
	/// </summary>
	public void FlattenLayers ()
	{
		if (user_layers.Count < 2)
			throw new InvalidOperationException ("Cannot flatten image because there is only one layer.");

		// Find the "bottom" layer
		UserLayer bottom_layer = user_layers[0];

		// Replace the bottom surface with the flattened image,
		// and dispose the old surface
		bottom_layer.Surface = GetFlattenedImage ();

		// The flattened pixels already carry the bottom layer's own visibility, opacity and blend
		// mode. Left in place they are applied a second time: a hidden bottom layer would render
		// (and export) as a blank image.
		bottom_layer.Hidden = false;
		bottom_layer.Opacity = 1.0;
		bottom_layer.BlendMode = BlendMode.Normal;

		// Reset our layer pointer to the only remaining layer
		CurrentUserLayerIndex = 0;

		// Delete all other layers
		while (user_layers.Count > 1)
			DeleteLayer (user_layers.Count - 1);

		document.Workspace.Invalidate ();
	}

	/// <summary>
	/// Returns all layers flattened to a new surface, optionally clipped by the selection.
	/// </summary>
	internal ImageSurface GetFlattenedImage (bool clip_to_selection = false)
	{
		// Create a new image surface
		ImageSurface surf = CairoExtensions.CreateImageSurface (Format.Argb32, document.ImageSize.Width, document.ImageSize.Height);

		using Context g = new (surf);

		if (clip_to_selection)
			document.Selection.Clip (g);

		// Blend each visible layer onto our surface
		foreach (var layer in GetLayersToPaint (includeToolLayer: false))
			layer.Draw (g);

		surf.MarkDirty ();
		return surf;
	}

	/// <summary>
	/// Returns all layers that are visible and need to be painted, optionally
	/// including tool and selection layers.
	/// </summary>
	public IEnumerable<Layer> GetLayersToPaint (bool includeToolLayer = true)
	{
		foreach (UserLayer userLayer in user_layers) {
			bool isCurrent = userLayer == CurrentUserLayer;

			if (!userLayer.Hidden && userLayer.Folder is not { Hidden: true }) {
				bool firstPiece = true;
				foreach (Layer layer in userLayer.GetLayersToPaint ()) {
					yield return layer;

					// The tool layer holds the stroke in progress. Committing it draws it onto the base
					// raster with normal (over) compositing, so it ends up on top of whatever was
					// already there - the live tool layer paints in that same spot, right above the
					// base raster/composite and below the layer's own objects, or a stroke over opaque
					// pixels would be invisible until mouse-up.
					if (firstPiece && isCurrent && includeToolLayer && tool_layer is not null && !ToolLayer.Hidden)
						yield return ToolLayer;

					firstPiece = false;
				}
			}

			// The overlay layer holds on-canvas UI (dashed rectangles, badges) that must
			// stay visible above the current layer's own content, unlike the tool layer.
			if (isCurrent && includeToolLayer && overlay_layer is not null && !OverlayLayer.Hidden)
				yield return OverlayLayer;

			if (isCurrent && ShowSelectionLayer && !SelectionLayer.Hidden)
				yield return SelectionLayer;
		}
	}

	/// <summary>
	/// Returns the index of the specified user layer.
	/// </summary>
	public int IndexOf (UserLayer layer)
	{
		return user_layers.IndexOf (layer);
	}

	/// <summary>
	/// Adds the provided layer at the requested index of the layer collection.
	/// </summary>
	public void Insert (UserLayer layer, int index)
	{
		user_layers.Insert (index, layer);

		if (user_layers.Count == 1)
			CurrentUserLayerIndex = 0;

		layer.PropertyChanged += RaiseLayerPropertyChangedEvent;

		LayerAdded?.Invoke (this, new IndexEventArgs (index));

		document.Workspace.Invalidate ();
	}

	/// <summary>
	/// Merges the current layer with the one below it.
	/// </summary>
	public void MergeCurrentLayerDown ()
	{
		if (CurrentUserLayerIndex == 0)
			throw new InvalidOperationException ("Cannot flatten layer because current layer is the bottom layer.");

		// Get our source and destination layers
		UserLayer source = CurrentUserLayer;
		UserLayer dest = user_layers[CurrentUserLayerIndex - 1];

		// Blend the layers
		using (Context g = new (dest.Surface))
			source.Draw (g);

		// Live objects come down with the layer instead of silently vanishing: the source's objects
		// land on top of the destination's, so both layers' sub-rows survive the merge in z-order.
		// Copies, not the originals, so the deleted source layer still holds its own objects for undo.
		// ponytail: object surfaces always composite above a layer's base raster, so a merged-down
		// object now draws over source base pixels that used to cover it. Rasterize first if that
		// stacking matters.
		if (source.HasAnyObjects)
			dest.Objects.AddRange (ObjectOpacity.CloneAll (source.Objects));

		DeleteCurrentLayer ();
	}

	/// <summary>
	/// Moves the current layer down 1 position in the layer collection.
	/// </summary>
	public void MoveCurrentLayerDown ()
	{
		if (CurrentUserLayerIndex == 0)
			throw new InvalidOperationException ("Cannot move layer down because current layer is the bottom layer.");

		UserLayer layer = CurrentUserLayer;
		int index = CurrentUserLayerIndex;
		DeleteLayer (index);
		Insert (layer, index - 1);

		SelectedLayerChanged?.Invoke (this, EventArgs.Empty);

		document.Workspace.Invalidate ();
	}

	/// <summary>
	/// Moves the current layer up 1 position in the layer collection.
	/// </summary>
	public void MoveCurrentLayerUp ()
	{
		if (user_layers.Count == 0 || CurrentUserLayerIndex < 0 || CurrentUserLayerIndex >= user_layers.Count - 1)
			throw new InvalidOperationException ("Cannot move layer up because current layer is the top layer.");

		UserLayer layer = CurrentUserLayer;
		int index = CurrentUserLayerIndex;

		DeleteLayer (index);
		Insert (layer, index + 1);

		CurrentUserLayerIndex = index + 1;

		SelectedLayerChanged?.Invoke (this, EventArgs.Empty);

		document.Workspace.Invalidate ();
	}

	/// <summary>
	/// Set the current user layer to the index specified.
	/// </summary>
	public void SetCurrentUserLayer (int i)
	{
		// Ensure that the current tool's modifications are finalized before
		// switching layers.
		tools.CurrentTool?.DoCommit (document);

		CurrentUserLayerIndex = i;
		SelectedLayerChanged?.Invoke (this, EventArgs.Empty);
	}

	/// <summary>
	/// Set the current user layer to the layer specified.
	/// </summary>
	public void SetCurrentUserLayer (UserLayer layer)
	{
		SetCurrentUserLayer (user_layers.IndexOf (layer));
	}

	/// <summary>
	/// Reorders the layers and reassigns their folders to match <paramref name="arrangement"/>
	/// (bottom to top, holding every layer once). The current layer stays current.
	/// </summary>
	public void Rearrange (IReadOnlyList<LayerSlot> arrangement)
	{
		if (arrangement.Count != user_layers.Count)
			throw new ArgumentException ("An arrangement must hold every layer once.", nameof (arrangement));

		UserLayer current = CurrentUserLayer;

		user_layers.Clear ();
		foreach (LayerSlot slot in arrangement) {
			slot.Layer.Folder = slot.Folder;
			user_layers.Add (slot.Layer);
		}

		CurrentUserLayerIndex = user_layers.IndexOf (current);

		LayersRearranged?.Invoke (this, EventArgs.Empty);
		SelectedLayerChanged?.Invoke (this, EventArgs.Empty);

		document.Workspace.Invalidate ();
	}

	/// <summary>
	/// Gets the user layer at the specified index.
	/// </summary>
	public UserLayer this[int index] => user_layers[index];

	private void RaiseLayerPropertyChangedEvent (object? sender, PropertyChangedEventArgs e)
	{
		LayerPropertyChanged?.Invoke (sender, e);
	}
}
