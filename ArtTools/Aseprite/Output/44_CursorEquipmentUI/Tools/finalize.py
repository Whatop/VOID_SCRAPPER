from audit import *
from datetime import datetime,timezone
from PIL import ImageOps
import html

ui='''# Remaining UI review — refreshed after concurrent development

The local tree changed during this art pass. The initial audit found borrowed icon bindings, a top lock/frame intersection and tiny ellipsized Reward text. Another development pass has now integrated the 28 icons, revised the slot marker owner, added Reward body scrolling and fixed cursor pointer ownership. Those changes were inspected and preserved, not authored by this art task. Initial evidence remains in Evidence/initial-*.json. Do not apply the superseded recommendations over the current implementation.

## Equipment frames: historical overlap is now separated

Current TestSlotButton remains 44x44 with an 18x18 icon at top-left (13,5). Kind text is 36x9 starting at (4,24.5); amount is 40x9 at (2,33.5). Detail/current-active frames use 32px framing and 18px icons. The saved Settlement development cards retain small 10px icons and 18px inspection icons. Keep essential names and detail text beside these small silhouettes.

The refreshed prefab binds lockedMarkerImage to EquipmentLockedMarker. It reserves an 8x8 rect at (33,3) with preserveAspect; the existing 16x12 glyph renders about 8x6 at (33,4). The equipped marker is 8x6 at (33,3). BuildStatusSlotButtonUI now uses Selected or Idle borders independently of the lock; shows the separate lock when locked; shows the separate equipped marker when equipped and not locked. Selected+Locked therefore retains selection visibility. The legacy top-lock frame remains a fallback for owners without the new marker binding, not the current prefab's normal path.

The starting renderer had 1–27 frame/icon intersection pixels across the 28 prepared icons in an integer nearest-neighbor model. The refreshed separate top-right marker has zero intersections in the same model, with the icon ending at x=31 and markers starting at x=33. The initial frame was drawn before the icon, so marker readability was also at risk; intersection counts alone never establish which object covers which. The current marker is a later sibling. No additional lock asset or relocation is needed. Keep the developer's existing fix.

Equipment_UI_States_480x270.png is a compatibility fixture of the refreshed saved renderer. It shows all selected/equipped/locked bit combinations and the existing Current Active slot, not a proposal to make impossible combinations playable. Current Active is a slot role. PlayerBuildStatusPanelUI, ReinforcementSlotUI and PlayerReinforcementController own ready, duration, charge and unavailable state. Do not bake any of these into item PNGs or change completed HUD duration/recharge separation.

All 28 prepared icons are now bound to pixel-identical runtime copies. The 10px and 18px comparison sheets show audit-start borrowed art -> retained dedicated art; they do not request a second import. The purple Sniper optics/aperture and narrow penetrators still need perceptual checks at 10px. Zero exact duplicates is not proof of human distinguishability. Keep names, levels, effects and action state accessible; no item redraw was justified.

## Reward/Reinforcement: preserve new scroll presentation

The initial saved panel was 300x240 with three 250x50 cards and 30px icons; code allowed essential text to shrink to 5px and ellipsize. The concurrent RemainingUiEquipmentAuthoring update now saves a 448x248 panel, three 416x62 cards spaced 67px, 24px icons, name 9px, category/level/body/effects 8px. Each card has a 368x26 detail ScrollRect at local (42,32), a masked viewport inset 6px for the scrollbar, effects followed by full description, and scroll reset on rebinding. Current saved layout evidence is ui-live-layout.json. Do not confuse its layout-driven child sizeDelta values with final ContentSizeFitter sizes.

The art pass's earlier alternate Reward layout was superseded before delivery and retained only under Evidence/Superseded. It is not recommended for implementation. No replacement layout mockup is being offered over this newly saved developer work. The completed HUD/shop scrolling is also untouched.

Remaining validation: native text rasterization and all supported localized strings; title/level separation; category height; effects and descriptions reachable by wheel, keyboard/gamepad where supported; scroll reset on option replacement; click versus drag does not consume a reward unintentionally; selection/paused ownership; header body still uses Ellipsis so verify worst-case actual source text. Do not fix a failure by shrinking essential text. No new confirm step, cost or reward mechanic is authorized by this review. Reinforcement options use GetAvailabilityText and BuildRichEffectSummary rather than trait MaxLevel.

## Still observed: research-special manufacturing costs

ShipTraitTreePanel.RefreshManufacturingCosts still requires trait.IsDevelopmentRoster. The three research Specials have that false, but TraitDefinition.IsManufacturableBlueprint and PermanentProgress.GetManufacturingAvailability allow their researched recipes. RefreshEquipmentDetails calls this display method; BuildEquipmentRequirements supplies requirements/status, not a fallback cost. Static result: a researched, unmanufactured Special can reach Manufacture while its price rows remain hidden.

Developer follow-up: reproduce this state, then align the existing cost-row visibility with the existing manufacturable-blueprint authority. Reuse the authored Scrap/Core rows and ownership text. No new layout or art is needed. Current costs are special_sector_stabilization 24 Scrap +1 Core, special_matter_compression 32+2, special_phase_navigation 40+3. The art task did not change this code. Verify researched/unresearched, manufactured/unmanufactured, insufficient resources, unsafe state and failed save. This is an implementation finding, not a balance proposal.

## Acceptance boundary

Offline fixtures are not new Play Mode captures. No Unity tests were run by this art task, and concurrent test files are not credited as our validation. Require current Unity import/reference checks, relevant tests, actual native 480x270 full-speed checks and human readability review after cursor integration. Preserve the separate developer pass's code and saved changes. Recheck the refreshed snapshot if development continues beyond this handoff.
'''
(OUT/'UI_REVIEW.md').write_text(ui,encoding='utf-8')
cp=OUT/'CURSOR_PROPOSALS.md';text=read(cp)
text=text.replace('DPI/resolution scaling and multiple UI target/reset races also need developer validation, but no new gameplay rule is required to integrate the numbered static cursor set. `MouseCursorTarget.OnDisable` unconditionally resetting to the scene default and hover Update reapplying its state are static ownership risks; they were not reproduced as runtime bugs in this art pass.', 'DPI/resolution scaling still needs developer validation. The concurrent development update added manager-owned pointer acquisition/release, owner-only reset and usability refresh while pressed. Preserve that correction; do not apply the initial audit\'s obsolete unconditional-OnDisable-reset concern. These ownership changes do not supply world-target or shotgun data, and no new gameplay rule is required to integrate the numbered static cursor set.')
cp.write_text(text,encoding='utf-8')
# Exact hotspot / transparent-data checks on the new art only.
pngs=sorted((OUT/'Exports').glob('*.png'));assert len(pngs)==8
for p in pngs:
 im=Image.open(p).convert('RGBA');assert all(a or (r==0 and g==0 and b==0) for r,g,b,a in im.get_flattened_data())
 if 'Crosshair' not in p.name:assert im.getpixel((0,0))==(249,252,252,255)
