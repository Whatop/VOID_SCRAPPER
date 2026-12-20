VOID SCRAPPER - PLAYER / WORLD ART PASS 45
2026-10-12 | ART DELIVERY ONLY | current local working tree

DELIVERY
16 authorized replacement poses: Tutorial craft (1), SupplyContainer (3),
HighValueWreck (4), DestroyedHull (4), four field-NPC craft (4).
3 unapproved concepts: conservative square player, alternative square player,
and a static Curse fragment mask. Nothing in Concepts is approved for binding.

Production/Sources/*.aseprite and Production/Exports/*.png are matching pairs.
Concepts/Sources/*.aseprite and Concepts/Exports/*.png are separate matching pairs.
All 19 sources are layered, single-frame poses with no animation tags.
Aseprite's single-frame 100ms document value is NOT a playback specification.
See ASSET_MAPPING.md and asset-map.json for exact old-to-new renderer mappings.
See Previews/ for native 480x270 mockups, 4x views and comparison sheets.
Every contextual preview is an offline composition, not a new Play Mode capture.

ART DECISIONS
Reuse: original craft and harvest occupancy silhouettes, existing structural
identities, runtime projectile/pickup/trace art, NPC PLAT underlays and all VFX.
New: clustered material shading, quieter panels and larger equipment details.
The production PNGs retain every original occupied pixel, including holes.
This retains art footprints; it is not proof of collision correctness in Unity.
The steel/cyan/bronze palette uses 1px source contours and 2-3px interior clusters.
No anti-aliasing, gradients, glow or state labels are baked into these bodies.

Supply: sealed rectangular casing, broad face and existing latch/strap variants.
Wreck: compact broken plate over an exposed chassis, rather than pickup symbols.
Hull: long separated structural masses, torn ends and a subdued cable spine.
Technician: the existing two open manipulators and small tuning equipment.
Converter: the existing broad body and central conversion assembly.
Black Market: restrained enclosed trader body with existing side cargo fittings.
Rescue Contact: the existing narrow communications craft and paired instruments.
These details express current roles; they add no service, reward or availability.

NATIVE SCALE - PRESERVE CURRENT SAVED TRANSFORMS
Camera orthographic size 4.21875 at 270px = 32 screen pixels per world unit.
Tutorial normal: 32x32 source, PPU32, accumulated scale 0.75 -> 24x24 canvas;
solid footprint 22.5x19.5px. Body local scale 1.25 is the existing +25% presentation.
Expedition normal: accumulated scale 0.45 -> 14.4x14.4 canvas.
Current cursed square: 16x16 source -> Tutorial 12px, Expedition 7.2px canvas.
NPCs: 64x64, PPU32, body scale 0.7 -> 44.8px canvas; role solids differ.
Supply: 64x32, PPU32, scale 0.5 -> 32x16px canvas.
Wreck: 64x64, PPU100, scale 1 -> 20.48px canvas, about 17px solid.
Hull: 128x128, PPU100, scale 2 -> 81.92px canvas, about 62-71 x 34-41px solid.
Keep the PPU100 exceptions: silently converting them to PPU32 enlarges the art.
Offline previews round fractional sizes with nearest-neighbor sampling. Rotation,
pixel phase and fractional-scale shimmer must be reviewed in actual native Play.
No camera, player size, collider or gameplay distance change is proposed here.

TUTORIAL STATE / INTEGRATION
Tutorial.unity binds PlayerShipVisualController and PlayerVisualStateController.
The former reads 01_basic_ship.asset; its authored machineGunSprite and the
scene's normalMachineGunSprite currently select the MuchineGun.png 32px cell.
PlayerVisualStateController.ApplyBaseSpriteState selects cursedBaseSprite when
the actual Curse is active, otherwise ResolveUncursedBaseSprite supplies the
normal weapon/ship selection. SynchronizeLayerSprites copies the active body
to the accent/legacy effects; it does not require additional drawn body states.
TutorialFlowController.CurseTransformationRoutine acquires the persistent Curse
through its existing sequence. Its temporary impact tween is not a new sprite.
Tutorial initialization uses PermanentProgress.LastSelectedWeaponTree and
SelectedShipId, falling back to MachineGun when progress is absent. Do not assume
every entry starts on MachineGun merely because the saved body uses that artwork.
PlayerRuntimeStatApplier.Apply passes the selected ShipDefinition to the visual
owner. The basic, shotgun and sniper definitions contain existing weapon art and
fall back to their previewSprite. Those selected-ship originals remain untouched;
Evidence/weapon-ship-selection.json identifies their exact sprite cells. This pass
replaces the saved Tutorial normal craft, not every permanent selected-ship visual.

Bind Tutorial_Craft_Normal ONLY to Tutorial's normalMachineGunSprite and initial
Body_StaticSprite. Preserve cursedBaseSprite and the shared 01_basic_ship asset.
Do not globally replace MuchineGun.png or change other scenes' ship selection.
Check initialization/weapon-switch events, the actual Tutorial weapon, transform
handoff, death breakup and scene re-entry for a frame of the old shared sprite.
If another Tutorial weapon bypasses normalMachineGunSprite, the developer must
resolve that existing owner path explicitly rather than changing the shared ship.
Source forward is image up (+Y). Existing +Y firing/exhaust anchors are tabulated
in Evidence/anchors-and-owners.json and Previews/Anchor_Inspection.png.
The concurrent developer muzzle-rotation correction is left untouched; this pack
does not supply replacement projectiles or muzzle flashes.

HARVEST STATE / INTEGRATION
HarvestObjectHealth owns damage, reward dropping, radar/collider/renderer death
cleanup and pooling. There is no per-damage body-sprite selection to author.
Each replacement maps to one existing object variant and remains one static pose.
ExpeditionMapGenerator uses all 4 wreck, 3 supply and 4 hull prefab entries.
Enemy-projectile damage policies differ by family and are configured by current
consumers; the art does not claim immunity, danger, rarity or guaranteed loot.
Base storage also uses HarvestObjectHealth but has approved dedicated modules;
those are excluded from this pass. Other debris and meteor families are unchanged.

NPC STATE / INTEGRATION
All five FieldNpcState values use the same body: WaitingForRescue, RescueCombat,
Available, Exhausted, RewardPending. FieldNpcObjective owns interaction/service
decisions; its CanInteract/Interact and dialogue/service paths are authoritative.
Technician offers trait tuning; Converter replaces equipped Reinforcement with
a compatible same-rarity option; BlackMarket opens the current reward choices;
RescueContact supplies the existing objective/navigation information path.
No cost, reward, service condition, dialogue, portrait or personality was authored.
Waiting in a base is not evidence that the craft offers an executable service.
Current rescue/portal availability and destination checks remain runtime-owned.

CRITICAL EXISTING MAPPING DEFECT / DEVELOPER DEPENDENCY
ExpeditionMapGenerator.PlaceFieldNpcBatch picks a random fieldNpcPrefabs entry, then
ConfigureFieldNpc overwrites its service through ResolveFieldNpcService(index).
Consequently prefab artwork and actual service need not match. Do not claim the
new role art guarantees runtime role recognition. Resolve the role/prefab contract
in the development pass and test generated NPCs before accepting that requirement.
The existing fallback service order is preserved; this art task chooses no new
spawn distribution or service rule. The four named prefab mappings remain exact.
NPC_BlackMarket is also miniTraderPrefab. Keep the trader interpretation and let
MiniTrader/UI own its service/hostility/availability. Do not bake a reward guarantee.

Nested rescue: Base A instantiates NPC_RescueContact as CaptiveNPC with
useBaseRescueFlow=1 and root scale 0.5 under the base root scale 2. The effective
body scale remains 0.7 / 44.8px canvas. Base B inherits Base A and this captive.
Do not flatten or detach this nested instance, change captivity or portal wiring,
or modify the base A/B defense compositions. See Evidence/nested-base-rescue.json.

NPC root trigger circles are radius 0.5 world units. ShipRotationRoot is present
on Technician; the other craft retain their existing rotation hierarchy. Source
forward is +Y; FieldNpcInertialMover2D uses the existing -90 degree offset.
Keep FieldNpcThrusterVFX2D exhaust transforms and their original source coordinates.
Technician/Converter/BlackMarket retain PLAT_0 underlays; RescueContact has none.
NPCSprite sorting order is 2; PLAT_0 is 0. Native NPC contexts include the underlay.
The named PromptAnchor transforms have no InteractionPromptAnchor component in
these prefabs. Main saved prompt UI uses target-top bounds +0.18 world units;
a name alone is not a production anchor binding. Preserve that existing fallback
and verify active child-renderer bounds with effects running. No prompts are baked.

PLAYER CONCEPT REVIEW - NOT APPROVED REPLACEMENTS
Current square remains the baseline. Both concepts retain its 16x16 full square
mask and center pivot. The conservative facing inset survives the small scale
better than the alternative's nested surface detail. Recommend the conservative
concept for review, with current size unchanged. No silhouette/collision redesign.
Material decision: whether a facing inset is wanted at all on the square identity.
Weapon color remains in weaponAccentRenderer and projectiles/VFX; do not create
extra mechanics or mislabel the three weapon tints as new body states.

CURSE CONCEPT REVIEW - NOT APPROVED REPLACEMENTS
Inspected editable packs 39/40 and their current consumers. The legacy outline
PhaseCombatVfx and silhouette-copy aura are suppressed when the current status
presentation exists. Do not rebind the older border sheets from this pack.
Current five particles grow/shrink/drift; periods are 1.60,1.73,1.86,1.99,2.12s,
phased by index. Size is 1-3 native pixels. The radius is derived from current
body bounds, with the existing outward drift; it is not the old pack's 20px box.
Activation 270ms, Loop bookkeeping 960ms, level-update Tick 200ms, Release 310ms
are current C# behavior, not timings for the supplied single-frame fragment.
Tick means an actual positive Curse-level change, not periodic damage.
Neutral traces are suppressed during Curse; previews compare them beside Curse,
not stacked as simultaneously active player effects.

Curse_Fragment_Mask is a 3x3 white mask with one missing corner, tinted by the
existing procedural purple/alpha. It adds no border, aura, sparks or white flashes.
The comparison keeps the five slots and motion unchanged and shows a notch only
at 3px. At 1-2px it retains squares to avoid losing an entire small particle.
Material decision: accept this tiny fragment distinction and implement deliberate
small-size sampling, or retain current squares. One 3px texture downsampled alone
does NOT guarantee that 1-2px fallback; developer must validate/choose the sampler.
No new particle controller, timing, radius or count is approved by the mockup.
Body-center exclusion is retained. The existing procedural orbit can approach
the shot centerline; the fragment never expands its footprint to solve that.
Check every firing angle in Play before claiming a continuously clear shot lane.
The 3.2s GIF samples only the current loop stage at 40ms/frame. Its replay seam is
not a proposed animation cycle. It is not Unity execution or full-speed acceptance.

EXPECTED IMPORT
Import new copies through the existing Assets/Art/ApprovedIntegration convention;
proposed destination: PlayerWorldArt/<asset-id>.png. Keep old files and .meta GUIDs.
Do not overwrite the old PNG or regenerate its .meta. Rebind only mapped owners
in a later developer pass. Texture type Sprite, Single, full untrimmed canvas,
center pivot (0.5,0.5), Point, Clamp, no compression/mipmaps, alpha transparency,
Full Rect mesh, sRGB color. Keep each row's PPU and saved scale/position/rotation.
Do not regenerate physics shapes/colliders from the new image. No new animation.
Concepts remain outside production import until approved.

CHECKS EXECUTED
Read current AGENTS, owners, production references, source files, import metadata,
five editable approved VFX sources and existing native captures. Extracted actual
sprite cells and retained a machine-readable binding/anchor/collider audit.
Reopened 19 new Aseprite files: 56 editable layers, one frame each, no tags.
Compared 105,993 composite pixels and 317,970 layer pixels against their PNG data.
Verified dimensions, binary alpha, palette membership, bounds and exact original
occupancy masks for all 16 production replacements. Inspected native and enlarged
comparisons with current player, Raider, projectiles and credit pickup references.
The full-square player concepts intentionally fill their 16px body canvas; all
other empty canvas pixels remain transparent. No matte background was added.
Known Aseprite PixelLab startup warning appeared; CLI finished and roundtrip checks
passed. No Unity import/test/Play execution is claimed by these checks.

PRESERVATION
Evidence/baseline.json inventories and SHA-256 hashes 15,144 pre-existing files.
Evidence/preservation.json records the final comparison and concurrent changes.
This task writes only this new pack. Approved original art, sources, .meta/GUIDs,
projectile VFX, +25% player presentation, boss art, backgrounds, cursors, equipment,
base/trading-station modules and unrelated local work are preserved.
Six existing scene/editor/test files changed concurrently outside this task;
see the exact list and the final geometry recheck. They were not reverted.
No production bindings, gameplay, audio, scenes or prefabs were edited by this task.
No commit or push.

REQUIRED DEVELOPMENT ACCEPTANCE AFTER INTEGRATION
1. Refresh current tree; verify source import, GUID/reference and mapped renderer
   assignments, PPU, pivots, bounds, sorting and nested prefab inheritance.
2. Resolve/test NPC generated service-to-art mapping and mini-trader reuse.
3. Run relevant PlayerReadabilityTests, CurseEquipmentTests, Tutorial guidance,
   EnemyRosterFieldBaseTests and RescueContactDialogueTests, plus existing harvest,
   pooling and projectile-policy coverage. Inspect current test ownership/names.
4. Actual native 480x270 Play: Tutorial movement, turn/fire/exhaust anchors,
   transformation, death breakup and re-entry; all harvest variants before/after
   hits, reward drops, death and pool reuse; NPC approach, rotation, thrusters,
   prompts/dialogue, all five service states, rescue, portal eligibility/use,
   nested A/B captives, mini-trader and cleanup across region transitions.
5. Full-speed review: shots and warnings in front of hulls, pickups versus harvest,
   fractional-scale shimmer, bright/dark regional backgrounds, motion and crowding.
   Compare square/Curse concepts only after a separate visual approval decision.
   Confirm neutral-trace suppression, real level-change Tick, release/death cleanup.
Human gameplay acceptance remains required. Art checks do not establish it.
