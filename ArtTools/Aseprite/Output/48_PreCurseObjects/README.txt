VOID SCRAPPER / 48_PreCurseObjects
ART PRODUCTION + DEVELOPER HANDOFF / 2026-10-18

Status: 12 additive non-pixel object masters and 12 transparent exports.
Art checks completed; Unity import, binding, runtime behavior and human acceptance are NOT established.
The current local tree, not HEAD or an earlier integration report, determined this inventory.

START HERE
  pair-manifest.json              Exact original GUID/fileID/rect -> new source/export map.
  anchor-map.json                 Inherited craft firing/exhaust and interaction anchor coordinates.
  STATE_COVERAGE.txt              Sequence, reward definitions, ship-selection matrix and scope gaps.
  Evidence/art-validation.json    Measured bounds, alpha, silhouette and world-size checks.
  Evidence/preservation.json      Starting-tree hash comparison and Git-status comparison.
  Previews/mockup-provenance.json Camera, poses, scales, retained HUD crops and mockup limitations.

All paths below are relative to this folder unless explicitly prefixed Assets/ or ArtTools/.
Every named output uses Sources/<name>_Smooth.aseprite and Exports/<name>_Smooth.png.
Each master has independent silhouette/material/identity/detail layers. Sources/construction.json
also retains curve/plane construction geometry. No bitmap blur or enlarged pixel bitmap is a
production layer. Aseprite rasterizes fitted continuous contours and material shading; simple
case, credit, repair, shield-cell and core planes are explicitly constructed. This follows the
subdued, layered non-pixel material treatment of environment pack 47 without changing that pack.

DELIVERED BODY ART / EXACT RETAINED PIXEL COUNTERPART
Name                  Pixel reference basename      Old -> new canvas    Old -> new PPU  Native canvas
Device_SignalRelay    Event_UnknownDevice.png        32x32 -> 256x256       100 -> 800      23.04x23.04
Core_Purple           PurpleCoreActive.png           64x64 -> 512x512        32 -> 256      73.60x73.60
Craft_MachineGun      MuchineGun.png [sprite rect]   32x32 -> 256x256        32 -> 256      24x24
Craft_Shotgun         Shotgun.png [sprite rect]      32x32 -> 256x256        32 -> 256      24x24
Craft_Sniper          Sniper.png [sprite rect]       32x32 -> 256x256        32 -> 256      24x24
Harvest_Supply01      container1.png                 64x32 -> 512x256        32 -> 256      64x32
Harvest_Wreck03       high_value_debris3.png         64x64 -> 512x512       100 -> 800      20.48x20.48
Resource_Credits      Pickup_Credit.png              16x16 -> 128x128        16 -> 128       8.96x8.96
Resource_Scrap        Pickup_Scrap.png               16x16 -> 128x128        32 -> 256       4.64x4.64
Resource_Alloy        AlloyPlate.png                 64x64 -> 512x512       128 -> 1024      4.96x4.96
Resource_Heal         Pickup_Heal.png                32x32 -> 256x256        32 -> 256      10.24x10.24
Item_ShieldCell       03_rf_shield_cell.png           64x64 -> 512x512       100 -> 800      20.48x20.48

Native canvas means full untrimmed body canvas at 480x270, normal camera orthographic size 4.21875,
and rest transforms. Visible silhouettes are smaller. Bob/pulse, cinematic focus, hit punch and
other live motion can change the instantaneous presentation; these are not authored animation states.

REUSE AND SOURCE REVIEW
Approved pack 19 editable Credit, Scrap and Heal sources were opened in Aseprite; their first frames
match the bound pixel exports. The core active source in pack 02 and Shield Cell in pack 46 were also
opened and compared. Their current production PNGs are retained, not re-exported or overwritten.
Pack 45 Tutorial_Craft_Normal, Supply_01 and Wreck_03 masters were opened and visually reviewed.
They are prepared alternatives, NOT the current Tutorial body bindings. This pack therefore maps to
the current Space Kit sprites instead. It does not silently promote pack 45 or produce all its variants.
No exact editable original for the current Space Kit ship sheets, relay, container, wreck or AlloyPlate
was verified. Their production PNGs are authoritative retained references; the manifest says so.
References/Editable_Sources_Inspection.png records the editable-source inspection.

RUNTIME INTEGRATION CONTRACT — DEVELOPER WORK, NOT IMPLEMENTED HERE
1. Drive style from actual possession of the persistent 45_pixel_curse trait. Keep the existing
   PlayerVisualStateController/RunTraitAcquisitionService/PermanentProgress authority. TutorialStep
   values in the inventory describe visibility only. Scene names, elapsed time, checkpoint numbers,
   entering an interaction radius, or a failed acquisition are not evidence of Curse possession.
