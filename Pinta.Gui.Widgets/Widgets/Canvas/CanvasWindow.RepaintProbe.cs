using System;
using System.Globalization;
using System.IO;
using Pinta.Core;

namespace Pinta;

/// <summary>
/// Developer hook for <c>scripts/canvas-repaint/run.sh</c>, which paints with a simulated pointer
/// and looks for places where a partial repaint differs from a full one. With
/// <c>IMPASTO_REPAINT_PROBE</c> naming a folder, the first opened document gets the requested tool,
/// zoom and scroll position, and the app then takes commands as files in that folder.
/// </summary>
/// <remarks>
/// Settings: <c>IMPASTO_REPAINT_TOOL</c>, <c>IMPASTO_REPAINT_ZOOM</c> (0 fits the image to the window)
/// and <c>IMPASTO_REPAINT_SCROLL</c>. The app writes <c>ready</c> with the canvas viewport's bounds
/// and the display scale, deletes <c>full-repaint</c> once it has repainted the whole window, and exits on <c>quit</c>.
/// </remarks>
public sealed partial class CanvasWindow
{
	private static bool repaint_probe_started;

	private void StartRepaintProbe ()
	{
		if (repaint_probe_started || Environment.GetEnvironmentVariable ("IMPASTO_REPAINT_PROBE") is not { } folder)
			return;

		repaint_probe_started = true;

		// Each step waits for the layout the previous one caused.
		RunAfter (3000, () => {
			tools.SetCurrentTool (Environment.GetEnvironmentVariable ("IMPASTO_REPAINT_TOOL") ?? "EraserTool");
			((Gtk.Window) GetRoot ()!).Maximize ();
		});
		RunAfter (4000, () => {
			double zoom = RepaintProbeSetting ("IMPASTO_REPAINT_ZOOM", 1);
			PintaCore.Actions.View.ZoomToWindowActivated = zoom == 0;
			if (zoom > 0)
				document.Workspace.Scale = zoom;
		});
		RunAfter (5000, () => {
			double scroll = RepaintProbeSetting ("IMPASTO_REPAINT_SCROLL", 0);
			scrolled_window.Hadjustment!.Value = scroll;
			scrolled_window.Vadjustment!.Value = scroll;
		});
		RunAfter (6000, () => {
			scrolled_window.TranslateCoordinates ((Gtk.Widget) GetRoot ()!, PointD.Zero, out PointD corner);
			File.WriteAllText (Path.Combine (folder, "ready"), string.Create (CultureInfo.InvariantCulture,
				$"{corner.X} {corner.Y} {scrolled_window.GetWidth ()} {scrolled_window.GetHeight ()} {GetNative ()!.GetSurface ()!.GetScale ()}"));
			ListenForRepaintCommands (folder);
		});
	}

	private void ListenForRepaintCommands (string folder)
	{
		const int TICKS_TRANSLUCENT = 5;
		const int TICKS_TO_SETTLE = 10;

		string quit = Path.Combine (folder, "quit");
		string full_repaint = Path.Combine (folder, "full-repaint");
		Gtk.Widget content = ((Gtk.Window) GetRoot ()!).Child!;
		int ticks = 0;

		GLib.Functions.TimeoutAdd (GLib.Constants.PRIORITY_DEFAULT, 40, () => {
			if (File.Exists (quit))
				Environment.Exit (0);

			if (!File.Exists (full_repaint))
				return true;

			// Changing the opacity of everything and back is what makes GTK repaint all of it.
			ticks++;
			content.Opacity = ticks < TICKS_TRANSLUCENT ? 0.99 : 1;
			if (ticks == TICKS_TO_SETTLE) {
				ticks = 0;
				File.Delete (full_repaint);
			}

			return true;
		});
	}

	private static double RepaintProbeSetting (string name, double fallback)
		=> double.TryParse (Environment.GetEnvironmentVariable (name), CultureInfo.InvariantCulture, out double value) ? value : fallback;

	private static void RunAfter (uint milliseconds, Action action)
		=> GLib.Functions.TimeoutAdd (GLib.Constants.PRIORITY_DEFAULT, milliseconds, () => {
			action ();
			return false;
		});
}
