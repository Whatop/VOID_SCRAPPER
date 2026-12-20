VOID SCRAPPER - FAR SPACE

BG_FarSpace.aseprite             512x512 editable, four layers
BG_FarSpace.png                  512x512 opaque gameplay tile
BG_FarSpace_TilePreview_2x2.png   1024x1024 native 2x2 repetition, no gutters
BG_FarSpace_Native_480x270.png    native-size crop crossing both tile seams

Layers: Void Base; Nebula - Broad Clouds; Nebula - Faint Crests;
Sparse Distant Stars.
Seven flat colors; no antialiasing, interpolated colors, soft alpha,
dither, painted bloom, geometry, UI, ships, planets or asteroids.
58 tiny star groups / 64 pixels across the 512x512 tile.
The full opaque background is intentional. Individual non-base source
layers use binary transparency and can be edited or hidden in Aseprite.

Repeat on both axes. Use Point filtering, no mipmaps and no compression
for hard pixels. Keep parallax slow and use whole-pixel visual offsets.
The preview has no seam lines or labels baked into the artwork.
No Unity scene, material, gameplay or approved art was changed.

Validated in Aseprite CLI + UTF-8-without-BOM Lua:
- 0 opposing-edge mismatches, including all independent layers
- 262144 editable-source vs exported-PNG pixel comparisons
- 1048576 tile-preview pixel comparisons
- 129600 wrapped native-crop pixel comparisons
- exactly 7 colors; full-opacity export; binary-alpha source layers
- mean luminance 10.40/255; cloud coverage 32.96%; only 64 star pixels

The existing Aseprite PixelLab extension emitted its known handle-pose.lua
startup warning. Generation completed and all output checks passed.

Project output: ArtTools/Aseprite/Output/35_FarSpace
Repeatable generation: ArtTools/Aseprite/Scripts/Generate-FarSpace.ps1
The helper refuses to overwrite an existing output. Use -PreviewOnly for a
new Temp preview, or -OutputName 35_FarSpace_02 for a separate output.
Original references are copied to Temp before inspection and remain unchanged.