cross=Image.open(OUT/'Exports/07_Crosshair.png').convert('RGBA')
assert cross.tobytes()==ImageOps.mirror(cross).tobytes()==ImageOps.flip(cross).tobytes()
assert not cross.crop((24,24,40,40)).getbbox()
save('Evidence/hotspot-checks.json',{'pointer_tip':[0,0],'pointer_states_verified':7,'crosshair_hotspot':[32,32],'symmetric_both_axes':True,'clear_centre_physical_rect':[24,24,40,40]})
# Refresh static import checks for the concurrent equipment copies.
rows=json.loads(read(OUT/'equipment-live-inventory.json'));imports=[]
for r in rows:
 if not r['dedicated_41']:continue
 p=ROOT/r['current_icon'];mt=read(Path(str(p)+'.meta'))
 settings={k:re.search(r'\b'+k+r': ([^\n]+)',mt)[1] for k in ['spritePixelsToUnits','filterMode','enableMipMap','textureCompression','nPOTScale','spriteMode','alphaIsTransparency'] if re.search(r'\b'+k+r': ([^\n]+)',mt)}
 assert r['matches_prepared_pixels'] and sha(p)==sha(ROOT/r['prepared_export'])
 imports.append({'id':r['id'],'binding':r['current_icon'],'matches_pack_export_bytes':True,'settings':settings})
save('Evidence/current-equipment-imports.json',imports)
save('Proposals/glyph-spec.json',{'approval':'REVIEW ONLY; no enum assignment or production binding','glyphs':[{'name':'EnemyCandidate','canvas':[64,64],'hotspot_top_left':[32,32],'sprite_pivot':'not used if hardware cursor','import':'same Cursor Texture2D settings as cursor-delivery.json if approved','logical_size_at_saved_4x':[16,16]},{'name':'InteractionEligible','canvas':[64,64],'sprite_pivot':[.5,.5],'hotspot':'not applicable; proposed UI prompt child','import':'Sprite Single, Full Rect, PPU32, Point, Clamp, no mipmaps/compression, alpha, no crop','logical_UI_rect':[16,16]}]})
baseline=json.loads(read(OUT/'Evidence/baseline.json'));changed=[];missing=[];art_count=0;art_changed=[]
for p,h in baseline.items():
 path=ROOT/p
 if not path.exists():missing.append(p);continue
 same=sha(path)==h
 if not same:changed.append(p)
 if p.startswith('ArtTools/') or path.suffix.lower() in ['.png','.aseprite','.ase','.psd','.jpg','.tga','.wav','.ogg','.mp3']:
  art_count+=1
  if not same:art_changed.append(p)
