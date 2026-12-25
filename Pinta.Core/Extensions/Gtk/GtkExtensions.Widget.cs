//
// GtkExtensions.cs
//
// Author:
//       Jonathan Pobst <monkey@jpobst.com>
//
// Copyright (c) 2010 Jonathan Pobst
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.

using System;
using System.Linq;
using Pinta.Resources;

namespace Pinta.Core;

/// <summary>
/// Style classes from libadwaita.
/// https://gnome.pages.gitlab.gnome.org/libadwaita/doc/1-latest/style-classes.html
/// </summary>
public static class AdwaitaStyles
{
	public const string Body = "body";
	public const string Compact = "compact";
	public const string DestructiveAction = "destructive-action";
	public const string DimLabel = "dim-label";
	public const string Error = "error";
	public const string Flat = "flat";
	public const string Heading = "heading";
	public const string Inline = "inline";
	public const string Linked = "linked";
	public const string Osd = "osd";
	public const string Spacer = "spacer";
	public const string SuggestedAction = "suggested-action";
	public const string Title4 = "title-4";
	public const string Toolbar = "toolbar";
	public const string Warning = "warning";
};


partial class GtkExtensions
{
	public static Gtk.Box BoxHorizontal (ReadOnlySpan<Gtk.Widget> children)
		=> Box (BoxStyle.Horizontal, children);

	public static Gtk.Box BoxVertical (ReadOnlySpan<Gtk.Widget> children)
		=> Box (BoxStyle.Vertical, children);

	public static Gtk.Box Box (
		BoxStyle style,
		ReadOnlySpan<Gtk.Widget> children) // TODO: Add 'params' keyword when updated to C#13
	{
		Gtk.Box stack = Gtk.Box.New (style.Orientation, style.Spacing ?? 0);

		// --- Optional
		if (style.CssClass is not null) stack.AddCssClass (style.CssClass);

		stack.AppendMultiple (children);

		return stack;
	}

	public static void AppendMultiple (
		this Gtk.Box box,
		ReadOnlySpan<Gtk.Widget> children) // TODO: Add 'params' keyword when updated to C#13
	{
		foreach (var child in children)
			box.Append (child);
	}

	/// <summary>
	/// In GTK4, toolbars are just a Box with a different CSS style class.
	/// </summary>
	public static Gtk.Box CreateToolBar ()
	{
		Gtk.Box toolbar = Gtk.Box.New (Gtk.Orientation.Horizontal, spacing: 0);
		toolbar.AddCssClass (AdwaitaStyles.Toolbar);
		return toolbar;
	}

	/// <summary>
	/// Remove all child widgets from a box.
	/// </summary>
	public static void RemoveAll (this Gtk.Box box)
	{
		while (box.GetFirstChild () is Gtk.Widget child)
			box.Remove (child);
	}

	// Impasto: GTK buttons fire `clicked` on button release, and only if the release lands back
	// inside the button (gtkbutton.c gates it on gtk_widget_contains). A click whose pointer is
	// still moving then releases just outside — nothing happens. Activating on press makes the
	// click register, which suits the always-visible chrome users hit while the pointer is on its
	// way somewhere (toolbox, quick access toolbar, layer rows).
	//
	// Claims the click sequence, so the button's own release-time `clicked` never fires on top of
	// the press-time activation — and with it any coexisting primary-button gesture, e.g. a long
	// press. Keyboard activation (Enter/Space) still goes through `clicked`, untouched. Existing
	// `OnClicked` handlers can stay wired: with the sequence claimed they only ever run for
	// keyboard, where the press gesture never fires.
	public static void ActivateOnPress (this Gtk.Button button, Action activate)
		=> button.AddController (CreatePressGesture (button, () => {
			activate ();
			return true;
		}));

	// Like ActivateOnPress, but does not claim the click, so a coexisting primary-button gesture
	// keeps working — used for the toolbox stack buttons, whose long press opens the flyout.
	// Instead the button's release-time `clicked` is swallowed (the selection already happened on
	// press), and the radio toggle that `clicked` default-handles is re-lit, since the press-time
	// selection left the button active.
	public static void ActivateOnPressKeepingLongPress (this Gtk.ToggleButton button, Action activate)
	{
		bool activated_on_press = false;

		button.AddController (CreatePressGesture (button, () => {
			activated_on_press = true;
			activate ();
			return false;
		}));

		button.OnClicked += (_, _) => {
			if (!activated_on_press) {
				activate (); // Keyboard activation; the press gesture never ran.
				return;
			}

			activated_on_press = false;
			if (!button.Active)
				button.Active = true;
		};
	}

