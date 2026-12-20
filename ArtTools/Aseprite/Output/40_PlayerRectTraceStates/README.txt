VOID SCRAPPER - PLAYER RECTANGULAR TRACE / ERROR ACCENT STATES

Quiet player-centered presentation accents, extending the established trace family.
5 editable Aseprite sources, 3 loop tags per source, 60 total frames.
All gameplay frames are 32x32 with transparent backgrounds.
Existing pack 34_PlayerRectTrace and the Curse pack remain unchanged.

STATES - FOUR FRAMES EACH
Idle: 300ms per frame, 1200ms loop.
  Two thin corner marks, two locator pixels, one small drifting scan packet.
  14 visible pixels. No white flashes.

Active: 220ms per frame, 880ms loop.
  Four short corner brackets with a restrained moving emphasis node.
  26 visible pixels; at most one near-white pixel per frame.
  The frame does not rotate; only the tiny corner emphasis changes.

Disabled: 400ms per frame, 1600ms loop.
  Detached dim traces with a persistent 4x4 lock marker below the ship.
  21 visible pixels, lower total luminance than Idle in every palette.
  The lock never disappears during the loop. No white flashes.

Five tint variants: Neutral, Green, Orange, Blue, Purple.
The first four palette slots reuse the approved trace family's region palettes.
Two shared desaturated slots (202A33, 42515B) keep Disabled subdued in every region.
Every tint has identical geometry and timing. Purple remains a passive region
accent; use the dedicated Curse status effect when the actual debuff is active.

SOURCE / EXPORT LAYOUT
VFX_Player_RectTraceStates_<Palette>.aseprite
  Frames 1-4: Idle; 5-8: Active; 9-12: Disabled.
  Layers: Rectangular Traces, Scan Nodes, Blocked State Marker.
VFX_Player_RectTraceStates_<Palette>.png
  Master horizontal strip, 384x32, containing all 12 frames.
Separate _Idle.png, _Active.png, _Disabled.png strips: 128x32 each.
Each source also has a JSON with frame rectangles, duration and tag metadata.
JSON frameTags are zero-based; clips first/last are one-based.

ALIGNMENT / COMBAT READABILITY
Designed around the unchanged 16x16 square player.
Keep all effect canvases centered on the player with pivot (0.5,0.5).
The central x6..25, y6..25 region stays transparent in every layer and frame.
An 8px forward shooting channel x12..19, y0..5 is also clear.
Keep traces aligned to the square; arbitrary independent rotation needs runtime
review because it can rotate a corner mark toward the player's square silhouette.
All lines have hard pixel edges, binary alpha and no smooth gradients.
No thick surrounding border, filled aura, shield or body overlay is included.
All states use fewer pixels than the approved Curse status loop.

SUGGESTED UNITY USE
Point filtering, Clamp wrapping, no compression, no mipmaps, Full Rect, 32 PPU.
Slice full 32x32 cells; do not trim. Play one state and one palette at a time.
All three states loop; do not play the complete master strip as one animation.
Prefer the dedicated Curse status effect while cursed rather than stacking both.
Place accents beneath projectiles and pickups. No gameplay state logic is included.

REVIEWS
PlayerRectTraceStates_ContactSheet.png: neutral animation frames at 3x,
native-size samples, and all five Active palettes.
PlayerRectTraceStates_Native_480x270.png: native player scale with approved
projectile and credit references. Player and context are preview-only.
PlayerRectTraceStates_Motion_480x270.gif: 4.8-second event-aligned timing sample.
The motion review is a sample, not a synchronized seamless cycle of all three
different animation periods. Each exported source loop is separately validated.
These are art review compositions, not Unity runtime captures.

VALIDATION
5 sources reopened: 60 frames, 15 tags, 3 editable layers per source.
61,440 source-to-master PNG pixel comparisons passed.
61,440 per-tag export comparisons and 184,320 layer comparisons passed.
15,360 comparisons confirmed the player remains pixel-identical in composites.
Checked binary alpha, palette, frame timing, canvas edges, clear center, forward
channel, matching tint geometry, continuous lock and state brightness hierarchy.
Adjacent/seam changes: Idle 6 pixels; Active and Disabled 4 pixels.
All original Input, Output and Scripts files verified unchanged by SHA-256.
See manifest.json, validation.json, reference_hashes.json and preservation.json.

REBUILD
Aseprite 1.3.18.6 CLI + UTF-8 without BOM Lua. Reference copies only.
The existing PixelLab extension printed its known handle-pose.lua dlg warning;
generation completed successfully and generated-asset validation passed.
Project helper: ArtTools\Aseprite\Scripts\Generate-PlayerRectTraceStates.ps1.
Use -PreviewOnly for staging, or -OutputName 40_PlayerRectTraceStates_02
for a new revision. The helper refuses existing output folders.
Copied scripts are provided in Scripts. When using those copies, pass -ToolRoot
pointing to the project's ArtTools\Aseprite directory.
No Unity scenes, prefabs, sprites, import settings, code or gameplay were changed.
