using System.Collections.Generic;

namespace Pinta.Core;

/// <summary>
/// Reorders the layer stack and reassigns layer folders in one step: dragging a layer or folder,
/// putting a layer in a folder or taking it out, dissolving a folder.
/// </summary>
public sealed class LayerArrangementHistoryItem (
	string icon,
	string text,
	IReadOnlyList<LayerSlot> before,
	IReadOnlyList<LayerSlot> after)
	: BaseHistoryItem (icon, text)
{
	public override void Undo () => Document!.Layers.Rearrange (before);

	public override void Redo () => Document!.Layers.Rearrange (after);
}
