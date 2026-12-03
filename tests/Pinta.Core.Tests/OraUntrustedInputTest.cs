using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;
using NUnit.Framework;

namespace Pinta.Core.Tests;

/// <summary>
/// .ora files are shared between people, so opening one must not let its contents exhaust memory
/// or disk, reach outside the archive, feed a hostile image to an arbitrary decoder, or hand
/// out-of-range values to the renderer. Each test takes a file Impasto itself saved and tampers
/// with one part, the way a hand-crafted file would.
/// </summary>
[TestFixture]
internal sealed class OraUntrustedInputTest : DocumentHarness
{
	private string directory = null!;

	[SetUp]
	public void CreateDirectory ()
		=> directory = Directory.CreateTempSubdirectory ("impasto-ora-untrusted").FullName;

	[TearDown]
	public void DeleteDirectory ()
		=> Directory.Delete (directory, recursive: true);

	[Test]
	public void AStackWithAnEntityDeclarationIsRefused ()
	{
		string path = SavedAndTampered (("stack.xml", Encoding.UTF8.GetBytes (
			"""
			<?xml version="1.0"?>
			<!DOCTYPE image [<!ENTITY a "aaaaaaaaaa"><!ENTITY b "&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;">]>
			<image w="32" h="32"><stack><layer name="&b;" src="data/layer0.png" /></stack></image>
			""")));

		Assert.Throws<XmlException> (() => Open (path), "A DTD could expand entities without bound or reference outside files.");
	}

	[Test]
	public void AnImageTooLargeToHoldIsRefused ()
	{
		string path = SavedAndTampered (Stack (width: 100_000, height: 100_000, layerCount: 1));

		Assert.Throws<InvalidDataException> (() => Open (path));
	}

	[Test]
	public void MoreLayersThanFitInMemoryAreRefusedBeforeAllocating ()
	{
		// 30 layers of 10000x10000 would be 12 GB of surfaces from a file of a few KB.
		string path = SavedAndTampered (Stack (width: 10_000, height: 10_000, layerCount: 30));

		Assert.Throws<InvalidDataException> (() => Open (path));
	}

	[Test]
	public void ALayerImageThatIsNotAPngIsRefused ()
	{
		// Bytes another gdk-pixbuf loader would accept; only the PNG loader may see a layer.
		string path = SavedAndTampered (("data/layer0.png", Xpm));

		Assert.Throws<InvalidDataException> (() => Open (path));
	}

	[Test]
	public void APngDeclaringAHugeSizeIsRefusedBeforeDecoding ()
	{
		byte[] png = [
			0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, // signature
			0, 0, 0, 13, (byte) 'I', (byte) 'H', (byte) 'D', (byte) 'R',
			0, 0, 0x75, 0x30, 0, 0, 0x75, 0x30, // 30000 x 30000
			8, 6, 0, 0, 0, 0, 0, 0, 0,
		];
		string path = SavedAndTampered (("data/layer0.png", png));

		Assert.Throws<InvalidDataException> (() => Open (path));
	}

	[Test]
	public void OutOfRangeLayerValuesAreClampedNotTrusted ()
	{
		string path = SavedAndTampered (("stack.xml", Encoding.UTF8.GetBytes (
			"""<image w="32" h="32"><stack><layer name="a" opacity="NaN" x="-99999999999" src="data/layer0.png" /></stack></image>""")));

		Document loaded = Open (path);

		Assert.That (loaded.Layers[0].Opacity, Is.EqualTo (1.0));
	}

	[Test]
	public void EffectSettingsAreHeldToTheirDeclaredRange ()
	{
		LayerTransformData data = new ();

		EffectDataSerializer.ApplyText (data, new Dictionary<string, string> {
			[nameof (LayerTransformData.ScaleHorizontal)] = "1e300",
			[nameof (LayerTransformData.ScaleVertical)] = "NaN",
			[nameof (LayerTransformData.ShearHorizontal)] = "-500",
		});

		Assert.That (data.ScaleHorizontal, Is.EqualTo (16), "Clamped to the declared maximum.");
		Assert.That (data.ScaleVertical, Is.EqualTo (1), "NaN is dropped; the default stays.");
		Assert.That (data.ShearHorizontal, Is.EqualTo (-89), "Clamped to the declared minimum.");
	}

	[Test]
	public void AMaskImageThatIsNotAPngIsRefused ()
	{
		Layer (0).CreateMask ();
		string path = SavedAndTampered (("data/layer0-mask.png", Xpm));

		Assert.Throws<InvalidDataException> (() => Open (path), "Masks reach the image decoder the same way layers do.");
	}

	[Test]
	public void MoreEffectNodesThanFitInMemoryAreRefused ()
	{
		// Each node can hold a canvas-sized surface: 200 of them at 4000x4000 are 12 GB.
		Layer (0).Objects.Add (new LayerTransformNode (new LayerTransformData { FlipHorizontal = true }));
		string nodes = string.Concat (Enumerable.Repeat ("""<transform position="0" />""", 200));
		string path = SavedAndTampered (
			Stack (width: 4000, height: 4000, layerCount: 1),
			("data/impasto-effects.xml", Encoding.UTF8.GetBytes ($"""<impasto-effects version="1"><layer index="0">{nodes}</layer></impasto-effects>""")));

		Assert.Throws<InvalidDataException> (() => Open (path));
	}

