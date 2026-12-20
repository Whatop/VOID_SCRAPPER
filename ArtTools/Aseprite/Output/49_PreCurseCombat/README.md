# Pre-Curse combat art — pack 49

Art production and developer handoff, 2026-10-18. Additive work from the current local working tree. **No production integration or Unity acceptance is claimed.**

Delivered **18 layered Aseprite masters, 48 static/timeline frame exports, and 12 horizontal animation sheets**. The three pack-48 player bodies are reused, including their current production imports. This closes the verified fresh-Tutorial combat raster work and the three selected-weapon paths; it does not certify that every narrative effect or every prepared equipment combination is non-pixel.

Start with `Previews/Combat_Pairs_Inspection.png`, `Previews/Animation_Timelines.png`, `ASSET_MAP.md`, and `combat-manifest.json`. Every new file is under this pack. `Sources/construction.json` retains editable geometric construction in addition to the actual layered `.aseprite` masters.

## What was produced and reused

| Coverage | Delivered artwork |
|---|---|
| Basic enemy | One static hull, preserving the offset gun, green cockpit, neutral armor and red faction panels |
| Projectiles | Compact MG, individual SG pellet, elongated Sniper, red/orange Basic enemy projectile |
| Muzzles | Three player one-shots and a **Basic-only** light-muzzle copy of the currently shared reference |
| Impacts | Light/MG, heavy/SG, precision/Sniper; existing blank cleanup frames retained |
| Player damage and dash | Generic hit and normal dash frame sets |
| Player death | Four smooth panels matching the currently bound four square fragments; no new breakup topology |
| Craft bodies | Pack 48 MG, Shotgun and Sniper sources/exports, hash-identical to current integrated imports |
| Exhaust and enemy bullet impact | Existing smooth Flare, EM Cloud and Explosion particle textures/materials reused |
| Arrival, hit flash, death burst, charge line | Existing continuous geometry or body-alpha sampling; no replacement raster needed |

The new art uses curve-defined contours, controlled gradients and separate material/energy layers. Production sprites were painted and exported in Aseprite; source pixels were construction measurements, not enlarged or blurred production paint. Original pixel artwork remains the pixel authority.

`state-coverage.json` records new/reused/procedural/excluded and unresolved cases individually. It explicitly distinguishes the Shield Cell's armor from ComponentShieldPassive. The teaching cell grants 8 Armor with no effect prefab. Its damage feedback uses the ordinary player hit path. The fresh Tutorial has no active component shield; the hidden boss shield trait is rejected by deployment initialization. No shield bubble or new activation effect was invented. The saved Shotgun shockwave is locked; no new shockwave raster was produced.

## Current-tree evidence and effective behavior

`TutorialFlowController.EnsureFreshTutorialRun` uses the saved selected ship and weapon to start a fresh Normal run. Normal and high-value salvage precede the Shield Cell teaching, followed by combat, signal/core interaction and acquisition. `SpawnGuaranteedCombatGroup` has **two references to the same Enemy_Basic prefab** (GUID `a69d9f77d4313b244b3a17fd1c67de4c`), at (-2.75, 1.75) and (2.75, -1.5). These are two instances, not two enemy designs. Their rewards are disabled. No Raider roster or boss art was produced.

EnemyBaseAI applies Basic_enemy data to EnemyAttack: effective attack range 6, interval 1.2 seconds, one projectile, zero spread, standard ranged attack. Projectile_Enemy supplies speed 8, range 8 and lifetime 2. Its null impact override **falls back** to PF_FX_Hit_Enemy in Bullet.Initialize; it does not erase the fallback. The particle impact is already smooth. EnemyHealth uses body flash and procedural death, not a new damaged hull or a bound explosion clip.

The three player weapons have explicit ProjectileDefinition overrides matching their weapon assets. Unmodified baseline values are MG: interval .1, speed 14, range 9, lifetime 1, spread 6; SG: interval .85, six pellets, speed 12, range 8, lifetime 2, spread 40; Sniper: stationary full charge 1.2, minimum .15, speed 22, range 16, lifetime 1. SG uses center-weighted distribution (exponent 1.55), jitter ±1.25°, speed variation ±4%, range variation ±3%. MG homing is enabled in its current definition. The art does not change any of these or claim guaranteed hits. Actual equipment modifiers remain authoritative, including width, tint, projectile count and conditional effects.

PlayerShipVisualController disables the legacy body Animator. Pack-48 static bodies are therefore the baseline. The explicit MG normal-body override still applies to MG weapon selections; other selected-ship fallback behavior remains unchanged. SniperStreak is an inactive child and is not a missing active effect. Enabled PlayerThrusterVFX and EnemyThrusterVFX2D emit the smooth particle prefab even though old exhaust Animators are disabled.

