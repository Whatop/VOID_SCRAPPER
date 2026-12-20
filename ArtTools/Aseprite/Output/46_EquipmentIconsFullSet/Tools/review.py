"""Offline native-size art fixtures. No screenshots or runtime claims are generated."""
from audit import *
from PIL import ImageChops
import html,math,itertools,textwrap
M=json.loads(read(OUT/'manifest.json'));rows=M['entries'];byid={r['id']:r for r in rows};P=OUT/'Previews';BG=(13,22,32,255);INK=(223,237,240,255);SUB=(139,159,173,255)
fonts={s:ImageFont.load_default(size=s) for s in [8,9,10,11,12]}
def text(im,x,y,t,size=9,c=INK):
 d=ImageDraw.Draw(im);d.fontmode='1';d.text((x,y),t,font=fonts[size],fill=c)
def box(im,rect,fill=(19,32,43,255),edge=(53,71,85,255)):ImageDraw.Draw(im).rectangle(rect,fill,edge)
def load(p):return Image.open(ROOT/p).convert('RGBA')
def icon(r,size=18,old=False):return load(r['referencePreview'] if old else r['export']).resize((size,size),Image.Resampling.NEAREST)
def mask(r,size):
 im=icon(r,size);white=Image.new('RGBA',im.size,INK);white.putalpha(im.getchannel('A'));return white
def blank(title):
 im=Image.new('RGBA',(480,270),BG);text(im,7,4,'MOCKUP / '+title,9);return im
def native(name,im):
 assert im.size==(480,270);im.convert('RGB').save(P/(name+'_480x270.png'));im.resize((1920,1080),Image.Resampling.NEAREST).convert('RGB').save(P/(name+'_4x.png'))
def code(r):return ('T' if r['kind']=='Trait' else 'R')+r['fileStem'].split('_')[0]
groups={'Board':[r for r in rows if r['category'] in ['Board','Structural','Research Special']], 'HiddenStory':[r for r in rows if r['category'] in ['Hidden Boss','Story Curse']], 'Legacy':[r for r in rows if r['category']=='Legacy'], 'Reinforcements':[r for r in rows if r['kind']=='Reinforcement']}
index=[]
for name,rr in groups.items():
 w=800;h=36+math.ceil(len(rr)/8)*114;im=Image.new('RGBA',(w,h),BG);text(im,8,6,name+' / new 64px; native 18px + 10px + 10px silhouette',12)
 for i,r in enumerate(rr):
  x=i%8*100;y=36+i//8*114;im.alpha_composite(icon(r,64),(x+3,y));im.alpha_composite(icon(r,18),(x+73,y+4));im.alpha_composite(icon(r,10),(x+73,y+31));im.alpha_composite(mask(r,10),(x+73,y+49));text(im,x+3,y+68,code(r)+' '+r['reviewNameEnglish'].split()[0][:10],9);text(im,x+3,y+83,r['id'].split('_')[-1][:16],8,SUB)
  index.append({'id':r['id'],'sheet':'Previews/Contact_'+name+'.png','cell':[x,y,100,114]})
 im.convert('RGB').save(P/('Contact_'+name+'.png'))
 for page,start in enumerate(range(0,len(rr),24),1):
  im=blank(name+' / old > new / 18px, 10px, mask')
  for i,r in enumerate(rr[start:start+24]):
   x=6+i%6*79;y=25+i//6*57;text(im,x,y,code(r)+' '+r['id'].split('_')[-1][:8],8)
   im.alpha_composite(icon(r,18,True),(x,y+13));text(im,x+20,y+17,'>',8,SUB);im.alpha_composite(icon(r,18),(x+29,y+13));im.alpha_composite(icon(r,10),(x+51,y+13));im.alpha_composite(mask(r,10),(x+65,y+13));text(im,x,y+36,r['reviewNameEnglish'][:15],8,SUB)
  text(im,6,258,'Point-sampled sizes. Offline mockup; Unity text/rendering unverified.',8,SUB);native('Native_'+name+'_'+str(page).zfill(2),im)