	private static Gtk.GestureClick CreatePressGesture (Gtk.Button button, Func<bool> on_press)
	{
		Gtk.GestureClick click = Gtk.GestureClick.New ();
		click.SetButton (Gdk.Constants.BUTTON_PRIMARY);
		click.OnPressed += (gesture, _) => {
			if (!button.GetSensitive ())
				return;

			if (on_press ())
				gesture.SetState (Gtk.EventSequenceState.Claimed);
		};
		return click;
	}

	private static readonly string shortcut_label = Translations.GetString ("Shortcut key");
	private static readonly string shortcuts_label = Translations.GetString ("Shortcut keys");

	// Impasto: lets a toolbar button's tooltip mention a related command's shortcut,
	// e.g. Paste mentioning the Paste Alternate shortcut and its (setting-dependent) destination.
	// The tooltip is rebuilt whenever the user rebinds shortcuts.
	public static Gtk.Button CreateToolBarItem (this Command action, bool force_icon_only = false, Command? alternate = null, string? alternate_description = null)
	{
		string label = action.ShortLabel ?? action.Label;

		Gtk.Button button = Gtk.Button.New ();
		button.ActionName = action.FullName;
		button.TooltipText = ToolBarItemTooltip (action, alternate, alternate_description);
		PintaCore.Shortcuts.ShortcutsChanged += (_, _) => button.TooltipText = ToolBarItemTooltip (action, alternate, alternate_description);

		// Press-time activation (keyboard still goes through the ActionName on `clicked`).
		button.ActivateOnPress (action.Activate);

		if (action.IsImportant && !force_icon_only) {
			Adw.ButtonContent buttonContent = Adw.ButtonContent.New ();
			buttonContent.IconName = action.IconName;
			buttonContent.Label = label;
			button.Child = buttonContent;
		} else {
			button.Label = label;
			button.IconName = action.IconName;
		}

		return button;
	}

	private static string ToolBarItemTooltip (Command action, Command? alternate, string? alternate_description)
	{
		string baseTooltip = action.Tooltip ?? action.Label;

		string fullTooltip = action.Shortcuts.Length switch {
			0 => baseTooltip,
			1 => $"{baseTooltip}\n{shortcut_label}: {ReadableAcceleratorLabel (action.Shortcuts[0])}",
			_ => $"{baseTooltip}\n{shortcuts_label}:\n" + string.Join ('\n', action.Shortcuts.Select (s => $"- {ReadableAcceleratorLabel (s)}")),
		};

		if (alternate_description is not null && alternate?.Shortcuts.Length > 0)
			fullTooltip += $"\n{alternate_description}: {ReadableAcceleratorLabel (alternate.Shortcuts[0])}";

		return fullTooltip;
	}

	public static Gtk.Button CreateDockToolBarItem (this Command action)
	{
		return action.CreateToolBarItem (force_icon_only: false);
	}

	public static Gtk.Separator CreateToolBarSeparator ()
	{
		Gtk.Separator sep = Gtk.Separator.New (Gtk.Orientation.Horizontal);
		sep.AddCssClass (AdwaitaStyles.Spacer);
		return sep;
	}

	public static Gtk.Button CreateToolBarButton (string iconName, string tooltip)
	{
		Gtk.Button button = Gtk.Button.NewFromIconName (iconName);
		button.TooltipText = tooltip;
		return button;
	}

	/// <summary>
	/// Reusable confirm (checkmark) button for polygon/lasso/shape tools.
	/// Finish the current operation, equivalent to pressing Enter.
	/// </summary>
	public static Gtk.Button CreateConfirmToolBarButton (string? tooltip = null)
	{
		string tip = tooltip ?? Translations.GetString ("Finish selection (Enter)");
		Gtk.Button button = CreateToolBarButton (Pinta.Resources.StandardIcons.ObjectSelect, tip);
		button.AddCssClass (AdwaitaStyles.Flat);
		return button;
	}

	/// <summary>
	/// Reusable undo/back button for polygon/lasso tools.
	/// Removes the last point, equivalent to Backspace.
	/// </summary>
	public static Gtk.Button CreateBackToolBarButton (string? tooltip = null)
	{
		string tip = tooltip ?? Translations.GetString ("Remove last point (Backspace)");
		Gtk.Button button = CreateToolBarButton (Pinta.Resources.StandardIcons.EditUndo, tip);
		button.AddCssClass (AdwaitaStyles.Flat);
		return button;
	}