Evidence snapshots are in `Evidence/owners.json`, `renderers.json`, `transforms.json`, `images.json`, `clip-timing.json`, and `source-inspection.json`. A graph reference alone is not an active-consumer assertion; the coverage manifest is the scoped result.

## Integration ownership

The current tree already has `CursePresentation.TryGetState`, `CursePresentationPalette`, and pack-47/48 production imports. Reuse this projection of **loaded PermanentProgress possession**. Unknown/unloaded progress is not proof of Curse absence. Never key art to scene, TutorialStep, time, or a guessed checkpoint.

Static pairs can use the existing fixed-sprite presentation convention. **Animated pairs need frame-aware integration in their existing frame owners.** CurseSpritePresentation is currently a fixed-sprite component; simply placing it beside an Animator would create competing writers. PhaseCombatVfx.Sample and the projectile/impact/dash/hit clip paths must continue to select the correct canonical pixel frame, then resolve its paired presentation without resetting elapsed time. Preserve source frame identity: passing an already resolved smooth sprite back as the canonical pixel key cannot restore the intended pixel frame.

The Basic light muzzle currently samples frames from the Raider heavy-muzzle sheet. **Do not add an unrestricted global heavy-muzzle frame replacement or replace that shared sheet.** Scope these new copies to EnemyLightMuzzle/Basic's consumer. Preserve unrelated boss uses and all post-Curse original bindings. Apply the same care to shared GenericHit and particle prefabs.

Refresh live and pooled bodies/frames on actual possession changes, and resolve style again on each lease. Do not restart an Animator, extend expiry, reset projectile motion, rescale colliders, or replay a one-shot to achieve the style switch. Arrival ghosts, white-flash overlays, retained projectiles and already active effects need lifecycle tests. PlayerVisualStateController retains final body ownership and the intentional craft-to-CurseBase square transformation.

## Dimensions, pivots and timing

`ASSET_MAP.md` lists sources, exports and sizes; `combat-manifest.json` gives **every old GUID/fileID, sheet crop, exact key time, new frame, normalized bounds, renderer fileID, scale and attachment**. `anchor-map.json` records the player and enemy fire/exhaust points.

Every new canvas and PPU are both 8× the current raster counterpart. Most new sprites use PPU 256; Basic's 512×512 hull uses PPU **512**, preserving its existing 64 PPU reference and .6 root scale. Never use a blanket PPU32 import. At native resolution, player body canvas is 24px, Basic hull canvas 19.2px, player projectile canvas 16px, Basic projectile canvas 16px, Basic muzzle canvas 11.52px, and death-panel canvas 4.8px. Visible alpha is smaller than the canvas.

Player muzzles: source forward **+Y**, pivot (.5, .1875), 128×128 canvas, top-left anchor (64, 104), existing **−90° correction**. Basic light muzzle: **+X**, pivot (.125, .5), .18 prefab scale, no extra correction. Basic bullet: +Y and −90°, .5 root scale. Dash pivot is (.75, .5). Do not recenter tight bounds or move the owner's firepoints to fit artwork.

| Animation | Current exact key starts, seconds | Owner release / stop |
|---|---|---|
| MG projectile loop | 0, .08, .16 (first frame again) | Clip .16499999; bullet expiry stays runtime-owned |
| SG projectile loop | 0, .1, .2 (first frame again) | Clip .205 |
| Sniper projectile loop | 0, .06, .12 (first frame again) | Clip .125 |
| Player muzzle MG / SG / SN | 0,.03,.07 / 0,.035,.09 / 0,.03,.08 | .1 / .12 / .12, including transparent final frame |
| Basic light muzzle | 0,.045,.105000002,.175000002 | **Released at .07**, before later array frames |
| Impact MG / SG / SN | 0,.03,.075,.13 / 0,.035,.09,.16 / 0,.03,.08,.14 | .16 / .2 / .17999999 |
| Normal dash | 0,.037777778,.085,.14166667 | .18 |
| Generic hit | 0,.032941174,.07529412,.13176471 | Clip .17; pooled lease .18 |

Aseprite stores whole milliseconds; rounding is reported per frame. **Use exact production seconds from the manifest for integration**, not newly imported Aseprite timing. Three projectile timelines retain their short repeated-first-frame terminal hold. All nine one-shots retain transparent last frames. The Basic muzzle's later frames are array compatibility, not permission to lengthen its visible flash. PooledMuzzleFlash also owns fading, translation following, owner-death interruption and release.