save('contact-index.json',index)
frames={state:load('Assets/Art/ApprovedIntegration/RegionPresentation/UI_EquipmentSlot_64_'+state+'.png') for state in ['Idle','Selected','EquippedMarker']}
lock=load('Assets/Art/ApprovedIntegration/RegionPresentation/UI_EquipmentSlot_64_LockedMarker.png')
def sliced(src,w=44,h=44,b=12):
 im=Image.new('RGBA',(w,h));ss=[0,b,64-b,64];xx=[0,b,w-b,w];yy=[0,b,h-b,h]
 for y in range(3):
  for x in range(3):im.alpha_composite(src.crop((ss[x],ss[y],ss[x+1],ss[y+1])).resize((xx[x+1]-xx[x],yy[y+1]-yy[y]),Image.Resampling.NEAREST),(xx[x],yy[y]))
 return im
def slot(r,selected=False,equipped=False,locked=False):
 im=Image.new('RGBA',(44,44),(15,24,30,255));im.alpha_composite(sliced(frames['Selected' if selected else 'Idle']));ic=icon(r,18)
 if locked:
  bands=ic.split();ic=Image.merge('RGBA',tuple(ch.point(lambda v:v*(.7 if j==3 else .35))for j,ch in enumerate(bands)))
 im.alpha_composite(ic,(13,5))
 if equipped and not locked:im.alpha_composite(frames['EquippedMarker'].resize((8,6),Image.Resampling.NEAREST),(33,3))
 if locked:im.alpha_composite(lock.resize((8,6),Image.Resampling.NEAREST),(33,4))
 text(im,4,24,'Active' if r['category']=='Active Reinforcement' else 'Charge' if r['kind']=='Reinforcement' else 'Trait',8,SUB)
 text(im,3,33,code(r),8);return im
overlap=[];states=list(itertools.product([False,True],repeat=3))
for r in rows:
 mask18=Image.new('L',(44,44));mask18.paste(icon(r,18).getchannel('A'),(13,5))
 for selected,equipped,locked in states:
  mark=Image.new('L',(44,44))
  if locked:mark.paste(lock.resize((8,6),Image.Resampling.NEAREST).getchannel('A'),(33,4))
  elif equipped:mark.paste(frames['EquippedMarker'].resize((8,6),Image.Resampling.NEAREST).getchannel('A'),(33,3))
  frame=sliced(frames['Selected' if selected else 'Idle']).getchannel('A')
  overlap.append({'id':r['id'],'selected':selected,'equipped':equipped,'locked':locked,'markerIntersectionPixels':sum(a>0 and b>0 for a,b in zip(mask18.get_flattened_data(),mark.get_flattened_data())),'frameIntersectionPixels':sum(a>0 and b>0 for a,b in zip(mask18.get_flattened_data(),frame.get_flattened_data())),'kindTextRectIntersection':0,'iconRect':[13,5,18,18],'kindTextRect':[4,24.5,36,9]})
for name,rr in groups.items():
 for page,start in enumerate(range(0,len(rr),15),1):
  im=blank(name+' / saved 44px slot / idle, selected+equipped, selected+locked')
  for i,r in enumerate(rr[start:start+15]):
   x=5+i%3*158;y=25+i//3*47
   for j,args in enumerate([(False,False,False),(True,True,False),(True,True,True)]):im.alpha_composite(slot(r,*args),(x+50*j,y))
  native('Frames_'+name+'_'+str(page).zfill(2),im)
save('Evidence/frame-compatibility.json',{'geometrySource':'Assets/03_Prefabs/TestSlotButton.prefab','stateOwner':'BuildStatusSlotButtonUI.UpdateEquipmentFrame','statesChecked':len(overlap),'rows':overlap,'textOverflowTested':False,'note':'Visual intersection is a nearest-neighbor offline geometry check; not a TMP overflow or Unity test.'})
im=blank('All 8 selected/equipped/locked combinations; UI-owned')
sample=[byid[k]for k in ['shared_cargo_bay','mg_twin_feed','sg_slug_coupler','sn_charge_aperture']]
for j,(sel,eq,lockstate)in enumerate(states):text(im,4+59*j,24,f'S{int(sel)}E{int(eq)}L{int(lockstate)}',8)
for i,r in enumerate(sample):
 for j,args in enumerate(states):im.alpha_composite(slot(r,*args),(6+j*59,40+i*51))
