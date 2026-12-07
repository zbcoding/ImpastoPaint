using System.Collections.Generic;
using ClipperLib;

namespace Pinta.Core;

/// <summary>
/// The part of the canvas an Impasto copy took: where its pixels sat and the selection outline they
/// were cut along, so a paste can put them back in the same place and shape.
/// </summary>
public sealed class CopiedRegion
{
	private readonly DocumentSelection outline;

	/// <summary>
	/// The canvas position of the copied image's top-left corner.
	/// </summary>
	public PointI Origin { get; }

	/// <param name="selection">The selection the copy was made through.</param>
	/// <param name="copiedBounds">The canvas rectangle the clipboard image was taken from.</param>
	public CopiedRegion (DocumentSelection selection, RectangleI copiedBounds)
	{
		Origin = copiedBounds.Location;
		outline = new DocumentSelection {
			SelectionPolygons = ClipToRectangle (selection.SelectionPolygons, copiedBounds),
			HandleBounds = copiedBounds.ToDouble (),
		};
	}

	/// <summary>
	/// The copied outline, moved so the copied image's top-left corner sits at <paramref name="pastePosition"/>.
	/// </summary>
	public DocumentSelection CreateSelectionAt (PointI pastePosition)
	{
		Cairo.Matrix offset = CairoExtensions.CreateIdentityMatrix ();
		offset.Translate (pastePosition.X - Origin.X, pastePosition.Y - Origin.Y);
		return outline.Transform (offset);
	}

	// The copied bounds are clamped to the canvas while a selection may run past its edge, so the
	// outline is trimmed to the pixels that actually reached the clipboard.
	private static List<List<IntPoint>> ClipToRectangle (List<List<IntPoint>> polygons, RectangleI bounds)
	{
		List<IntPoint> rectangle = [
			new (bounds.Left, bounds.Top),
			new (bounds.Left + bounds.Width, bounds.Top),
			new (bounds.Left + bounds.Width, bounds.Top + bounds.Height),
			new (bounds.Left, bounds.Top + bounds.Height),
		];

		Clipper clipper = new ();
		clipper.AddPaths (polygons, PolyType.ptSubject, true);
		clipper.AddPath (rectangle, PolyType.ptClip, true);

		List<List<IntPoint>> clipped = [];
		clipper.Execute (ClipType.ctIntersection, clipped);
		return clipped;
	}
}

/// <summary>
/// Remembers the <see cref="CopiedRegion"/> of Impasto's last image copy for exactly as long as the
/// clipboard still holds that copy. Ownership is decided by GDK's own record of the content this
/// process put on the clipboard, never by asking the system clipboard for formats, so it reads the
/// same on every backend; other applications still receive a plain image.
/// </summary>
public sealed class CopiedRegionTracker
{
	private Gdk.Clipboard? watched_clipboard;

	// ponytail: holding the provider keeps the copied texture alive until the clipboard's `changed`
	// signal drops it. GDK holds it anyway while it is the clipboard content, so the extra cost is one
	// stale copy on a backend that notices an outside change late. Upgrade: a GObject weak ref.
	private Gdk.ContentProvider? copied_content;
	private CopiedRegion? copied_region;

	/// <summary>
	/// Call right after putting the region's image on <paramref name="clipboard"/>.
	/// </summary>
	public void Remember (Gdk.Clipboard clipboard, CopiedRegion region)
	{
		Watch (clipboard);
		copied_content = clipboard.GetContent ();
		copied_region = region;
	}

	/// <summary>
	/// The region the clipboard's image was copied from, or null when the clipboard holds anything
	/// other than Impasto's last image copy.
	/// </summary>
	public CopiedRegion? Find (Gdk.Clipboard clipboard)
		=> HoldsCopiedContent (clipboard) ? copied_region : null;

	private bool HoldsCopiedContent (Gdk.Clipboard clipboard)
		=> copied_content is not null
		&& clipboard.GetContent () is Gdk.ContentProvider content
		&& content.Handle.DangerousGetHandle () == copied_content.Handle.DangerousGetHandle ();

	private void Watch (Gdk.Clipboard clipboard)
	{
		if (watched_clipboard == clipboard)
			return;

		if (watched_clipboard is not null)
			watched_clipboard.OnChanged -= ForgetIfReplaced;

		clipboard.OnChanged += ForgetIfReplaced;
		watched_clipboard = clipboard;
	}

	private void ForgetIfReplaced (Gdk.Clipboard clipboard, System.EventArgs args)
	{
		if (HoldsCopiedContent (clipboard))
			return;

		copied_content = null;
		copied_region = null;
	}
}
