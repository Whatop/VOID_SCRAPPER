import sys
sys.dont_write_bytecode = True
from audit_equipment_art import ROOT,OUT,read,write,sha
from pathlib import Path
from PIL import Image
import collections,html,json,os,re,subprocess
from urllib.parse import quote,unquote

def link(path,label=None):
    relative=os.path.relpath(ROOT/path,OUT).replace('\\','/')
    return '<a href="'+quote(relative,safe='/')+'">'+html.escape(label or path)+'</a>'
def pic(path,size):
    return '<img width="'+str(size)+'" height="'+str(size)+'" src="'+quote(os.path.relpath(ROOT/path,OUT).replace('\\','/'),safe='/')+'" alt="'+html.escape(Path(path).stem)+'">'
rows=json.loads(read(OUT/'inventory.json'));spec=json.loads(read(OUT/'equipment_spec.json'))
structures=[]
for name,source,export,runtime,prefab,renderer in [
 ('Trading station','12_SalvageTradingStation/salvage_trading_station_neutral.aseprite','12_SalvageTradingStation/salvage_trading_station_neutral.png','NeutralShop','Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab','Visual'),
 ('Raider outpost','13_RaiderBase/raider_outpost.aseprite','13_RaiderBase/raider_outpost_normal.png','RaiderOutpost','Assets/03_Prefabs/Enemy/PF_FactionBase_A.prefab','Visual/Walls_Trigger/Center'),
 ('Raider turret','13_RaiderBase/raider_turret.aseprite','13_RaiderBase/raider_turret_normal.png','RaiderTurret','Assets/03_Prefabs/Turret.prefab','HeadPivot'),
 ('Raider power node','13_RaiderBase/raider_power_node.aseprite','13_RaiderBase/raider_power_node_normal.png','RaiderPowerNode','Assets/03_Prefabs/Enemy/PF_FactionBase_A.prefab','Visual/Object/FIXED_MUCHINE'),
 ('Raider power node active','13_RaiderBase/raider_power_node.aseprite','13_RaiderBase/raider_power_node_active.png','RaiderPowerNodeActive','Assets/03_Prefabs/Enemy/PF_FactionBase_A.prefab','Visual/Object/FIXED_MUCHINE/VisualRoot'),
 ('Raider storage','13_RaiderBase/raider_storage.aseprite','13_RaiderBase/raider_storage_normal.png','RaiderStorage','Assets/03_Prefabs/Enemy/PF_FactionBase_A.prefab','Visual/Object/CoinBox')]:
    source='ArtTools/Aseprite/Output/'+source;export='ArtTools/Aseprite/Output/'+export;runtime='Assets/Art/ApprovedIntegration/World/'+runtime+'.png'
    guid=re.search(r'^guid: (\w+)',read(ROOT/(runtime+'.meta')),re.M)[1]
    structures.append({'role':name,'source':source,'approved_export':export,'runtime_png':runtime,'runtime_guid':guid,'prefab':prefab,'renderer_path':renderer,'prefab_contains_guid':guid in read(ROOT/prefab),'export_runtime_bytes_equal':sha(ROOT/export)==sha(ROOT/runtime),'source_exists':(ROOT/source).is_file(),'decision':'reuse, preserve existing binding and footprint'})
assert all(s['source_exists'] and s['prefab_contains_guid'] for s in structures)
write('structure_reuse_mapping.json',structures)

