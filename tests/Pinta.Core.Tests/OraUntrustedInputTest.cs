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
		string path = SavedAndTampered (("data/layer0.png", Encoding.ASCII.GetBytes ("/* XPM */\nstatic char * x[] = {\"1 1 1 1\",\"a c #FF0000\",\"a\"};\n")));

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

	private static (string Entry, byte[] Content) Stack (int width, int height, int layerCount)
	{
		string layers = string.Concat (Enumerable.Repeat ("""<layer src="data/layer0.png" />""", layerCount));
		return ("stack.xml", Encoding.UTF8.GetBytes ($"""<image w="{width}" h="{height}"><stack>{layers}</stack></image>"""));
	}

	// Saves the harness document as .ora, then overwrites one entry.
	private string SavedAndTampered ((string Entry, byte[] Content) replacement)
	{
		string path = Path.Combine (directory, "tampered.ora");
		Format.Exporter!.Export (Document, Gio.FileHelper.NewForPath (path), PintaCore.Chrome.MainWindow);

		using ZipArchive archive = ZipFile.Open (path, ZipArchiveMode.Update);
		archive.GetEntry (replacement.Entry)?.Delete ();
		using Stream stream = archive.CreateEntry (replacement.Entry).Open ();
		stream.Write (replacement.Content);
		return path;
	}

	private static Document Open (string path)
		=> Format.Importer!.Import (Gio.FileHelper.NewForPath (path));

	private static FormatDescriptor Format
		=> PintaCore.ImageFormats.GetFormatByExtension ("ora")
			?? throw new AssertionException ("The OpenRaster format is unavailable.");
}
