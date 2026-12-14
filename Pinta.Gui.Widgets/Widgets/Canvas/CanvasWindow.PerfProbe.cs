using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Pinta.Core;
using Pinta.Gui.Widgets;

namespace Pinta;

/// <summary>
/// Developer probe for canvas lag, driven by <c>scripts/perf-stroke.sh</c>. With
/// <c>IMPASTO_PERF_STROKE</c> set, the first opened document gets a synthetic brush stroke, one
/// point per frame, and the app prints per-frame timings to stderr and exits. With
/// <c>IMPASTO_PERF_EXPORT</c> also set, it times the autosave (.ora) export instead.
/// </summary>
/// <remarks>
/// Settings: <c>IMPASTO_PERF_TOOL</c> (tool type name, default PaintBrushTool),
/// <c>IMPASTO_PERF_ZOOM</c> (default 1), <c>IMPASTO_PERF_FRAMES</c> (stroke length, default 120).
/// </remarks>
public sealed partial class CanvasWindow
{
	private const string PERF_PREFIX = "[perf]";

	private static readonly bool perf_probe_enabled = Environment.GetEnvironmentVariable ("IMPASTO_PERF_STROKE") is not null;
	private static readonly List<double> perf_canvas_update_ms = [];
	private static bool perf_probe_started;

	/// <summary>Records one canvas texture update; a no-op unless the probe is running.</summary>
	internal static void RecordPerfCanvasUpdate (long startTimestamp)
	{
		if (perf_probe_enabled)
			perf_canvas_update_ms.Add (Stopwatch.GetElapsedTime (startTimestamp).TotalMilliseconds);
	}

	private void StartPerfProbe ()
	{
		if (!perf_probe_enabled || perf_probe_started)
			return;

		perf_probe_started = true;

		// Lets startup, the first layout and the zoom-to-window fit settle before measuring.
		GLib.Functions.TimeoutAdd (GLib.Constants.PRIORITY_DEFAULT, 4000, () => {
			if (Environment.GetEnvironmentVariable ("IMPASTO_PERF_EXPORT") is not null)
				RunPerfExport ();
			else
				RunPerfStroke ();
			return false;
		});
	}

	private void RunPerfExport ()
	{
		IImageExporter exporter = PintaCore.ImageFormats.GetFormatByExtension ("ora")!.Exporter!;
		string path = System.IO.Path.Combine (System.IO.Path.GetTempPath (), "impasto-perf-export.ora");
		List<double> export_ms = [];

		for (int i = 0; i < 2; i++) {
			long start = Stopwatch.GetTimestamp ();
			exporter.Export (document, Gio.FileHelper.NewForPath (path), (Gtk.Window) GetRoot ()!);
			export_ms.Add (Stopwatch.GetElapsedTime (start).TotalMilliseconds);
		}

		System.IO.File.Delete (path);
		PrintPerfHeader ();
		PrintPerfStats (".ora export", export_ms);
		Environment.Exit (0);
	}

	private void RunPerfStroke ()
	{
		int frames = int.Parse (Environment.GetEnvironmentVariable ("IMPASTO_PERF_FRAMES") ?? "120", CultureInfo.InvariantCulture);
		double zoom = double.Parse (Environment.GetEnvironmentVariable ("IMPASTO_PERF_ZOOM") ?? "1", CultureInfo.InvariantCulture);

		tools.SetCurrentTool (Environment.GetEnvironmentVariable ("IMPASTO_PERF_TOOL") ?? "PaintBrushTool");
		PintaCore.Actions.View.ZoomToWindowActivated = false;
		document.Workspace.Scale = zoom;

		List<double> frame_interval_ms = [];
		List<double> tool_move_ms = [];
		List<double> paint_ms = [];
		long paint_start = 0;
		long last_frame_time = 0;
		int frame = -1;

		Gdk.FrameClock clock = GetFrameClock ()!;
		clock.OnBeforePaint += (_, _) => paint_start = Stopwatch.GetTimestamp ();
		clock.OnAfterPaint += (_, _) => {
			if (frame >= 0)
				paint_ms.Add (Stopwatch.GetElapsedTime (paint_start).TotalMilliseconds);
		};
		perf_canvas_update_ms.Clear ();

		AddTickCallback ((_, frameClock) => {
			long frame_time = frameClock.GetFrameTime ();
			if (frame >= 0)
				frame_interval_ms.Add ((frame_time - last_frame_time) / 1000.0);
			last_frame_time = frame_time;
			frame++;

			PointD point = PerfStrokePoint (document.ImageSize, frame / (double) frames);
			ToolMouseEventArgs args = new () {
				State = Gdk.ModifierType.Button1Mask,
				MouseButton = MouseButton.Left,
				PointDouble = point,
				WindowPoint = point,
				RootPoint = point,
			};

			long start = Stopwatch.GetTimestamp ();
			if (frame == 0) {
				// A hover first, as a real pointer gives one before its press.
				tools.DoMouseMove (document, new ToolMouseEventArgs {
					MouseButton = MouseButton.None,
					PointDouble = point,
					WindowPoint = point,
					RootPoint = point,
				});
				tools.DoMouseDown (document, args);
			} else if (frame < frames) {
				tools.DoMouseMove (document, args);
			} else {
				tools.DoMouseUp (document, args);
				PrintPerfHeader ();
				PrintPerfStats ("frame interval", frame_interval_ms);
				PrintPerfStats ("tool mouse move", tool_move_ms);
				PrintPerfStats ("canvas update", perf_canvas_update_ms);
				PrintPerfStats ("layout+paint", paint_ms);
				Environment.Exit (0);
			}
			tool_move_ms.Add (Stopwatch.GetElapsedTime (start).TotalMilliseconds);
			return true;
		});
	}

	/// <summary>A gently curving diagonal across the middle of the image, like a hand-drawn line.</summary>
	private static PointD PerfStrokePoint (Size image, double progress)
		=> new (
			image.Width * (0.3 + 0.4 * progress),
			image.Height * (0.3 + 0.3 * progress + 0.05 * Math.Sin (progress * 6)));

	private void PrintPerfHeader ()
	{
		string renderer = GetNative ()?.GetRenderer ()?.GetType ().Name ?? "unknown";
		Console.Error.WriteLine ($"{PERF_PREFIX} image={document.ImageSize.Width}x{document.ImageSize.Height} zoom={document.Workspace.Scale:0.##} display-scale={GetNative ()?.GetSurface ()?.GetScale ():0.##} renderer={renderer}");
	}

	private static void PrintPerfStats (string name, List<double> ms)
	{
		if (ms.Count == 0) {
			Console.Error.WriteLine ($"{PERF_PREFIX} {name}: no samples");
			return;
		}

		List<double> sorted = [.. ms.Order ()];
		Console.Error.WriteLine (string.Create (CultureInfo.InvariantCulture,
			$"{PERF_PREFIX} {name,-16} n={sorted.Count,4} mean={sorted.Average (),7:F2} p50={sorted[sorted.Count / 2],7:F2} p95={sorted[(int) (sorted.Count * 0.95)],7:F2} max={sorted[^1],7:F2} ms"));
	}
}