	[Test]
	public void OutOfRangeShapeValuesAreClampedNotTrusted ()
	{
		AddObject (Layer (0), Box (new Cairo.Color (1, 0, 0, 1), new RectangleI (2, 2, 8, 8)), "box");
		string path = SavedAndEdited ("data/impasto-shapes.xml", root => {
			XmlElement shape = FirstElement (root, "shape");
			shape.SetAttribute ("width", "2000000000");
			shape.SetAttribute ("style", "7");
			shape.SetAttribute ("cap", "42");
			shape.SetAttribute ("object-blend", "77");
			FirstElement (shape, "arrow1").SetAttribute ("angle", "1e300");
		});

		ShapeObject loaded = Open (path).Layers.UserLayers[0].ShapeObjects.Single ();

		Assert.That (loaded.BrushWidth, Is.EqualTo (10_000), "A stroke this wide would rasterise for minutes.");
		Assert.That (loaded.FillStyle, Is.EqualTo (3), "Clamped to the last fill style.");
		Assert.That (loaded.LineCap, Is.EqualTo (Cairo.LineCap.Butt), "An undefined cap falls back to the default.");
		Assert.That (loaded.BlendMode, Is.EqualTo (BlendMode.Normal), "An undefined blend mode falls back to Normal.");
		Assert.That (loaded.Arrow1.AngleOffset, Is.EqualTo (360));
	}

	[Test]
	public void AHugeFontSizeIsCappedNotTrusted ()
	{
		AddObject (Layer (0), Text ("a", new PointI (1, 1)), "text");
		string path = SavedAndEdited ("data/impasto-text.xml", root => {
			XmlElement text = FirstElement (root, "text");
			text.SetAttribute ("font", "Sans 75000");
			text.SetAttribute ("fill", "9");
		});

		TextObject loaded = Open (path).Layers.UserLayers[0].TextObjects.Single ();

		Assert.That (loaded.Engine.Font.GetSize (), Is.EqualTo (PangoExtensions.UnitsFromPixels (2000)), "Laying out text this large would exhaust memory.");
		Assert.That (loaded.FillStyle, Is.EqualTo (3));
	}

	// An image another gdk-pixbuf loader would accept. The comment puts a 1x1 size where a PNG
	// header keeps it, so only the signature check can tell this is not a PNG.
	private static readonly byte[] Xpm = Encoding.Latin1.GetBytes (
		"/* XPM */\n/*    \0\0\0\u0001\0\0\0\u0001 padding */\nstatic char * x[] = {\"1 1 1 1\",\"a c #FF0000\",\"a\"};\n");

	private static (string Entry, byte[] Content) Stack (int width, int height, int layerCount)
	{
		string layers = string.Concat (Enumerable.Repeat ("""<layer src="data/layer0.png" />""", layerCount));
		return ("stack.xml", Encoding.UTF8.GetBytes ($"""<image w="{width}" h="{height}"><stack>{layers}</stack></image>"""));
	}

	private static XmlElement FirstElement (XmlElement parent, string name)
		=> parent.GetElementsByTagName (name).OfType<XmlElement> ().First ();

	// Saves the harness document as .ora, then overwrites the given entries.
	private string SavedAndTampered (params (string Entry, byte[] Content)[] replacements)
	{
		string path = Saved ();
		using ZipArchive archive = ZipFile.Open (path, ZipArchiveMode.Update);
		foreach ((string entry, byte[] content) in replacements)
			Replace (archive, entry, content);
		return path;
	}

	// Saves the harness document as .ora, then edits one of its XML entries in place.
	private string SavedAndEdited (string entry, Action<XmlElement> edit)
	{
		string path = Saved ();
		using ZipArchive archive = ZipFile.Open (path, ZipArchiveMode.Update);
		XmlDocument xml = new ();
		using (Stream stream = archive.GetEntry (entry)!.Open ())
			xml.Load (stream);
		edit (xml.DocumentElement!);
		Replace (archive, entry, Encoding.UTF8.GetBytes (xml.OuterXml));
		return path;
	}

	private string Saved ()
	{
		string path = Path.Combine (directory, "tampered.ora");
		Format.Exporter!.Export (Document, Gio.FileHelper.NewForPath (path), PintaCore.Chrome.MainWindow);
		return path;
	}

	private static void Replace (ZipArchive archive, string entry, byte[] content)
	{
		archive.GetEntry (entry)?.Delete ();
		using Stream stream = archive.CreateEntry (entry).Open ();
		stream.Write (content);
	}

	private static Document Open (string path)
		=> Format.Importer!.Import (Gio.FileHelper.NewForPath (path));

	private static FormatDescriptor Format
		=> PintaCore.ImageFormats.GetFormatByExtension ("ora")
			?? throw new AssertionException ("The OpenRaster format is unavailable.");
}
