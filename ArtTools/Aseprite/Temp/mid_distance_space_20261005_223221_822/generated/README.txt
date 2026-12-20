VOID SCRAPPER - MID DISTANCE SPACE

BG_MidDistanceSpace.aseprite
  Editable 512x512 tile, four separate layers.
BG_MidDistanceSpace.png
  Transparent gameplay tile. No far background is baked in.
BG_MidDistanceSpace_TransparentRepeat_2x2.png
  Transparent 1024x1024 repetition proof with no gutters or labels.
BG_MidDistanceSpace_TilePreview_2x2.png
  1024x1024 preview composited over a copied, offset BG_FarSpace.png.
BG_MidDistanceSpace_Native_480x270.png
  Native-size composition crossing both tile seams, for art review only.

LAYERS
Medium-Distance Stars: 40 sparse point-star groups, 1-3 pixels across.
Blue Micro Debris: 14 dim tiny particles.
Gray Salvage Flecks: 12 irregular particles.
Tiny Asteroid Fragments: 6 small flat-shaded fragments.
The largest wrapped fragment is 7x5 pixels (19 occupied pixels).

Eight opaque blue/gray palette colors plus transparency.
171 occupied pixels out of 262144: 0.06523% coverage / 99.93477% transparent.
No soft alpha, antialiasing, smooth gradients, bloom, large objects or UI.
The far-space clouds belong only to the opaque review previews.

PARALLAX
Repeat on both axes using Point filtering, no mipmaps and no compression.
Place this transparent layer above Far Space and below gameplay sprites.
Use a restrained scroll speed and whole-pixel visual offsets.
No Unity scene, material, gameplay or approved art was changed.

VALIDATION
Aseprite 1.3.18.6 CLI + UTF-8-without-BOM Lua.
0 opposing-edge mismatches in the main tile and each editable layer.
262144 saved Aseprite/PNG pixel comparisons.
2097152 transparent/composited tile-repeat pixel comparisons.
129600 native wrapped-crop pixel comparisons.
Wrapped connected-component check: 72 components; maximum 7x5 pixels.
All original Input/Output/Scripts files remained unchanged.

The existing PixelLab handle-pose.lua startup warning appeared;
generation completed and all saved-output validation passed.

Project output: ArtTools/Aseprite/Output/36_MidDistanceSpace
Repeatable helper: ArtTools/Aseprite/Scripts/Generate-MidDistanceSpace.ps1
Run with -PreviewOnly to stage a new Temp review. For a separate published
version, use -OutputName 36_MidDistanceSpace_02. Existing output is never overwritten.