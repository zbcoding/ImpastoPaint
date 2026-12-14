# Change Log

All notable changes to this project will be documented in this file.

Impasto is a fork of the [Pinta Project](https://github.com/PintaProject/Pinta).
Everything below the "Pinta Project history" heading, plus the "Inherited from Pinta"
entries, is upstream Pinta work; the Impasto sections cover changes made in this fork.

## Impasto - [Unreleased](https://github.com/zbcoding/ImpastoPaint/compare/v0.8.2...main)

Changes for the next release go here.

### Fixed

- GTK no longer warns "Locale not supported by C library" at startup and falls back to the
  C locale.

## Impasto - [0.8.2](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.8.2) - 2026-12-14

### Changed

- On Linux, Impasto uses GTK's GL renderer unless `GSK_RENDERER` names another, such as
  `GSK_RENDERER=vulkan` for GTK's own default. With the Vulkan renderer, brush strokes ran at
  half the frame rate on some drivers (NVIDIA with fractional display scaling).

### Fixed

- Autosave no longer freezes the app while it writes. It used to block for several seconds
  on large images, and a stroke started during the freeze came out broken. Now only copying
  the image blocks; encoding and writing happen in the background.
- Add-ins with translated names, such as Night Vision and Block Brush, load again when Impasto
  is started with a `C` or `POSIX` locale instead of failing with an error dialog.

## Impasto - [0.8.1](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.8.1) - 2026-12-07

### Added

- Add-in developers can import `samples/ImpastoAddin.targets` to build against an Impasto
  checkout in any folder beside the add-in, or the one `IMPASTO_SOURCE_ROOT` names, and
  install with `dotnet build -p:InstallAddin=true` on Windows, macOS and Linux.

### Changed

- Paste and Paste Into New Layer (Ctrl+Shift+V) put a region copied or cut in Impasto back
  where it came from, so cutting from one layer and pasting onto a new one keeps it in place.
  An ellipse or lasso selection keeps its shape when pasted. Images copied in other
  applications still paste at the top-left of the view.

## Impasto - [0.8.0](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.8.0) - 2026-12-03

### Added

- Layer folders: right-click a layer and choose **Add to New Folder** to start a collapsible
  section in the Layers panel. Drag layers onto the folder's row, or among its layers while it
  is expanded, to add them; drag the folder's row to move all of its layers at once. The
  folder's checkbox hides or shows everything in it, and right-clicking its row renames or
  removes it. Folders only group layers: each layer still blends on its own. Move Layer
  Up/Down steps a layer out of or into a folder at its edge. Folders are saved in `.ora` files
  and read from other applications' ORA layer groups.
- The Mode button on the shape and Text tool toolbars shows a **Ras.** or **Obj.** badge, the
  same marker editable objects carry, so the current mode reads at a glance.

### Changed

- The project save command is labelled **Save as Impasto project (.ora)...**.
- Layer, folder and object names are limited to 255 characters, in the name fields and when
  a file is opened.

### Security

- Opening an `.ora` file from someone else is safer. The reader refuses files that declare XML
  entities, layer or mask images that are not PNGs or are too large, canvases Impasto cannot
  hold, and more layers, masks and effects than fit in memory. Out-of-range values (opacity,
  sizes, positions, enum values, effect settings) load clamped or as their defaults instead of
  reaching the renderer.

### Fixed

- The app could crash with a stack overflow when the Layers panel opened a layer's rows of
  shapes, text or effects, for example right after the first object was added to a layer.
- Using the color wheel's brightness slider no longer reports an unhandled exception, and
  releasing it adds the color to the recent colors again.

## Impasto - [0.7.7](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.7.7) - 2026-11-26

### Fixed

- The app icon drew its painted "I" as a full square on KDE Plasma's taskbar and other
  Qt-rendered surfaces, which ignore SVG `clipPath`. The scalable icon now uses plain shapes.

## Impasto - [0.7.6](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.7.6) - 2026-11-25

### Fixed

- Ctrl+scroll zooms while a mouse button is held, so a selection, shape or stroke can be
  dragged out while zooming out to find its end point and back in to place it.
- The Windows build failed to start (`DllNotFoundException` for `libgtk-4-1.dll`) because the
  installer was missing `libz-1.dll`, which GStreamer needs since MSYS2 moved to zlib 1.4.

## Impasto - [0.7.5](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.7.5) - 2026-11-23

### Changed

- Painting with the pencil, eraser, recolor or gradient on a layer that has a mask or local
  effect nodes (Gaussian Blur, colour adjustments) redraws only around the stroke instead of
  the whole layer on every mouse move. The paint brush and clone stamp no longer rebuild the
  layer mid-stroke.
- Median, Sharpen, Outline Edge, Unfocus and Reduce Noise render about 2–4x faster.
- Layer effect nodes check for changed input faster, and Dents and Polar Inversion no longer
  allocate memory per pixel.
- Painting on large images keeps up with the cursor: the canvas re-uploads only the 512px
  tiles a change touches instead of the whole image. Needs GTK 4.24 or later; older GTK
  versions keep uploading the whole image.

### Fixed

- Global fill and magic wand could miss matching pixels on tall images because threads
  overwrote each other's bits.

## Impasto - [0.7.4](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.7.4) - 2026-11-23

### Changed

- The app id is now `io.github.zbcoding.Impasto` (was `com.github.zbcoding.Impasto`). The
  Flatpak copies settings, palettes, shortcuts, add-ins, autosaves and recent files over from
  the old id on first start. Native installs keep using `~/.config/Impasto` and need nothing.

## Impasto - [0.7.3](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.7.3) - 2026-11-22

### Added

- Settings > UI > "Check for updates on startup" turns off the startup check for a newer
  release, and the File menu item it adds.
- When the update check can't reach GitHub, for example offline or in a Flatpak sandbox
  without network access, the File menu shows "Check for Updates…", which opens the releases
  page.

## Impasto - [0.7.2](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.7.2) - 2026-11-16

### Added

- Repeat Last Effect (Ctrl+F) and Repeat Last Adjustment (Ctrl+Alt+F) apply the last effect or
  adjustment again with the same settings, without its dialog, to the current layer and
  selection. The Effects and Adjustments menus name it, for example "Repeat Gaussian Blur".

### Fixed

- Saving, undoing back past the save and making a new change, then undoing and redoing no
  longer marks the image as saved; closing it still asks to save.
- Autosave no longer skips an image after undoing and then making a new change, and an image
  that has been saved no longer offers a stale autosave for recovery after a crash.
- An effect or adjustment whose dialog is open while you switch tabs applies to the image it
  was opened for, with its undo step there too; its preview shows only on that image. Closing
  that image ends the preview. Opening a second effect while one dialog is open no longer shows
  an error, and editing the image while the dialog is open no longer breaks the preview.
- Moving an effect's slider on a layer that already has effects no longer previews the effect
  without them, and pressing OK right after a slider change no longer drops the effect.
- Reconfiguring an effect on a layer and pressing Cancel keeps its previous settings.
- Holding undo or redo on a layer with effects can no longer undo the same step twice.
- Layer Properties and Object Properties change only the layer or object they were opened on,
  even after picking another layer, reordering objects, or closing the image. Object Properties
  closes as Cancel when its object is removed or replaced instead of staying open with no effect.
- Quitting or closing all images after choosing Save in the prompt now finishes the quit or
  close instead of stopping after the first image.
- Save As can't flatten a different image than the one being saved, and closing or quitting
  again while a save prompt is open no longer asks twice or saves an image that was closed.
- Saving or switching tabs with a shape tool active no longer deletes the shapes on the image
  you switched to.
- Switching tools, saving, copying or opening an adjustment in the middle of a drag finishes
  the drag: brushes no longer keep painting on hover, a middle-button pan no longer gets stuck,
  and undo waits until the mouse button is released.
- Undo in the middle of a shape drag no longer moves a different shape.
- A click with no drag no longer empties the selection with the lasso, or stamps another tool's
  preview with the paintbrush or clone stamp. Committing text or moved pixels mid-drag no longer
  crashes or reorders their undo steps.
- Brightness/Contrast, Posterize, Curves and Auto Level effects on a layer render their current
  settings after being reconfigured, and their dialogs reopen showing those settings.
- The text alignment buttons can switch to any alignment.
- Saving a JPEG, AVIF or WebP asks for quality based on the image being saved, not the active one.
- Pasting while switching tabs during a slow clipboard read pastes into, and resizes, the right
  image.
- Ticking "Show grid" in the canvas grid dialog updates the View menu's Show Grid check.
- Importing settings that reset the canvas surround colour updates the colour button in
  Preferences.
- After a tool's right-click pin menu, grouped tool buttons open their flyout again.
- Picking a colour on the colour wheel's sliders adds it to the recent colours.

## Impasto - [0.7.1](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.7.1) - 2026-11-04

### Added

- Resizing moved pixels by a corner or edge grip now snaps the dragged corner or edge: to other
  layers' pictures, shapes and text with "Align to objects" on, and to the grid, ruler or canvas
  edges and centre with "Snap to grid/ruler/center" on. Dragging a corner onto the matching corner
  of a picture on another layer gives both the same size.

### Fixed

- With snapping on, a resize grip on content that isn't lined up with the grid can be grabbed
  again. The press used to snap away from the grip and move the content instead.
- Resizing moved pixels several times, especially squashing them small and stretching them back
  out, no longer leaves pixels outside the marching ants that still move with the selection.
- After mirroring moved pixels by dragging a grip past the opposite side, each corner grip shows
  the resize cursor for the corner it now sits on.

## Impasto - [0.7.0](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.7.0) - 2026-11-03

### Added

- Painting outside the selection twice in a row (paintbrush, pencil, eraser, recolor or paint
  bucket) makes the selection outline pop outward twice, showing where painting is limited to.
  It waits a couple of seconds before popping again.

## Impasto - [0.6.1](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.6.1) - 2026-10-29

### Fixed

- Erasing or painting on a display with fractional scaling (e.g. 155%) no longer flickers thin
  dark lines next to the brush, or occasionally leaves a sliver of the stroke undrawn until the
  canvas repaints. The canvas now redraws whole after each change rather than just the changed
  patch, which GTK's GPU renderers sampled slightly differently.

## Impasto - [0.6.0](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.6.0) - 2026-10-14

### Added

- Move Selected Pixels has a Mode dropdown: Move (the default), Skew and Perspective. Skew puts a
  grip on each edge; dragging one slides that edge along itself and slants the pixels. Perspective
  puts a grip on each corner; each moves on its own, for fitting a flat image onto an angled
  surface in a photo. Both grips have their own cursors, and holding Alt over one shows the
  rotate cursor, since an Alt-drag rotates. Each drag is one undo step.
  Adjusting the same selection again resamples from the pixels as they were before the first
  skew or perspective drag, so repeated adjustments do not blur them further.
- Move Selected Pixels has a 3D mode. Corners drag across the screen as in Perspective, and
  holding Shift while dragging one up or down pushes it away or pulls it closer. A ring of grips
  outside the edges turns and tilts the selection in 3D (Shift for 15° steps), and Alt+arrow
  keys turn it 5° at a time. A Field of view setting on the toolbar sets how strong the
  perspective is. Hovering a Skew, Perspective or 3D grip shows a hint naming its keys. The
  depth and turn keys can be rebound under Transform Tools.

### Fixed

- Rotate / Zoom Layer no longer leaves the layer untransformed for some combinations of offset
  and perspective values, where the perspective's vanishing line crossed the image's top-left
  corner.

### Changed

- The Layers panel Thumbnail Size slider goes bigger, and thumbnails shrink to fit the panel's
  width, so the largest settings fill the sidebar instead of running past its edge. When the
  layer name sits under its thumbnail, it lines up with the thumbnail's left edge.
- New app logo: the painted "I" sits on a white canvas tile, with a palette and brush in front.
  It keeps the old orange-to-blue colours, now laid on in brush strokes. Earlier logos are kept
  in `docs/logos/`.

## Impasto - [0.5.0](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.5.0) - 2026-09-30

### Added

- The eraser has an Opacity slider (1-100%). A stroke erases each pixel to at most that share
  however often it passes over it, so scrubbing does not build up; right-click strokes blend
  toward the secondary color by the same share.
- The Smooth eraser has a Feather slider (0-100%, shown only for that type). It sets how much of
  the brush radius fades out at the edge; 0 gives a hard edge and 100 is the old softness.
  The fade now ends at the cursor's circle, so the eraser no longer clears pixels outside it.
- Settings has a Keyboard tab, which replaces the Clipboard tab. It keeps the "Paste external
  images onto a new layer" option and has a button that opens Keyboard Shortcuts, which is still
  in the Help menu too.
- Open Recent shows a greyed "No recent items..." entry when there are no recent files, instead
  of an empty submenu.
- The Text tool's font dropdown has a search box. Typing filters the list to families whose name
  contains the text, so "mono" finds "DejaVu Sans Mono".
- Help ▸ Contents (F1) opens the new user guide at <https://impastopaint.com/docs/>, and Help ▸
  Impasto Website opens <https://impastopaint.com/>. Both used to open the GitHub repository.
- Moved objects line up with the other objects in the image. While you drag a shape, a text
  object, or a moved selection or pasted image, its edges and centre lines are pulled onto the
  edges and centre lines of every other visible shape, text object and image, and a pink guide
  shows what it lines up with. Text also lines up by its letters and its first line's baseline,
  not only by its padded box, so two sizes of text can share one baseline. It is on by default;
  View ▸ Align to objects, below the snap toggle, turns it off. It works whether or not
  grid/ruler/center snapping is on.
- When moving selected pixels that overlap shapes or text on the same layer, the rasterize
  prompt also offers "Move to New Layer". It lifts only the layer's pixels onto a new layer
  directly above, with the same blend mode and opacity, and leaves the shapes and text editable
  where they were. Layers with effects still have to be rasterized first.

- Dragging with a tool past the edge of a zoomed-in canvas now scrolls the view that way, faster
  the further past the edge the pointer goes, and the tool keeps working on the part of the image
  that scrolls into view. A band a few pixels inside the edge also counts, so a maximized window
  whose canvas touches the screen edge still scrolls. The pan tool and middle-button pan are
  unaffected.

- Photoshop documents (`.psd`) open with their layers, on every platform. Each layer keeps its
  name (including non-Latin names), position, opacity, fill opacity, visibility and blend mode,
  and its layer mask becomes an editable Impasto mask. Groups are flattened into their layers: a
  hidden group's layers come in hidden, and a group's opacity and mask are applied to each layer
  inside it. A file saved without layers opens as its merged image. Limits: 8-bit RGB and
  grayscale only (16/32-bit, CMYK, Lab, indexed and large-document `.psb` files are refused with
  a message); Photoshop blend modes Impasto lacks (Linear Burn, Vivid Light, Pin Light and the
  like) import as Normal; clipping masks, vector masks, adjustment and fill layers, layer
  effects and editable text come in as their stored pixels only. Photoshop files can be opened,
  not saved.

- Opening a file in a format Impasto can read but not write (Photoshop, PDN, and any read-only
  system format) now says so right away, and points to Save As, so edits aren't made expecting
  Save to write that file back. The check follows the format list, so a format stops warning
  as soon as Impasto can save it.

- A text or shape object's row in the Layers panel can be dragged onto another layer's row, its
  mask row, or between its object rows to move the object to that layer. It keeps its place on
  the canvas, and the move is a single undo step. Modifier rows stay on their own layer: the
  drag is refused there, so the pointer shows it can't drop instead of a move that does nothing.

### Changed

- A single Escape now deselects. It used to take two quick presses. Escape still finalizes any
  text or shape being edited first, and while the pointer is over the canvas the Text and Lasso
  tools still take the first press to finish typing or cancel the outline. Ctrl+Z restores a
  selection cleared by accident. Escape in a toolbar field, such as the brush width or font size,
  only returns focus to the canvas; it no longer finalizes the edit or deselects.
- The quick deselect appears in Keyboard Shortcuts as the rebindable "Deselect All (Quick)" row.
  The read-only "×2" reference row is gone, and the Deselect toolbar tooltip now shows whatever
  key it is bound to.
- In Keyboard Shortcuts, a binding waiting on "Press keys..." is set to None if you click another
  binding or OK instead of pressing a key. This is how to remove a shortcut, and it works for tool
  shortcuts too. Escape, switching tabs or typing in the search box cancels instead and keeps the
  old key.
- The glow around the canvas is now a shade of the canvas surround color, darker on light
  surrounds and lighter on dark ones, fading out to transparent, instead of a fixed grey border.
- Zooming with the pointer keeps an edge or corner of the image pinned only when the pointer is
  within 15% of it, then blends back to zooming at the pointer by 30%, so zooming near the middle
  follows the pointer instead of drifting toward an edge.

- License files are simpler. The Paint.NET license moved into `THIRD-PARTY-NOTICES.md`, which
  now opens with a short list of what each license file covers, and its separate "PDN Reference
  License" section is gone from Help > About. The Windows installer's license page now shows
  Impasto's own license and Pinta's, instead of only Pinta's original notice. The notices
  and the headers of the source files that descend from Paint.NET now say plainly
  that this code comes from Paint.NET's early MIT-licensed 3.x source release by way of Pinta,
  why Microsoft holds copyright on parts of it, and that Paint.NET is a trademark Impasto is
  not affiliated with.

- Ctrl+scroll and pinch zoom now keep the image's edges in view. An image edge that is on screen,
  on the same side of the visible image as the pointer, is never pushed off screen by zooming in,
  so zooming toward a corner keeps the whole corner visible without scrolling back to it. Once
  both edges on an axis are off screen, zoom stays anchored under the pointer. Zooming around the
  pointer also no longer drifts when the image is smaller than the window and centered in it.

### Fixed

- Images too large to hold in memory, such as 30000 x 30000, are refused instead of crashing. The
  limit is about 2 GB of pixels per layer (up to 23170 x 23170 for a square, or 30000 x 10000 for
  a wide image): New Image keeps OK disabled, Resize Image and Resize Canvas explain the limit, and
  opening such a Photoshop file reports it as too large.

- Resize Canvas opens with the current canvas size. It used to reopen with the width and height
  from the last resize, so a newly opened image showed the wrong numbers.

- With Maintain aspect ratio on, Resize Canvas and Resize Image round the linked width or height to
  the nearest pixel instead of dropping the fraction, so the result is closer to the original shape.

- Dropping a folder onto the window no longer tries to read it as an image and fails with a list
  of loader errors. Dropped folders are skipped and named in one message; every dropped file is
  still tried, whatever its extension. Dropping more than 10 files asks before opening them all.
  Opening a folder any other way says "Folders cannot be opened."
- An image dragged in from a web browser that fails to open no longer clears the save location
  of whichever image was already active.

- Saving to a format without layers (PNG, JPEG, ...) no longer writes a blank or faded image when
  the bottom layer is hidden or translucent. Flatten folded every layer into the bottom layer but
  left its hidden flag, opacity and blend mode on it, so they were applied a second time. The
  flattened layer is now visible, fully opaque and Normal blend, and undoing the flatten restores
  the old settings.
- Dragging a pasted image, or a selection already lifted by an earlier drag, no longer asks to
  rasterize the shapes or text it happens to cover. Those pixels float above the layer until the
  selection is finished, so there was nothing to bake.
- Ctrl+Shift+A was also a default shortcut for View > Normal Size, so Keyboard Shortcuts marked
  Deselect All as duplicated even after Reset to default. Normal Size keeps Ctrl+0.
- Keyboard Shortcuts row tooltips show the key as "Shift+Ctrl+A" rather than the raw
  "<Primary><Shift>A".
- The Text tool's Area mode now creates area text. Every new click used to flip the Point/Area
  menu back to Point and make point text.
- An empty area box can be moved and resized before you type into it.
- Changing Point/Area after clicking but before typing drops the blank text, so the next click
  starts fresh in the new mode.
- Switching point text to Area no longer makes a box that runs off the canvas. The box stops at
  the canvas's right edge and the text wraps inside it.
- Selecting a text object, for example by clicking its row in the Layers panel, no longer
  changes how it looks. It used to pick up the previous text's alignment and underline, so
  centred text could become left-aligned.
- The AppImage's bundled-library notice (`usr/share/doc/impasto/THIRD-PARTY.AppImage.md`) said
  its libraries came from Ubuntu 24.04, but the AppImage has been built on Ubuntu 26.04. The
  notice now names the release of whatever system builds the image.
- The Layers panel thumbnail of a layer holding shapes or text keeps the image's shape. A wide
  image used to show an extra transparent strip along the bottom of its thumbnail that the image
  itself does not have (a tall one was cropped instead).
- Toolbar button tooltips show the new key after a shortcut is changed in Keyboard Shortcuts,
  including the quick-deselect key on Deselect and the Paste Alternate key on Paste. They used
  to keep showing the key from when the window opened until restart.

- A paintbrush stroke now finishes drawn: the stroke is painted on a scratch layer and only moved
  onto the real layer when the button is released, and nothing asked the canvas to repaint that
  swap, so releasing without moving the pointer again left the last stretch of the stroke showing
  its scratch-layer version until something else forced a redraw.

- The dashed rectangle, grips and "Obj." badge around a text or shape object now go away when
  they no longer point at anything: after selecting the layer's own row or its mask row instead
  of the object's, and after hiding the layer or the object from the Layers panel.

- Layers > Import from File now reads every format the file picker offers it. It decoded files
  with the system image loader instead of Impasto's own readers, so OpenRaster and PDN files
  always failed, and AVIF failed wherever the system had no AVIF loader. A file that failed to
  import also left an empty, un-undoable layer behind; the layer is now only added once the
  file has been read.

- A stroke that paints the canvas while the pointer stays outside it is now undoable. The
  paintbrush, eraser, pencil, recolor tool and freeform shape all decided they had changed pixels
  from the pointer being inside the canvas, which is a different question: a wide brush dragged
  along an edge paints without the pointer ever arriving, and a drag fast enough to be sampled off
  one edge and then off the opposite one still paints everything it crossed. Those strokes
  committed pixels with no history entry and could be neither undone nor redone. Each tool now
  asks whether what it painted overlaps the canvas.

## Impasto - [0.4.0](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.4.0) - 2026-09-15

### Added

- **File > Save as Impasto project (.ora)...** saves the open image as an OpenRaster (`.ora`) file, the
  only format Impasto exports that keeps layers, masks, text, shapes and effect nodes editable.
  It was always available through the Save As dialog's type dropdown, but only to someone who
  already knew that `.ora` is what an Impasto project is. Because the command picks the format
  before the dialog opens, the dialog offers the project filter alone, the name comes pre-filled
  with `.ora` already appended, and the project format outranks whatever the name says - type
  `sketch.png` into it and the dialog comes back offering `sketch.ora` rather than writing
  flattened pixels. It also leaves the remembered export format for plain Save As alone.

- The Magic Wand's tolerance slider now retunes the selection you already have. Every point you
  clicked since the selection was last changed from elsewhere is re-flooded as you drag, so the
  marked area grows and shrinks under the pointer instead of needing another click per guess. A
  whole run of the slider is a single undo step, and a slider move after something else has taken
  over the selection - Select All, another tool, an undo - leaves that selection alone.

### Changed

- The readme leads with the work Impasto is for, and nine machine-translated readmes sit beside
  it - zh-CN, es, pt-BR, fr, de, it, ru, ja, ko - each marked as a machine translation and linked
  from a language list at the top. The privacy paragraph it used to carry moved to
  [docs/privacy-policy.md](docs/privacy-policy.md), which now names every connection the program
  makes on its own: the update check against the GitHub releases API on start, and the three
  add-in repository indexes the add-in gallery refreshes when it is opened.

### Fixed

- Saving under a name the Save dialog has to correct no longer sends you back to the folder you
  started in. Typing a name with no extension (or an unknown one) re-shows the dialog with the
  extension filled in, but a re-shown dialog re-sends the folder it was first configured with -
  the last directory used, or the document's own - throwing away wherever you had navigated to.
  It now reopens on the folder you chose, as do the retries after declining to flatten an image
  and after a failed write.

- The status bar's image size chip no longer spells out aspect ratios that do not reduce, such as
  `1601:1423`. A ratio is shown exactly when its terms are at most two digits (`4:3`, `16:9`);
  otherwise the closest two-digit ratio is shown as an approximation (`1601 × 1423` reads
  `≈9:8`), and a shape that no short ratio describes to within a tenth of a percent leaves the
  chip showing just the pixel dimensions.

- Dithering no longer leaves a seam along the right and bottom edge of every region it renders:
  the error diffused into the last column and row was dropped, because the bound checks treated
  the region's inclusive right and bottom edge as exclusive.

## Impasto - [0.3.1](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.3.1) - 2026-09-10

### Fixed

- Buttons in the always-visible chrome now activate on button press instead of button release, so
  a click whose pointer is still moving registers instead of silently doing nothing. This covers
  the toolbox's tool buttons (including the stacked tools' flyout entries and pinned buttons),
  the quick access toolbar's New/Open/Save/Undo/... buttons, the status bar's zoom buttons, the
  dock pads' minimize/maximize/float buttons, the colors window's swap/reset buttons, the tools'
  finish/back buttons (text tool, lasso), and the tool selector dropdown's entries. The long
  press that opens a stacked tool's flyout, and drag-to-reorder, keep working. Layer rows select
  on press for the same reason, before the row's drag-to-reorder can swallow the click.