text(im,8,250,'Locked suppresses equipped marker; selection border remains visible.',8,SUB);native('State_Combinations',im)
# Actual saved Reward panel/card rectangles; sample labels are not localization proof.
for kind,ids in [('Traits',['mg_stable_feed','mg_twin_feed','sn_reserve_capacitor']),('Reinforcements',['rf_repair_drone','rf_gravity_mine','rf_sn_scan_marker'])]:
 im=Image.new('RGBA',(480,270),BG);box(im,(16,11,463,258),(10,18,27,255));text(im,32,18,'REWARD CHOICE / ART MOCKUP',11);text(im,32,36,'Saved 448x248 panel; 416x62 cards. Full details remain scrollable.',8,SUB)
 for i,id in enumerate(ids):
  r=byid[id];x=32;y=55+67*i;box(im,(x,y,x+415,y+61));im.alpha_composite(icon(r,24),(x+7,y+6));text(im,x+42,y+4,r['reviewNameEnglish'],9);text(im,x+282,y+4,'Lv 1 / '+field(r['rawDefinition'],'maxLevel','-') if r['kind']=='Trait' else r['category'],8);text(im,x+42,y+20,r['branch']+' / '+r['category'],8,SUB)
  area=Image.new('RGBA',(362,26),(19,32,43,255));wrapped=textwrap.wrap(r['verifiedMeaning'],width=72)
  for j,t in enumerate(wrapped):text(area,0,j*10,t,8)
  im.alpha_composite(area,(x+42,y+32));box(im,(x+406,y+32,x+409,y+57),(31,45,59,255));box(im,(x+406,y+33,x+409,y+40),(128,157,169,255))
 text(im,6,260,'MOCKUP / actual saved geometry; scroll position and text are illustrative.',8,SUB);native('Reward_'+kind,im)
# Saved Settlement slots: use fixed node rectangles; never infer dynamic catalog positions.
geo=json.loads(read(OUT/'Evidence/ui-rectangles.json'));sett=[g for g in geo if 'Settlement.unity' in g['asset']]
byPath={g['path'].split('EquipmentDevelopment/')[-1]:g for g in sett}
shared=[r for r in rows if r['kind']=='Trait' and r['category'] in ['Board','Structural'] and r['id'].startswith('shared_')]
im=blank('Settlement equipment / saved fixed-card geometry')
box(im,(72,24,471,246),(10,18,23,255));text(im,82,28,'Equipment Development',11);text(im,82,51,'Shared / illustration of fitted slots',9,SUB)
for i,r in enumerate(shared[:12]):
 rr=byPath['Slot'+str(i)]['topLeftRect'];x,y,w,h=[round(v)for v in rr];box(im,(x,y,x+w-1,y+h-1));ip=byPath['Slot'+str(i)+'/Icon']['topLeftRect'];ix,iy=int(ip[0]),int(ip[1]);im.alpha_composite(icon(r,10),(ix,iy));text(im,ix+13,iy,r['reviewNameEnglish'][:12],8);text(im,ix+13,iy+11,'Lv 1',8,SUB)