	public static Gtk.SpinButton CreateToolBarSpinButton (
		double min,
		double max,
		double step,
		double init_value)
	{
		Gtk.SpinButton spin = Gtk.SpinButton.NewWithRange (min, max, step);
		spin.FocusOnClick = false;
		spin.Value = init_value;
		// After a spin button is edited, return focus to the canvas so that
		// tools can handle subsequent key events.
		spin.OnValueChanged += (o, e) => {
			if (!PintaCore.Workspace.HasOpenDocuments) return;
			PintaCore.Workspace.ActiveWorkspace.GrabFocusToCanvas ();
		};
		return spin;
	}

	/// <summary>
	/// Creates a Gtk.MenuButton with the popover configured to show regular nested
	/// menus rather than sliding menus.
	/// </summary>
	public static Gtk.MenuButton CreateMenuButton (Gio.MenuModel model, string iconName, string? tooltip = null)
	{
		Gtk.PopoverMenu popover = Gtk.PopoverMenu.NewFromModelFull (model, Gtk.PopoverMenuFlags.Nested);

		Gtk.MenuButton menu = Gtk.MenuButton.New ();
		menu.Popover = popover;
		menu.IconName = iconName;
		menu.TooltipText = tooltip;

		return menu;
	}

	public static Gtk.Scale CreateToolBarSlider (
		int min,
		int max,
		int step,
		int val)
	{
		Gtk.Scale slider = Gtk.Scale.NewWithRange (Gtk.Orientation.Horizontal, min, max, step);
		slider.WidthRequest = 150;
		slider.DrawValue = true;
		slider.ValuePos = Gtk.PositionType.Left;
		slider.SetValue (val);
		slider.SetCssClasses ([Styles.ToolBarScale]);
		return slider;
	}

	public static void Toggle (this Gtk.ToggleButton button)
	{
		button.Active = !button.Active;
	}


	/// <summary>
	/// Returns the Cancel / Ok button pair in the correct order for the current platform.
	/// This can be used with the Gtk.Dialog constructor.
	/// </summary>
	public static void AddCancelOkButtons (this Gtk.Dialog dialog)
	{
		Gtk.Widget ok_button;
		if (PintaCore.System.OperatingSystem == OS.Windows) {
			ok_button = dialog.AddButton (Translations.GetString ("_OK"), (int) Gtk.ResponseType.Ok);
			dialog.AddButton (Translations.GetString ("_Cancel"), (int) Gtk.ResponseType.Cancel);
		} else {
			dialog.AddButton (Translations.GetString ("_Cancel"), (int) Gtk.ResponseType.Cancel);
			ok_button = dialog.AddButton (Translations.GetString ("_OK"), (int) Gtk.ResponseType.Ok);
		}

		ok_button.AddCssClass (AdwaitaStyles.SuggestedAction);
	}

	/// <summary>
	/// Helper function to avoid repeated casts. The dialog's content area is always a Box.
	/// </summary>
	public static Gtk.Box GetContentAreaBox (this Gtk.Dialog dialog)
		=> (Gtk.Box) dialog.GetContentArea ();

	/// <summary>
	/// Set all four margins of the widget to the same value.
	/// </summary>
	/// <param name="w"></param>
	/// <param name="margin"></param>
	public static void SetAllMargins (this Gtk.Widget w, int margin)
	{
		w.MarginTop = w.MarginBottom = w.MarginStart = w.MarginEnd = margin;
	}

	/// <summary>
	/// For a combo box that has an entry, provides easy access to the child entry widget.
	/// </summary>
	public static Gtk.Entry GetEntry (this Gtk.ComboBox box)
	{
		if (!box.HasEntry)
			throw new InvalidOperationException ("Combobox does not have an entry");

		return (Gtk.Entry) box.Child!;
	}

	/// <summary>
	/// Helper function to return whether the text field of a Gtk.Entry has focus (i.e. is
	/// currently being edited). Gtk.Entry.HasFocus does not match this.
	/// </summary>
	public static bool IsEditingText (this Gtk.Entry entry)
	{
		Gtk.Widget? entryText = entry.GetFirstChild ();

		if (entryText is null) {
			Console.Error.WriteLine ("Failed to find child text widget for Gtk.Entry");
			return false;
		}

		return entryText.HasFocus;
	}