- The floating Colors window no longer crashes the application before it opens. Its swap button
  read the palette service while the panel was still being constructed, before the service was
  handed over, so building the window threw and took the process down with it.

## Impasto - [0.3.0](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.3.0) - 2026-09-10

### Added

- The layers pad menu has a Thumbnail Size slider in its own section. It grows the layer
  thumbnails in both the sidebar and the floating layers window; large thumbnails push the layer
  names underneath them so they stay readable, and the lowest setting hides thumbnails entirely.
  The size is remembered between sessions.

### Fixed

- Dragging out a selection from the canvas's top-left corner now draws the rectangle you dragged
  instead of selecting the whole canvas. A hidden selection keeps its resize grips positioned
  where they last were, and a Deselect leaves them covering the entire canvas, so a press near
  the origin grabbed the invisible top-left grip and resized that full-canvas rectangle. Grips
  are only grabbable while the selection they belong to is visible now. Resizing a visible
  selection by a grip also replaces it properly, so dragging a corner inwards shrinks it rather
  than combining with the selection it started from.

- Clicking a layer in the layers pad now always makes it the current layer, so the next Cut acts
  on the layer you picked. A click whose press drifted a few pixels started a drag-and-drop
  instead, which cancelled the row's click and left the previous layer current; dropping back on
  the same row did nothing, so the gesture silently had no effect and a second click appeared to
  be needed.

