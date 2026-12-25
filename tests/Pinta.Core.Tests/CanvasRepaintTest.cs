using System;
using NUnit.Framework;
using Pinta.Gui.Widgets;

namespace Pinta.Core.Tests;

/// <summary>
/// GTK repaints only the strip of the canvas that changed, so every strip must come out exactly as
/// it would in a full repaint. Where it does not, painting leaves thin lines on screen that vanish
/// on the next full repaint. That depends on GTK's GPU renderer and on the display scale, so these
/// tests draw the canvas's own render nodes with the GL renderer at several scales.
/// </summary>
/// <remarks>
/// Explicit because it needs a display and a working GL driver. Run it after touching how the
/// canvas is drawn, or after a GTK update:
/// <c>dotnet test tests/Pinta.Core.Tests --filter FullyQualifiedName~CanvasRepaintTest</c>.
/// <c>scripts/canvas-repaint/run.sh</c> covers the same ground through the whole app.
/// </remarks>
[TestFixture, Explicit ("needs a display and GTK's GL renderer")]
internal sealed class CanvasRepaintTest
{
	private static readonly Size view = new (360, 260);
	private static readonly Size image = new (700, 400); // two tiles across

	// Canvas positions in the window: at its corner, and between whole pixels.
	private static readonly PointD[] offsets = [new (0, 0), new (3.4, 5.7)];

	private Gsk.Renderer? renderer;

	[OneTimeSetUp]
	public void CreateRenderer ()
	{
		Gtk.Module.Initialize ();
		if (!Gtk.Functions.InitCheck ())
			Assert.Ignore ("No display to render on.");
		if (!GtkExtensions.SupportsSnapshotSnap)
			Assert.Ignore ("Matching repaints need GTK 4.24 or later.");

		// GTK downloads a rendered texture from the thread that owns the main context, and waits for
		// it forever if another thread (such as the garbage collector's) holds it at that moment.
		Assert.That (GLib.MainContext.Default ().Acquire (), Is.True);

		renderer = Gsk.GLRenderer.New ();
		renderer.RealizeForDisplay (Gdk.Display.GetDefault ()!);
	}

	[OneTimeTearDown]
	public void DestroyRenderer ()
	{
		if (renderer is null)
			return;

		renderer.Unrealize ();
		GLib.MainContext.Default ().Release ();
	}

	/// <summary>
	/// The checkerboard is opaque, so whatever is underneath must never show through a seam between
	/// its tiles. Over a black backdrop a seam is darker than the darkest square.
	/// </summary>
	[Test]
	public void NothingShowsThroughTheCheckerboard ([Values (1f, 1.25f, 1.5f, 1.75f, 2f)] float displayScale)
	{
		const int DARKEST_SQUARE = 199;
		Gdk.Texture pattern = CairoExtensions.CreateTransparentBackgroundSurface (size: 16).ToTexture ();
		Graphene.Rect canvas = ToRect (new RectangleI (0, 0, 800, 600));

		foreach (PointD offset in offsets) {
			for (int y = 40; y < 100; y += 5) {
				foreach (int height in (int[]) [2, 9, 20]) {
					RectangleI strip = new (40, y, 280, height);
					byte[] pixels = Render (s => s.AppendRepeatingTexture (pattern, canvas), displayScale, offset, strip);
					Assert.That (Darkest (pixels, strip), Is.GreaterThanOrEqualTo (DARKEST_SQUARE - 1), $"strip {strip}, offset {offset}");
				}
			}
		}
	}

