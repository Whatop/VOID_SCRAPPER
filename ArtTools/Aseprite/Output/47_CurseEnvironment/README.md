# Curse environment art — pack 47

Art production and developer handoff, 2026-10-18. Additive work against the current local tree. **No Unity integration or acceptance is claimed.**

Delivered: **14 editable Aseprite masters and 14 PNG exports**: ten smooth meteor counterparts, three smooth Tutorial parallax layers, and one reusable smooth menu star. Existing pixel artwork is retained. The menu's solid void fill already works in either treatment and needs no replacement bitmap. The manifest has 15 records including that retained fill.

The approved selection contract is **Curse absent → non-pixel; Curse possessed → pixel**. A scene name, Tutorial checkpoint, timer, or passing Curse decoration is not evidence of possession.

## Start here

- [Complete pair manifest](pair-manifest.json): exact renderer/file IDs, original GUIDs, source/export paths, dimensions, pivots, normalized bounds, per-asset import settings and Tutorial spawn transforms.
- [Meteor comparison board](Previews/Meteor_Pairs_Inspection.png): identical canvas placement and orientation; enlarged for material/landmark inspection.
- [Tutorial large-meteor comparison](Previews/Tutorial_Large1_Comparison.png), [moving-small-meteor comparison](Previews/Tutorial_MovingSmall_Comparison.png), [menu comparison](Previews/Menu_DriftInspection_Comparison.png).
- [Mockup provenance](Previews/mockup-provenance.json) and [validation](Evidence/final-validation.json).

Every contextual image is an **OFFLINE MOCKUP**, not a new Play Mode capture. Individual `*_480x270.png` files are native-size frames; comparison boards place two native frames side by side with an external caption. `*_Inspection4x.png` enlarges native pixels with nearest-neighbor sampling.

## What the current project actually draws

**Boot/main menu:** `BootMainMenuUI/Background`, `MainMenuSpaceBackground` component **224558126**, owns 30 stationary UI star rectangles and seven moving asteroid Images. Those seven instances use **four unique sprites**, not seven new variants. The background fill is Image **224558127**, color `(0.025, 0.035, 0.055, 1)`. Stars currently use null-sprite UI white quads. The Canvas is Screen Space Overlay with a 480×270 reference resolution; it is not the Tutorial parallax system. Keep its explicit RectTransform sizes, anchors, tints, alpha, drift/collision settings and hierarchy.

**Tutorial:** `TutorialBackgroundPresentation/RegionParallax` uses three live SpriteRenderers: FarSpace **1311494684**, MidStars **1528254395**, NearDebris **683212591**. Packs 35–37 exactly match their production PNG copies. Retain their factors **0.08 / 0.28 / 0.6**, tint **(0.7, 0.9, 1, 1)**, sorting, tiled drawing and camera-coverage calculation.

Pack 31's `BG_Tutorial` remains region metadata; its `RegionPlateVisual` is inactive in this path. `BeginRegionPresentation()` also disables the legacy generated background root (starfield, planet and old debris). `PF_DynamicSpaceBackgroundLite` is not bound as Tutorial's `dynamicLitePrefab`. These are inventoried exclusions, not missing production pairs. No new all-in-one menu/Tutorial plate was made.

`TutorialFlowController` **1071186337** instantiates six distinct meteor prefabs in `CreateAuthoredDecorations()` at Start. Those instances are retained through Tutorial steps and Curse acquisition unless gameplay destroys them. OnDestroy cleans up the remaining instances. `MeteorObstacle.TakeDamage()` uses hit/break feedback and removes a depleted object; it does not select damaged sprite variants. No damage-state artwork was invented.

## New artwork and reuse map

All new editable rasters are `Sources/<stem>.aseprite`; all matching transparent meteor exports are `Exports/<stem>.png`. All have one static frame, no animation tags, and no approved animation timing. The six meteor layers separately expose outer contour, fractured shadow, crater walls/stone shade, stone face, raised planes/rims, and rim light.

