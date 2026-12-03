using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Pinta.Core;

/// <summary>
/// A named, collapsible section of the layers panel holding a run of adjacent layers. Purely
/// organizational: its layers still blend one by one with whatever is below them; hiding the
/// folder hides all of them. Folders do not nest.
/// </summary>
public sealed class LayerFolder (string name)
{
	public string Name { get; set => field = Layer.ClampName (value); } = Layer.ClampName (name);
	public bool Hidden { get; set; }
}

/// <summary>One layer and the folder it sits in, as one step of a layer arrangement.</summary>
public readonly record struct LayerSlot (UserLayer Layer, LayerFolder? Folder);

/// <summary>
/// Rearrangements of the layer stack that keep each folder's layers adjacent. Arrangements run
/// bottom to top, like <see cref="DocumentLayers.UserLayers"/>; apply one with
/// <see cref="DocumentLayers.Rearrange"/>.
/// </summary>
public static class LayerFolders
{
	public static ImmutableArray<LayerSlot> Arrangement (IEnumerable<UserLayer> layers)
		=> [.. layers.Select (layer => new LayerSlot (layer, layer.Folder))];

	/// <summary>A folder name no folder in <paramref name="layers"/> uses yet.</summary>
	public static string NextFolderName (IEnumerable<UserLayer> layers)
	{
		HashSet<string> taken = [.. layers.Select (layer => layer.Folder?.Name).OfType<string> ()];
		for (int n = 1; ; ++n) {
			// Translators: {0} is a number that makes a new layer folder's name unique, e.g. "Folder 2".
			string name = Translations.GetString ("Folder {0}", n);
			if (!taken.Contains (name))
				return name;
		}
	}

	/// <summary>
	/// Moves <paramref name="layer"/> next to <paramref name="target"/>, into whatever folder
	/// <paramref name="target"/> is in (or out of any folder, when it is in none).
	/// </summary>
	public static ImmutableArray<LayerSlot> MoveLayerBesideLayer (IReadOnlyList<LayerSlot> slots, UserLayer layer, UserLayer target, bool above)
	{
		LayerFolder? targetFolder = FolderOf (slots, target);
		return MoveBlock (slots, s => s.Layer == layer, s => s.Layer == target, above, _ => targetFolder);
	}

	/// <summary>
	/// Moves <paramref name="layer"/> onto <paramref name="folder"/>'s row: into the folder as its
	/// top layer, or just above the folder and outside it.
	/// </summary>
	public static ImmutableArray<LayerSlot> MoveLayerToFolder (IReadOnlyList<LayerSlot> slots, UserLayer layer, LayerFolder folder, bool intoFolder)
		=> MoveBlock (slots, s => s.Layer == layer, s => s.Folder == folder, above: true, _ => intoFolder ? folder : null);

	/// <summary>
	/// Moves all of <paramref name="folder"/>'s layers, as one block, next to <paramref name="target"/>
	/// — or next to the whole folder <paramref name="target"/> is in, since folders do not nest.
	/// </summary>
	public static ImmutableArray<LayerSlot> MoveFolderBesideLayer (IReadOnlyList<LayerSlot> slots, LayerFolder folder, UserLayer target, bool above)
		=> FolderOf (slots, target) is { } targetFolder
			? MoveFolderBesideFolder (slots, folder, targetFolder, above)
			: MoveBlock (slots, s => s.Folder == folder, s => s.Layer == target, above, s => s.Folder);

	/// <summary>Moves all of <paramref name="folder"/>'s layers, as one block, next to <paramref name="target"/>'s.</summary>
	public static ImmutableArray<LayerSlot> MoveFolderBesideFolder (IReadOnlyList<LayerSlot> slots, LayerFolder folder, LayerFolder target, bool above)
		=> MoveBlock (slots, s => s.Folder == folder, s => s.Folder == target, above, s => s.Folder);

	/// <summary>Takes <paramref name="layer"/> out of its folder, placing it just above the folder.</summary>
	public static ImmutableArray<LayerSlot> RemoveFromFolder (IReadOnlyList<LayerSlot> slots, UserLayer layer)
		=> FolderOf (slots, layer) is { } folder
			? MoveBlock (slots, s => s.Layer == layer, s => s.Folder == folder, above: true, _ => null)
			: [.. slots];

	/// <summary>
	/// Puts <paramref name="layer"/> in the new <paramref name="folder"/>. A layer already in a
	/// folder leaves it first, so the new folder sits just above the old one.
	/// </summary>
	public static ImmutableArray<LayerSlot> AddToNewFolder (IReadOnlyList<LayerSlot> slots, UserLayer layer, LayerFolder folder)
		=> [.. RemoveFromFolder (slots, layer).Select (s => s.Layer == layer ? s with { Folder = folder } : s)];

	/// <summary>Dissolves <paramref name="folder"/>; its layers stay where they are.</summary>
	public static ImmutableArray<LayerSlot> RemoveFolder (IReadOnlyList<LayerSlot> slots, LayerFolder folder)
		=> [.. slots.Select (s => s.Folder == folder ? s with { Folder = null } : s)];

	/// <summary>
	/// Move Layer Up/Down at a folder's edge: the layer at <paramref name="index"/> leaves its folder,
	/// or joins the folder it is about to step into, instead of swapping places. Null when the step
	/// is a plain swap with a neighbour in the same folder (or both in none).
	/// </summary>
	public static ImmutableArray<LayerSlot>? CrossFolderEdge (IReadOnlyList<LayerSlot> slots, int index, int direction)
	{
		LayerFolder? folder = slots[index].Folder;
		int neighbour = index + direction;
		LayerFolder? neighbourFolder = neighbour >= 0 && neighbour < slots.Count ? slots[neighbour].Folder : null;
		if (folder == neighbourFolder)
			return null;

		// Leaving comes first: a layer between two folders steps out of its own, then into the next.
		LayerFolder? next = folder is null ? neighbourFolder : null;
		return [.. slots.Select ((s, i) => i == index ? s with { Folder = next } : s)];
	}

	private static LayerFolder? FolderOf (IReadOnlyList<LayerSlot> slots, UserLayer layer)
		=> slots.First (s => s.Layer == layer).Folder;

	// Lifts the moving slots out and reinserts them, refoldered, above or below the anchor slots.
	// With nothing left to anchor to (a folder's only layer dropped on that folder), the block stays
	// where it was and only its folder changes.
	private static ImmutableArray<LayerSlot> MoveBlock (
		IReadOnlyList<LayerSlot> slots,
		Func<LayerSlot, bool> isMoving,
		Func<LayerSlot, bool> isAnchor,
		bool above,
		Func<LayerSlot, LayerFolder?> refolder)
	{
		List<LayerSlot> moving = [.. slots.Where (isMoving).Select (s => s with { Folder = refolder (s) })];
		List<LayerSlot> rest = [.. slots.Where (s => !isMoving (s))];

		int insertAt;
		if (!rest.Exists (s => isAnchor (s)))
			insertAt = slots.ToList ().FindIndex (s => isMoving (s));
		else if (above)
			insertAt = rest.FindLastIndex (s => isAnchor (s)) + 1;
		else
			insertAt = rest.FindIndex (s => isAnchor (s));

		rest.InsertRange (insertAt, moving);
		return [.. rest];
	}
}
