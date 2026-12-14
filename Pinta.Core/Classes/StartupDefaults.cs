using System.Globalization;

namespace Pinta.Core;

/// <summary>
/// Process-wide defaults chosen at startup, before GTK or any add-in loads.
/// </summary>
public static class StartupDefaults
{
	/// <summary>
	/// The culture to use instead of <paramref name="current"/>, or null to keep it. A C/POSIX
	/// locale gives .NET the invariant culture, whose empty name makes Mono.Addins throw while
	/// localizing an add-in's strings (it takes the first two characters), so those add-ins fail
	/// to load. Such a locale names no language, and the UI is shown in English for it anyway.
	/// </summary>
	public static CultureInfo? FallbackCulture (CultureInfo current)
		=> current.Name.Length == 0 ? new CultureInfo ("en-US") : null;

	/// <summary>
	/// The GSK renderer to request, or null to leave GTK's choice. On Linux GTK's Vulkan renderer
	/// paints the canvas at half the frame rate of its GL renderer on some drivers (NVIDIA at a
	/// fractional display scale); a renderer the user set with GSK_RENDERER always wins.
	/// </summary>
	public static string? DefaultRenderer (bool isLinux, string? configuredRenderer)
		=> isLinux && configuredRenderer is null ? "gl" : null;
}
