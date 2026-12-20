VOID SCRAPPER - CURSE DEBUFF / STATUS VFX PACK

Four compact player-centered effects: 4 editable Aseprite sources, 4 tags,
20 frames. Transparent PNG horizontal sheets and JSON timing/import metadata.
The player, projectile, pickup, and background references appear ONLY in previews.

ANIMATIONS
VFX_Player_Curse_StatusLoop
  32x32, 6 frames at 160ms each, 960ms loop.
  Broken violet brackets, a few displaced packets, and dark cuts.
  45 visible pixels maximum, no white flashes, two pixel changes at loop seam.

VFX_Player_Curse_Activation
  48x48, 5 frames, 45/55/65/70/35ms, 270ms total.
  Distant fragments contract and attach; the brackets briefly lock onto the player.
  Peak 66 visible pixels and four white-violet feedback pixels.
  Ends transparent for handoff to StatusLoop.

VFX_Player_Curse_Tick
  32x32, 4 frames, 40/55/65/40ms, 200ms total.
  Two opposing broken brackets and packets briefly misalign, then settle away.
  Peak 34 visible pixels, two white-violet feedback pixels. Ends transparent.

VFX_Player_Curse_Release
  48x48, 5 frames, 55/65/70/75/45ms, 310ms total.
  Pressure opens outward; broken links separate into dim residual pixels.
  Peak 36 visible pixels, no white flash. Ends transparent.

EDITABLE LAYERS
Broken Brackets
Corrupted Packets
Void Splits
White Feedback

PALETTE
151223, 35204F, 603785, 9650C1, CF77EB, F0B3FB, FCE9FF.
All six energy tones match the approved Purple Core source.
Dark cuts remain inside tiny fragments; they never cover the ship.
Hard integer pixels, binary alpha, no anti-aliasing or smooth gradients.
No NULL boss geometry, large core flashes, full-screen distortion, or smoke.

ALIGNMENT / READABILITY
Centered pivot for every asset. Designed around the existing 16x16 square player.
A 20x20 central exclusion window stays transparent on EVERY layer and frame:
  32px canvas: x6..25, y6..25.
  48px canvas: x14..33, y14..33.
An additional 8px-wide forward channel is clear above that window.
Keep the effects aligned with the square player; independent arbitrary rotation
could rotate a fragment into the square's corners and needs runtime checking.
Place effects below projectiles and pickups in the rendering order.
Optional baseline rectangular traces should yield to the debuff while it is active.

SUGGESTED PLAYBACK
Apply once, then StatusLoop while cursed. Trigger Tick only on meaningful updates;
it can briefly replace StatusLoop, then resume it. Stop the loop before Release.
Each one-shot includes its final transparent frame. No random per-frame noise.
Do not play every sheet as a loop. No Curse logic or timings are implemented here.

UNITY IMPORT
Slice sheets by their full 32x32 or 48x48 cells; do not trim.
Point filter, Clamp wrapping, no compression, no mipmaps, Full Rect mesh, 32 PPU.
Pivot (0.5,0.5). JSON frameTags use zero-based frame endpoints.
Keep authored frame durations. Runtime sorting and behavior still need integration.

PREVIEWS
CurseStatus_ContactSheet.png: all frames, nearest-neighbor enlargement,
unchanged player included only for scale. Loop/Tick are 3x; Apply/Release are 2x.
CurseStatus_Native_480x270.png: all four states at native size, with approved
cool player shots and a credit pickup to assess combat contrast.
CurseStatus_Sequence_480x270.gif: 33-frame application, loop, tick, release review.
These are art compositions, not Unity runtime captures.

VALIDATION
Reopened 4 sources; verified 20 frames, 4 tags, durations and four editable layers.
33,280 source-to-PNG and 133,120 editable layer pixel comparisons passed.
40,000 clear-center pixel checks and 5,120 player preservation comparisons passed.
Binary alpha, palette, firing-channel clearance, canvas margins, one-shot cleanup,
brightness hierarchy and loop seam checked. White flashes absent from the loop.
Source/reference hashes checked; approved art remains unchanged.
See validation.json, manifest.json, reference_hashes.json, preservation.json.

WORKFLOW
Aseprite 1.3.18.6 CLI + Lua, UTF-8 without BOM. Source copies only.
The pre-existing PixelLab handle-pose.lua dlg warning appeared at startup;
Aseprite completed and all generated-asset validation passed.
Project script: ArtTools\Aseprite\Scripts\Generate-CurseStatusVFX.ps1.
Use -PreviewOnly for staging or -OutputName 39_CurseStatusVFX_02 for a new revision.
The script refuses existing output directories and verifies reference hashes.
Delivery copies are under Scripts; pass -ToolRoot pointing to project
ArtTools\Aseprite when running from that folder.
No Unity scenes, prefabs, shaders, settings, or gameplay code were modified.
