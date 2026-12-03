using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Pinta.Core;

[GObject.Subclass<Gtk.DropDown>]
public sealed partial class ToolBarDropDownButton
{
	private bool show_label = false;

	private readonly Gtk.Box selected_box = Gtk.Box.New (Gtk.Orientation.Horizontal, 0);
	private readonly Gtk.Image dropdown_icon = Gtk.Image.New ();
	private readonly Gtk.Label dropdown_label = Gtk.Label.New (null);
	private readonly Gtk.DrawingArea dropdown_badge = Gtk.DrawingArea.New ();

	// We store the index of the previous selection to avoid having to iterate through all items on the list.
	private int previous_index = 0;
	private readonly Gtk.StringList string_list = Gtk.StringList.New (null);

	private readonly List<ToolBarItem> items = [];
	private readonly List<ToolBarItemWidget> toolbar_item_widgets = [];
	public ReadOnlyCollection<ToolBarItem> Items { get; private set; }

	[MemberNotNull (nameof (Items))]
	partial void Initialize ()
	{
		// We create the widgets inside the dropdown to avoid having to create yet another custom widget
		// for the selectedFactory. Also, we can reference them directly when updated, avoiding
		// .nextSibling hacks.
		dropdown_label.MarginStart = 4;
		dropdown_badge.MarginStart = 4;
		dropdown_badge.ContentWidth = (int) EditableObjectBadge.Width + 1;
		dropdown_badge.ContentHeight = (int) EditableObjectBadge.Height + 1;
		dropdown_badge.Valign = Gtk.Align.Center;
		dropdown_badge.Visible = false;
		dropdown_badge.SetDrawFunc ((_, context, _, _) => DrawBadge (context));
		selected_box.Append (dropdown_icon);
		selected_box.Append (dropdown_label);
		selected_box.Append (dropdown_badge);

		Items = new (items);

		SetModel (string_list);

		Gtk.SignalListItemFactory selectedFactory = Gtk.SignalListItemFactory.New ();
		selectedFactory.OnSetup += OnSetupSelectedItem;
		selectedFactory.OnBind += OnBindSelectedItem;
		SetFactory (selectedFactory);

		Gtk.SignalListItemFactory listFactory = Gtk.SignalListItemFactory.New ();
		listFactory.OnBind += OnBindListItem;
		SetListFactory (listFactory);
	}

	public static ToolBarDropDownButton New (bool showLabel = false)
	{
		ToolBarDropDownButton button = NewWithProperties ([]);
		button.show_label = showLabel;
		return button;
	}

	private void OnSetupSelectedItem (Gtk.SignalListItemFactory factory, Gtk.SignalListItemFactory.SetupSignalArgs args)
	{
		Gtk.ListItem item = (Gtk.ListItem) args.Object;
		item.SetChild (selected_box);
	}

	private void OnBindSelectedItem (Gtk.SignalListItemFactory sender, Gtk.SignalListItemFactory.BindSignalArgs args)
	{
		ToolBarItem toolbar_item = items[(int) Selected];

		dropdown_icon.SetFromIconName (toolbar_item.ImageId);
		if (show_label) { dropdown_label.SetText (toolbar_item.Text); }
		dropdown_badge.Visible = toolbar_item.BadgeLabel is not null;
		dropdown_badge.QueueDraw ();

		// SetSelectedIndex checks if the index changed, so we don't need to check here again. This check
		// is important because OnBindSelectedItem gets called both when the selected item changes and on
		// widget initialization/setup.
		SetSelectedIndex ((int) Selected);
	}

	private void DrawBadge (Cairo.Context g)
	{
		if (items.Count == 0 || items[previous_index].BadgeLabel is not string label)
			return;

		// The theme's text color, so the badge reads like the icon beside it in light and dark themes.
		dropdown_badge.GetStyleContext ().GetColor (out Gdk.RGBA color);
		EditableObjectBadge.Draw (g, new PointD (0.5, 0.5), color.ToCairoColor (), label);
	}

	private void OnBindListItem (Gtk.SignalListItemFactory sender, Gtk.SignalListItemFactory.BindSignalArgs args)
	{
		Gtk.ListItem item = (Gtk.ListItem) args.Object;

		ToolBarItemWidget toolbar_item = toolbar_item_widgets[(int) item.Position];
		item.SetChild (toolbar_item);
	}

	public ToolBarItem AddItem (string text, string imageId)
	{
		return AddItem (text, imageId, null, null);
	}