	/// <summary>
	/// Zooms where a screen pixel can fall exactly between two image pixels (110%, 125%, 150%) are
	/// the ones where a partial repaint used to pick the other pixel.
	/// </summary>
	[Test]
	public void AStripOfTheImageMatchesAFullRepaint (
		[Values (0.35, 0.75, 1, 1.1, 1.25, 1.37, 1.5, 2, 3)] double zoom,
		[Values (1f, 1.25f, 1.5f, 1.75f, 2f)] float displayScale)
	{
		CanvasTextureTiles tiles = new (image);
		using Cairo.ImageSurface noise = CreateNoise ();
		tiles.Update (noise, new RectangleI (PointI.Zero, image));

		Graphene.Rect canvas = ToRect (new RectangleI (0, 0, (int) (image.Width * zoom), (int) (image.Height * zoom)));
		Gsk.ScalingFilter filter = zoom >= 1 ? Gsk.ScalingFilter.Nearest : Gsk.ScalingFilter.Linear;
		Random random = new (3);

		// Also scrolled to where the two tiles meet.
		PointD tileEdge = new (60 - 512 * zoom, -41);
		foreach (PointD offset in (PointD[]) [.. offsets, tileEdge]) {
			void Draw (Gtk.Snapshot snapshot) => tiles.Append (snapshot, filter, canvas);
			byte[] full = Render (Draw, displayScale, offset, new RectangleI (PointI.Zero, view));

			for (int i = 0; i < 6; i++) {
				RectangleI strip = new (random.Next (0, 200), random.Next (0, 150), random.Next (5, 160), random.Next (3, 110));
				byte[] partial = Render (Draw, displayScale, offset, strip);
				Assert.That (LargestDifference (partial, full, strip), Is.LessThanOrEqualTo (8), $"strip {strip}, offset {offset}");
			}
		}
	}

	/// <summary>
	/// Renders what <paramref name="draw"/> appends as a display of the given scale would, over black
	/// and limited to <paramref name="strip"/> (in device pixels) the way GTK limits a partial repaint.
	/// </summary>
	private byte[] Render (Action<Gtk.Snapshot> draw, float displayScale, PointD offset, RectangleI strip)
	{
		Graphene.Rect viewport = ToRect (new RectangleI (PointI.Zero, view));
		Gtk.Snapshot snapshot = Gtk.Snapshot.New ();

		snapshot.PushClip (ToRect (strip));
		snapshot.AppendColor (new Cairo.Color (0, 0, 0).ToGdkRGBA (), viewport);
		snapshot.Save ();
		snapshot.Scale (displayScale, displayScale);
		snapshot.Translate (offset.ToGraphenePoint ());
		draw (snapshot);
		snapshot.Restore ();
		snapshot.Pop ();

		using Gdk.Texture texture = renderer!.RenderTexture (snapshot.ToNode ()!, viewport);
		using Cairo.ImageSurface surface = texture.ToSurface ();
		return surface.GetData ().ToArray ();
	}

	private static Cairo.ImageSurface CreateNoise ()
	{
		Cairo.ImageSurface surface = CairoExtensions.CreateImageSurface (Cairo.Format.Argb32, image.Width, image.Height);
		Random random = new (5);
		foreach (ref ColorBgra pixel in surface.GetPixelData ())
			pixel = random.Next (2) == 0 ? ColorBgra.FromBgra (15, 15, 15, 255) : ColorBgra.FromBgra (240, 240, 240, 255);
		surface.MarkDirty ();
		return surface;
	}

	private static Graphene.Rect ToRect (RectangleI bounds)
	{
		Graphene.Rect rect = Graphene.Rect.Alloc ();
		rect.Init (bounds.X, bounds.Y, bounds.Width, bounds.Height);
		return rect;
	}

	private static int Darkest (byte[] pixels, RectangleI strip)
	{
		int darkest = 255;
		ForEachPixel (strip, i => darkest = Math.Min (darkest, pixels[i]));
		return darkest;
	}

	private static int LargestDifference (byte[] a, byte[] b, RectangleI strip)
	{
		int largest = 0;
		ForEachPixel (strip, i => largest = Math.Max (largest, Math.Abs (a[i] - b[i])));
		return largest;
	}

	// Everything drawn here is grey, so the first channel of each pixel stands for all three.
	private static void ForEachPixel (RectangleI strip, Action<int> visit)
	{
		for (int y = strip.Y; y < strip.Y + strip.Height; y++)
			for (int x = strip.X; x < strip.X + strip.Width; x++)
				visit ((y * view.Width + x) * 4);
	}
}