- Cut and Copy no longer do nothing while a text edit is open with no text selected. The text tool
  claimed both commands for any open edit, and its own cut has nothing to do without selected
  characters, so the canvas selection was neither copied nor erased - no clipboard change, no
  history entry, no message. It now declines unless it has selected text, letting the canvas-level
  cut and copy run.

- Cut, Erase Selection and Fill Selection now act on a layer's mask while its mask row is the
  selected paint target, matching every paint tool. They read and wrote the layer's colour raster
  instead, so cutting while painting a mask destroyed pixels the user was not editing, left the
  mask untouched, and undid onto the wrong surface. Copy reads the mask on that path too, so
  Cut puts the mask region on the clipboard rather than the colour pixels it did not remove.

- Redoing a paste puts the pasted content back where it was pasted. The history entry recorded the
  pixels but not their position or an oversized image's dimensions, so undo followed by redo
  dropped the content at the canvas's top-left corner - away from its own selection outline - and
  clipped anything hanging past the canvas edge.

- The side dock now shrinks to its icon strip once every pad in it is minimized, and loses its
  resize handle while it is empty. It used to keep the width the pads had - a wide blank column
  the user could drag even wider with nothing in it.

## Impasto - [0.2.1](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.2.1) - 2026-09-05

### Fixed

- The Levels dialog no longer crashes when the selection reaches past the canvas, which Offset
  Selection and moving a selection off-canvas both produce. Its histogram measured the
  selection's bounds verbatim and read past the end of the layer; it now measures only the part
  of the region that lies on the layer.

- Align Object now lands the object flush against the region's right and bottom edges instead of
  two pixels short, and centers it on the object's true bounds. Aligning an object as wide or tall
  as the region, or running the effect with the selection dragged fully off the canvas, used to
  throw on the render thread - where the exception was swallowed, so the effect just did nothing.

- Feather now covers the last row of the region it is given: the bottom canvas edge fades exactly
  like the top one, and the image's final row is no longer left blank.

- Auto Crop measures one row and column further, so it no longer keeps a leftover line of
  background on the right and bottom edges. A fully blank image is now left alone rather than
  cropped to a single pixel.

- The smooth eraser can now erase the canvas's last column and row. Its pixel loops stopped one
  short of the brush box's far edge, and clipping the brush to the canvas is exactly what put that
  edge there, so a stripe along the right and bottom sides survived any amount of scrubbing.

- The magic wand and paint bucket no longer drop a region that sits in the last column or row of
  what they matched, which a global-mode match can easily produce.
- The "Tool buttons" popover hint tier now also silences the canvas's tool-handle tooltips -
  the shape control-point coordinates and text corner captions answered the hover directly
  and never asked the tier, so they survived a setting that promised no canvas hints. They
  go through the same gate as every other canvas surface now.
- The "Tool buttons" tier also silences the status-bar palette's swatch captions now. The
  colors dock's swatches were already gated, but the status bar answered the same hover
  through its own tooltip handler, so one set of swatches survived a setting that promised
  none on the palette swatches. The bar's action icons (wheel, float, swap, reset) are
  ordinary chrome buttons and keep their tooltips, as documented.

### Changed

- The popover hint preference's middle option is now "Tool buttons" and does what it says: hints
  appear on the toolbox's tool buttons and nowhere else - none on the canvas, none on the palette
  swatches. It was labeled "Essential" and behaved identically to "All", since the only gate in
  the code was on/off.

## Impasto - [0.2.0](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.2.0) - 2026-09-02

### Added

- The Line tool's toolbar now leads with a "Type" dropdown (Curve/Line) controlling how newly
  added points join their neighbors, replacing the removed Shape Type dropdown's Open/Closed
  toggle for this tool. `S` snaps the selected control point to Curve and `D` to Line, and the
  width control is labeled "Size". Both are rebindable and shown in the dropdown's tooltip. With
  no control point selected they do nothing and leave the key to the toolbox, so `S` still
  reaches the selection tools.

- Adding a control point now defaults to `A` across every shape tool, not just the Line tool.
  Space is consumed by whichever toolbar dropdown or spin button has focus, which made the
  binding unreachable right after touching the toolbar. Still rebindable, Space included.

- Linux releases now include `Impasto-x86_64.AppImage`, a single-file build that bundles the
  GTK 4 runtime and needs no system GTK. Built by `scripts/build-appimage.sh` on each tagged
  release alongside the existing Flatpak and distro zip. Impasto needs GTK 4.18 or newer, which
  no Ubuntu 24.04 package provides, so the image bundles 4.22 and is built on a host whose glibc
  is 2.43 - the version a system needs to run it. On anything older, use the Flatpak.

- The Line/Curve tool now has a "Close shape" toggle that connects the last point back to the
  first. Fill and Fill + Outline never drew that closing segment on an open chain, so a filled
  line/curve was painted against an outline that stayed open, and a two-point fill painted
  nothing at all. Fill-only mode sketches a dashed preview until the chain encloses area.

- Clicking a shape's control point, or starting a text edit, now selects that object's sub-row
  in the layers dock and scrolls it into view - the reverse of clicking a sub-row to edit the
  object it names.

### Changed

- Arrowheads are suspended while a line/curve shape is closed: a closed outline has no start or
  end point to hang them off. The arrow controls are hidden until the shape is reopened, and the
  arrow settings are kept for when it is.

- The arrow Size, Angle and Length spin buttons now carry a warning highlight on a value that is
  legal but almost never intended - an arrow smaller than the line width it sits on, or a
  negative angle or length.

- The text tool's corner grips are now canvas handles like the shape and selection grips: they
  show a tooltip on hover (including while typing, where the hover hint used to stay silent) and
  keep a constant size instead of growing with the zoom level.

- The text tool's tool box tooltip now describes re-editing, resizing, moving, rotating and
  finishing a text object, with the effective shortcut for each.

- The About dialog's license label no longer names Paint.NET directly, in line with the rest of
  the application.

- The shape tools' "Shape Type" dropdown for converting a shape in place (e.g. Line to Triangle,
  Rectangle to Ellipse) has been removed. Every shape has state a conversion has nowhere to map to
  or from another kind - arrows, triangle style, corner radius, partial-ellipse geometry, or, for
  Open vs Closed Line/Curve Series, simply which points the tool's own control-point-based drawing
  produces - so a conversion either silently dropped what made the shape distinct or produced a
  shape the source tool never draws on its own (e.g. an open line missing one side of what was a
  rectangle). Each shape is now reachable only through its own tool, as it already was for drawing
  a new one.

### Fixed

- Starting a Move Selected Pixels drag over live objects now offers to rasterize once. Two dialogs
  used to come up for one drag: one for whatever object sat under the cursor, then another for
  everything the selection reached.

- A newly drawn shape now takes the lowest object name its layer is not already using, so two
  sub-rows never read "Open Curve Shape 1". Numbering came from a counter that started over each
  session and never saw the shapes arriving already named - from a reopened file, a merged-down
  layer, a duplicated one - so drawing after any of those handed out a name the layer had.

- A layer's shapes no longer disappear when a shape tool is built after they were loaded. The
  shared live-engine list was emptied while still marked as holding that layer's shapes, so the
  tool never reloaded them and the next save wrote the empty list back over them.

- Toggling an arrowhead on the Line tool now actually shows its Size / Angle / Length options
  again, instead of silently failing (and spamming Gtk-CRITICAL warnings) whenever the toolbar
  had been rebuilt after activation.

- The "Obj." badge on a rotated text object now stays against the text box's lower-left corner
  and turns with it, instead of being placed from the box's axis-aligned bounds and drifting away
  from the corner it labels (about 30px at 45 degrees, further past a quarter turn).

- The text tool no longer crashes if a tool-switch shortcut is pressed while dragging a text
  object's border, a corner grip, or its rotate handle.

- Move Selection and Move Selected Pixels no longer go permanently unresponsive if a tool-switch
  shortcut is pressed mid-drag; the drag is now finished instead of left stuck.