2. Resolve the existing visual identity first, then select its non-pixel or retained pixel body.
   Preserve selected-ship and weapon fallback behavior; MachineGun has a separate explicit normal
   body override. Ensure PlayerShipVisualController.VisualChanged and PlayerVisualStateController
   cannot repeatedly overwrite one another's selected art.
3. Preserve the approved player transformation: the 32x32 normal craft becomes the existing
   16x16 CurseBase square at PPU32, same owner transform. That intentional 24px -> 12px canvas change
   is not a mapping defect to compensate. No post-Curse body is created or redesigned here.
4. Relay: swap only the same live body SpriteRenderer 511745484. Preserve its cyan rest tint,
   interaction anchor and separate tutorial-purple pulse effect. Its used state does not require
   a damaged body. Core: select the smooth body while uncursed; keep reveal, input availability,
   hit contribution, idle float, pulse renderer, transfer tween and alpha under TutorialFlowController.
   On successful acquisition the core is consumed/hidden. Do not leave a pixel core at its old position.
5. Harvest: preserve the one bound intact body per target. Health/hit/explosion/death are current
   behavior, not new damage sprite stages. Preserve the Tutorial supply instance's scale=1 override;
   prefab default=0.5 is not its native Tutorial presentation. The spawned high-value wreck is at
   the Flow's configured (0,0), not the prefab's editor placement.
6. RewardPickup: choose after pickup kind/currency initialization, and again when possession changes
   for a still-live instance. OnEnable can run before InitializeCurrency/InitializeHeal and carry the
   previous pooled kind. Reset the body selection for every reuse; do not reuse a stale cached sprite.
   Preserve cached base transforms, 30-second lifetime, attraction/cargo/full-health rules, per-kind
   visual multipliers, bob/pulse and Alloy tint. Never multiply scale by eight to use a larger source.
7. Shield Cell: supply a world-pickup presentation mapping keyed to rf_shield_cell. Its definition.Icon
   also serves inventory/UI; do not globally replace that catalog binding with this smooth body.
   Preserve rarity bubble and input prompt ownership. No catalog or UI state change is part of this pack.
8. Keep every body separate from interaction text, radar markers, bubbles, reticles, warnings, selection
   rings, projectiles and existing effects. No text, fonts, animation timings, transition effects or
   new mechanics are delivered. Preserve originals and their GUIDs when importing additive textures.

IMPORT AND ANCHORS
- New textures: Sprite (2D/UI), Single, Center pivot (0.5,0.5), Full Rect mesh, Clamp, alpha transparency,
  sRGB, no mipmaps, uncompressed, no platform downscale below authored dimensions. Use each manifest PPU;
  there is no global PPU for this pack. Start smooth textures with Bilinear, retain existing pixel filters.
- Source dimensions and PPU both increase eightfold; world canvas is exactly unchanged for each pair.
  Do not crop to alpha bounds, SetNativeSize, rotate atlas sprites or shift renderer transforms.
- The three ship sheet entries serialize custom pivot (0,0) but alignment=Center (0). The effective
  center pivot is used here; do not copy the inactive custom pivot as a bottom-left anchor.
- Craft forward remains Unity +Y / image up. FirePoint and both MG muzzles, exhaust anchors, interaction
  positions and pickup centers are unchanged. anchor-map.json gives numeric inspection coordinates.
- Relay and Alloy alpha bounds touch an original canvas edge; Sniper touches the bottom. The same
  edge contact is inherited, not new cropping. Use Clamp and safe atlas gutter rules; do not add visible
  padding that changes normalized bounds or PPU. Alpha bounds checks establish no newly expanded crop.

NATIVE REVIEW / OBSERVATIONS
Previews/Body_Pairs_Inspection.png shows retained pixel and smooth artwork, then their actual rest
footprints with current tint. Previews/Craft_Anchor_Inspection.png overlays inherited anchors for review.
Ten 480x270 PNGs include the full staged inventory, persistent relay, core consumption, conditional
pickup persistence and retained pickup-bubble context. Each has a nearest-neighbor 4x inspection view.
Comparison boards keep camera, position, orientation and owner scale identical. The only state-pair
exceptions are the approved player square transformation and the absorbed core disappearing.

The inventory composition is a staged readability sheet, NOT a reachable single Tutorial checkpoint.
The pixel-reference inventory is NOT a claim that the harvest targets or core survive acquisition.
The existing far-space image is held fixed to isolate object changes. Actual environment switching
belongs to pack 47. HP/resource UI pixels come from an existing native capture for overlap reference;
they do not certify current live values. Full composition provenance is recorded beside the previews.

