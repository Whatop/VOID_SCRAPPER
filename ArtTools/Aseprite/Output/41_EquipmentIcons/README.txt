VOID SCRAPPER — EQUIPMENT ART DELIVERY AND DEVELOPER HANDOFF
Audited from the current local working tree, 2026-10-06. English handoff.

DELIVERY STATUS
28 dedicated equipment icons created as layered Aseprite sources and transparent
PNG exports. 85 existing item bindings retained for reuse. No Unity production
asset, reference, prefab, scene, gameplay code or import metadata was changed.
This completes source artwork for the confirmed dedicated-icon gaps, not Unity
integration or the entire cursor/structure backlog. Locked-frame layout needs
developer review; cursor direction and any revised modular structure layouts
remain unresolved. No commit or push.

Open REVIEW.html for the searchable inventory, linked sources, exports and native
previews. inventory.json is the full machine-readable audit; equipment_spec.json
is the exact 28-entry integration map, palette and intended import specification.

CURRENT INVENTORY — RECOUNTED, NOT TAKEN FROM HISTORICAL DOCUMENT TOTALS
TraitCatalog_Main.asset: 72 unique referenced TraitDefinitions, Resources loading
disabled. Their current serialized flags yield 48 development-board entries,
3 research Specials, 17 legacy entries, 3 hidden boss traits and 1 story Curse.
Reinforcement Catalog.asset: 41 referenced definitions, Resources loading disabled:
23 ActiveEquipment and 18 RechargeableConsumable entries. All 113 references
resolve to existing icon PNGs. There are zero null production icon bindings.

The gap was dedicated identity: 25 board entries and all 3 research Specials use
borrowed icons. Some borrow active Reinforcement or other weapon-family icons;
others collide with items simultaneously visible in the same catalog. All have
established gameplay effects. The new images replace those visual ambiguities
only when the developer applies the handoff. They do not add equipment/effects.

Each inventory row records exact ID, catalog status, definition path/GUID,
serialized icon fileID/GUID, resolved current PNG, original numbered PNG when
found, English effect summary, serialized effects and proposed replacement.
112 item rows match the bytes of their existing numbered PNG original. These are
raster originals; an old layered Aseprite source was not found for them. The
existing Curse PNG remains its source of record. Newly delivered icons all have
editable layered sources. No source history was fabricated for retained art.

Assets/02_Scripts/Config/New Trait Definition.asset is an uncatalogued blank
authoring template with no ID or gameplay role. It is not an additional production
equipment entry; no icon was invented for it. All 17 compatibility-only legacy
entries and their definitions, icons, numeric gaps, GUIDs and semantics remain.

NEW ARTWORK
Sources/: 28 individual 64x64 .aseprite files, one static Icon tag/frame each.
Exports/: matching 28 RGBA PNGs, 64x64, untrimmed, transparent background.
The source filename retains the equipment definition's existing numeric prefix
and ID. IDs and paths are never renumbered. The five editable layers are:
  Hardware and Shadow
  Metal Housing
  Functional Mechanism
  Energy and Role Accent
  Edge Highlights

Sources use a 32x32 construction grid expanded exactly 2x. Hard pixel edges,
6–9 visible colors per icon, no antialiasing, gradients or partial alpha. The
17-color shared palette is sampled exactly from six retained production icons;
equipment_spec.json records the color-to-reference provenance. The existing
equipment language supplies dark machinery, beveled silver metal and compact
colored mechanisms. Fine ornamental sparks were omitted for 18px/10px legibility.

New silhouettes: seven Sweeper modules; seven Breacher modules; seven Lancer
modules; the Shared reflector; three structural frames; three research Specials.
Concepts derive from actual effects and runtime descriptions. Examples:
- Twin Feed: paired feed hardware, not permanent double projectiles.
- Slug Coupler: two inputs into one center slug, not replacing all pellets.
- Anchor Optics: mounted scope, not the borrowed stasis-device implication.
- Phase Navigation: navigation optics, not teleportation.
- Reflector/Compensator: no permanent immunity claim.
Each entry's full concept and original binding are in equipment_spec.json.

