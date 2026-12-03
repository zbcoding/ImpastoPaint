namespace Pinta.Core;

/// <summary>A folder's own settings, as one undoable state.</summary>
public readonly record struct LayerFolderProperties (string Name, bool Hidden)
{
	public static LayerFolderProperties Of (LayerFolder folder) => new (folder.Name, folder.Hidden);
}

/// <summary>Renames a layer folder or shows/hides it.</summary>
public sealed class LayerFolderPropertiesHistoryItem (
	string icon,
	string text,
	LayerFolder folder,
	LayerFolderProperties before,
	LayerFolderProperties after)
	: BaseHistoryItem (icon, text)
{
	public override void Undo () => Apply (before);

	public override void Redo () => Apply (after);

	private void Apply (LayerFolderProperties properties)
	{
		folder.Name = properties.Name;
		folder.Hidden = properties.Hidden;
		Document!.Workspace.Invalidate ();
	}
}
