using System.IO;
using System.IO.Compression;
using System.Linq;
using NUnit.Framework;

namespace Pinta.Core.Tests;

/// <summary>
/// Autosave captures a document on the main thread and writes the capture on a worker thread
/// while the user keeps painting, and Save writes through the same capture.
/// </summary>
[TestFixture]
internal sealed class OraSnapshotTest : DocumentHarness
{
	private string directory = null!;

	[SetUp]
	public void CreateDirectory ()
	{
		directory = Path.Combine (Path.GetTempPath (), Path.GetRandomFileName ());
		Directory.CreateDirectory (directory);
	}

	[TearDown]
	public void RemoveDirectory () => Directory.Delete (directory, recursive: true);

	/// <summary>
	/// The autosave writes while the user goes on painting, so it must hold the picture as it
	/// was when captured. A capture that still pointed at the live layers would save a mix of
	/// before and after, which on a worker thread can also be a torn read.
	/// </summary>
	[Test]
	public void ACaptureIsUnaffectedByLaterEdits ()
	{
		PaintRaster (Layer (0), s => Fill (s, Red), "Red");

		string path = Path.Combine (directory, "captured.ora");
		using (OraFormat.Snapshot snapshot = OraFormat.Capture (Document)) {
			PaintRaster (Layer (0), s => Fill (s, Blue), "Blue");

			using FileStream stream = File.Create (path);
			snapshot.Write (stream);
		}

		Document reloaded = OraImporter ().Import (Gio.FileHelper.NewForPath (path));

		Assert.That (reloaded.Layers.UserLayers[0].Surface.GetColorBgra (PointI.Zero), Is.EqualTo (Red));
	}

	/// <summary>
	/// OpenRaster readers identify the file by an uncompressed "mimetype" first entry. Splitting
	/// the export into capture and write rebuilt the archive, so its layout is pinned here.
	/// </summary>
	[Test]
	public void TheMimetypeEntryComesFirstAndUncompressed ()
	{
		string path = Path.Combine (directory, "layout.ora");
		OraExporter ().Export (Document, Gio.FileHelper.NewForPath (path), PintaCore.Chrome.MainWindow);

		using ZipArchive archive = ZipFile.OpenRead (path);
		ZipArchiveEntry first = archive.Entries[0];

		Assert.Multiple (() => {
			Assert.That (first.FullName, Is.EqualTo ("mimetype"));
			Assert.That (first.CompressedLength, Is.EqualTo (first.Length), "stored, not deflated");
			Assert.That (archive.Entries.Select (e => e.FullName),
				Does.Contain ("stack.xml").And.Contain ("mergedimage.png").And.Contain ("Thumbnails/thumbnail.png"));
		});
	}

	private static IImageExporter OraExporter ()
		=> PintaCore.ImageFormats.GetFormatByExtension ("ora")!.Exporter!;

	private static IImageImporter OraImporter ()
		=> PintaCore.ImageFormats.GetFormatByExtension ("ora")!.Importer!;
}