| Pair ID | Retained original under `Assets/Space Kit/Asteroids/` | New stem | Old → new canvas |
|---|---|---|---|
| MET_menu_mid32 | Mid/mid32.png | MET_menu_mid32_Smooth | 64² → 512² |
| MET_menu_small12 | Small/small (12).png | MET_menu_small12_Smooth | 32² → 256² |
| MET_menu_mid1 | Mid/mid1.png | MET_menu_mid1_Smooth | 64² → 512² |
| MET_menu_mid17 | Mid/mid17.png | MET_menu_mid17_Smooth | 64² → 512² |
| MET_tutorial_large1 | Big/Asteroid (2).png | MET_tutorial_large1_Smooth | 128² → 1024² |
| MET_tutorial_large2 | Big/Asteroid (1).png | MET_tutorial_large2_Smooth | 128² → 1024² |
| MET_tutorial_small1 | Small/small (3).png | MET_tutorial_small1_Smooth | 32² → 256² |
| MET_tutorial_small2 | Small/small (9).png | MET_tutorial_small2_Smooth | 32² → 256² |
| MET_tutorial_small3b | Small/small (13).png | MET_tutorial_small3b_Smooth | 32² → 256² |
| MET_tutorial_small3 | Mid/mid5.png | MET_tutorial_small3_Smooth | 64² → 512² |

The original Space Kit PNGs are the locally available masters for these ten sprites; no original editable meteor source was found. Their PNGs and `.meta` files remain unchanged. Do not replace or globally reimport them: other contexts may use them.

| Pair ID | Retained source | New stem | Canvas / PPU / world tile |
|---|---|---|---|
| BG_FarSpace | 35_FarSpace/BG_FarSpace.aseprite | BG_FarSpace_Smooth | 512² / 32 / 16×16 |
| BG_MidDistanceSpace | 36_MidDistanceSpace/BG_MidDistanceSpace.aseprite | BG_MidDistanceSpace_Smooth | 512² / 32 / 16×16 |
| BG_NearDebris | 37_NearDebris/BG_NearDebris.aseprite | BG_NearDebris_Smooth | 1024² / 32 / 32×32 |
| UI_MenuStar | Existing UI white quad | UI_MenuStar_Smooth | 32² texture; retain each 1–2 logical-pixel rect |
| UI_MenuVoid | Existing solid UI fill | Retained, no new bitmap | Stretch to parent; same color and anchors |

FarSpace remains opaque. MidDistance and NearDebris remain transparent. Each background master retains the four authoring-layer roles of its pixel counterpart; the three runtime planes remain separate. Stars, moving meteors, player, UI and text are not baked into background exports.

### Authored Tutorial instance footprint

These are **existing values**, not proposed changes. Canvas pixel width is at 480×270, orthographic size 4.21875, 32 screen pixels per world unit. Visible contours occupy less than the full canvas. Parent/VisualRoot scales in the source prefabs are 1.

| Spawn index / prefab | Position | Rotation | Runtime scale | Canvas width at native size |
|---|---|---:|---:|---:|
| 0 / PF_Meteor_Small_1 | (-14, 5) | 17° | 0.72 | 7.37 px |
| 1 / PF_Meteor_Small_2 | (-8, 14) | 70° | 0.83 | 8.50 px |
| 2 / PF_Meteor_Large_1 | (-2, -15) | 123° | 0.94 | 38.50 px |
| 3 / PF_Meteor_Small_3 | (7, 14) | 176° | 1.05 | 21.50 px |
| 4 / PF_Meteor_Large_2 | (15, -6) | 229° | 0.72 | 29.49 px |
| 5 / PF_Meteor_Small_3 1 | (3, 7) | 282° | 0.83 | 8.50 px |

`movingSmallMeteorCount=1`: only the first RigidbodyDrift meteor is enabled to move. The two large meteors are StaticTerrain. Preserve this behavior; the appearance switch must not respawn an object, reset its velocity/HP, reroll rotation, or alter collision geometry. Menu asteroid canvases range from 12.11 to 27.99 logical pixels, with substantial transparent margins on some variants.

## Construction and identity checks