	public ToolBarItem AddItem (string text, string imageId, object? tag)
	{
		return AddItem (text, imageId, tag, null);
	}

	public ToolBarItem AddItem (string text, string imageId, object? tag, string? tooltip)
	{
		ToolBarItemWidget widget = ToolBarItemWidget.New (text, imageId);
		widget.TooltipText = string.IsNullOrEmpty (tooltip) ? text : $"{text}\n{tooltip}";
		toolbar_item_widgets.Add (widget);
		// We append an empty string because we only need the list's index.
		// Otherwise, we'd need to make ToolBarItem inherit from GObject, which is undesired.
		// Also, we'd need the indexes anyway to update the previous selection, so
		// storing anything else is not required.
		string_list.Append ("");

		ToolBarItem item = new (text, imageId, tag, tooltip);
		// This is done to ensure the first item has a checkmark if it was selected.
		if (items.Count == 0) { widget.SetCheckmarkVisible (true); }
		items.Add (item);

		return item;
	}

	public new ToolBarItem SelectedItem {
		get => items.Count == 0
			? throw new InvalidOperationException ("Attempted to get SelectedItem from a drop down with no items.")
			: items[previous_index];
		set { SetSelectedIndex (items.IndexOf (value)); }
	}

	public int SelectedIndex {
		get => items.Count == 0 ? -1 : previous_index;
		set { SetSelectedIndex (value); }
	}

	private void SetSelectedIndex (int index)
	{
		if (index < 0 || index >= items.Count) {
			return;
		}

		if (index != previous_index) {
			toolbar_item_widgets[previous_index].SetCheckmarkVisible (false);
			toolbar_item_widgets[index].SetCheckmarkVisible (true);

			// Recorded before Selected changes: GTK may rebind the selected item synchronously, and
			// that re-enters here; seeing the new index already current stops a second change event.
			previous_index = index;
			Selected = (uint) index;
			OnSelectedItemChanged ();
		}

		if (UseSelectedItemTooltip) {
			ToolBarItem item = items[index];
			TooltipText = string.IsNullOrEmpty (item.Tooltip) ? item.Text : $"{item.Text}\n{item.Tooltip}";
		}
	}

	/// <summary>
	/// Whether selecting an item overwrites the button's TooltipText with that item's text and
	/// tooltip. Set false to keep a custom tooltip, e.g. one describing every item at once.
	/// </summary>
	public bool UseSelectedItemTooltip { get; set; } = true;

	private void OnSelectedItemChanged ()
	{
		SelectedItemChanged?.Invoke (this, EventArgs.Empty);
	}

	public event EventHandler? SelectedItemChanged;
}

public sealed class ToolBarItem
{
	public ToolBarItem (string text, string imageId) : this (text, imageId, null, null) { }

	public ToolBarItem (string text, string imageId, object? tag) : this (text, imageId, tag, null) { }

	public ToolBarItem (string text, string imageId, object? tag, string? tooltip)
	{
		Text = text;
		ImageId = imageId;
		Tag = tag;
		Tooltip = tooltip;
	}

	public string ImageId { get; }
	public object? Tag { get; }
	public string Text { get; }
	public string? Tooltip { get; }

	/// <summary>
	/// An <see cref="EditableObjectBadge"/> label drawn beside the icon on the button, so a mode
	/// shows the same marker as the objects it creates.
	/// </summary>
	public string? BadgeLabel { get; set; }

	public T GetTagOrDefault<T> (T defaultValue)
		=> Tag is T value ? value : defaultValue;
}

[GObject.Subclass<Gtk.Box>]
internal sealed partial class ToolBarItemWidget
{
	private readonly Gtk.Image image = Gtk.Image.New ();
	private readonly Gtk.Label label = Gtk.Label.New (null);
	private readonly Gtk.Image selected_icon = Gtk.Image.NewFromIconName (Resources.StandardIcons.ObjectSelect);

	partial void Initialize ()
	{
		selected_icon.Visible = false;
		selected_icon.Hexpand = true;
		selected_icon.Halign = Gtk.Align.End;

		label.MarginStart = 4;

		Append (image);
		Append (label);
		Append (selected_icon);
	}

	public static ToolBarItemWidget New (string text, string imageId)
	{
		ToolBarItemWidget widget = NewWithProperties ([]);
		widget.image.IconName = imageId;
		widget.label.SetLabel (text);

		return widget;
	}

	public void SetCheckmarkVisible (bool visible)
	{
		selected_icon.Visible = visible;
	}
}
