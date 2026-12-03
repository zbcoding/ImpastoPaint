using System.Collections.Immutable;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Pinta.Gui.Widgets;

namespace Pinta.Core.Tests;

/// <summary>
/// Layer folders are organizational: a named run of adjacent layers in the one flat stack. Every
/// rearrangement must keep each folder's layers adjacent — a folder split around a loose layer
/// would draw that layer inside the folder's run in z-order while the panel shows it outside —
/// and must not change how anything composites except through the folder's own visibility.
/// </summary>
[TestFixture]
internal sealed class LayerFolderTest : DocumentHarness
{
	[Test]
	public void DroppingALayerAmongAFoldersLayersPutsItInThatFolder ()
	{
		(UserLayer background, UserLayer loose, UserLayer lower, UserLayer upper, LayerFolder folder) = SceneWithFolder ();

		Rearrange (slots => LayerFolders.MoveLayerBesideLayer (slots, loose, upper, above: true));

		AssertStack ((background, null), (lower, folder), (upper, folder), (loose, folder));
	}

	[Test]
	public void UndoPutsTheLayerBackOutOfTheFolder ()
	{
		(UserLayer background, UserLayer loose, UserLayer lower, UserLayer upper, LayerFolder folder) = SceneWithFolder ();

		Rearrange (slots => LayerFolders.MoveLayerBesideLayer (slots, loose, upper, above: true));
		Document.History.Undo ();

		AssertStack ((background, null), (loose, null), (lower, folder), (upper, folder));
		Assert.That (Document.Layers.CurrentUserLayer, Is.SameAs (upper), "Rearranging must not change the current layer.");
	}

	// Taking a layer out from the middle of a folder must not leave it between the folder's other
	// layers, or the folder would be split in two.
	[Test]
	public void RemovingAMiddleLayerFromAFolderLiftsItAboveTheFolder ()
	{
		(UserLayer background, UserLayer loose, UserLayer lower, UserLayer upper, LayerFolder folder) = SceneWithFolder ();
		UserLayer top = Document.Layers.AddNewLayer (string.Empty); // joins the folder above `upper`

		Rearrange (slots => LayerFolders.RemoveFromFolder (slots, upper));

		AssertStack ((background, null), (loose, null), (lower, folder), (top, folder), (upper, null));
	}

	[Test]
	public void RemovingAFoldersOnlyLayerLeavesItWhereItIs ()
	{
		UserLayer background = Layer (0);
		UserLayer only = AddLayer ();
		UserLayer above = AddLayer ();
		LayerFolder folder = new ("Only");
		Rearrange (slots => LayerFolders.AddToNewFolder (slots, only, folder));

		Rearrange (slots => LayerFolders.RemoveFromFolder (slots, only));

		AssertStack ((background, null), (only, null), (above, null));
	}

	// Folders do not nest: a folder dropped on a layer of another folder goes beside that whole
	// folder, never in among its layers.
	[Test]
	public void AFolderDroppedOnAnotherFoldersLayerLandsBesideThatFolder ()
	{
		(UserLayer background, UserLayer loose, UserLayer lower, UserLayer upper, LayerFolder folder) = SceneWithFolder ();
		LayerFolder other = new ("Other");
		Rearrange (slots => LayerFolders.AddToNewFolder (slots, background, other));

		Rearrange (slots => LayerFolders.MoveFolderBesideLayer (slots, other, lower, above: false));

		AssertStack ((loose, null), (background, other), (lower, folder), (upper, folder));
	}

	[Test]
	public void ALayerDroppedOnAFolderRowGoesInOnTopOrSitsJustAbove ()
	{
		(UserLayer background, UserLayer loose, UserLayer lower, UserLayer upper, LayerFolder folder) = SceneWithFolder ();

		Rearrange (slots => LayerFolders.MoveLayerToFolder (slots, background, folder, intoFolder: true));
		AssertStack ((loose, null), (lower, folder), (upper, folder), (background, folder));

		Rearrange (slots => LayerFolders.MoveLayerToFolder (slots, background, folder, intoFolder: false));
		AssertStack ((loose, null), (lower, folder), (upper, folder), (background, null));
	}