The approved meteor silhouette and material/feature boundaries were used as geometric construction guides. Long contours were fitted, raster stair steps replaced with continuous curves, and stone planes shaded continuously in Aseprite. This is not a blurred/resized pixel PNG. `Sources/construction.json` retains editable geometry; `Tools/prepare_geometry.py` extracts that construction data and `Tools/build.lua` paints layered native rasters. These tools only write inside pack 47 and do not rebuild approved packs.

A single built-in image-generation material study was rejected because it changed the contour and crater spacing. It is retained as `References/Rejected_Mid32_SmoothStudy.png`, with its prompt and disposition in `Evidence/imagegen-study.txt`; it is not a production export.

All ten meteor pairs have exactly matching normalized alpha bounds and centered pivots. At the original pixel grid, silhouette intersection-over-union is **0.99125–1.0**. Maximum alpha-centroid drift on either axis is **0.186 original pixels**. Inspection of the paired board confirms the same major crater groups, elongated tips, broken sides and fracture orientations. Small surface facets and edge samples differ intentionally. These measurements establish geometric correspondence, not human gameplay acceptance.

FarSpace re-evaluates the original periodic cloud field and seed with continuous shading; its four layer roles, cloud lobes and 58 star groups remain. The middle plane still has **72 wrapped connected objects** and the near plane **20**, including the original border-crossing fragments. No density or object placement has been increased. Smooth FarSpace mean luma is **9.689/255**, versus the approved pack's approximately 10.40/255. The smooth cloud silhouette is deliberately softer while retaining the same peripheral field structure.

## Developer integration requirements

1. **Use actual possession.** `PlayerVisualStateController.RefreshCurseState()` (line 434) checks the bound persistent negative story trait through `PermanentProgress.HasPersistentStoryTrait()`. The bound asset is `Assets/02_Scripts/Config/TraitDefinition/Story/45_pixel_curse.asset`, GUID `2acdf8b0594e4b7b9ebaae09a8860b6a`, stable ID `pixel_curse`. The gameplay adapter exposes `IsCursed` and `CurseStateChanged`. Boot must resolve loaded persistent possession even when no player presentation component exists. Respect progress-loaded/changed lifecycle and teardown; the art package does not choose an implementation architecture.
2. **Current gaps remain unwired.** `SpaceBackgroundGenerator2D.ApplyCurseBackgroundState()` returns early while region presentation is active (line 1209), so the older normal/minimal-background switch does not implement this contract. `MainMenuSpaceBackground` initializes authored visuals at line 93 and runs `UpdateCursedPasser()` at line 401; its timer is not possession. No change to those owners was made here.
3. **Swap only the relevant appearance references.** Keep live renderer/Image objects and all runtime transforms, bounds, material/tint ownership, HP, velocities and cleanup. Map the pairs to the exact consumers in `pair-manifest.json`; do not replace the shared original asset globally. Keep region tints and boss/background ownership unchanged.
4. **Import by role.** New meteor sprites: Single, Full Rect, centered pivot, **PPU 800** for the 8× texture, Bilinear, Clamp, sRGB, alpha transparency, no mipmaps, no compression. Keep menu Image rect dimensions; do not call SetNativeSize. Tutorial backgrounds: unchanged **PPU 32**, Bilinear, Repeat, Full Rect, unchanged canvases, no mipmaps/compression; no atlas trimming, padding, rotation or packing that breaks repeat. Menu star: Bilinear, Clamp, PPU 100, keep rect/tint/alpha. Max-size settings must not downscale the delivered canvas. Retained pixel references keep their existing Point filtering and metadata. This is not a global filter recommendation.
5. **No timing/effect proposal is included.** These are paired static appearances. Existing frame inspection durations are not animation approval. The developer must not infer a crossfade, flash, morph, recoil response, or checkpoint trigger from these comparisons.

## Preview evidence and output-resolution review

`Previews/` contains ten native frames: saved menu startup, an illustrative menu drift snapshot, two large-meteor contexts, and a moving-small-meteor context, each in both states. Camera positions and all transforms are recorded in `mockup-provenance.json`. Tutorial mockup cameras are (-3.5,-14), (13.5,-5), and (-13,4); the first moving meteor is frozen at its authored spawn for the paired comparison. These positions are inspection choices, not new game layouts or acquisition checkpoints.