Repeatable tools live in ArtTools/Aseprite/Scripts/:
  audit_equipment_art.py        catalog/source/preservation inventory
  prepare_equipment_spec.py     approved-behavior concepts and sampled palette
  build_equipment_icons.lua    Aseprite layered authoring
  Generate-EquipmentIcons.ps1  create-only batch generation + source validation
  validate_equipment_icons.lua reopened source/export checks
  review_equipment_art.py       native mockups and geometry measurements
  finalize_equipment_handoff.py report, links, manifest and preservation checks
Python audit/review requires Pillow; Aseprite production uses the installed
D:/SteamFolder/steamapps/common/Aseprite/Aseprite.exe. No new dependencies installed.
The runner refuses existing Sources/ or Exports/. For a reproducibility check,
copy equipment_spec.json to a fresh directory under ArtTools/Aseprite/Temp/ and
run Generate-EquipmentIcons.ps1 -OutputDirectory <that-directory>. Never remove
approved sources to make room for regeneration. The retained Temp rebuild is
recorded in rebuild_validation.json; it is QA output, not a second production pack.

No Current Active, Selected, Equipped, Locked, rarity, level or charge markers
are baked into the new icons. Existing UI owners continue to supply those states.

PRODUCTION INTEGRATION — DEVELOPER HANDOFF
1. Import ONLY Exports/*.png into the exact destination paths listed per entry:
   Assets/Art/ApprovedIntegration/EquipmentIcons/<existing-number>_<ID>.png
   Sources stay canonical in this ArtTools package. Let Unity create NEW .meta
   files for new imports. Preserve every existing .meta and definition GUID.
2. Expected imports: Sprite (2D and UI), Single, Full Rect, PPU 32, centered pivot
   (0.5,0.5), zero border, Point filter, no mipmaps, sRGB, alpha transparency,
   Clamp, NPOT scaling None, no compression including platform overrides,
   maximum size at least 64. Do not trim or rotate the canvas.
3. Update only the existing TraitDefinition.icon reference for the 28 exact
   definition paths/GUIDs in equipment_spec.json. Do not overwrite the borrowed
   Config/Icons PNG: other retained definitions still depend on that original.
   No catalog membership, effect value, recipe, progression or legacy flag changes.
4. IMPORTANT PPU COMPATIBILITY: 112 current item bindings use 100 PPU; only the
   current Curse uses 32. Explicit UI rectangles remain the same, but
   TraitPickup.ApplyVisual assigns TraitDefinition.Icon to a SpriteRenderer
   without normalizing its size. A 64px sprite changes nominal bounds from 0.64
   to 2 world units when switching 100 -> 32 PPU (3.125x). Developer must preserve
   the intended world pickup footprint using the existing visual owner before
   accepting the binding. A visual-child scale ratio of 0.32 preserves the old
   full-canvas bounds where appropriate; never scale the collider/gameplay root
   or globally rescale retained 100-PPU items. Verify pooled reuse too.
5. ApprovedVisualIntegration.AuthorTraits currently unconditionally reapplies
   24 old placeholder mappings, including 21 of these new icon IDs and 3 retained
   boss IDs. Update/guard that relevant authoring mapping as part of integration,
   or it can undo the new bindings on a later authoring run. StructuralFrameAuthoring
   only assigns its borrowed icon when creating a missing definition. None of
   these authoring tools was run or edited here.

FRAME AND TEXT COMPATIBILITY — OBSERVATIONS FOR THE DEVELOPER
Verified against the current saved TestSlotButton.prefab, shared inventory prefab,
CurseEquipmentAuthoring, BuildStatusSlotButtonUI and Settlement.unity bindings.
The earlier pack-33 recommendation of a 64px slot/32px icon is not the current UI.

Inventory storage: 44x44 card; 18x18 icon at local top-left (13,5); kind label
36x9 at top 24.5; amount label 40x9 at top 33.5. The nominal icon/text gap is
only 1.5px. Current-active and selected-detail frames are 32x32 with 18x18 icons.
Idle/Selected/Locked frame imports use a 12px border with UI multiplier 3.125;
Equipped has zero border and scales as a whole. That difference matters to badges.

The native mockup's Locked marker intersects opaque icon pixels for all 28 new
icons (1–27 sampled pixels). The Locked frame keeps its 12px top slice, while
the icon begins at y5. This is a geometry warning from an integer-rounded art
model, not a claim of executed Unity clipping tests. Drawing order and unowned
tint determine which part is obscured in-game. Locked previews use the saved
0.35 RGB / 0.7 alpha icon tint; no unowned overlay is assigned in the prefab.

Selected+Equipped uses the separate cropped check marker, anchored to the card's
top quarter: 11x8.25px at 44px card size. The rounded mockup found no overlap
with the 28 new silhouettes, but the fractional size requires actual pixel-grid
review. The 32px Current Active check and icon have visible separation.

Do not shrink or offset individual icon exports to hide the Locked issue: it
would make their optical alignment inconsistent elsewhere. Current card geometry
cannot put a full 18px icon below a 12px marker band AND above the label starting
at y24.5. The developer should resolve the marker's reserved space within the
existing hierarchy and owner. No layout, selection or equipment behavior changed.

Settlement: the saved first board card is 70x25, with a 10x10 icon centered 7px
from its left edge, plus a 55x23 label rectangle beginning 13px from the left.
The icon ends at x12, leaving roughly 1px before the label. The fitted indicator
has its own 24x8 bottom-right rectangle. The detail icon is 18x18. A prior
authoring script's 70x24 values are superseded by this saved scene measurement.
At 10px, tiny coils/bolts disappear; frame mass, long rails, tripod, open spars,
aperture and color accents remain useful, but names are necessary for recognition.
No identical raster pairs were found at 10px or 18px; that is not a perceptual
acceptance test. Retain the existing separate text and fitted/locked labels.

PREVIEWS AND EVIDENCE BOUNDARY
Previews/ contains 19 images, each exactly 480x270:
- Equipment_18px_Comparison and Settlement_10px_Comparison: old/new at actual size.
- Frame_States_01..07: every new icon in Idle, Selected, Equipped, Locked and
  Selected+Equipped; card text is a labeled stand-in for Unity TMP.
- Inventory_Shared/Research/Sweeper/Breacher/Lancer_Mockup: native existing
  inventory framing, bounded icon substitutions and explicit art-only detail text.
  The Current Active panel retains real Reinforcement art, not a passive trait.
- Settlement_Structural/Research_Mockup: same equipment IDs and existing labels,
  with 10px card icons and the 18px detail icon replaced in a saved game capture.
- Current_Active_Reuse: eight retained Reinforcement examples at 32px frame/18px icon.
- Cursor_Existing_Dark/BrightBase: retained 64px cursor texture comparisons.

All new contextual images are labeled ART MOCKUP/MOCKUP. Backgrounds are earlier
local Unity captures, not new Play Mode execution with these icons. Original
captures remain untouched. preview_provenance.json gives each capture path.
Existing_Icons_ContactSheet.png and New_Icons_ContactSheet.png are larger audit
sheets for source-scale inspection, not native gameplay screenshots.

CURSORS — REUSE AUDIT, PROPOSAL ONLY FOR NEW DIRECTION
Settlement.unity already supplies Default static fallback from
Assets/Space Kit/Mouse/Pressed_Mouse.png, 64x64, hotspot (0,0), with an existing
Settlement animation. Expedition scene-default Crosshair uses
Assets/Space Kit/Mouse/Crosshair.png, 64x64, hotspot (32,32). Preserve both and
their existing animation frames/presets. cursor_existing_mapping.json records them.

MouseCursorManager has no approved EnemyAim or world Interaction state enum;
MouseCursorTarget currently describes UI Selectable hover/press/disabled states.
Crosshair is a scene default, not evidence of approved enemy targeting rules.
On the bright base capture the thin white crosshair ring competes with floor
lines; its dark edge and cyan center help. At file-native 64px both textures are
large relative to 480x270. Hardware cursor pixels and OS DPI are not represented
by a GameView capture, so the mockup does not establish runtime cursor scale.

Read CURSOR_AND_STRUCTURE_PROPOSAL.txt. No unapproved replacement cursor, enemy
state, interaction state, spread fan or range asset was exported as final artwork.
Range/spread variation, choke, center weighting and slug behavior already exist
in ShotgunWeapon; a single fixed cone bitmap could misrepresent them. Developer
and design retain range meaning, state priority, targeting, recoil and geometry.

RAIDER BASE / TRADING STATION — EXISTING ART REUSED
Existing packs already contain editable art:
  ../12_SalvageTradingStation/: neutral, shield-active, hostile/shield-broken
  ../13_RaiderBase/: outpost, turret, power node and storage; normal/active/damaged
See structure_reuse_mapping.json for exact source/export/runtime/prefab paths.
Current runtime NeutralShop, RaiderOutpost, RaiderPowerNode(+Active), RaiderStorage
and RaiderTurret bindings resolve. Base B inherits Base A's established layout.
Existing pack pixels and gameplay layouts were not replaced or regenerated.

Current functional requirements were inspected: bases are combat/salvage/rescue
encounters with guards, security node, powered turrets/gates, storage, prison,
NPC rescue and portal routes. Shops support trade/repair/maintenance, a neutral
safe zone, an approach/portal-arrival point outside the body collider, shield
warning/recovery, and hostility from shield break or defense/security sabotage.
Their existing authorities and saved footprints remain the reference.

The earlier 128px station's suggested art approach (64,112) is not authority to
move the current portal, colliders or trade zone. Source poses are available for
reuse, but no approved revised collision-aligned modular footprint, zone/approach
map, or full mapping from Warning/recovery/hostility states to module poses was
found for a NEW layout. Such final modular production is deferred. Do not equate
the shield-active art pose with a gameplay Warning state without that mapping.

CHECKS ACTUALLY PERFORMED
- Parsed current catalogs, definitions, effects, source paths and icon GUID/fileIDs.
- Reopened all 28 Aseprite sources; compared 114,688 pixels with the PNG exports.
- Verified 64x64 dimensions, five layers, one static tag/frame, bounds with at least
  a 2px transparent margin, binary alpha/zero transparent RGB, sampled palette,
  exact 2px construction grid, and no source/export mismatch.
- Ran the create-only generator in a separate Temp directory; all 28 exported
  PNGs are byte-identical to the delivered production set.
- Inspected source-scale and real 18px/10px previews, current-active frames,
  card states and native contextual mockups. Recorded geometric overlap warnings.
- Audited original-numbered PNG agreement for 112 retained/borrowed bindings.
- Checked preservation hashes for 4,084 pre-existing project/art/doc files.
  4,082 remain byte-identical. Two gameplay files changed concurrently outside
  this art work: FrigateTriadBossController.DefenseOverseer.cs and
  ExpeditionOperationController.Briefing.cs. This task did not write or revert
  them. All protected artwork and .meta files remain unchanged. See
  preservation_validation.json for exact paths and hashes.
- Checked new report links, file counts and preview dimensions. See validation.json.

The pre-existing Aseprite PixelLab handle-pose.lua:58 dialog warning appeared at
batch startup. Generation, reopening, comparison and deterministic rebuild all
completed successfully; the extension was not modified.

PRESERVED SCOPE
Approved player projectiles, +25% player presentation, all boss sprites/VFX,
three-layer backgrounds, Curse VFX, old-border developer work, frame originals,
legacy equipment and every existing production binding/import were preserved.
No new missing Curse particle asset was identified; particle scale animation and
old-border removal remain developer validation. No audio work was performed.

REQUIRED AFTER INTEGRATION — NOT EXECUTED BY THIS ART PASS
Run relevant Unity import/compile and asset/reference validation, then actual
native 480x270 Play Mode checks. Confirm all 28 references, retained legacy/boss/
Curse/Reinforcement references, 32-PPU pickup footprint and pooling, current-active
charges and recharge fill, Selected/Equipped/Locked combinations, both inventory
and Settlement sizes, English/Korean labels, clipping/scrolling and dark/bright
backgrounds. Verify authoring reruns do not restore old placeholder bindings.
The Locked badge intersection is unresolved until reviewed in the real UI.
No Unity import, Test Runner, Play Mode or gameplay acceptance is claimed here.
