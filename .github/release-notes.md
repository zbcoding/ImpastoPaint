### Flatpak users: reinstall under the new app ID

If you already changed the flatpark install after version 0.7.6, you don't need to do this again.

The Flatpak app ID changed from `com.github.zbcoding.Impasto` to `io.github.zbcoding.Impasto` at version 0.7.6. If you installed Impasto from flatpark, `flatpak update` will not move you to the new ID. Install it once:

```
flatpak install flatpark io.github.zbcoding.Impasto
```

Your settings, autosaves and recent files are copied over the first time the new version starts. After that you can remove the old one with

```
flatpak uninstall com.github.zbcoding.Impasto
```

https://flatpark.org/apps/io.github.zbcoding.Impasto/

### Which file to download

- **Windows**: `Impasto-win-x64.exe`
- **Windows ARM**: `Impasto-win-arm64.exe`
- **Mac**: `Impasto-osx-x64-unsigned.dmg`
- **Mac (ARM)**: `Impasto-osx-arm64-unsigned.dmg`

The Windows and macOS builds are unsigned and cause the OS to show the unsigned application notice. Click through the advanced settings so that you can run the application.

### Which Linux build to take

- **Flatpak** - carries its own GTK, runs anywhere flatpak does, Ubuntu 22.04 and 24.04 included. Use this one if unsure.
- **AppImage** - bundles GTK but is built against glibc 2.43, so it needs Ubuntu 26.04, Fedora 44, Arch or newer. It will not start on Ubuntu 24.04, Ubuntu 22.04, Fedora 43 or Debian 13.
- **Zip** - uses your distribution's GTK, which must be 4.18 or newer.

