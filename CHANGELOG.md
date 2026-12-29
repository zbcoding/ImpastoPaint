# Change Log

All notable changes to this project will be documented in this file.

## Impasto - [Unreleased](https://github.com/zbcoding/ImpastoPaint/compare/v0.8.3...main)

Changes for the next release go here.

## Impasto - [0.8.3](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.8.3) - 2026-12-29

### Fixed

- Thin dark horizontal lines no longer appear over transparent areas of the canvas while
  painting or erasing at a fractional display scale.
- At zoom levels such as 110%, 125% and 150%, one-pixel details no longer change width beside a
  brush stroke at a fractional display scale.

## Impasto - [0.8.2](https://github.com/zbcoding/ImpastoPaint/releases/tag/v0.8.2) - 2026-12-14

### Changed

- On Linux, Impasto uses GTK's GL renderer unless `GSK_RENDERER` names another, such as
  `GSK_RENDERER=vulkan` for GTK's own default. With the Vulkan renderer, brush strokes ran at
  half the frame rate on some drivers (NVIDIA with fractional display scaling).

### Fixed

- GTK no longer warns "Locale not supported by C library" at startup and falls back to the
  C locale.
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

