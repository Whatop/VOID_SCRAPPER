VOID SCRAPPER - BASE / STATION PRESENTATION, PACK 42
2026-10-07, English art handoff. Current local working tree.

Eight new editable Aseprite sources and transparent PNG exports are in Sources/
and Exports/. These are static state poses, not looping animations.

Open REVIEW.html for the native 480x270 review gallery.
Read HANDOFF.txt before integration; runtime_state_map.json is the precise map.

The subsequent developer contract defines a 3x2-world-unit service floor at the
saved PortalArrivalPoint. Its 96x64 source/export and three additional native
mockups are complete. Read SERVICE_FLOOR_HANDOFF.txt for the new contract.
The initial HANDOFF.txt and 14 earlier previews remain historical evidence;
their service-area pending text is superseded by this addendum. Unity integration,
portal eligibility, import/reference checks and Play Mode remain developer work.

Approved packs 12 and 13, player presentation/projectiles, boss artwork/VFX,
backgrounds, all Unity data and unrelated local work are unchanged.
No commit, push, gameplay edit or production binding was made.

Evidence:
- asset_manifest.json: sources, exports, layers, canvases and anchors.
- reuse_inventory.json: original assets reused and why.
- runtime_state_map.json: state owner, predicate, placement, import and dependencies.
- validation.json: reopened Aseprite/PNG pixel comparisons and original-layer checks.
- preview_manifest.json: exact context sources and limitations for each mockup.
- preview_validation.json: native dimensions and review scope.
- preservation_validation.json: SHA-256 comparison against the starting tree.
- Evidence/approved_original_hashes.json: all 40 original pack-file hashes.
- asset_hashes.json: hashes of the seven new editable sources and seven exports.

Production scripts in ../../Scripts/ are specific to this additive pack:
audit_base_station_art.py, inspect_base_station_sources.lua,
Generate-BaseStationStates.ps1, build_base_station_states.lua,
validate_base_station_states.lua, review_base_station_states.py,
finalize_base_station_handoff.py. The service addendum uses
build_station_service_floor.lua and review_station_service_floor.py. The original
review/finalizer scripts refuse to overwrite metadata after the service addendum.

The generator refuses to overwrite its Sources/ or Exports/ folders. Do not run
the old full-pack generators with replacement flags. New assets must be imported
additively by the implementation owner, preserving existing .meta/GUID references.
