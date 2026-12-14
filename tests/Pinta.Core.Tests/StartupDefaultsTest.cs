using System.Globalization;
using NUnit.Framework;

namespace Pinta.Core.Tests;

[TestFixture]
internal sealed class StartupDefaultsTest
{
	/// <summary>
	/// Under a C/POSIX locale, Mono.Addins cut the invariant culture's empty name to two
	/// characters and threw, so add-ins with translated names (Night Vision, Block Brush) failed
	/// to load behind an error dialog. The replacement must have a name that survives that cut.
	/// </summary>
	[Test]
	public void ACLocaleFallsBackToANamedCulture ()
	{
		CultureInfo? fallback = StartupDefaults.FallbackCulture (CultureInfo.InvariantCulture);

		Assert.That (fallback, Is.Not.Null);
		Assert.That (fallback!.Name, Has.Length.AtLeast (2));
	}

	/// <summary>A locale the user chose is theirs; only one that names no language is replaced.</summary>
	[TestCase ("en-US")]
	[TestCase ("de-DE")]
	[TestCase ("ja")]
	public void ANamedLocaleIsKept (string name)
		=> Assert.That (StartupDefaults.FallbackCulture (new CultureInfo (name)), Is.Null);

	/// <summary>
	/// GTK reads LANG for the categories the session leaves unset. A bare "en_US" matches no
	/// locale the C library has installed, so GTK warned and fell back to C.
	/// </summary>
	[TestCase ("en-US", "en_US.UTF-8")]
	[TestCase ("pt-BR", "pt_BR.UTF-8")]
	public void TheNativeLocaleNameCarriesACodeset (string culture, string expected)
		=> Assert.That (StartupDefaults.NativeLocaleName (new CultureInfo (culture)), Is.EqualTo (expected));

	/// <summary>
	/// GTK 4.24 renamed the GL renderer from "ngl" to "gl" and warns about the old name, so the
	/// default must be the current name.
	/// </summary>
	[Test]
	public void LinuxDefaultsToTheGlRenderer ()
		=> Assert.That (StartupDefaults.DefaultRenderer (isLinux: true, configuredRenderer: null), Is.EqualTo ("gl"));

	/// <summary>A renderer the user picked with GSK_RENDERER, e.g. to go back to Vulkan, must win.</summary>
	[TestCase ("vulkan")]
	[TestCase ("cairo")]
	public void ARendererTheUserSetIsLeftAlone (string configured)
		=> Assert.That (StartupDefaults.DefaultRenderer (isLinux: true, configured), Is.Null);

	/// <summary>The GL measurement was Linux-only; Windows and macOS keep GTK's own choice.</summary>
	[Test]
	public void OtherPlatformsKeepGtksChoice ()
		=> Assert.That (StartupDefaults.DefaultRenderer (isLinux: false, configuredRenderer: null), Is.Null);
}