- Move Selection and Move Selected Pixels no longer leave a real, invisible selection active after
  moving without one to begin with (the tools' "move the whole layer" fallback); that selection
  used to survive the drag and silently clip every later paint tool to wherever the drag ended.

- The shape tools (Ellipse, Rectangle, Rounded Line, Triangle, Line/Curve) no longer go
  permanently unresponsive if a tool-switch shortcut is pressed while drawing or moving a shape.

- Cutting or erasing part of a layer that has both a clipped effect or transform and an object
  reaching past that clip no longer commits some of that object's pixels without the effect
  applied; that case now falls back to baking the whole stack, the same as when the selection
  reaches the effect directly.

- Opening a corrupted or maliciously crafted `.pdn` file can no longer force a multi-gigabyte
  allocation or crash on a mismatched layer size; Impasto now rejects it with a clear error
  instead.

- Declining the "changing rows resets the palette" prompt (Resize Palette) no longer applies the
  dialog's palette size and recently-picked-colors count anyway; both used to be silently stepped
  to fit the row count the dialog was previewing (e.g. an 8-color recent list dropping to 6) even
  when that row change was then declined.

- Deleting or hiding the layer a shape's "Obj." badge and control-point handles belong to now
  clears them from the canvas immediately, instead of leaving them showing over whatever layer
  became current (or over nothing, once the layer was gone).

- Moving selected pixels (or pasting an image) onto other art on the same layer no longer erases
  that art wherever the moved or pasted content itself has any transparency. Finishing the move
  used to composite it with an unconditional replace, so a transparent pixel inside the moved
  content's own footprint punched a hole in whatever was already at the destination instead of
  leaving it showing through.

- Undoing or redoing a mask-targeted edit against a layer whose mask was since removed now fails
  with a clear error instead of silently corrupting the layer's colour pixels.

- Saving under a name whose extension isn't recognized (e.g. `photo.tar.gz`) now re-prompts for a
  valid extension instead of silently writing the selected format's bytes under the unrecognized
  name.

- Autosaving no longer waits indefinitely behind one very long continuous brush stroke; a document
  is now autosaved after 5 minutes even if a mouse button is still held.

- The layers dock now recovers automatically if adding a layer's row unexpectedly fails, instead
  of drifting out of sync with the document for the rest of the session.

- An add-in installed during the current session now shows its own tool and effect icons
  immediately, instead of falling back to the default icon until Impasto is restarted.

- Clicking the status bar's quick-color swatch twice in a row while its color picker is already
  open no longer races two color picks against each other.

- Fixed several memory leaks: an editable object's scratch surface when baking objects into a
  layer's raster, an object's own faded or blended scratch surface on every redraw, and an undo
  snapshot's "before" surface after most drawing, painting-object, or text-edit strokes.

- The Gradient tool no longer crashes when a colour or the gradient type changes after a gradient
  drawn inside a selection: finishing the drag handed the tool's copy of the pre-gradient pixels
  to the undo history, which disposes it, while the tool kept reading it to re-render.

- Snapping a control point's tension with `S` or `D` outside a drag is now undoable, and clicking
  on the reshaped curve lands where the curve is drawn rather than where it used to be.

- The Resize Palette dialog's confirmation prompt no longer had its answer inverted: Cancel no
  longer wipes an edited palette back to defaults, and Reset no longer silently keeps the edited
  palette instead of resetting it.

## Impasto - [0.1.1](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.1.1) - 2026-08-28

### Fixed

- Saving with a file name that has no extension no longer silently redirects the write to a
  different file (which could land on a portal staging file instead of a real name, e.g. under
  Flatpak). Impasto now re-shows the Save As dialog with the selected format's extension already
  filled in, instead of rebuilding the target file after the dialog has already returned one -
  rebuilding it broke desktop portals, the same issue Pinta fixed upstream in bug 1958670.
- A dotfile-style name such as `.bashrc` in the Save field no longer saves without an extension.
  The name counted as its own extension, so the format's extension was never appended and the
  file was written hidden.

## Impasto - [0.1.0](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.1.0) - 2026-08-27

### Added

- The Resize Palette dialog now sets the number of palette rows (2 or 3, default 2), and each
  field has a button that restores its default. Changing the row count reloads the default
  palette, so an edited palette asks for confirmation first.

- The Add-in Manager Gallery now includes an Impasto repository with a packaged, source-visible
  sample add-in that demonstrates one effect and one custom tool.

- Open documents are now autosaved to `~/.config/Impasto/autosave` every minute (configurable via
  the `autosave-enabled` and `autosave-interval` settings). Autosaves are cleared on a normal
  quit, so on the next launch after a crash Impasto offers to reopen the work it saved.
  Each autosave is checked before being offered, and one that the crash left incomplete is
  reported rather than opened. Each open document keeps a single autosave file that is
  overwritten in place, and at most ten unrecovered autosaves are kept.
  Autosaving waits for a gap in the user's work: it never begins while a mouse button is
  held, and only runs once the interface has nothing else to do. A document that is slow to
  export is then autosaved less often - up to every five minutes - rather than stalling the
  interface every interval or being skipped for its size.
  Based on Pinta PR #2189 by: colin-i
- The floating Colors window now has a single-pixel image-sampling eyedropper, keeps recent and
  quick colors on one row when its width permits, and supports changing a quick color with Ctrl-click or middle-click.
- The floating Colors window's Code box accepts any CSS color notation: hex with or without the
  leading hash, `rgb()`, `hsl()`, `hwb()`, `oklch()`, named colors, `transparent`, and
  `currentColor`. Commas are optional wherever CSS allows them, so `rgb(255, 87, 51)` and
  `rgb(255 87 51)` both work. The box keeps writing back in whichever notation was last typed,
  so a color entered as `oklch(45% 0.1 3)` is still shown as OKLCH after the wheel or sliders
  change it. Typing an empty function such as `oklch()` switches the box to that notation
  without having to write out a color.
- The primary and secondary color swatches in the floating Colors window are larger, matching the
  width of the swap and eyedropper buttons beneath them.
- The hue/saturation wheel is now drawn over a circular checkerboard, and a second checkbox beside
  the brightness one previews the selection's opacity against it. The primary and secondary
  swatches use the same checkerboard and follow the same checkbox.
- Palette > Set Number of Colors now also sets the number of recently picked colors, so both
  counts can be changed without opening Settings.
- Clicking the primary or secondary swatch in the status bar now opens the floating Colors
  window, with that swatch selected, instead of the modal Choose Colors dialog. The status bar
  keeps showing its colors while the window is open.
- Settings now allows 0–24 recently picked colors in increments matching the palette's row count;
  zero hides the section, with defaults of eight colors for two rows and twelve for three rows.
- Layers can now be made exclusively visible from their context menu. Ctrl+1 through Ctrl+5
  solo the bottom five layers; repeating the action shows all layers again. These shortcuts
  can be changed in Keyboard Shortcuts.
- Editable layer effects are now saved. An `.ora` file written by Impasto keeps each layer's
  effect nodes - their settings, strength, blend mode, name, position in the layer and the
  selection they were applied to - so reopening the file leaves every effect still editable.
  Other applications still see the flattened image. An effect from an add-in cannot be restored
  this way, so saving warns and lists what will become part of the layer's pixels instead, and an
  effect this build does not have is kept inert with its settings rather than failing the open.
- The Text Tool's Justify button is now disabled in Point mode, where justification has no
  effect because point text has no fixed width to fill.

- Settings > UI can now hide the tool box and pick tools from a dropdown instead: the tool chip
  above the canvas keeps its size but becomes a menu of every tool, marked with a triangle. The
  menu is the toolbox laid out sideways — the same groups in the same order, divided by the same
  rules, each under a small heading, two tools per row — with each tool's icon, name and shortcut
  key. It is as tall as its groups need and no taller, scrolling only on a short screen or with
  many add-in tools installed. Turning the setting on hides the column of tool
  buttons and turning it off brings it back; View > Tool Box can still show both at once.

- Adjustments and effects can now be applied as editable nodes on a layer rather than being burned
  into its pixels. A node keeps the settings it was run with, a strength, a blend mode, a name and
  the selection it covered, and it can be reordered, re-edited, hidden or removed at any time. Each
  node's render is cached, so re-editing one only recomputes the nodes above it, and a long render
  shows a busy cursor. Nodes appear in the Layers dock marked `Fx`. An operation that has to work
  on flat pixels - merging, flattening, a Layer menu transform, a canvas resize - asks first, then
  bakes only the nodes it must.
- Layers can now carry an editable transform node, so a layer can be moved, scaled or rotated
  without resampling its pixels until something forces the bake.
- Layers can now carry an editable mask. The mask is painted like any other surface, shows its own
  border on the canvas, and is saved and restored with the document.
- Shapes and text objects now appear as their own rows beneath their layer in the Layers dock,
  so a layer's contents can be selected and reordered from the same place as the layers.
- Levels and Curves keep their settings across a save and reload, and an effect can declare
  whether its nodes survive that round trip; the claim is checked before it is trusted.
- Tool input now snaps to the canvas grid or to the units the rulers are drawn in, whichever is
  shown, including the axonometric lattice and the tick spacing the rulers actually chose at the
  current zoom. Canvas edges and centre lines act as a fallback when no grid or ruler is visible,
  and the guide a point is being held against is drawn while the drag lasts. A dragged shape, a
  moved text object and a moved selection all snap by their whole bounding box rather than by the
  corner under the pointer. Snapping toggles with Ctrl+Alt+G.
- The canvas grid lines can now be given any color and opacity, chosen with Impasto's own color
  picker.
- A shape can now be rotated by alt-dragging one of its control points; the pointer changes to a
  rotate cursor and the angle is shown while dragging.
- Add-ins now get a place of their own throughout the interface: their menu items live under an
  Add-ins container, their tools sit in a separate toolbox section whose tooltips name the add-in
  the tool came from, and an add-in can ship its own icons. Add-in compatibility is versioned
  separately from Impasto's own release number, so an add-in built against one release keeps
  working, and a faulty add-in is contained instead of taking the application down with it.
- Entry fields in a flyout now explain themselves in a caption popover.
- An image or canvas resize large enough to slow the machine down now asks for confirmation first,
  showing the resulting dimensions and the memory estimate.
- The zoom and move-selection cursors are now drawn at 2x for high-density displays.
- New shapes and text objects now default to Raster mode (fuses to layer), and Raster is listed
  before Object (editable later) in both mode dropdowns.
- On a shape's edge, left click now drags the whole shape and right click adds a control point
  (previously the reverse), matching the grab-cursor hint already shown there. Right click on an
  existing control point still drags the whole shape, since there is no point to insert on top of
  one already there.
- The Recolor tool's reverse direction (right click) is now also bound to a user-configurable
  click gesture (default Alt+Click), so a trackpad or stylus without an easy second button can
  still reach both directions. The stroke's direction is fixed at mouse-down, so releasing the
  gesture mid-drag cannot flip it halfway.

### Fixed

- Undoing the bake that a flip, rotate or resize performs now restores the layer's mask, which the
  bake had been dropping for good, and redoing it no longer leaves the pre-bake image painted over
  the baked pixels.
- An ellipse selection now closes at every vertex of its polygon, so its bounds match the box it
  was drawn in. Cropping to an ellipse had been coming up a pixel short along one edge.
- Opening a file that is already open now switches to that document instead of opening a second
  copy of it.
- Shapes and text objects keep their stacking order across a save and reload.
- Closing a document below the active one no longer changes which document is in front.
- Autosaving keeps running after a single document is closed or a single setting is changed.
- Effects, adjustments and object selection now agree with a non-rectangular selection, rather than
  treating its bounding box as the selected area.
- Raster strokes, live shapes, the text caret and the text selection highlight all show on a layer
  that carries effect nodes.
- Undoing a gradient no longer throws, and dragging a layer or object row onto another no longer
  crashes.
- A resize past the size the graphics driver can upload no longer crashes; the confirmation
  dialog reports the limit instead.
- A tool whose icon cannot be resolved now draws a stand-in rather than an empty button, and both
  copies of a pinned tool light up together.
- Enum settings are kept across launches.
- Toggling a soloed layer now shows all layers again, and justification spacing in flowing text
  is bounded so a short line cannot stretch without limit.
- A file that cannot be opened is reported in plain words instead of the raw GLib error text.

- Moving selected pixels on a layer with effect nodes now follows the pointer while dragging when
  the selection lies outside every effect's zone. The move had only appeared once the mouse button
  was released.
- Text objects no longer jump in font size when the alignment (or another toolbar setting) is
  changed after drag-resizing the text: the toolbar's font description is now kept in sync with
  the resized font, so a later toolbar change no longer re-applies the stale pre-resize size.
- Autosave recovery now distinguishes process lifetimes when process IDs are reused, leaves
  another running instance's partial exports untouched, and reports startup recovery errors.
- The large-image memory warning's dimensions and estimate can now be translated.

- The color wheel and float-window buttons now move with the status-bar palette when its color
  count or row count changes.
- The floating Colors window now gives its recent and quick palettes the same two or three rows,
  keeps each default palette in one row-band, and shows unobstructed click guidance below each grid.
- The Add-in Manager labels Impasto's Gallery section as **Impasto Add-ins** instead of exposing
  its `raw.githubusercontent.com` download host.

- Saving a document with shapes or text to `.ora` no longer fails with "Cannot access a closed
  Stream"

## Impasto - [0.0.1](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.0.1) - 2026-08-09

First Impasto release, with added features, and started by forking Pinta 3.1.2.

### Added

- Renamed the application to Impasto. Added Impasto to the About dialog, license sections and issue/support links
- Shapes and text are now editable sub-layer objects: each layer lists its objects, which can be shown/hidden, renamed, reordered by drag and drop, blended, given per-object opacity, rasterized or deleted individually
- Layers can be duplicated together with their objects, and object sub-rows can be moved between positions
- The scissors (smart) selection, healing brush and smart patch tools moved into a premium add-in that's still in development; freeform and polygon lasso remain part of the free Lasso Select tool
- The About dialog legal section now uses expandable license and notice panels with independent scrolling
- The Text Tool now offers a Point/Area mode: Area (flow) text wraps to fit a box that can be resized by dragging a corner, in addition to the existing point text
- The Text Tool now supports justified alignment, which stretches line spacing to fill the area box
- The splatter brush now allows the minimum and maximum splatter size to be configured separately from the brush width
- The floating Colors window now shows a persistent live color picker (wheel/square surface, sliders, hex entry, swap display, and recent/quick swatches) instead of the docked color bar
- The floating Colors panel and color-wheel popover's quick/recent swatch grids now wrap into extra rows instead of growing wider or clipping
- Preferences now has a Palette size control alongside the existing extended-palette-rows checkbox, and the palette resize dialogs now step by the current row count so every column stays full
- Preferences now has a "Show quick access toolbar" checkbox to hide the main icon toolbar row, on by default
- The Deselect toolbar button's tooltip now mentions the quick double-tap Escape shortcut ("Esc (×2)")
- The Keyboard Shortcuts dialog now shows a reference-only "Deselect All (Quick, ×2)" row documenting the double-tap Escape gesture

### Changed

- Updated dependencies to require libadwaita 1.8+
- Double tap Esc to deselect
- The Keyboard Shortcuts dialog now shows a separate, independently rebindable row for each of a command's shortcuts (e.g. "Deselect All" and "Deselect All (Alternate)") instead of only exposing the first one

### Fixed

- Fixed pressing Escape twice no longer being restricted to the selection tools: it now deselects any still-outlined selection regardless of the active tool, and first finalizes an in-progress Shape or Text edit (Object or raster) so a half-drawn shape or half-typed text is committed
- Fixed the floating Colors panel crashing on launch with a stack overflow, caused by the hex entry's change handler re-entering `ApplyColor`/`RedrawAll` before the reentrancy guard was set
- Fixed a crash when clicking around the History panel to jump between states non-linearly, caused by the selection handler re-entering itself while undoing/redoing
- Fixed the Text Tool lagging while drag-resizing a large amount of text, by skipping the re-layout when the rounded font size has not actually changed
- Fixed editable shapes reverting to their original position after rotating or flipping the image or layer, because the vector control points were not transformed along with the raster
- Fixed a potential UI freeze when pasting into the Text Tool, caused by blocking the GTK thread on the clipboard read
- Fixed undo/redo operating on the active document instead of the one the history item belongs to, so undoing while a different tab is focused no longer corrupts the wrong document
- Fixed status-bar labels reserving space after being disabled in Settings, and made image size/aspect ratio yield before cursor position at the fully expanded color-section boundary without re-expanding folded color sections during a narrowing resize.
- Fixed the status bar collapsing erratically as the window narrows: the cursor position and image size chips now slide out to the right under the zoom controls in a fixed order, the color swatch grids shrink before either section folds into the color wheel popover, and the color wheel / float colors buttons no longer drift across the swatches.
- Fixed saving a file without a file extension when a format is chosen from the Save As dialog's type dropdown, without mangling filenames that already have an (unrecognized) extension
- Fixed AVIF export being unavailable on Windows due to a native library name mismatch, and added the missing `libavif` dependency to the Windows and macOS build workflows
- Fixed a persisted AVIF default save format being selected even when libavif is unavailable, which could crash Save As
- Fixed objects not being baked into the layer when merging, flattening or applying a Layer menu transform
- Fixed TGA export writing incorrect colors, and JPEG export using freed memory
- Fixed the canvas not re-fitting to the window on resize, and the toolbox not scrolling
- Fixed the layer properties dialog dimming the screen, and a stack overflow when drawing a shape after object unification

## Inherited from Pinta - [unreleased upstream work](https://github.com/PintaProject/Pinta/compare/3.1...HEAD), shipped in Impasto 0.0.1

Thanks to the following upstream contributors who worked on this release:
- @cameronwhite
- @Lehonti
- @spaghetti22
- @Matthieu-LAURENT39
- @jordanbrotherton
- @pedropaulosuzuki
- @yioannides
- @njm25
- @levanel
- @Aryezz
- @IArnaut2
- @robertoffmoura
- @tmds
- @AoMas17
- @Pashockerr
- @radialserial

### Added

- Pinta can now save images as AVIF (#2185)
- Added a new "Slash" brush type (#1974)
- The status bar color palette now supports Ctrl+clicking to edit a color, in addition to middle clicking (#1436)
- The Resize Image and Resize Canvas dialogs now remember their settings (#1869, #1972)
- The Text Tool now allows choosing the join mode between 'Miter Join', 'Round Join' and 'Bevel Join' (#1969, #1985)
- Added new `Center Offset` parameter for the Twist effect (#1210, #2026)
- Added new `Strength` parameter for the Sepia adjustment (#2025)
- The axonometric canvas grid now supports configuring the angle (#1438, #2028)
- Added support for importing `.ppm` files (#2031)
- The flood tools now support holding the Shift key to switch to Global mode (#2075)
- The transform tools now support holding the Ctrl key to translate the selection by larger increments when using the arrow keys (#2072, #1559)
- The palette widget now shows the color's hex code in the tooltip (#2068, #2074)
- The side panels can now be hidden using the F12 shortcut in addition to the existing menu item (#2119)
- Added a keyboard shortcuts dialog (#2172, #1434)
- The Clone Stamp tool now visualizes the position of the clone origin (#1923, #2190)
- The text tool now keeps text as re-editable objects per layer, so it can be re-edited later with Ctrl+click and moved with right-drag (#1337)
- Shape tools now keep shapes as re-editable objects per layer, including geometry, style, arrows, rounded corners, and specialized shape state (#1405)
- Brush-family tools now support Alt+Mouse Scroll to change brush size (#1883)

### Changed

- Effect dialogs no longer dim the canvas during live previews (#1334, reported by @prokoudine)
- Upgraded the minimum required .NET version to 10.0 (#2081)
- Migrated to the Tmds.DBus.Protocol library for compile-time code generation (#2199)
- Effect dialogs now hide options that are not currently relevant (#1960)
- Fixed several minor UX issues in the color dialog (#1795)
- The text tool now provides a separate adjustment for the font size and font variant, which doesn't require opening the font dialog (#1947, #1961, #2043, #1965)
- The text tool now allows choosing any font-weight supported by Cairo, not just Normal and Bold (#1965, #1967)
- Adjusted the layout of the layers panel to avoid issues with overlay scrollbars preventing the visibility toggle from being clicked (#1828, #2021)
- Gradient types and colors can now be changed before finalizing the gradient (#2058, #2059)
- Moved the Layers menu out of the main menu. The actions are available from a menu button in the Layers panel, or from right-clicking on layers (#1386, #2056)
- Dropdowns in the toolbar now show the icons of each option and highlight the currently selected item when opened (#1977, #2092)
- Adjusted layout of toolbar options in the shape tools to improve usability (#2012, #2019, #2039, #2107)
- Added new icons for several effects and menu buttons (#2102)
- Menu buttons now display popout nested menus instead of sliding menus (#2131)

### Fixed

- Fixed saving images as JPEG on some systems where the image loader reports an alpha channel even when the pixbuf has none, which caused "encoder does not support the color type Rgba8" errors (#1774, #2238)
- Fixed a bug where duplicate submenus could be produced by add-ins with effect categories that were not translated (#1933, #1935)
- The layers and history panels now scroll automatically to the selected item after any updates (#1867, #1828)
- Fixed a bug where toolbox buttons other than the active tool could be highlighted in certain situations (#1369, #2099)
- Fixed a bug with switching between shape tools that could cause unfinalized shapes to be stuck (#1420, #2096)
- Fixed multiple bugs when adding a new layer when the topmost layer was not selected (#2150, #2129)
- Fixed errors when dragging and dropping files on macOS (#2170, #2124)
- Fixed issues with overlay scrollbars intercepting clicks on selection handles (#2200, #2201)
- Fixed occasional errors after reordering layers and later undoing (#2214, #2139)
- The desktop file now lists MIME types for additional image formats, so they can be opened from the file manager's right-click menu: WebP (#2185, reported by @Qronikarz, suggested fix by @cameronwhite), HEIC (#653, reported by @voltagex), JPEG XL (#2206, reported by @david2000hun1), QOI (#2033, reported by @Lehonti), Farbfeld (#2036, contributed by @Lehonti), ICO (#1786, reported by @Stephan-P), and PDN (#950, reported by @lammel-hub)

# Pinta Project history

Releases below were made by the Pinta Project before the Impasto fork.

## [3.1.2](https://github.com/PintaProject/Pinta/release/tag/3.1.2) - 2026/03/29

### Fixed
- Fixed issues with some icons failing to load under certain GTK versions (#2078, #1950)
- Fixed crash when right-clicking on a layer in certain scenarios (#1940)
- Fixed bug with the gradient tool creating unnecessary history items (#2060, #2059)
- Fixed crash when setting gamma to zero in the Levels dialog (#2035, #2041)
- The right click menu for layers now includes options to move the layer up or down in the layer stack (#2004, #2007)

## [3.1.1](https://github.com/PintaProject/Pinta/release/tag/3.1.1) - 2026/01/10

### Added
- The Windows installer now supports a non-administrative install mode (#1915, #1918)

### Fixed
- Fixed packaging issue where the release tarball was missing required files (#1905, #1907)
- Fixed performance regression with the selection tools on large images after the canvas widget rewrite in version 3.1 (#1912, #1909)
- Fixed regression from Pinta 3.1 where the selection handles could become inverted in certain scenarios (#1917, #1921)
- Fixed regression from Pinta 3.1 where drag gestures starting outside the canvas were not registered (#1929, #1908)
- Fixed regression from Pinta 3.1 where drag gestures did not update the canvas position displayed in the status bar (#1929, #1908)

## [3.1](https://github.com/PintaProject/Pinta/release/tag/3.1) - 2025/12/23

Thanks to the following contributors who worked on this release:
- @cameronwhite
- @badcel
- @ericksson
- @JGCarroll
- @Lehonti
- @UrtsiSantsi
- @pedropaulosuzuki
- @bplaat
- @stefan-dangl
- @PabloRufianJimenez
- @Matthieu-LAURENT39
- @spaghetti22

### Added
- Implemented a new axonometric grid (View > Canvas Grid... > Show Axonometric Grid) (#1438, #1541)
- Rewrote the canvas widget to improve performance and memory usage issues for zoomed-in images (#1020, #1485)
- Added a new Cells effect (#1589)
- Added a polygon selection mode to the Lasso Select tool (#1725, #1096)
- The Gradient tool now provides handles for adjusting the gradient length and direction (#1533, #1773)
- The "About" dialog now includes links to the issue tracker and discussion forum (#1343)
- When compiling Pinta, the GirCoreSource MSBuild property can be set to easily build Pinta against a local build of gir.core for easy debugging (#1403)
- Keyboard shortcuts are now displayed on all toolbar button tooltips (#1408, #1432)
- Added a right click menu for layers, containing actions that can be applied to the selected layer (#1588)
- The Dithering effect can now use Pinta's current palette in addition to the effect's preset color palettes (#1594)
- Random seed values for effects can now be directly controlled, in addition to use the Reseed button (#1592, #1591)
- Support for color picking in `SimpleEffectDialog`. Useful for add-in developers (#1611)
- The text tool now supports using Ctrl+Backspace to delete words (#1680)
- Added a Windows ARM64 installer (#1699, #1378)
- The selection of an area on the canvas is now being projected and highlighted on the rulers (#1723)
- The selection outline is now animated for improved visibility (#1521, #1829)
- Added a Radius Percentage parameter to the Twist effect (#1739)
- The Splatter brush can now repeatedly draw while holding the mouse down (#1817)

### Changed
- Packaging changes
  - Updated dependencies to require GTK 4.18+ and libadwaita 1.7+
  - Pinta now consistently uses an application ID of `com.github.PintaProject.Pinta`, which previously had been applied in patches for downstream packages (#1706, #1419)
- Breaking API changes for add-ins will require add-ins to be rebuilt against Pinta 3.1
  - Attributes used for effect configuration properties (`CaptionAttribute`, `MaximumValueAttribute`, ...) are now in the `Pinta.Core` assembly and the `Pinta.Core` namespace (#1665)
  - Methods `RegisterEffect`, `UnregisterInstanceOfEffect`, `RegisterAdjustment`, and `UnregisterInstanceOfAdjustment` in `EffectsManager` are now generic (#1678)
- Removed use of deprecated Gtk.FontButton (#1421)
- View menu moved from hamburger menu to dedicated button (#1428, #1471)
- Updated the application icon on macOS to better match the platform's icon style guidelines (#1572)
- Removed the blend mode parameter from the Clouds effect. The replacement workflow is to create a new layer and configure the layer's blend mode (#1695)
- Transparent palette colors are now drawn against a checkerboard pattern for improved visibility (#1759)
- Saving an image with multiple layers to a format that does not support layers will now warn the user that the image is being flattened (#1856, #1283)

### Fixed
- Fixed a bug where cancelling the color picker dialog could still update the palette colors (#1390, #1411)
- The text tool's "Normal and Outline" mode now draws the outline behind the text to avoid obscuring it (#1423, #1426)
- Improved the handling of negative angle values in the Rotate / Zoom Layer dialog (#1142, #1440)
- Fixed incorrect behavior with transparent colors in the Gradient tool (#1552, #1543)
- Fixed issues where the layer widget did not show the correct selected layer when switching documents (#1602, #1573)
- Fixed toolbar layout issues with displaying the cursor position and selection size (#1429, #1540)
- Fixed a potential hang when switching the active layer in a tool with uncommitted edits (#1463, #1660)
- Fixed a bug in the text tool where Ctrl+A only selected starting from the current line (#1698)
- The icon and window title now appear correctly on KDE Wayland sessions (#1419)
- Fixed bug where the text tool could incorrectly display a default cursor (#1707)
- Fixed drifting when holding Shift while expanding a rectangle selection using the vertical or horizontal handles (#1733)
- Fixed issue where icons were missing from the top bar (#1814)
- Fixed a potential error in the text tool when pressing Left at the beginning of a line (#1824)
- Fixed issues where mouse button releases were not correctly registered in certain situations (#1456, #1891)
- Fixed bug where copying did not include unfinalized text (#1666, #1894)
- Fixed issues with missing translations for libadwaita dialogs on macOS (#1877, #1417)

## [3.0.5](https://github.com/PintaProject/Pinta/release/tag/3.0.5) - 2025/11/24

### Fixed

- Fixed several icons which did not display properly with GNOME 49 (#1812, #1814)

## [3.0.4](https://github.com/PintaProject/Pinta/release/tag/3.0.4) - 2025/10/05

### Fixed
- Fixed errors with saving JPEG files using the glycin pixbuf loader (#1774, #1785)
- Fixed a few SVG icons which did not display properly in GTK 4.20 (#1797, #1796)

## [3.0.3](https://github.com/PintaProject/Pinta/release/tag/3.0.3) - 2025/08/01

Thanks to the following contributors who worked on this release:
- @cameronwhite
- @ericksson
- @Lehonti

### Fixed
- Fixed a packaging issue for the macOS arm64 build which caused many icons to disappear (#1605)
- Fixed an issue where hiding a panel did not cause other panels to expand into the available space (#1472, #1500)
- Fixed incorrect behavior of the Atkinson method in the Dithering effect (#1489)

## [3.0.2](https://github.com/PintaProject/Pinta/releases/tag/3.0.2) - 2025/07/06

Thanks to the following contributors who worked on this release:
- @cameronwhite

### Fixed
- Fixed an error when loading the add-in repositories (#1547, #1542)
- Fixed a bug in the Levels dialog where the Red and Blue toggles were reversed (#1551)
- The Vulkan DLL is now bundled with the Windows installer, which fixes errors on startup for certain systems (#1497, #1530)
- Fixed performance issues when opening a large number of files (#1574, #1578)

## [3.0.1](https://github.com/PintaProject/Pinta/releases/tag/3.0.1) - 2025/06/07

Thanks to the following contributors who worked on this release:
- @cameronwhite
- @JGCarroll
- @Lehonti
- @UrtsiSantsi

### Added
- Added an option (View -> Show/Hide -> Menu Bar) to switch to a menu bar layout instead of a header bar (#781, #1418)
- Pinta now configures a compatibility version number for add-ins, to support running add-ins built against older versions such as Pinta 3.0 (#1379, #1389)

### Changed
- Improved the sizing of the toolbox icons, particularly for high DPI displays (#1374)
- The text tool now uses the system's default font rather than being hardcoded to Arial, which may not exist on some systems (#1422, #1421)
- Updated translations

### Fixed
- Fixed an issue where the toolbar's height could change when switching tools (#1370, #1391)
- Fixed potential crashes when adjusting the brush width (#1340)
- Fixed a bug on Windows where Pinta did not use the system's language for translations (#1473, #1493)

## [3.0](https://github.com/PintaProject/Pinta/releases/tag/3.0) - 2025/04/11

Thanks to the following contributors who worked on this release:
- @cameronwhite
- @evgeniy-harchenko
- @f-i-l-i-p
- @khoidauminh
- @Lehonti
- @logiclrd
- @Matthieu-LAURENT39
- @potatoes1286
- @ptixed
- @solarnomad7
- @TheodorLasse
- @yarikoptic
- @zWolfrost

### Added
- Ported to GTK4 and libadwaita
- Upgraded the minimum required .NET version to 8.0
- Added an arm64 installer for macOS (Apple silicon)
- Restored support for add-ins, which had been disabled in Pinta 2.0 due to technical limitations
- Added a preference (in the `View` menu) for switching between a dark or light color scheme
- Added an improved color picker dialog (#570, #761, #1025)
- Added a canvas grid with customizable size, replacing the previous pixel grid (#1028, #1105)
- Added ability to choose tile type (#1051) and edge behavior (#1141) in tile reflection effect
- Added a new "Dithering" effect (#457)
- Added "Voronoi Diagram" effect (#692)
- Ported "Vignette" and "Dents" effects from Paint.NET 3.36 (#881, #885)
- Added "Feather Object" effect (#886, #953)
- Added "Align Object" effect (#936, #961)
- Added "Outline Object" effect (#971)
- Added support for exporting to portable pixmap (`.ppm`) files (#549)
- Added a nearest-neighbor resampling mode when resizing images (#596)
- Added support for customizable gradients in the fractal and clouds effects (#578, #678, #683)
- Added a new `Offset Selection` option to the `Edit` menu to expand or contract the current selection (#661, #740, #746)
- The Windows build of Pinta now supports loading `.webp` images (#770)
- Improved zooming behavior with trackpads, including support for the pinch to zoom gesture (#634, #715)
- The Windows installer is now signed, thanks to the support of [SignPath](https://about.signpath.io/) (#1054)
- The brush size and line width settings for many tools can now be adjusted with the `[` and `]` keyboard shortcuts (#796, #1155)

### Changed
- Due to API changes in GTK4, the File -> New Screenshot option now invokes platform-specific tools (the XDG screenshot portal on Linux, and the screenshot tool on maCOS). This is currently unsupported on Windows
- When building Pinta using the Makefile, 'dotnet publish' is now run during the build step rather than the install step.
- Added a "Reseed" button for the random noise used by several effects (such as "Add Noise" and "Frosted Glass").  Previously, the noise pattern changed every time the effect was computed (including when other parameters were changed).
- Saving an image already saved in a format that supports multiple layers to a format that does not support layers will now explicitly prompt the user to flatten the image before saving, rather than silently flattening it (#909)
- The add-in manager dialog now filters out old versions incompatible with the current version of Pinta, or new addins requiring future version of Pinta ([#1580205](https://bugs.launchpad.net/pinta/+bug/1580205))
- The tool windows on the right side of the dock layout can now be completely hidden (#1179)

### Fixed
- Twist effect applied locally based on selection instead of entire image (#1089)
- Zoom blur effect now zooms inside the image's bounds instead of way outside of them (#1125)
- Fixed issues where the system language settings on macOS did not properly take effect in Pinta ([#1976178](https://bugs.launchpad.net/pinta/+bug/1976178))
- Fixed an issue where the Pan tool's cursor could show up as a missing icon ([#2013047](https://bugs.launchpad.net/pinta/+bug/2013047))
- Fixed errors when saving a file that was opened with a missing or incorrect extension ([#2013050](https://bugs.launchpad.net/pinta/+bug/2013050))
- Fixed a bug where certain layer opacity settings could be incorrectly rounded ([#2020596](https://bugs.launchpad.net/pinta/+bug/2020596))
- Fixed bugs in the shape tools and the Lasso Select tool which prevented the last row and column of the image from being used (#467)
- Fixed issues where the Curves dialog could not easily edit existing control points ([#1973602](https://bugs.launchpad.net/pinta/+bug/1973602))
- Fixed a bug where dragging a control point in the Curves dialog could unexpectedly erase other control points ([#1973602](https://bugs.launchpad.net/pinta/+bug/1973602))
- Improved error handling when loading incompatible add-ins ([#2047274](https://bugs.launchpad.net/pinta/+bug/2047274))
- The Clone Stamp tool no longer resets the destination offset after each stroke ([#2031257](https://bugs.launchpad.net/pinta/+bug/2031257))
- Fixed potential errors when pasting in the text tool if the clipboard didn't contain text ([#2047495](https://bugs.launchpad.net/pinta/+bug/2047495))
- The text tool now supports pre-editing to display the intermediate characters entered by an input method ([#2047445](https://bugs.launchpad.net/pinta/+bug/2047445))
- Fixed layout issues in the effect dialogs ([#2049937](https://bugs.launchpad.net/pinta/+bug/2049937))
- Fixed a bug where the Flip Horizontal / Vertical items in the Image menu incorrectly activated the Layer menu's flip actions ([#2051430](https://bugs.launchpad.net/pinta/+bug/2051430))
- Fixed a bug where the `uninstall` Makefile target did not remove icons (#792)
- Fixed a potential crash on some platforms when entering characters in the text tool using an input method (#722)
- The angle picker widget now supports fractional angles (#807)
- Fixed issues with restoring saved settings in the Eraser tool (#839)
- Fixed dragging issues in the Curves adjustment dialog with modifiers such as Num Lock active (#871)
- Fixed a bug where the file picker dialogue would open the wrong directory after a failed save (#914)
- Fixed unexpected drawing behavior when using semi-transparent colors with the Paint Brush tool (#941)
- The Text tool now supports configuring whether antialiasing is enabled (#935)
- Fixed various artifacts in the shape tools, particularly with larger brush widths (#733, #955)
- Fixed an issue where the text tool did not immediately redraw after changes to the font or color of unfinalized text (#952, #975)
- Fixed an issue where the text tool could unexpectedly redraw existing text with the latest palette color, or fail to finalize uncommitted text (#1097, #1176)
- Fixed a bug where cut / paste operations did not behave as expected with complex selections (#951, #978)
- Fixed transparency behavior for several effects (#1184, #1229)
- Fixed issues with the Soften Portrait effect where the `Softness` and `Lighting` parameters had no effect (#1217)

## [2.1.2](https://github.com/PintaProject/Pinta/releases/tag/2.1.2) - 2024/04/20

Thanks to the following contributors who worked on this release:
- @cameronwhite

### Added

### Changed
- Support building against .NET 8 (replacing .NET 7) in addition to .NET 6

### Fixed
- Fixed AppStream validation errors in `xdg/pinta.appdata.xml`
- Fixed issues where the system language settings on macOS did not properly take effect in Pinta ([#1976178](https://bugs.launchpad.net/pinta/+bug/1976178))
- Fixed issues on macOS with loading webp images (#770)

## [2.1.1](https://github.com/PintaProject/Pinta/releases/tag/2.1.1) - 2023/02/26

Thanks to the following contributors who worked on this release:
- @cameronwhite

### Changed
- Updated translations

### Fixed
- Fixed a bug where the Save As file dialog failed to open when using the file chooser portal (e.g. for sandboxed Snap or Flatpak packages), if the image's file type did not support exporting (e.g. SVG) ([#2002021](https://bugs.launchpad.net/pinta/+bug/2002021))
- Fixed a potential error when opening or closing Pinta, if the last dialog directory setting was an empty string ([#2002188](https://bugs.launchpad.net/pinta/+bug/2002188), [#2001734](https://bugs.launchpad.net/pinta/+bug/2001734))
- Fixed error messages when dragging and dropping to open a file ([#2003384](https://bugs.launchpad.net/pinta/+bug/2003384))
- Fixed an issue where the tab labels could not shrink, limiting the minimum size of the window ([#2006572](https://bugs.launchpad.net/pinta/+bug/2006572))
- Fixed errors on Windows when opening non-ASCII file paths through the "Open With" context menu ([#2006974](https://bugs.launchpad.net/pinta/+bug/2006974))
- Improved error handling in the add-in manager dialog ([#1419283](https://bugs.launchpad.net/pinta/+bug/1419283))

## [2.1](https://github.com/PintaProject/Pinta/releases/tag/2.1) - 2023/01/03

Thanks to the following contributors who worked on this release:
- @cameronwhite
- @jpobst
- @JanDeDinoMan
- @MrCarroll
- @supershadoe
- @Zekiah-A
- @Zeti123

### Added
- Updated icons to symbolic SVG icons, which are more usable for dark themes and high-res screens (#204, #207, [#1738106](https://bugs.launchpad.net/pinta/+bug/1738106), [#1909573](https://bugs.launchpad.net/pinta/+bug/1909573))
- Added "Transparency Mode" to the Gradient tool
- The selection move handles and shape control point handles are now much easier to use when working on zoomed in or small images (#211, #223, [#1173756](https://bugs.launchpad.net/pinta/+bug/1173756), [#1958924](https://bugs.launchpad.net/pinta/+bug/1958924), [#1958920](https://bugs.launchpad.net/pinta/+bug/1958920))
- The File -> New Screenshot command now uses the XDG screenshot portal if available. This fixes issues with taking screenshots under Wayland (#218, [#1955841](https://bugs.launchpad.net/pinta/+bug/1955841))
- Improved canvas rendering performance (#209, #210)
- Added support for loading files from virtual filesystems such as Google Drive mounts (#215, [#1958763](https://bugs.launchpad.net/pinta/+bug/1958763))
- Improved support for `.ora` files
  - Hidden layers are now round-tripped correctly for `.ora` files ([#1377566](https://bugs.launchpad.net/pinta/+bug/1377566))
  - When saving a `.ora` file, a flattened image (`mergedimage.png`) is now included in the archive. This is required by the spec to accommodate viewer software ([#1377566](https://bugs.launchpad.net/pinta/+bug/1377566))
- Image or palette files that have an unknown extension but have valid contents can now be loaded ([#1679570](https://bugs.launchpad.net/pinta/+bug/1679570))
  - The file dialog also now uses MIME types on Linux and macOS, allowing valid image files with unknown extensions to be included in the image file filter (#216)
- Updated the application icon (#220)
- WebP support
  - For Linux users, [webp-pixbuf-loader](https://github.com/aruiz/webp-pixbuf-loader/) is now a suggested dependency to enable WebP support in Pinta
  - `webp-pixbuf-loader` is now included with the macOS package for WebP support
- Upgraded to .NET 7
  - Building against .NET 6 (LTS) is still supported. When building from the tarball, .NET 6 will be used if .NET 7 is unavailable

### Changed
- Pinta now uses the standard GTK about dialog
- The Line / Curve tool no longer requires pressing Ctrl to start drawing a shape when the mouse is outside the canvas ([#1999997](https://bugs.launchpad.net/pinta/+bug/1999997))

### Fixed
- Fixed a bug where the default linear gradient was reflected rather than clamped
- The gradient tool now updates correctly when drawing transparent colors. Previously, old results were visible under the transparent color ([#1937942](https://bugs.launchpad.net/pinta/+bug/1937942))
- The history panel is now more readable when a dark theme is used (#207)
- Fixed an issue where the Cairo surface for live effect previews was not always disposed (#206)
- Fixed errors that could occur if a selection existed but had zero area (e.g. after inverting a full selection) ([#1754440](https://bugs.launchpad.net/pinta/+bug/1754440))
- Fixed an issue on Windows where the ruler's text did not render correctly (#212)
- Fixed a regression from Pinta 2.0 where the rulers did not draw a marker for the current mouse position (#214)
- Improved the zoom tool's rectangle zoom when working with smaller images
- Fixed a potential crash when opening / adding an image after actions in the layer list panel ([#1959598](https://bugs.launchpad.net/pinta/+bug/1959598))
- Fixed an issue where the "All Files" filter in the Open File dialog ignored files with no extension, and did not work in the macOS native file chooser ([#1958670](https://bugs.launchpad.net/pinta/+bug/1958670), [#1679570](https://bugs.launchpad.net/pinta/+bug/1679570))
- Fixed a crash in the text tool when pressing Ctrl+X without a selection (#219, [#1964398](https://bugs.launchpad.net/pinta/+bug/1964398))
- The application icon now appears correctly on KDE Wayland sessions [#1967687](https://bugs.launchpad.net/pinta/+bug/1967687)
- Fixed an issue where the selection could be invalid after undoing a rotation [#1975864](https://bugs.launchpad.net/pinta/+bug/1975864)
- Fixed a bug where the selected layer could be changed while updating the layer list widget [#1965101](https://bugs.launchpad.net/pinta/+bug/1965101)
- Fixed a bug in the shape tools where changing the shape type did not always take effect (#235, #238, [#1993332](https://bugs.launchpad.net/pinta/+bug/1993332), [#1635902](https://bugs.launchpad.net/pinta/+bug/1635902))
- Fixed an issue on macOS where toolbar drop down button menus items could not be selected properly
- Pinta now always saves files to the exact file name chosen by the native file dialog, without e.g. appending a default extension. This fixes issues where files saved through desktop portals could be lost ([#1958670](https://bugs.launchpad.net/pinta/+bug/1958670))
- Fixed a bug where an empty dash pattern resulted in nothing being drawn ([#1973706](https://bugs.launchpad.net/pinta/+bug/1973706))
- Fixed issues where certain dash patterns did not draw correctly ([#1959032](https://bugs.launchpad.net/pinta/+bug/1959032))
- Fixed a bug where pasting into a new image could occasionally zoom the new image to 1% ([#1959673](https://bugs.launchpad.net/pinta/+bug/1959673))

## [2.0.2](https://github.com/PintaProject/Pinta/compare/2.0.2...HEAD) - 2022/01/13

Thanks to the following contributors who worked on this release:
- @cameronwhite

### Changed
- Updated translations

### Fixed
- When the Windows installer is run in silent mode, fixed an issue where Pinta was automatically launched after installation
- Fixed a macOS packaging issue that caused copy/paste operations to fail ([#1957814](https://bugs.launchpad.net/pinta/+bug/1957814))

## [2.0.1](https://github.com/PintaProject/Pinta/releases/tag/2.0.1) - 2022/01/06

Thanks to the following contributors who worked on this release:
- @cameronwhite
- @jpobst

### Changed
- Some of the less frequently used items in the View menu (e.g. hiding the toolbar or status bar) are now grouped in their own submenu (#203)
- Updated translations

### Fixed
- Fixed a missing file (`installer/linux/install.proj`) from the release tarball that caused the `install` build step to fail
- Fixed a bug where opening a large number of tabs could cause the window's width to expand ([#1956182](https://bugs.launchpad.net/pinta/+bug/1956182))
- Fixed a bug that could cause a border to appear around the image when zoomed in far enough to require scrolling
- Fixed an issue where tool shortcuts could be affected by Num Lock being enabled ([#1093935](https://bugs.launchpad.net/pinta/+bug/1093935))
- Fixed an issue where the credits text in the About dialog was aligned incorrectly ([#1956168](https://bugs.launchpad.net/pinta/+bug/1956168))

## [2.0](https://github.com/PintaProject/Pinta/releases/tag/2.0) - 2021/12/31

Thanks to the following contributors who worked on this release:
- @cameronwhite
- @jpobst
- @darkdragon-001
- @thekolian1996
- @iangzh

### Added
- Ported to GTK3 and .NET 6
  - Many changes to the appearance of standard GTK widgets and dialogs (e.g. the color picker and file dialogs). GTK3 themes should also now be supported.
  - Improved support for high-DPI displays.
  - The platform-native file dialogs are now used ([#1909807](https://bugs.launchpad.net/pinta/+bug/1909807), [#1909664](https://bugs.launchpad.net/pinta/+bug/1909664)).
  - A GTK version of 3.24.21 or higher is recommended. Earlier versions have a bug with changing the file filter in the Save As dialog ([#1909807](https://bugs.launchpad.net/pinta/+bug/1909807)).
  - On macOS, the menu now appears in the global menu bar instead of the application window.
  - Changed the text tool to use the standard GTK font chooser widget ([#1311873](https://bugs.launchpad.net/pinta/+bug/1311873), [#1866653](https://bugs.launchpad.net/pinta/+bug/1866653), [#890589](https://bugs.launchpad.net/pinta/+bug/890589))
  - Changed several tools to use spin buttons rather than editable combo boxes for e.g. selecting brush sizes ([#1186516](https://bugs.launchpad.net/pinta/+bug/1186516)).
  - The Open Recent menu item was deprecated in GTK3 and has been removed, but similar functionality is available in the file dialog's Recent section.
  - Support for add-ins has been removed, but may return in a future release ([#1918039](https://bugs.launchpad.net/pinta/+bug/1918039)).
  - The Windows and macOS installers now bundle all necessary dependencies. Separately installing GTK and .NET / Mono is no longer required.

- Added a status bar widget containing the position / selection information, zoom, and the color palette (#154)
- Changed the tool palette to be a single column (#155)
- Added recently used colors to the color palette widget (#154)
- Tools now save their settings for the next time Pinta is opened (#178).
- The primary and secondary palette colors are now saved in the application settings (#171).
- The canvas can now be panned by clicking and dragging with the middle mouse button (#176, [#419](https://communiroo.com/PintaProject/pinta/suggestions/419), [#1883629](https://bugs.launchpad.net/pinta/+bug/1883629)).
- On macOS, keyboard shortcuts now use Command instead of Ctrl.
- The macOS installers are now signed and notarized.

### Changed
- The Paste Into New Image action no longer creates several unnecessary history items (#170).
- Performance improvements for the paint bucket and magic wand tools (#159).
- Performance improvements for the selection tools when interactively adjusting the selection.
- Removed the Images pad, which is obsolete now that tabs are used (#153).

### Fixed
- Fixed several Unicode-related issues in the text tool ([#1422445](https://bugs.launchpad.net/pinta/+bug/1422445)).
- Fixed issue on macOS where Pinta could launch in the wrong language ([#1900310](https://bugs.launchpad.net/pinta/+bug/1900310)).
- Improved the UX of the Close and Save As confirmation dialogs ([#1909576](https://bugs.launchpad.net/pinta/+bug/1909576), [#1909688](https://bugs.launchpad.net/pinta/+bug/1909688)).
- Fixed a bug where the Pan tool did not work if scrolling could only occur in the Y direction ([#1909910](https://bugs.launchpad.net/pinta/+bug/1909910)).
- Fixed issues where the zoom level was not maintained when resizing an image ([#1889673](https://bugs.launchpad.net/pinta/+bug/1889673)).
- Fixed an issue where opening a file URI from the command line did not work ([#1908806](https://bugs.launchpad.net/pinta/+bug/1908806)).
- Fixed an issue where hiding a layer could leave the selection still visible ([#1907987](https://bugs.launchpad.net/pinta/+bug/1907987)).
- Fixed issues with the text tool and certain input methods (#200, [#1350349](https://bugs.launchpad.net/pinta/+bug/1350349)).
- Fixed an issue where the text tool's font settings were incorrect after undo operations (#201, [#1910495](https://bugs.launchpad.net/pinta/+bug/1910495)).
- Fixed the Copy Merged action's behaviour for non-rectangular selections ([#1363388](https://bugs.launchpad.net/pinta/+bug/1363388)).

## [1.7.1](https://github.com/PintaProject/Pinta/releases/tag/1.7.1) - 2021/11/20

Thanks to the following contributors who worked on this release:
- @cameronwhite
- @jpobst
- @darkdragon-001
- @JamiKettunen
- @thekolian1996
- @tdgroot
- @nikita-yfh
- @pikachuiscool2
- @yaminb
- @dandv
- @City-busz
- @jefetienne

### Added
- The canvas can now be scrolled horizontally by holding Shift while using the mouse wheel (#141)
- The primary and secondary palette colors can now be swapped by pressing X (#147)
- Added a more user-friendly dialog when attempting to open an unsupported file format (#143, [#1856821](https://bugs.launchpad.net/pinta/+bug/1856821))
- Zooming in and out can now be done without pressing the Ctrl key (#150).
- Arrow keys can be used to move by a single pixel in the Move Selected Pixels and Move Selection tools ([#1906141](https://bugs.launchpad.net/pinta/+bug/1906141)).
- Shift can now be used to constrain to a uniform scale when scaling using the Move Selected Pixels tool (#138).
- The About dialog now allows easily copying the version information to the clipboard for use when reporting bugs ([#1924249](https://bugs.launchpad.net/pinta/+bug/1924249)).

### Changed
- Fixed inconsistent behavior when switching between tools that share the same shortcut, such as the selection tools (#144, [#1558767](https://bugs.launchpad.net/pinta/+bug/1558767))
- Improved error messages when the user does not have read or write permissions for a file ([#1715150](https://bugs.launchpad.net/pinta/+bug/1715150)).
- The appdata file is now installed to `/usr/share/metainfo` instead of the legacy path `/usr/share/appdata` (#186).
- Tooltips for tabs now show the full file path instead of only the file name (#187).

### Fixed
- Fixed a bug where Auto Crop could incorrectly remove an additional pixel on the bottom and right side of the image. ([#1191390](https://bugs.launchpad.net/pinta/+bug/1191390)).
- Fixed a bug where drawing a single pixel with the Pencil tool used black instead of the palette color ([#1897245](https://bugs.launchpad.net/pinta/+bug/1897245)).
- Fixed issues with the zoom controls when using a French locale ([#1464855](https://bugs.launchpad.net/pinta/+bug/1464855))
- Fixed invalid URLs in `pinta.appdata.xml` (#140, #145)
- Added missing release notes to `pinta.appdata.xml` (#142)
- Fixed a regression introduced in Pinta 1.7 that could produce blurred pixels when using the Move Selected Pixels tool ([#1904304](https://bugs.launchpad.net/pinta/+bug/1904304)).
- Fixed a bug where the Rotate / Zoom Layer dialog could leave the layer in a state where all future actions were also transformed ([#1905176](https://bugs.launchpad.net/pinta/+bug/1905176)).
- Fixed a bug where the document might not be marked as modified after certain undo / redo actions ([#1905165](https://bugs.launchpad.net/pinta/+bug/1905165)).
- Fixed a bug where the Move Selected Pixels tool did not handle transparent pixels correctly ([#1905706](https://bugs.launchpad.net/pinta/+bug/1905706)).
- Fixed a bug where deselecting via a single click in the select tool could cause bugs with undoing earlier history items ([#1905719](https://bugs.launchpad.net/pinta/+bug/1905719)).
- Fixed a bug where the initial corner of a rectangle shape could be cut off ([#1922470](https://bugs.launchpad.net/pinta/+bug/1922470)).
- Fixed a bug where the text tool was not correctly clipped against the selection ([#1910511](https://bugs.launchpad.net/pinta/+bug/1910511)).
- Improved handling of memory allocation failures for large images ([#776346](https://bugs.launchpad.net/pinta/+bug/776346)).
- Fixed a bug where the shape tools did not redraw after changes to the fill style until the cursor entered the canvas ([#1937921](https://bugs.launchpad.net/pinta/+bug/1937921)).
- Fixed a crash when opening an invalid palette file (#146, [#1890450](https://bugs.launchpad.net/pinta/+bug/1890450)).

## [1.7](https://github.com/PintaProject/Pinta/releases/tag/1.7) - 2020/08/04

Thanks to the following contributors who worked on this release:
- @cameronwhite
- @jpobst
- @don-mccomb
- @jeneira94
- @akaro2424
- @anadvu
- @miguelfazenda
- @skkestrel
- @codeprof
- @hasufell
- @Mailaender
- @averissimo
- @tdaffin
- @Shuunen
- @jkells
- @scx
- @albfan
- @rajter
- @dandv
- @jaburns
- @aivel

### Added
- A new [user guide](https://pinta-project.com/user-guide/) has been written for the Pinta website! Thanks to @jeneira94, @akaro2424, and @anadvu for their contributions!
- Added a tab view to switch between images. The tabs can also be docked side-by-side or pulled into new windows. (#94).
- The Rotate / Zoom dialog now supports zooming and panning ([#1252756](https://bugs.launchpad.net/pinta/+bug/1252756)).
- Added a Smooth Erase tool, which is enabled using the Type menu on the Erase tool's toolbar (#110).
- The Pencil tool can switch between different blend modes (#124, [#1688743](https://bugs.launchpad.net/pinta/+bug/1688743)).
- Added support for JASC PaintShop Pro palette files (#126).
- The transform tools can now rotate in fixed increments by holding Shift (#134).
- The Move Selected tool can now scale by holding Ctrl (#138).
- Dragging and dropping a URL (e.g. image from a web browser) to download and open the image is now supported (#80, [#644123](https://bugs.launchpad.net/pinta/+bug/644123)).
- Performance improvements when interacting with selections, particularly for large images ([#1428740](https://bugs.launchpad.net/pinta/+bug/1428740)).
- The Rectangle Select tool now shows different arrow cursors at each corner of the selection ([#1188143](https://bugs.launchpad.net/pinta/+bug/1188143)).
- Added an AppData file for integration with some Linux app stores (#121).

### Changed
- .NET 4.5 / Mono 4.0 are now required.
- Mono 6.x is strongly recommended for [Mac](https://www.mono-project.com/download/stable/#download-mac) and [Linux](https://bugs.launchpad.net/pinta/+bug/1877235) users.
- UI improvements to the New Image dialog (#99, [[1424547](https://bugs.launchpad.net/pinta/+bug/1424547)).
- The Rotate / Zoom dialog now rotates in-place instead of changing the layer's size.
- Cairo blend operations are now used instead of PDN's managed blend modes (#98, [#1248933](https://bugs.launchpad.net/pinta/+bug/1248933), [#1091910](https://bugs.launchpad.net/pinta/+bug/1091910)).
- The tool windows can now only be closed with the View -> Tool Windows menu, as it was easy to accidentally close them without knowing how to recover them ([#1428720](https://bugs.launchpad.net/pinta/+bug/1428720)).
- The shortcut for the Intersect selection mode is now Alt + Left Click instead of using Shift, which had caused conflicts with holding Shift to constrain the selection to a square ([#1426660](https://bugs.launchpad.net/pinta/+bug/1426660)).

### Fixed
- Fixed many issues where selection changes did not update correctly ([#1438022](https://bugs.launchpad.net/pinta/+bug/1438022), [#1188924](https://bugs.launchpad.net/pinta/+bug/1188924), [#1429830](https://bugs.launchpad.net/pinta/+bug/1429830), [#1098137](https://bugs.launchpad.net/pinta/+bug/1098137), #105).
- Fixed incorrect behaviour when using the Shift key to constrain to a square or circle in the Rectangle and Ellipse tools ([#1452607](https://bugs.launchpad.net/pinta/+bug/1452607)).
- The option to expand the canvas when pasting an image now only changes the canvas size in the dimension where the pasted image is larger ([#1883623](https://bugs.launchpad.net/pinta/+bug/1883623)).
- Fixed a bug where Auto Crop used the current layer instead of the entire image when deciding what to crop, and takes the selection into account ([#1434928](https://bugs.launchpad.net/pinta/+bug/1434928), [#1434906](https://bugs.launchpad.net/pinta/+bug/1434906)).
- Fixed potential crashes when switching tools without any open documents ([#1425612](https://bugs.launchpad.net/pinta/+bug/1425612)).
- Fixed a potential bug where the OK button in the New Image dialog could be incorrectly disabled ([#1430203](https://bugs.launchpad.net/pinta/+bug/1430203)).
- Fixed a crash when clicking on the Open Images pad after closing all images ([#1430789](https://bugs.launchpad.net/pinta/+bug/1430789)).
- Fixed a bug where the Levels dialog closed unexpectedly when clicking on one of the color checkboxes ([#1435045](https://bugs.launchpad.net/pinta/+bug/1435045)).
- The outline width settings on the Text Tool's toolbar now only show up if they are relevant to the stroke style being used ([#1426663](https://bugs.launchpad.net/pinta/+bug/1426663)).
- Fixed a potential crash creating gradients ([#1446217](https://bugs.launchpad.net/pinta/+bug/1446217)).
- Fixed issues where the selection handles disappeared after pressing Delete ([#1424629](https://bugs.launchpad.net/pinta/+bug/1424629)).
- Fixed several transparency-related issues with premultiplied alpha (#109, #113, #114, #117, #125).
- Corrected display problems in the Move Selected Tool and live previews for effects (#115).
- Add-ins can now load icons correctly (#116).
- Fixed strange behaviour when the width or height of a drawn rounded rectangle is 0 (#112).
- Fixed issues with the text tool on OSX ([#1425749](https://bugs.launchpad.net/pinta/+bug/1425749)).
- Fixed inconsistent labels in the UI ([#1579033](https://bugs.launchpad.net/pinta/+bug/1579033)).
- Fixed issues with the zoom tool under certain locales (#139, #133, [#1464855](https://bugs.launchpad.net/pinta/+bug/1464855)).
- Fixed issues when drawing on very zoomed-in images (#129, #133).
- Fixed issues where brushes could draw outside the selection ([#1775709](https://bugs.launchpad.net/pinta/+bug/1775709)).
- Fixed issues with the docking library ([#832395](https://bugs.launchpad.net/pinta/+bug/832395)).
- Fixed a bug where undoing a history item could set the background palette color to the foreground color ([#1888131](https://bugs.launchpad.net/pinta/+bug/1888131)).
- Fixed issues where the zoom level was not maintained when undoing a Crop to Selection ([#1888885](https://bugs.launchpad.net/pinta/+bug/1888885)).
- Fixed an error on newer Mono versions when opening URLs via the menu items under the Help menu ([#1888883](https://bugs.launchpad.net/pinta/+bug/1888883)).
- Fixed some occasional crashes on dragging and dropping or pasting into a new image ([#1838620](https://bugs.launchpad.net/pinta/+bug/1838620), [#1508777](https://bugs.launchpad.net/pinta/+bug/1508777)).
- Fixed issues where using the Rectangle Select tool after the Move Selection or Move Selected Pixels tools did not update correctly ([#1889647](https://bugs.launchpad.net/pinta/+bug/1889647), [#1473430](https://bugs.launchpad.net/pinta/+bug/1473430), [#1889774](https://bugs.launchpad.net/pinta/+bug/1889774)).
- Adjusted `Pinta.Install.proj` to simplify installing to a custom prefix ([#781836](https://bugs.launchpad.net/pinta/+bug/781836)).