Craft bow, cockpit and gun/wing masses remain distinct; the long Sniper nose and Shotgun rear housing
retain their orientations. The supply face is less noisy while its cyan corners and orange side bands
remain. Relay triangle/shards and the purple core diamond remain recognizable; runtime tint darkens the
relay substantially and is deliberately not compensated in the bitmap. Credit/repair-case/cell symbols
are continuous planes. Scrap and Alloy remain extremely small (4.64 and 4.96px canvases): their tiny
material/shape distinctions cannot be certified from static body images. Existing 20.48px pickup bubbles
help locate and color-code them; WithBubbles previews retain those original assets. Confirm identification
while moving, overlapping and attracting in Play Mode. No unapproved enlargement was made to conceal this.

Smooth source art does not guarantee smooth output. Saved Tutorial camera has no target texture,
orthographic size 4.21875; current UniversalRP render scale is 1 and project default output is 1920x1080.
These saved values are not a measurement of the user's live Game view, window or runtime render path.
Review both 480x270 and the actual output window at 100%. Compare Coverage_Smooth_DirectOutput_1920x1080
against the 4x-nearest native proof: a low-resolution render target/upscale still looks pixelated despite
smooth contours. Check renderer material sampling, filtering, any runtime camera/RT override, atlas and
canvas behavior before claiming the presentation contract is satisfied. Do not silently change camera,
player scale, resolution or pixel-path filtering.

CHECKS EXECUTED
- Read current Tutorial sequence, selected ship/weapon consumers, scene overrides, reward definitions,
  spawned/pool consumers, pixel imports and source packs 19/45 (plus relevant 02/46 and style reference 47).
- Opened 8 existing editable masters without saving them. Wrote only this additive pack.
- Reopened every new .aseprite in Aseprite, flattened frame 1 and compared every RGBA pixel to its PNG.
  All 12 agree. All have one static frame and zero tags; no animation timing is approved by default duration.
- Measured 8x dimensions/PPU ratios, effective pivots, exact normalized bounds, RGBA transparency,
  partial edge alpha, material color counts, source-grid silhouette overlap and alpha centroid differences.
  See Evidence/art-validation.json and final-validation.json for actual results, not assumptions.
- Visually inspected source-reference boards, final body pairs, native compositions, retained bubbles,
  anchor overlay, consumption/persistence comparisons and magnified output.
- Hashed the starting 17,184-file preservation baseline and compared it after production, including
  original ArtTools artwork, Assets/.meta, ProjectSettings, Packages and design docs. See preservation.json.
- Aseprite CLI emits an existing PixelLab handle-pose.lua:58 dlg warning. The processes return success;
  independent reopen/export comparisons succeed. This warning is not reported as a Unity check.

NOT EXECUTED / REQUIRED DEVELOPER ACCEPTANCE
No Unity import, compile, Test Runner, new Play Mode capture, full-speed play or human acceptance was
performed. The old capture is inspection context only. This art pass changes no scene/prefab/code/catalog,
localization, binding, GUID, gameplay, original artwork, background, meteor, audio or approved player/VFX.
No commit or push. Remaining pixel enemy/bullet/VFX gaps are recorded in STATE_COVERAGE.txt.

After additive integration, run relevant asset/reference and state regression tests, then native 480x270
full-speed Play Mode and actual-window review. Cover:
  * fresh uncursed entry, saved Curse entry, Tutorial re-entry/death reset and scene transitions;
  * all selected-ship/weapon paths, fallback IDs, final player override and unchanged firing/exhaust anchors;
  * actual successful Curse grant, interrupted/failed acquisition, persistent relay and consumed core;
  * live resource selection, Heal/Credits/Scrap/Alloy pooled reuse in both directions and across Curse;
  * initialization order, 30s expiry, collection, Shield Cell world-only mapping, prompt/rarity separation;
  * alpha/material/tint, runtime bob/pulse, core reparent/restore, scale restoration and disable/destroy cleanup;
  * movement, combat targeting, projectile/warning/interaction overlap, low-resolution sampling and cleanup.
Do not infer any of those outcomes from these offline previews or static integrity checks.

REPRODUCIBILITY
Use the installed Aseprite CLI through Tools/run_aseprite.py (hidden process). Tools/prepare.py creates
the curve/plane plans; run_aseprite.py build.lua authors only this pack; Tools/package.py measures/maps
and composes offline previews; Tools/validate.py checks the delivered package and preservation baseline.
Do not run a full existing-pack rebuild. Do not rerun baseline.py: it is the original immutable snapshot.