	/// <summary>
	/// Configures a spin button to immediately activate the default widget after pressing Enter,
	/// by configuring the editable text field.
	/// In GTK4, Gtk.SpinButton.SetActivateDefault() requires a second Enter to activate.
	/// </summary>
	public static void SetActivatesDefaultImmediate (
		this Gtk.SpinButton spin_button,
		bool activates)
	{
		Gtk.Editable? editable = spin_button.GetDelegate ();

		if (editable is null)
			return;

		// TODO-GTK4 (bindings, unsubmitted) - should be able to cast to a Gtk.Text from Gtk.Editable
		Gtk.Text text = (Gtk.Text) GObject.Internal.InstanceWrapper.WrapHandle<Gtk.Text> (editable.Handle.DangerousGetHandle (), ownedRef: false);
		text.SetActivatesDefault (activates);
	}

	/// <summary>
	/// Remove the widget if it is a child of the box.
	/// Calling Remove() produces warnings from GTK if the child isn't found.
	/// </summary>
	public static void RemoveIfChild (
		this Gtk.Box box,
		Gtk.Widget to_remove)
	{
		Gtk.Widget? child = box.GetFirstChild ();
		while (child != null) {

			if (child == to_remove) {
				box.Remove (child);
				return;
			}

			child = child.GetNextSibling ();
		}
	}

	/// Wrapper around TranslateCoordinates which uses PointD instead of separate x/y parameters.
	public static bool TranslateCoordinates (
		this Gtk.Widget src,
		Gtk.Widget dest,
		PointD src_pos,
		out PointD dest_pos)
	{
		bool result = src.TranslateCoordinates (
			dest,
			src_pos.X,
			src_pos.Y,
			out double x,
			out double y);

		dest_pos = new (x, y);

		return result;
	}

	/// <summary>
	/// Checks whether the mousePos (which is relative to topwidget) is within the area and returns its relative position to the area.
	/// </summary>
	/// <param name="widget">Drawing area where returns true if mouse inside.</param>
	/// <param name="topWidget">The top widget. This is what the mouse position is relative to.</param>
	/// <param name="mousePos">Position of the mouse relative to the top widget, usually obtained from Gtk.GestureClick</param>
	/// <param name="relPos">Position of the mouse relative to the drawing area.</param>
	/// <returns>Whether or not mouse position is within the drawing area.</returns>
	public static bool IsMouseInDrawingArea (this Gtk.Widget widget, Gtk.Widget topWidget, PointD mousePos, out PointD relPos)
	{
		widget.TranslateCoordinates (topWidget, 0, 0, out double x, out double y);
		relPos = new PointD ((mousePos.X - x), (mousePos.Y - y));
		if (relPos.X >= 0 && relPos.X <= widget.GetWidth () && relPos.Y >= 0 && relPos.Y <= widget.GetHeight ())
			return true;
		return false;
	}

	/// <summary>
	/// Helper method for scrolling to the selected item in a list view.
	/// When a new item is added, immediately scrolling to the end doesn't scroll far enough (likely
	/// because the widget's size hasn't updated). Performing the scroll after UI events have
	/// been processed works well.
	/// </summary>
	public static void ScrollToSelectedItem (this Gtk.ListView view, Gtk.SingleSelection selection)
	{
		GLib.Functions.IdleAdd (GLib.Constants.PRIORITY_LOW, (() => {
			view.ScrollTo (selection.Selected, Gtk.ListScrollFlags.None, null);
			return false;
		}));
	}

	/// <summary>
	/// Helper method for displaying a repeated tiling texture.
	/// </summary>
	/// <remarks>
	/// When GTK repaints a strip shorter than one tile, it draws each row of tiles separately. Unless a
	/// tile is a whole number of device pixels, the rows meet in a half-covered pixel, which leaves a
	/// thin line of whatever is underneath until that spot is repainted. Hence the snapping.
	/// </remarks>
	public static void AppendRepeatingTexture (this Gtk.Snapshot snapshot, Gdk.Texture texture, Graphene.Rect bounds)
	{
		snapshot.Save ();
		if (SupportsSnapshotSnap)
			snapshot.SetSnapRound ();

		snapshot.PushRepeat (bounds, childBounds: null);

		Graphene.Rect patternBounds = Graphene.Rect.Alloc ();
		patternBounds.Init (0, 0, texture.Width, texture.Height);
		snapshot.AppendTexture (texture, patternBounds);

		snapshot.Pop ();
		snapshot.Restore ();
	}
}