r=byid['shared_cargo_bay'];im.alpha_composite(icon(r,18),(313,28));text(im,338,30,r['reviewNameEnglish'],9);box(im,(313,67,467,183),(16,26,32,255))
for j,line in enumerate(['Raises cargo capacity.','Names, effects, levels,','costs and action status','remain UI-owned.','','No new prices or levels','are proposed here.']):text(im,319,74+j*12,line,8)
text(im,7,258,'MOCKUP / fixed slots and inspection icon; catalog scroll is not simulated.',8,SUB);native('Settlement',im)
# Current inventory prefab has a separate Current Active frame and detail frame.
im=blank('Inventory / saved panel and icon geometry')
box(im,(27,20,456,264),(10,18,24,255));box(im,(34,56,235,155));box(im,(34,164,235,251));box(im,(242,56,449,251));text(im,39,62,'Active Reinforcement',8);text(im,40,169,'Equipment storage',8);text(im,251,72,'Twin feed',10)
active=byid['rf_guard_drone'];detail=byid['mg_twin_feed'];im.alpha_composite(sliced(frames['Idle'],32,32),(41,75));im.alpha_composite(icon(active,18),(48,83));im.alpha_composite(sliced(frames['Selected'],32,32),(408,61));im.alpha_composite(icon(detail,18),(415,69))
text(im,80,83,'Guard drone',9);text(im,80,101,'Bullet clearing on deployment;',8);text(im,80,112,'brief orbit and interception.',8);text(im,40,140,'Ready / charges: UI-owned',8,SUB)
for j,line in enumerate(['MG / levels remain UI-owned','Stabilizes sustained fire.','At maximum level, periodically','adds a delayed follow-up shot.','','Not permanent double projectiles.','Details remain scrollable.']):text(im,250,103+j*13,line,8)
for i,id in enumerate(['mg_twin_feed','mg_stable_feed','sg_slug_coupler','sn_reserve_capacitor']):im.alpha_composite(slot(byid[id],i==0,False,False),(38+i*47,186))
text(im,8,255,'MOCKUP / status wording is illustrative; no new action rules.',8,SUB);native('Inventory_CurrentActive',im)
# Pickup sizes from saved camera and 1x root/IconSprite scales; not a gameplay capture.
im=blank('World pickup scale / 32 screen px per world unit')
for j,ids in enumerate([['shared_cargo_bay','mg_twin_feed','rf_shield_cell'],['boss_sector_barrier','special_matter_compression','pixel_curse']]):
 for i,id in enumerate(ids):
  r=byid[id];normalized=r['kind']=='Trait' and r['category'] in ['Board','Structural','Research Special'];px=64/100*32 if normalized else 64/r['expectedPPU']*32;x=18+i*156;y=37+j*105;box(im,(x,y,x+139,y+85),(7,14,22,255));im.alpha_composite(icon(r,round(px)),(x+8,y+6));text(im,x+4,y+71,code(r)+' / '+str(round(px,2))+'px',8);r['worldPickupReview']={'cameraPixelsPerUnit':32,'authoredRootScale':1,'authoredIconScale':1,'manufacturableNormalization':normalized,'expectedCanvasScreenPixels':px,'roundingPreviewOnly':True}
text(im,8,250,'MOCKUP / standard pickup canvas ~20.48px. Curse is size reference only;',8,SUB);text(im,8,260,'Curse field drop is disabled. Drone reuse of item art needs Play checks.',8,SUB);native('World_Pickup_Scale',im)
# Small-size nearest silhouette pairs, a review aid (not human recognition proof).
neighbors=[]
for r in rows:
 aa=icon(r,10).getchannel('A');best=None
 for other in rows:
  if r==other:continue
  bb=icon(other,10).getchannel('A');inter=sum(a>0 and b>0 for a,b in zip(aa.get_flattened_data(),bb.get_flattened_data()));union=sum(a>0 or b>0 for a,b in zip(aa.get_flattened_data(),bb.get_flattened_data()));iou=inter/union if union else 0
  if best is None or iou>best['silhouetteIoU']:best={'id':r['id'],'neighbor':other['id'],'silhouetteIoU':round(iou,4)}
 neighbors.append(best)
save('Evidence/small-silhouette-neighbors.json',neighbors)
seen=set();pairs=[]
for row in sorted(neighbors,key=lambda r:r['silhouetteIoU'],reverse=True):
 key=tuple(sorted([row['id'],row['neighbor']]))
 if key not in seen:pairs.append(row);seen.add(key)
im=blank('Closest 10px silhouettes / color-independent inspection')
for i,n in enumerate(pairs[:20]):
 x=8+i%4*118;y=26+i//4*45;r=byid[n['id']];o=byid[n['neighbor']];text(im,x,y,code(r)+' / '+code(o),8)
 for j,item in enumerate([r,o]):im.alpha_composite(icon(item,18),(x+j*50,y+14));im.alpha_composite(mask(item,10),(x+24+j*50,y+18))
