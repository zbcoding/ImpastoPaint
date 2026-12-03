# Impasto's OpenRaster files

`.ora` is Impasto's only lossless format: it is what Save produces for a layered
document, and what [autosave](../Pinta.Core/Managers/AutosaveManager.cs) writes to
`~/.config/Impasto/autosave/<pid>/`. It is a ZIP archive following the
[OpenRaster spec](https://www.openraster.org/), plus Impasto-only entries for what the spec
has no place for: editable text, shapes, effect and transform nodes, and layer masks.

Reader and writer both live in `Pinta.Core/ImageFormats/OraFormat.cs`.

## Archive layout

| Entry | Written by | Notes |
|---|---|---|
| `mimetype` | Impasto and every ORA writer | `image/openraster`, stored uncompressed. Must be first |
| `stack.xml` | Impasto and every ORA writer | Layer stack, top layer first; folders as nested stacks |
| `data/layer<i>.png` | Impasto and every ORA writer | One per user layer, in bottom-to-top index order. Raster pixels only, unmasked (see [Baking](#baking) for the exception) |
| `mergedimage.png` | Impasto and every ORA writer | The whole document flattened: objects, effects and masks included |
| `Thumbnails/thumbnail.png` | Impasto and every ORA writer | Longest side 256px |
| `data/impasto-text.xml` | Impasto only | Editable text objects. Omitted when the document has none |
| `data/impasto-shapes.xml` | Impasto only | Editable shape objects. Omitted when the document has none |
| `data/impasto-effects.xml` | Impasto only | Effect and transform nodes. Omitted when the document has none |
| `data/layer<i>-mask.png` | Impasto only | Layer `i`'s mask; `data/layer<i>-mask-hidden.png` when the mask is turned off |
| `impasto/manifest.xml` | Impasto only | Format version, writing app, and the features the file uses |

`<i>` is the layer's bottom-to-top index; every Impasto entry is keyed back to its layer by it.

## The layer stack

`stack.xml` is plain ORA: `<image w h version="0.0.5" generator><stack><layer opacity name
composite-op src visibility>`. Blend modes are translated to and from the standard
`composite-op` names, so a layer stack survives a round trip through any other ORA
application.

A layer folder is a nested `<stack name visibility>` around its layers. Impasto folders do
not nest, so on load a layer inside nested stacks from another application joins the folder
of its outermost one. Whether a folder was expanded is not saved; folders open expanded.

## Objects and nodes

An Impasto layer is raster pixels plus one ordered list of objects drawn on top of them, in
z-order: text, shapes, and modifier nodes (effects and transforms), which apply to everything
below them on the layer. The pixels go in `data/layer<i>.png`; the list is split by kind across
the three sidecar entries:

```xml
<impasto-shapes version="1">
  <layer index="0">
    <shape position="1" type="2" name="Ellipse 1" hidden="0" object-opacity="1" object-blend="0"
           outline="#000000ff" fill="#ffffffff" width="2" …>
      <arrow1 show="0" … /><arrow2 show="0" … />
      <point x="10" y="12" tension="0" />
      <clip><poly><pt x="0" y="0" />…</poly></clip>
    </shape>
  </layer>
</impasto-shapes>
```

`data/impasto-text.xml` has the same shape, with `<text>` elements holding the font,
colors, alignment, bounds, wrap width and one `<line>` element per line of the text engine.

`data/impasto-effects.xml` holds the modifier nodes:

```xml
<impasto-effects version="1">
  <layer index="0">
    <effect id="…" effect-name="Gaussian Blur" position="0" name="" hidden="0"
            object-opacity="1" object-blend="0">
      <param name="Radius" value="2" />
      <clip>…</clip>
    </effect>
    <transform position="2" …>
      <param name="…" value="…" />
    </transform>
  </layer>
</impasto-effects>
```

`id` is the effect's stable identifier; `effect-name` is only for display. Opacity on a node
is its strength, and its blend mode mixes the result back into its input.

Shared across all three:

- `position` is the object's index in the layer's single list. Each kind is read from its
  own entry, so without it a layer that interleaved text, shapes and nodes would reopen
  regrouped by kind, changing what is drawn over what and what a node applies to. An entry
  without `position` (older files) keeps the order its own entry listed it in, after the
  positioned objects.
- `name`, `hidden`, `object-opacity` and `object-blend` are read and written in one place
  (`WriteObjectCommon`/`ReadObjectCommon`), so the kinds can't drift.
- `<clip>` (shapes and nodes; text has none) is the frozen draw-time selection: without it,
  a shape or effect applied inside a selection comes back unclipped on reopen.

An effect whose `id` this build doesn't have (an uninstalled add-in, or a newer Impasto)
reopens as an inactive node that keeps its `id`, name and parameters, so re-saving the file
doesn't strip them.

## Masks

A mask is a separate grayscale PNG per layer. The layer's own PNG is written unmasked, so
the mask applies exactly once on load; the `-mask-hidden` name is how a turned-off mask
reopens turned off.

## Baking

A node is saved as a node only if its effect can be rebuilt on load: the effect must claim
`SurvivesSaveAndReload`, and every one of its settings must be serializable. Otherwise the
node is baked:

- The node and everything below it on the layer are rendered into `data/layer<i>.png`.
  Objects and nodes above it are written as usual and reopen editable, with their `position`
  counted from just above the baked part.
- If that baked part includes a text or shape object, the whole layer is written as its
  finished composite (mask included), with no sidecar or mask entries of any kind for it,
  so nothing is drawn twice on load.

## The manifest

```xml
<impasto-manifest version="1" app="Impasto" app-version="…" features="layer-effects layer-masks" />
```

`features` lists what the file uses, so a reader can tell without parsing every entry;
absent features are not listed. `version` is Impasto's own sidecar layout version,
independent of the OpenRaster version in `stack.xml`. Impasto writes the manifest but does
not read it yet.

## Compatibility

- **Other ORA applications read Impasto files correctly.** Unknown entries are ignored, and
  objects, effects and masks still appear in `mergedimage.png` and the thumbnail. What they
  lose is editability, and the individual `data/layer<i>.png` files hold only raster pixels:
  an application that rebuilds the image from the layer stack shows the layers without their
  objects, effects or masks. Folders appear as layer groups.
- **Impasto reads other applications' ORA files correctly.** The Impasto entries are
  optional; without them a document is simply all raster.
- **Round-tripping through another editor drops the objects, nodes and masks**, since it will
  not rewrite the Impasto entries. Rasterize before handing a file off if that matters.

## Opening files from others

`.ora` files get shared, so the reader treats every file as hostile:

- XML entries may not declare a DTD (no entity expansion, no external references) and are
  capped at 16M characters.
- Layer and mask images must be PNGs (checked by signature, so no other image decoder ever
  sees them), with a header size Impasto can hold, read only up to that size.
- Canvas size must be one Impasto can create, and layers, masks and effect nodes together
  must fit the same memory budget Photoshop documents get.
- Numbers are range-checked: a malformed, NaN or out-of-range value falls back to its default
  or is clamped. Effect settings are held to the minimum and maximum the effect declares.
- Names are cut to 255 characters.
- Nothing in a file names code to run: an effect is looked up among the ones this build
  registers, and an unknown one stays inert.

A file that breaks a size or memory limit is refused with an error; a single bad value just
loads as its default.

## Adding to the format

Bump an entry's `version` attribute only when old Impasto builds would misread a new file.
Adding an attribute or element doesn't need it: every attribute is read through
`GetAttribute (element, name, default)`, and unknown elements are skipped, so an older file
missing it, or an older build ignoring it, both keep working.

Every new attribute needs its write, its read and its default. A value written but not read
back is silently lost on reopen, and the round trip is the only thing that catches it.

A new value read from a file needs a range too: read it through `ReadInt`, `ReadDouble` or
`ReadEnum`, never a bare `Parse`.