Menu UI pixels come from `Logs/PlayAcceptance/ResultCheck/Rendered/boot-native.png`; Tutorial HUD, objective and player/warning pixels come from `Logs/FeedbackPolish3/Tutorial/Rendered/01-dash-instruction-anticipation.png`. Menu strings and the Tutorial dash-instruction role were checked against current owners. The historical overlays are held identical across each comparison; their displayed HP, objective activity and player pose are illustrative, not evidence of the current live session. UI/player art is not part of any runtime export. The current native camera scale is used; no camera zoom or player enlargement was introduced to help the artwork.

At native size the smallest Tutorial meteor is about seven canvas pixels wide; fine stone modeling is necessarily subtle there. Its contour and position remain stable. The larger meteors retain two-crater/fracture identity; smooth clouds are quieter than pixel clusters behind the warning and text. Menu tints keep both asteroid treatments subordinate to the menu. These are offline observations only; fast motion, hit feedback and subjective recognition still need Play Mode review.

The saved standalone baseline and menu display label are **1920×1080**, but this pass did not measure a live window. The saved Tutorial camera has no bound target RenderTexture or PixelPerfectCamera component; UniversalRP has renderScale 1. Do not equate the 480×270 art reference with proof of a fixed 480×270 render target. The actual runtime/window path must be measured by development.

Compare `Menu_Smooth_DirectOutput_1920x1080.png` and `Menu_Smooth_LowResolutionPath_1920x1080.png` at 100% display size. The former samples the same artwork directly at the configured output size; the latter enlarges a 480×270 frame with nearest-neighbor sampling. `Tutorial_Smooth_DirectOutput_1920x1080.png` is another sampling illustration. They do **not** authorize a rendering change or reproduce URP effects. Smooth source art can still appear pixelated through a low-resolution render path. In Unity, record actual `Screen.width/height`, Game View dimensions, target texture/render scale, camera viewport and Canvas scaling, then inspect at that exact window output resolution as well as native 480×270.

## Executed validation and remaining acceptance

Executed in this art pass:

- Reopened all 14 `.aseprite` files in Aseprite; rendered their visible layers and compared every export pixel. **Zero source/export mismatches**, one frame each, zero animation tags.
- Checked dimensions, alpha, exact normalized meteor bounds, pivot/PPU footprint equivalence and original-grid silhouette/centroid correspondence.
- Verified both repeat axes in all three PNG tiles and every independent editable background layer. `*_Seam2x2.png` files show unlabelled, unresampled repeats; wrapped component counts are unchanged.
- Inspected the ten-pair material board, native Tutorial/menu comparisons, and seamless FarSpace repetition. Confirmed all native mockup files are 480×270.
- Saved the initial dirty Git status and SHA-256 baseline of 17,039 existing files. See `Evidence/final-validation.json` for the final preservation result and `delivered-sha256.json` for delivered masters/exports. Aseprite emitted the existing PixelLab `handle-pose.lua:58` startup warning; the native scripts completed and their independent reopen/export assertions passed.

**Developer acceptance still required after integration:** Unity import and reference validation; relevant Edit/Play Mode tests; correct initial selection from saves with and without Curse; acquisition while a meteor is moving; same object identity/position/rotation/scale/velocity/HP before and after; Boot ↔ Tutorial/other scene transitions; late-created and pooled/dead meteor handling; repeated tiling at both edges/corners while moving the camera; no tint/sorting/parallax regression; no duplicated event subscriptions or lingering objects on disable/destroy/reload. Run actual native 480×270 full-speed Play Mode, inspect UI/player/projectile/cargo/warning contrast, and review the real window output. Record human recognition/readability acceptance separately.

Approved sources, Space Kit originals, `.meta`/GUIDs, production bindings, scenes, prefabs, code, gameplay, player presentation/projectiles, boss art/VFX and existing background packs were left untouched. No commit or push. No new hazards, regional content, audio, transition effects or game rules were produced.