native('Similar_Silhouettes',im)
save('manifest.json',M)
esc=html.escape
cards=[]
for r in rows:
 attrs=esc(' '.join([r['id'],r['displayName'],r['category'],r['reviewNameEnglish'],r['verifiedMeaning']]),quote=True);src='Exports/'+r['fileStem']+'.png';old='References/'+r['fileStem']+'.png'
 cards.append(f'<article data-search="{attrs}"><small>{esc(code(r)+" / "+r["category"])}</small><h3>{esc(r["reviewNameEnglish"])}</h3><code>{esc(r["id"])}</code><p>{esc(r["displayName"])}</p><div class="art"><img width="64" height="64" src="{src}"><img width="18" height="18" src="{src}"><img width="10" height="10" src="{src}"><img class="mask" width="10" height="10" src="{src}"></div><div class="old">Before 18px <img width="18" height="18" src="{old}"> After <img width="18" height="18" src="{src}"></div><p>{esc(r["verifiedMeaning"])}</p><p class="muted">{esc(r["visualConcept"])}</p><a href="Sources/{r["fileStem"]}.aseprite">Editable source</a> · <a href="{src}">PNG</a> · PPU {r["expectedPPU"]:g}</article>')
previewlinks=''.join(f'<li><a href="Previews/{esc(p.name)}">{esc(p.stem)}</a></li>'for p in sorted(P.glob('*'))if not p.stem.endswith('_4x'))
htmltext='''<!doctype html><html lang="en"><meta charset="utf-8"><title>VOID SCRAPPER · 113 equipment icons</title><style>
*{box-sizing:border-box}body{margin:0;background:#0d1620;color:#dfeef0;font:15px/1.5 system-ui}header{position:sticky;top:0;background:#0d1620f7;padding:20px 28px;border-bottom:1px solid #364655;z-index:2}h1{font-size:25px;margin:0}input{width:min(600px,85vw);padding:10px;background:#1b2a39;color:white;border:1px solid #657481;border-radius:5px}a{color:#8ad8e0}.intro,details{margin:18px 28px}#grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(290px,1fr));gap:14px;margin:24px}article{background:#142330;border:1px solid #344350;padding:17px;border-radius:6px}article h3{margin:5px 0;font-size:18px}code{font-size:12px;overflow-wrap:anywhere;color:#9faeb7}.art{height:94px;display:flex;align-items:center;gap:22px}.art img,.old img{image-rendering:pixelated;object-fit:contain}.mask{filter:brightness(0) invert(1)}small,.muted{color:#95adbd}.old{display:flex;gap:9px;align-items:center}article[hidden]{display:none}li{display:inline-block;margin:5px 15px 5px 0}button{cursor:pointer;background:#243c4d;color:white;border:1px solid #657481;padding:5px;margin:3px}
</style><header><h1>VOID SCRAPPER · complete equipment icon family</h1><p>113 editable sources + transparent exports · art review, no production integration</p><input id="search" placeholder="Search stable ID, name, category, effect…"><span id="count"></span><div><button data-query="">All</button><button data-query="Legacy">Legacy</button><button data-query="Research Special">Research</button><button data-query="Hidden Boss">Boss</button><button data-query="Story Curse">Curse</button><button data-query="Rechargeable Consumable">Rechargeable</button><button data-query="Active Reinforcement">Active</button></div></header><p class="intro">64px source, native 18px / 10px, silhouette and before/after. View at browser 100%; OS scaling can affect physical size. English review names are explanatory, not new localization. Selected, Equipped, Locked and Current Active remain UI owned. Static art only. <a href="HANDOFF.txt">Developer handoff</a> · <a href="manifest.json">Exact manifest</a></p><details><summary>Indexed contact sheets and offline mockups</summary><ul>'''+previewlinks+'</ul></details><main id="grid">'+''.join(cards)+'''</main><script>const q=document.querySelector('#search'), cards=[...document.querySelectorAll('article')];function filter(){let s=q.value.toLowerCase();cards.forEach(c=>c.hidden=!c.dataset.search.toLowerCase().includes(s));document.querySelector('#count').textContent=' '+cards.filter(c=>!c.hidden).length+' / 113';}q.addEventListener('input',filter);document.querySelectorAll('button').forEach(b=>b.onclick=()=>{q.value=b.dataset.query;filter()});filter();</script></html>'''
(OUT/'REVIEW.html').write_text(htmltext,encoding='utf8')
print('Review pages',len(list(P.glob('*.png'))),'frame checks',len(overlap),'marker intersections',sum(r['markerIntersectionPixels']for r in overlap),'frame intersections',sum(r['frameIntersectionPixels']for r in overlap))
print('Nearest silhouettes',pairs[:8])