baseline=json.loads(read(OUT/'preservation_baseline.json'))
drift=[p['path'] for p in baseline if not(ROOT/p['path']).exists() or sha(ROOT/p['path'])!=p['sha256']]
external_paths={'Assets/02_Scripts/Boss/FrigateTriadBossController.DefenseOverseer.cs','Assets/02_Scripts/RunRuntime/ExpeditionOperationController.Briefing.cs'}
assert set(drift)<=external_paths,drift
write('preservation_validation.json',{'passed_art_preservation':True,'all_snapshot_hashes_unchanged':not drift,'checked_files':len(baseline),'unchanged_files':len(baseline)-len(drift),'concurrent_external_changes':[{'path':path,'baseline_sha256':next(b['sha256']for b in baseline if b['path']==path),'current_sha256':sha(ROOT/path),'handling':'Outside art scope; not written or reverted by this task.'}for path in drift],'scope':'Task-start hashes of existing first-party scenes, definitions, code, prefabs, art, sources/exports/scripts and design documents; tracked and untracked files included. No blanket claim for ignored logs or vendor files.'})

parts=['''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>VOID SCRAPPER Equipment Art Handoff</title>
<style>body{margin:0;background:#0d1620;color:#dfedf0;font:15px/1.6 system-ui}main{max-width:1360px;margin:auto;padding:28px}h1{font-size:30px;line-height:1.2}h2{margin-top:34px;color:#66c4d6}a{color:#8ed8e8}code,pre{font-family:Consolas,monospace}pre{white-space:pre-wrap;font-size:13px;background:#121f29;padding:18px}img{image-rendering:pixelated;object-fit:contain;background:#101b25}figure{margin:12px 0}figcaption{font-size:12px;color:#a3b9c4}.grid{display:flex;gap:18px;flex-wrap:wrap}.native{width:480px;max-width:none;height:270px}.card{background:#17232e;padding:14px;border:1px solid #405663}.warning{border-left:4px solid #d59856;padding:12px 18px;background:#29251f}.scroll{overflow:auto}table{border-collapse:collapse;width:100%;font-size:12px}td,th{text-align:left;vertical-align:top;border-bottom:1px solid #405663;padding:10px;overflow-wrap:anywhere}th{position:sticky;top:0;background:#263a48}td:first-child{min-width:185px}td small{color:#9bb3bf}input{padding:10px;width:420px;max-width:90%;background:#17232e;color:white;border:1px solid #66c4d6}.status{color:#9fdec2}summary{cursor:pointer;color:#8ed8e8;font-size:18px}li{margin-bottom:5px}</style><main>
<h1>VOID SCRAPPER<br>Equipment icons &amp; art handoff</h1>
<p>Current local tree · 6 October 2026 · 480×270 · 32 PPU target · editable Aseprite</p>
<p class="status">28 dedicated icons created · 72 traits + 41 Reinforcements audited · 85 existing item artworks retained for reuse.</p>
<div class="warning"><b>Art delivery, integration pending.</b> No Unity assets or bindings changed. Locked badge clearance and 100→32 PPU pickup size need developer validation. New cursor direction and revised modular structure layouts remain proposals/dependencies. Every contextual preview below is a mockup, not new Play Mode evidence.</div>
<p><a href="README.txt">English completion report and developer handoff</a> · <a href="equipment_spec.json">28-entry integration map</a> · <a href="inventory.json">113-entry inventory</a> · <a href="CURSOR_AND_STRUCTURE_PROPOSAL.txt">Cursor and structure proposal</a> · <a href="validation.json">Checks actually performed</a></p>
<h2>Native-size review</h2><div class="grid">''']
for name,caption in [('Equipment_18px_Comparison_480x270.png','Current borrowed icon → new dedicated icon, both 18×18.'),('Settlement_10px_Comparison_480x270.png','Settlement card size, 10×10. Names remain necessary for recognition.'),('Inventory_Sweeper_Mockup_480x270.png','Existing inventory framing with icon substitutions. Current Active remains a Reinforcement.'),('Settlement_Structural_Mockup_480x270.png','Existing structural card layout: open/light, standard rails, heavy braces.'),('Settlement_Research_Mockup_480x270.png','Research Special silhouettes and orange/green/blue accents.'),('Current_Active_Reuse_480x270.png','Existing Reinforcement icons; current 32px frame and 18px art.')]:
    parts.append(f'<figure><img class="native" src="Previews/{name}" alt="{html.escape(caption)}"><figcaption>{caption} <a href="Previews/{name}">PNG</a></figcaption></figure>')