assert not art_changed and not missing,(art_changed,missing)
current={rel(p):sha(p) for base in ['Assets','ProjectSettings','Packages'] for p in (ROOT/base).rglob('*') if p.is_file()}
save('Evidence/current-project-snapshot.json',current)
save('Evidence/preservation.json',{'captured_utc':datetime.now(timezone.utc).isoformat(),'baseline_count':len(baseline),'original_art_files_checked':art_count,'original_art_changed':art_changed,'baseline_files_missing':missing,'concurrent_existing_files_changed':changed,'interpretation':'Concurrent developer changes observed and preserved. This art task wrote only inside Output/44_CursorEquipmentUI; total tree unchanged is NOT claimed.','new_production_files_observed':[p for p in current if p not in baseline]})
(OUT/'Evidence/git-status-after.txt').write_bytes(subprocess.check_output(['git','status','--short'],cwd=ROOT))
# Local gallery uses exact native dimensions; the separate 4x files are for inspection.
previews=sorted((OUT/'Previews').glob('*480x270.png'))
body=['<!doctype html><html lang="en"><meta charset="utf-8"><title>VOID SCRAPPER art review</title><style>body{background:#101921;color:#e2e9ee;font:16px system-ui;margin:32px;max-width:1100px}a{color:#80cad8}article{display:inline-block;vertical-align:top;width:500px;margin:0 20px 30px 0}img{image-rendering:pixelated;width:480px;height:270px;border:1px solid #415464}h1{font-size:26px}h2{font-size:16px}p{line-height:1.5}</style><h1>VOID SCRAPPER — cursor and equipment review</h1><p>Art handoff, 2026-10-10. Every image below is a mockup or compatibility fixture, not a new Play Mode capture. Eight numbered cursors are ready for existing-state integration. World/shotgun proposals remain unapproved.</p><p><a href="HANDOFF.txt">Developer handoff</a> · <a href="UI_REVIEW.md">Refreshed UI review</a> · <a href="CURSOR_PROPOSALS.md">World-state proposals</a> · <a href="equipment-asset-map.csv">Exact equipment map</a> · <a href="EQUIPMENT_VALUES.md">Current levels/effects/costs</a></p><p>All 28 dedicated equipment icons were concurrently integrated by a separate developer pass; this audit preserves and verifies their copies. No duplicate rebind is requested. New art sources and PNGs are in Sources/Exports; unapproved glyphs are under Proposals.</p>']
for p in previews:
 name=p.name;mag=name.replace('_480x270','_4x');body.append('<article><h2>'+html.escape(p.stem.replace('_',' '))+'</h2><a href="Previews/'+mag+'"><img src="Previews/'+name+'" alt="'+html.escape(p.stem)+'"></a><p><a href="Previews/'+name+'">Native file</a> · <a href="Previews/'+mag+'">4x inspection</a></p></article>')
body.append('</html>');(OUT/'REVIEW.html').write_text('\n'.join(body),encoding='utf-8')
(OUT/'README.txt').write_text('Start with REVIEW.html and HANDOFF.txt.\nSources/Exports: 8 static existing-state cursors.\nProposals/Sources and Exports: 2 unapproved world-state glyphs.\nEquipment pack 41 reused; concurrent production integration verified, not performed here.\n11 native 480x270 previews + 4x inspection views.\nNo Unity work, commit or push by this art task.\n',encoding='utf-8')
save('delivery-manifest.json',{'files':[{'path':p.relative_to(OUT).as_posix(),'sha256':sha(p),'bytes':p.stat().st_size} for p in sorted(OUT.rglob('*')) if p.is_file() and p.name!='delivery-manifest.json'],'native_previews':len(previews),'new_existing_state_cursors':8,'unapproved_glyphs':2,'reused_equipment_icons':28})
print({'original_art_files_unchanged':art_count,'concurrent_existing_files':len(changed),'equipment_copies_byte_identical':len(imports),'native_previews':len(previews),'hotspots_pass':True})
