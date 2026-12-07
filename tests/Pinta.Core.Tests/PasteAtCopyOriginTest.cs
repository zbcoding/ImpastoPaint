using NUnit.Framework;

namespace Pinta.Core.Tests;

/// <summary>
/// A paste of Impasto's own copy has to land where the copy came from and keep the outline it was
/// cut along. Otherwise a lasso or ellipse cut pasted back onto a new layer floats as a rectangle,
/// and moving it drags the transparent corners along as part of the selection.
/// </summary>
[TestFixture]
internal sealed class PasteAtCopyOriginTest : DocumentHarness
{
	private static readonly RectangleI EllipseBounds = new (10, 8, 12, 10);

	private CopiedRegion CopyEllipse ()
	{
		Document.Selection.CreateEllipseSelection (EllipseBounds.ToDouble ());
		return new CopiedRegion (Document.Selection, Document.GetSelectedBounds (true));
	}

	[Test]
	public void PastingAtTheOriginRestoresTheCopiedEllipse ()
	{
		CopiedRegion copied = CopyEllipse ();

		DocumentSelection pasted = copied.CreateSelectionAt (copied.Origin);

		Assert.Multiple (() => {
			Assert.That (copied.Origin, Is.EqualTo (EllipseBounds.Location),
				"the copy has to remember where its pixels sat on the canvas");
			Assert.That (pasted.GetBounds ().ToInt (), Is.EqualTo (EllipseBounds),
				"pasted back at its origin, the outline has to sit over the copied pixels");
			Assert.That (pasted.Intersects (new RectangleD (EllipseBounds.X, EllipseBounds.Y, 1, 1)), Is.False,
				"the outline has to stay an ellipse, not grow into its bounding rectangle");
		});
	}

	// A clamped paste (the target canvas is smaller) moves the pixels, so the outline must move with
	// them or the marquee would sit over empty canvas.
	[Test]
	public void PastingElsewhereMovesTheOutlineWithThePixels ()
	{
		CopiedRegion copied = CopyEllipse ();
		PointI clampedPosition = new (0, 0);

		DocumentSelection pasted = copied.CreateSelectionAt (clampedPosition);

		Assert.That (pasted.GetBounds ().ToInt (),
			Is.EqualTo (new RectangleI (clampedPosition, EllipseBounds.Size)));
	}

	// The clipboard image only holds the on-canvas part of a selection that runs past the edge, so
	// the restored outline has to stop where those pixels stop.
	[Test]
	public void OutlineIsTrimmedToThePixelsThatWereCopied ()
	{
		Document.Selection.CreateRectangleSelection (new RectangleD (CanvasSize - 6, 4, 20, 8));
		RectangleI copiedBounds = Document.GetSelectedBounds (true);

		CopiedRegion copied = new (Document.Selection, copiedBounds);

		Assert.That (copied.CreateSelectionAt (copied.Origin).GetBounds ().ToInt (),
			Is.EqualTo (new RectangleI (CanvasSize - 6, 4, 6, 8)));
	}
}