	// Move Layer Up/Down at a folder's edge steps the layer out of (or into) the folder instead of
	// swapping it past a layer of another run.
	[Test]
	public void MovingUpAcrossFolderEdgesLeavesThenJoins ()
	{
		LayerFolder lowerFolder = new ("Lower");
		LayerFolder upperFolder = new ("Upper");
		UserLayer a = Layer (0);
		UserLayer b = AddLayer ();
		ImmutableArray<LayerSlot> slots = [new (a, lowerFolder), new (b, upperFolder)];

		ImmutableArray<LayerSlot> left = LayerFolders.CrossFolderEdge (slots, 0, 1)!.Value;
		Assert.That (left[0].Folder, Is.Null, "The top layer of a folder steps out of it first.");

		ImmutableArray<LayerSlot> joined = LayerFolders.CrossFolderEdge (left, 0, 1)!.Value;
		Assert.That (joined[0].Folder, Is.SameAs (upperFolder), "A loose layer below a folder steps into it.");

		Assert.That (LayerFolders.CrossFolderEdge (joined, 0, 1), Is.Null, "Within one folder the move is a plain swap.");
		Assert.That (LayerFolders.CrossFolderEdge (joined, 1, 1)!.Value[1].Folder, Is.Null, "The very top layer can still leave its folder.");
	}

	// The folder's eye hides its layers without touching their own visibility, so showing the
	// folder again brings back exactly the layers that were showing before.
	[Test]
	public void HidingAFolderHidesItsLayersAndKeepsTheirOwnVisibility ()
	{
		Fill (Layer (0).Surface, Blue);
		UserLayer red = AddLayer (Red);
		LayerFolder folder = new ("Red");
		Rearrange (slots => LayerFolders.AddToNewFolder (slots, red, folder));

		folder.Hidden = true;
		Assert.That (Flattened (), Is.EqualTo (Blue));
		Assert.That (red.Hidden, Is.False);

		folder.Hidden = false;
		Assert.That (Flattened (), Is.EqualTo (Red));
	}

	[Test]
	public void ANewLayerAddedAboveAFolderLayerJoinsTheFolder ()
	{
		(_, _, _, UserLayer upper, LayerFolder folder) = SceneWithFolder ();
		Document.Layers.SetCurrentUserLayer (upper);

		UserLayer added = Document.Layers.AddNewLayer (string.Empty);

		Assert.That (added.Folder, Is.SameAs (folder));
	}

	[Test]
	public void FoldersSurviveAnOpenRasterRoundTrip ()
	{
		(_, _, _, _, LayerFolder folder) = SceneWithFolder ();
		folder.Hidden = true;

		string directory = Directory.CreateTempSubdirectory ("impasto-folders").FullName;
		try {
			FormatDescriptor format = PintaCore.ImageFormats.GetFormatByExtension ("ora")!;
			string path = Path.Combine (directory, "folders.ora");
			format.Exporter!.Export (Document, Gio.FileHelper.NewForPath (path), PintaCore.Chrome.MainWindow);
			Document loaded = format.Importer!.Import (Gio.FileHelper.NewForPath (path));

			LayerFolder?[] folders = [.. loaded.Layers.UserLayers.Select (layer => layer.Folder)];
			Assert.That (folders[0], Is.Null);
			Assert.That (folders[1], Is.Null);
			Assert.That (folders[2], Is.Not.Null.And.SameAs (folders[3]), "Both layers come back in the one folder.");
			Assert.That (folders[2]!.Name, Is.EqualTo (folder.Name));
			Assert.That (folders[2]!.Hidden, Is.True);
		} finally {
			Directory.Delete (directory, recursive: true);
		}
	}