Smooth imports: RGBA, sRGB, alpha transparency, Bilinear, no mipmaps, uncompressed, Full Rect, Clamp, no NPOT resize, no trim or atlas rotation. Use the exact pivot/PPU per record. Preserve Point filtering and existing GUIDs for retained pixel assets. Do not change particle imports or globally change texture filtering.

## Review material and observations

- `Previews/*_Smooth_480x270.png` and `*_PixelReference_480x270.png`: identical staged camera/object poses and existing UI framing, with smooth environment, meteors and craft/harvest references. These are offline comparisons, not reachable-Tutorial-state evidence.
- `Previews/*_480x270.mp4`: five 60fps, two-second timing samples (MG, SG, Sniper, arrival, dash/death). Lossless animated WebP companions and native-cell storyboards are included. Motion uses measured timing; paths, impact plane and death velocities are explicit fixtures, not Unity physics or aim predictions.
- `Previews/Orientation*_480x270.png`: cardinal/diagonal player and enemy attachments. `*_Inspection4x.png` are nearest enlargements for inspection only.
- `Previews/Switch_Absent_480x270.png` / `Switch_Present_480x270.png`: matching staged poses and effect age; the player's intentional square transformation remains. This is not evidence that all staged objects survive the real Tutorial sequence. UI pixels are held constant because fonts are outside this pass.
- `Previews/Sampling_Direct_1920x1080.png` / `Sampling_NativeUpscale_1920x1080.png`: direct sampling versus native-resolution enlargement. The current saved Unity fixture capture and render-state log confirm a 1920×1080 output with camera ortho 4.21875 and URP scale 1. They are **prior integration evidence**, not a new combat-art test or a measurement of the user's current live window.

Native review observations: friendly compact MG and separate SG pellets remain distinguishable from the elongated Sniper and red circular hostile shot. The enemy bullet's comparatively large visible diameter is inherited from current art/scale; it was not enlarged. No new bloom or trail extends any effect envelope. SG simultaneous impacts can still create a bright cluster; this existing overlap requires full-speed Unity review. MG details remain only a few native pixels. Smooth source art cannot make a 480×270 render look continuously smooth when enlarged; do not solve that limitation by changing camera/player size.

The geometric arrival cues, exhaust particles, white-flash shader and randomized death burst are documented/reused rather than replaced with PNGs. The offline compositor is not a Unity particle/shader emulator. Pickup sparkle, core/relay narrative pulses, resource bubbles, radar/interaction UI, audio and boss presentation are outside this combat pack and remain unchanged; no global pre-Curse-screen completeness claim is made.

## Validation and remaining developer checks

Executed art checks are recorded in `Evidence/final-validation.json`: actual Aseprite reopen/export equality, every frame/sheet cell, dimensions, normalized bounds, alpha, pivot/PPU world-size equivalence, repeated-frame loop closure, one-shot clear frames, exact timing metadata versus millisecond inspection timing, video dimensions/rate/duration, and baseline preservation. Existing source packs, imports, GUIDs, code, scenes, prefabs, catalogs, localization, fonts and unrelated work were left unchanged. No commit or push.

The existing square death fragments do not reconstruct the selected ship. Their smooth counterparts preserve current behavior; authoring ship-specific debris requires an explicit separate design decision. Animated style projection, pooled animation restart behavior, ghost refresh, and the enemy particle PSDestroy callback remain development validation responsibilities.

After integration, run the relevant `CursePresentationTests`, `CurseEquipmentTests`, `CombatReadabilityTests`, `FeedbackPolishTests`/2/3, `EquipmentWeaponRuntimeTests`, and appropriate Tutorial regressions, with added tests for the actual new binding paths. Verify saved asset references/imports and compile first. Exercise fresh and saved ship/weapon selections; canonical frame mapping; +Y/−90° and Basic +X muzzle orientation; exact loop/one-shot timing; range/lifetime expiry; live acquisition and reset; scene re-entry; pool reuse without stale frames/tint/scale; death/interruption; arrival collider/AI timing; overlay/ghost cleanup; and unchanged weapon/equipment behavior.

Finally run actual **native 480×270 full-speed Play Mode** and actual-window review with movement, all firing directions, rapid MG fire, SG overlaps, Sniper charge/cancel/fire, active effects during possession change, exhaust, impact, death and cleanup. Recheck UI/warning contrast and compare screenshots at matching transforms. No Unity import, Test Runner, new Play Mode, human feel or campaign acceptance was executed by this art pass.
