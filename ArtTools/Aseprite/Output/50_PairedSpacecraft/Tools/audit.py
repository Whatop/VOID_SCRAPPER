"""Read-only production inventory; writes exclusively to additive pack 50."""
from pathlib import Path
import re,json,hashlib,subprocess,collections,sys
from PIL import Image,ImageDraw,ImageFont
OUT=Path(__file__).resolve().parents[1];ROOT=OUT.parents[3]
def read(p):return p.read_text(encoding='utf-8-sig',errors='replace')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def rel(p):return p.relative_to(ROOT).as_posix()
def save(n,v):(OUT/n).write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf8')
def field(t,k,d=''):
 m=re.search(r'^  '+re.escape(k)+r': (.*(?:\n    [^\n]+)*)',t,re.M)
 if not m:return d
 v=m[1].replace('\n    ',' ')
 if v.startswith('"'):
  try:return json.loads(v)
  except ValueError:pass
 return v
def blocks(p):return {m[2]:m[3]for m in re.finditer(r'--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!|\Z)',read(p),re.S)}
def ref(t,k):
 m=re.search(re.escape(k)+r': \{fileID: (-?\d+)',t);return m[1]if m else ''
def sprite(path,sid):
 im=Image.open(path).convert('RGBA');mt=read(Path(str(path)+'.meta'));rect=[0,0,*im.size];pivot=[.5,.5]
 if field(mt,'spriteMode')=='2':
  sub=next(s for s in re.split(r'    - serializedVersion:',mt.split('  spriteSheet:')[-1])if re.search(r'      internalID: '+str(sid)+r'\b',s))
  rect=[int(float(re.search(r'^        '+k+r': ([^\n]+)',sub,re.M)[1]))for k in ['x','y','width','height']]
  pm=re.search(r'      pivot: \{x: ([\d.-]+), y: ([\d.-]+)',sub)
  if pm:pivot=list(map(float,pm.groups()))
  # Unity SpriteAlignment.Center overrides a stale serialized custom pivot.
  am=re.search(r'      alignment: (\d+)',sub)
  if am and am[1]=='0':pivot=[.5,.5]
 x,y,w,h=rect;im=im.crop((x,im.height-y-h,x+w,im.height-y));return im,{'rectBottomLeft':rect,'pivot':pivot,'ppu':float(field(mt,'spritePixelsToUnits','100')),'textureDimensions':list(Image.open(path).size),'bounds':im.getbbox(),'importText':mt}
