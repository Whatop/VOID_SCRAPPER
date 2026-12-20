VOID SCRAPPER - NEAR DEBRIS PARALLAX LAYER

Gameplay asset
BG_NearDebris.png: 1024x1024, transparent, seamless in both directions.
BG_NearDebris.aseprite: editable RGBA source, four layers, one frame.

Layers
Torn Hull Plates
Broken Ribs and Machinery
Tiny Asteroid Pieces
Metal Wear and Edge Facets

20 isolated objects: 14 metallic wreck fragments and 6 tiny asteroid pieces.
8 flat opaque colors; alpha is only 0 or 255. No anti-aliasing or gradients.
814 visible pixels; 99.9224% transparent. Largest object: 84 visible pixels.
Maximum wrapped object bounds: 14x13 pixels. Minimum anchor spacing: 166 pixels.
Some objects cross tile edges and continue on the opposite edge.

Previews
BG_NearDebris_TransparentRepeat_2x2.png: 2048x2048 transparent repeat.
BG_NearDebris_TilePreview_2x2.png: 2048x2048 composition over copied Far Space
and Mid Distance assets. The background and stars are preview-only.
BG_NearDebris_Native_480x270.png: native-size composite crop for readability.
Only BG_NearDebris.png is the standalone near-debris gameplay layer.

Suggested Unity import
Point filtering, Repeat wrapping, no mipmaps, uncompressed texture.
Keep this layer below gameplay sprites and use pixel-aligned scrolling.
No Unity assets, scenes, import settings, or gameplay were modified.

Validation
Reopened .aseprite: 1024x1024, 4 layers, 1 frame.
1,048,576 source-to-PNG pixel comparisons passed.
8,388,608 repeat-preview and 129,600 native-preview comparisons passed.
Opposing edges match for every layer and the flattened export.
All 20 connected objects counted with wrapping across tile boundaries.
Existing Input, Output, and Scripts files preserved by SHA-256 checks.
See validation.json, manifest.json, preservation.json, and reference_hashes.json.

Generation
Aseprite 1.3.18.6 CLI plus Lua; UTF-8 without BOM.
The existing PixelLab extension emitted its known handle-pose.lua dlg warning.
Aseprite completed successfully and all generated-asset checks passed.

Project helper: ArtTools\Aseprite\Scripts\Generate-NearDebris.ps1
Use -PreviewOnly for staging, or -OutputName 37_NearDebris_02 for a new revision.
The helper refuses existing output folders and checks reference hashes.
Copies of the scripts are included in this delivery's Scripts folder.
When running a delivery copy, pass -ToolRoot pointing to project ArtTools\Aseprite.