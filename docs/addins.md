# Add-ins

Add-ins serve three audiences: add-ins written for upstream Pinta load unchanged, new Impasto
add-ins use the same contract, and the basic features of PDN-style effect plugins are a
goal (see "Not available yet").

Packaging, discovery and installation are Mono.Addins': `.mpack` archives, a manifest, a
registry under `~/.config/Impasto/addins/`. Three separate concerns are easy to confuse, so
keep them apart:

| Layer | Owner | Notes |
|---|---|---|
| Packaging and discovery | Mono.Addins | One mechanism for every add-in. There is no second loader |
| Which API the binary was compiled against | manifest dependency | `AddinDependency ("Pinta", …)`; host assembly versions are deliberately ignored (`Impasto/AddinAssemblyResolver.cs`) |
| What a loaded add-in may reach | this document | Where the work is |

## The contract

One entry point: implement `IExtension`, mark it `[Mono.Addins.Extension]`, register from
`Initialize`, undo it in `Uninitialize`. `Pinta.Core` carries `[TypeExtensionPoint]` on seven
other types; only `IExtension` is wired, so an extension node for any of the others is never
read.

Manifest, minimally:

```csharp
[assembly: Mono.Addins.Addin ("MyAddin", "0.1", Category = "Effects")]
[assembly: Mono.Addins.AddinName ("My Add-in")]
[assembly: Mono.Addins.AddinDependency ("Pinta", PintaCore.PintaCompatVersion)]
```

`PintaCore.PintaCompatVersion` is what this fork offers add-ins; `PintaAddinCompatVersion` is
the oldest it accepts, and 3.0 is the GTK3 → GTK4 boundary below which nothing can work.

`ApplicationVersion` is Impasto's release number, not the add-in API: depending on it makes an
add-in incompatible with every host, and baking it into the add-in's own version ties the
add-in to one release. Give the add-in its own version string.

## Building an add-in

An add-in compiles against an Impasto source checkout. `samples/ImpastoAddin.targets` finds
that checkout and installs the build; copy it into the add-in's repository and import it:

```xml
<Import Project="ImpastoAddin.targets" />
<ItemGroup>
  <ImpastoProject Include="Pinta.Core;Pinta.Tools" />
</ItemGroup>
```

- **Finding Impasto.** `IMPASTO_SOURCE_ROOT` (environment variable or `-p:`) wins. Otherwise
  any folder beside the add-in project's folder that holds Impasto's sources qualifies, so the
  checkout's folder name does not matter. The highest `configure.ac` version wins, then a main
  git checkout over a linked worktree; a remaining tie is an error naming the candidates.
- **Installing.** `dotnet build -p:InstallAddin=true` copies the assembly and the project's `icons`
  directory to `Impasto/addins/addins/<AssemblyName>/` under the user's application data folder.

Working example: `samples/ImpastoSampleAddin`, which builds against its own checkout.

## Provenance decides placement

Where a contribution came from is decided in one place, `AddinMenu.IsApplicationDirectory`: the
application's assemblies sit beside the executable, an add-in's live under the registry. Every
surface that separates the two reads it, so the menus, the toolbox and the Add-in Manager cannot
disagree — and an add-in cannot claim to be part of the application by setting a flag.

### Menus

An add-in's effects and adjustments are grouped under an **Add-ins** container in the menu they
belong to, by the add-in's name, then by whatever category it asked for:

```
Effects ▸ Add-ins ▸ My Add-in ▸ Distort ▸ My Effect
```

The add-in does not opt in — placement is decided from the assembly a contribution was declared
in, so add-ins written for upstream Pinta land in the container too. `EffectMenuCategory` is a
qualifier under the add-in's name, not a location, and the default `"General"` is left off.

The container is created when the first contribution arrives and removed when the last one
leaves, so a menu no add-in touched shows nothing extra. It is a section, which pins it below
the menu's own items in every locale. Two levels below the container is the depth ceiling;
a deeper path is folded into the last label. `AddinMenu` owns all of this.

`AddinActions.AddMenuItem` / `RemoveMenuItem` add commands to the top-level Add-ins menu.

### Toolbox

An add-in's tools get their own section, below every built-in one and behind a divider
(`docs/toolbox-layout.md`). `Priority` only orders them within that section, and add-in tools
never collapse into a built-in's flyout stack. Each button's tooltip names the add-in that
supplied the tool, so several installed add-ins stay distinguishable.

### Add-in Manager

The Installed tab lists what the user installed first, then an **Included with Impasto** section
for the add-ins that ship with the application. Those are marked `Hidden`, which upstream used to
keep them out of the list entirely; they are shown here so the tab answers "what is installed",
and they carry `CantUninstall | CantDisable` so neither control appears for them.

The Gallery combines the two Pinta community repositories with Impasto's own repository. The
latter currently contains the packaged sample from `samples/ImpastoSampleAddin/repository`;
its source and distributable stay together so the listed add-in is directly inspectable.

## Icons

Ship icons the way the application does — `icons/hicolor/scalable/actions/<name>-symbolic.svg`
beside the assembly — and return `<name>-symbolic` from `Icon`. Each installed add-in's `icons`
directory is added to the theme's search path at startup.

An icon name that does not resolve draws a stand-in in the toolbox, not a broken-image glyph.
Effects already default to `Resources.Icons.EffectsDefault`.

## Not available yet

- **Keyboard bindings.** `KeyboardShortcutManager.ToolBindings` is a closed list, so an add-in
  tool's keys cannot be rebound by the user. Overrides are also keyed on the bare type name,
  which two add-ins can collide on.
- **Preferences.** Settings persist through `ISettingsService`, but there is no extension point
  in the Preferences dialog and setting keys are not namespaced per add-in.
- **File formats.** `ImageConverterManager.RegisterFormat` exists, but registration does not
  dedupe by extension and `UnregisterFormatByExtension` removes every format claiming that
  extension — including a built-in one. Both need fixing before add-in formats are safe.
- **PDN-style plugins.** Basic PDN effect plugins are meant to run, but there is
  no compatibility layer for their API yet.