	// The Layers panel redraws its rows when a history step is added, so the folder must already
	// carry its new name (and visibility) by then, or the panel keeps showing the old one.
	[Test]
	public void AFolderChangeIsAppliedBeforeThePanelHearsOfIt ()
	{
		(_, _, _, _, LayerFolder folder) = SceneWithFolder ();
		LayersListViewItem folderRow = LayersListViewItem.NewFolderRow (Document, folder);
		LayerFolderProperties? seen = null;
		Document.History.HistoryItemAdded += (_, _) => seen = LayerFolderProperties.Of (folder);

		folderRow.RenameFolder ("Sky");
		Assert.That (seen, Is.EqualTo (new LayerFolderProperties ("Sky", false)));

		folderRow.HandleVisibilityToggled (false);
		Assert.That (seen, Is.EqualTo (new LayerFolderProperties ("Sky", true)));

		Document.History.Undo ();
		Assert.That (LayerFolderProperties.Of (folder), Is.EqualTo (new LayerFolderProperties ("Sky", false)));
	}

	// Names from any source — a file written elsewhere included — are capped, so a huge name
	// cannot blow up the panel rows or the saved stack. The cut counts characters the way the
	// name fields do and never leaves half of a two-unit character behind.
	[Test]
	public void LongLayerAndFolderNamesAreCutAtTheLimitWithoutSplittingACharacter ()
	{
		string tooLong = new string ('a', Pinta.Core.Layer.MaxNameLength - 1) + "😀😀";
		string expected = new string ('a', Pinta.Core.Layer.MaxNameLength - 1) + "😀";

		Layer (0).Name = tooLong;
		LayerFolder folder = new (tooLong);

		Assert.That (Layer (0).Name, Is.EqualTo (expected));
		Assert.That (folder.Name, Is.EqualTo (expected));
		Assert.That (Pinta.Core.Layer.ClampName ("short"), Is.EqualTo ("short"));
	}

	[Test]
	public void AFolderRowTakesLayersButNotItsOwnFolder ()
	{
		(_, UserLayer loose, UserLayer lower, _, LayerFolder folder) = SceneWithFolder ();
		LayersListViewItem folderRow = LayersListViewItem.NewFolderRow (Document, folder);

		Assert.That (WidgetFor (folderRow).CanAcceptDrop (LayersListViewItem.New (Document, loose)), Is.True,
			"A layer dropped on a folder's row goes into the folder.");
		Assert.That (WidgetFor (LayersListViewItem.New (Document, lower)).CanAcceptDrop (folderRow), Is.False,
			"A folder cannot be dropped among its own layers.");
		Assert.That (WidgetFor (LayersListViewItem.New (Document, loose)).CanAcceptDrop (folderRow), Is.True,
			"A folder can be dropped beside a loose layer.");
	}

	// Background, a loose layer, then a folder of two layers on top; `upper` is current.
	private (UserLayer Background, UserLayer Loose, UserLayer Lower, UserLayer Upper, LayerFolder Folder) SceneWithFolder ()
	{
		UserLayer background = Layer (0);
		UserLayer loose = AddLayer ();
		UserLayer lower = AddLayer ();
		UserLayer upper = AddLayer ();
		LayerFolder folder = new ("Folder");
		Rearrange (slots => LayerFolders.AddToNewFolder (slots, lower, folder));
		Rearrange (slots => LayerFolders.MoveLayerToFolder (slots, upper, folder, intoFolder: true));
		AssertStack ((background, null), (loose, null), (lower, folder), (upper, folder));
		return (background, loose, lower, upper, folder);
	}

	private void Rearrange (System.Func<ImmutableArray<LayerSlot>, ImmutableArray<LayerSlot>> rearrange)
		=> PintaCore.Actions.Layers.Rearrange (Document, Resources.StandardIcons.Folder, "Rearrange", slots => rearrange (slots));

	private void AssertStack (params (UserLayer Layer, LayerFolder? Folder)[] expected)
		=> Assert.That (
			Document.Layers.UserLayers.Select (layer => (layer, layer.Folder)),
			Is.EqualTo (expected),
			"Layers bottom to top, with their folders.");

	private ColorBgra Flattened ()
	{
		using Cairo.ImageSurface flat = Document.GetFlattenedImage ();
		return flat.GetColorBgra (new PointI (0, 0));
	}

	private static LayersListViewItemWidget WidgetFor (LayersListViewItem row)
	{
		LayersListViewItemWidget widget = LayersListViewItemWidget.New ();
		widget.SetItem (row);
		return widget;
	}
}