parts.append('</div><h2>Frame states: every new icon</h2><p>Saved 44×44 card dimensions. Locked icon tint uses the saved 0.35 RGB / 0.7 alpha. Labels stand in for TMP. State markers are separate from equipment art.</p><div class="grid">')
for i in range(1,8):parts.append(f'<figure><img class="native" src="Previews/Frame_States_{i:02}_480x270.png" alt="Frame-state mockup page {i}"></figure>')
parts.append('</div><h2>Full current inventory</h2><p>Filter by ID, status, role or path. The original fileID/GUID binding and complete effect values are in <a href="inventory.json">inventory.json</a>. PNG originals are explicitly distinguished from layered sources. New imports are only proposed destinations.</p><input id="query" aria-label="Filter inventory" placeholder="Filter equipment ID, role, board, legacy, Special…"><p id="counter">113 entries</p><div class="scroll"><table><thead><tr><th>ID / status</th><th>Actual role / evidence</th><th>Current artwork / original</th><th>Delivery / integration</th></tr></thead><tbody>')
for r in rows:
    src=link(r['source'],'Numbered PNG original') if r['source'] else 'No layered source identified; retain runtime PNG.'
    delivery='Reuse existing artwork and binding.'
    if r.get('new_export'):
        delivery=pic(r['new_export'],64)+'<br>'+link(r['new_source'],'Editable Aseprite')+' · '+link(r['new_export'],'Runtime PNG')+'<br>'+html.escape(r['concept'])+'<br><small>Import destination: '+html.escape(r['integration_destination'])+'</small>'
    parts.append('<tr><td><b>'+html.escape(r['id'])+'</b><br>'+html.escape(r['status'])+'<br><small>'+html.escape(r.get('use_type') or '')+'</small></td><td>'+html.escape(r['role_english'])+'<br>'+link(r['definition'],'Existing definition')+'<br><small>GUID '+r['definition_guid']+'</small></td><td>'+pic(r['current_icon'],64)+'<br>'+link(r['current_icon'],'Current bound PNG')+'<br>'+src+'<br><small>'+html.escape(r['source_note'])+'</small></td><td>'+delivery+'</td></tr>')
parts.append('</tbody></table></div><h2>Cursor reuse and pending direction</h2><p>Existing Default fallback: Pressed_Mouse.png, hotspot (0,0). Existing Crosshair: hotspot (32,32). These previews use one PNG pixel per image pixel; they do not validate OS DPI or hardware-cursor scale. No approved EnemyAim/world Interaction or shotgun display contract was found.</p><div class="grid">')
for n in ['Dark','BrightBase']:parts.append(f'<figure><img class="native" src="Previews/Cursor_Existing_{n}_480x270.png" alt="Existing cursor reuse on {n}"></figure>')
parts.append('</div><p><a href="CURSOR_AND_STRUCTURE_PROPOSAL.txt">Read the explicitly unapproved compact-cursor proposal and structure layout requirements.</a></p><h2>Structure artwork: reuse before production</h2><table><tr><th>Existing role</th><th>Editable source / export</th><th>Current binding</th></tr>')
for s in structures:parts.append('<tr><td>'+s['role']+'</td><td>'+link(s['source'],'Aseprite source')+' · '+link(s['approved_export'],'Approved export')+'</td><td>'+link(s['runtime_png'],'Runtime PNG')+'<br>'+link(s['prefab'],'Existing prefab')+'<br>'+html.escape(s['renderer_path'])+'</td></tr>')
parts.append('</table><p>Existing trade/repair/maintenance, safe-zone, shield/hostility, security/storage/prison and approach/portal owners were inspected. No new collision-aligned modular layout or complete new pose-to-state contract was approved in the current tree. Existing art and layouts were preserved.</p><h2>Complete English handoff</h2><details><summary>Read report, checks, preservation and remaining Unity work</summary><pre>'+html.escape(read(OUT/'README.txt'))+'</pre></details><h2>Source-scale comparison</h2><p>64px originals retain more decorative detail; the new equipment mechanisms use fewer colors and larger clusters for small UI display. This contact sheet is an art review image, not a runtime capture.</p><img src="New_Icons_ContactSheet.png" width="840" height="480" alt="New source-scale and 18px icons"><p><a href="Existing_Icons_ContactSheet.png">All existing item icons</a> · <a href="source_export_validation.json">114,688 pixel comparisons</a> · <a href="frame_layout_measurements.json">Layout measurements</a> · <a href="preservation_validation.json">Preservation result</a></p><script>const q=document.getElementById("query");q.addEventListener("input",()=>{let n=0;for(const r of document.querySelectorAll("tbody tr")){r.hidden=!r.textContent.toLowerCase().includes(q.value.toLowerCase());if(!r.hidden)n++;}document.getElementById("counter").textContent=n+" entries";});</script></main></html>')
(OUT/'REVIEW.html').write_text(''.join(parts),encoding='utf-8')

