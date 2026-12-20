VOID SCRAPPER - PLAYER PROJECTILE / SHOT VISUAL PACK

Dedicated replacement art for temporary player projectile presentation.
New art package only: Unity sprite references and gameplay were not changed.
Earlier approved files and temporary assets remain preserved on disk.

CONTENTS
5 editable Aseprite sources, 9 tagged clips, 27 animation frames.
All gameplay exports have transparent backgrounds; review images have backdrops.
Every source has four editable layers:
  Jacket / Primary Shape; Cool Energy; White Core; Spark Residue.
Six palette slots: 294B65, 536E80, 438FC4, 69CFDF, B9EFF5, F4FCFF.
Only opaque or transparent pixels. No blur, soft alpha, AA, or smooth gradients.

PROJECTILES - 16x16 FRAME CELLS
Shot_Player_MachineGun: tiny jacketed dart, 3x6 visible footprint, 14 pixels.
Shot_Player_Shotgun: broader individual pellet, 5x7 footprint, 27 pixels.
Shot_Player_Sniper: long needle with small stabilizers, 5x12, 28 pixels.
Each has a two-frame Flying loop with a stable silhouette and subtle edge glint.
Frame duration: MachineGun 80ms, Shotgun 100ms, Sniper 60ms.
Use *_Sprite.png for static projectile rendering or *_Flying.png for the loop.
The shotgun export is ONE pellet; create the spread in gameplay as appropriate.
No projectile has a large baked trail or bloom.

IMPACTS - 32x32 FRAME CELLS
VFX_Player_ShotImpact.aseprite contains three separate four-frame tags:
  Light      frames 1-4    30/45/55/30ms     160ms total
  Heavy      frames 5-8    35/55/70/40ms     200ms total
  Precision  frames 9-12   30/50/60/40ms     180ms total
Tiny center flash, short directional sparks, residual pixels, transparent cleanup.
Heavy is wider; Precision is elongated along the shot direction.
Maximum visible pixels in any impact frame: 47. No explosion-sized filled area.
Last frame of EACH tag is deliberately fully transparent.

COMPACT MUZZLES - 16x16 FRAME CELLS
VFX_Player_CompactMuzzle.aseprite contains three separate three-frame tags:
  MachineGun  frames 1-3   30/40/30ms    100ms total
  Shotgun     frames 4-6   35/55/30ms    120ms total
  Sniper      frames 7-9   30/50/40ms    120ms total
All end transparent. Maximum footprint: 9x11 pixels, 43 visible pixels.
The muzzle anchor is (8,13) in image coordinates; place it just beyond the barrel.

EXPORTS / UNITY IMPORT
Each source has a master horizontal strip and JSON frame/timing metadata.
Separate per-tag strips are included for direct grid slicing.
JSON frameTags use zero-based ranges; clip first/last values are one-based.
Read one tag at a time; do not play a multi-tag master strip as one long loop.
Do not trim cells. Suggested settings: Point, no compression, no mipmaps,
Full Rect mesh, Clamp wrapping, 32 pixels per unit.
Projectile and impact pivots: (0.5,0.5).
Muzzle pivot: (0.5,0.1875), corresponding to image anchor (8,13).
Source forward is UP in image space / local +Y in Unity.
Apply a rotation offset if the existing projectile renderer faces local +X.
At non-quarter-turn angles Unity rasterization still requires runtime review.
No collision size, damage, fire rate, spread, speed, or prefab logic is authored here.

REVIEW FILES
PlayerProjectiles_ContactSheet.png: comparison with native and nearest-neighbor zooms.
PlayerProjectiles_Native_480x270.png: exact native-size art composition, actual player.
PlayerProjectiles_Motion_480x270.gif: 48-frame illustrative shot-motion review.
Player, Raider targets, and Far Space backdrop appear ONLY in review images.
The preview firing cadences and pellet spread illustrate readability; they do not
represent verified production weapon behavior. These are not Unity captures.

VALIDATION
Saved Aseprite sources reopened successfully: 5 files, 27 frames, 9 tags.
16,128 source-to-master PNG pixel comparisons and 16,128 tag comparisons passed.
64,512 editable layer pixel comparisons passed.
All frame timings, tag ranges, cell dimensions, palette limits, and alpha checked.
All one-shot cleanup frames clear; all flying frames non-empty and silhouette-stable.
No canvas clipping. Player scale-reference pixels remain unobscured.
The player palette has no exact color overlap with the approved Raider muzzle.
See validation.json, manifest.json, preservation.json, and reference_hashes.json.
Existing Input, Output, and Scripts files checked by SHA-256 and left unchanged.

WORKFLOW / REBUILD
Generated with Aseprite CLI + UTF-8 without BOM Lua.
The existing PixelLab extension printed its known handle-pose.lua dlg warning;
generation finished successfully and all asset validation passed.
Project helper: ArtTools\Aseprite\Scripts\Generate-PlayerProjectiles.ps1.
Use -PreviewOnly for staging, or -OutputName 38_PlayerProjectiles_02 for a new revision.
The helper refuses existing output folders and verifies copied reference hashes.
Delivery copies of scripts live under Scripts. When using those copies, pass
-ToolRoot pointing to the project's ArtTools\Aseprite directory.