preview_files=list((OUT/'Previews').glob('*.png'))
assert len(preview_files)==19 and all(Image.open(p).size==(480,270)for p in preview_files)
source_validation=json.loads(read(OUT/'source_export_validation.json'))
rebuild=json.loads(read(OUT/'rebuild_validation.json'))
all_links=re.findall(r'(?:href|src)="([^"]+)"',read(OUT/'REVIEW.html'))
missing=[url for url in all_links if url!='validation.json' and not(OUT/unquote(url)).exists()]
assert not missing,missing
assert len(rows)==113 and all((ROOT/r['current_icon']).exists()for r in rows)
assert len({r['id']for r in rows})==113
assert len(list((OUT/'Sources').glob('*.aseprite')))==len(spec['icons'])==28
assert len(list((OUT/'Exports').glob('*.png')))==28
for p in (ROOT/'ArtTools/Aseprite/Scripts').glob('*equipment*'):
    if p.is_file():assert not p.read_bytes().startswith(b'\xef\xbb\xbf'),p
write('validation.json',{'passed':True,'scope':'Offline art/source/static-reference checks only','trait_catalog_count':72,'reinforcement_catalog_count':41,'production_item_total':113,'new_icon_count':28,'source_export_pixels_compared':source_validation['pixelsCompared'],'source_export_passed':source_validation['passed'],'rebuild_byte_identical':rebuild['byteIdentical'],'native_480x270_mockups':len(preview_files),'unchanged_existing_files':len(baseline)-len(drift),'concurrently_changed_gameplay_files_left_untouched':drift,'html_local_links_checked':len(all_links),'missing_links':missing,'unity_import_executed':False,'unity_asset_validation_executed':False,'unity_test_runner_executed':False,'unity_play_mode_executed':False,'open_items':['Locked badge clearance in actual UI','32 PPU pickup world size compatibility','Approved enemy/interaction cursor direction and state contract','Shotgun effective-range/spread contract','Any new modular structure footprint and pose/state contract']})
write('delivery_manifest.json',{'generator':'void-equipment-icons-v1','files':[{'path':p.relative_to(OUT).as_posix(),'bytes':p.stat().st_size,'sha256':sha(p)}for p in sorted(OUT.rglob('*'))if p.is_file() and p.name not in ('delivery_manifest.json','git_status_after.txt')]})
(OUT/'git_status_after.txt').write_bytes(subprocess.check_output(['git','status','--short','-uall'],cwd=ROOT))
print('FINAL CHECKS PASSED:',28,'sources/',28,'exports/',len(preview_files),'native mockups/',len(baseline)-len(drift),'unchanged files/',len(drift),'concurrent changes left untouched/',len(all_links),'report links')
