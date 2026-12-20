"""Hand-authored equipment mechanisms, on the approved 2px construction grid.
Writes layer intermediates and review metadata only in pack 46. Aseprite assembles
the actual editable documents; these intermediates are not source substitutes.
"""
from audit import *
import math
M=json.loads(read(OUT/'manifest.json'));PAL=json.loads(read(OUT/'palette.json'))
C={k:tuple(bytes.fromhex(v))+(255,) for k,v in PAL.items()}
NAMES=['01 Hardware silhouette','02 Beveled metal panels','03 Functional mechanism','04 Restrained energy accents','05 Edge highlights']
T='''Cargo bay|Raises cargo capacity.|Open double-rail cargo cradle.
Salvage protocol|Legacy: increases harvest yield from wrecks.|Salvage processor with intake jaws and separated output scrap.
Salvage magnet|Extends pickup collection radius.|Horseshoe collector with open mouth.
Reinforced plating|Legacy: increases maximum HP.|Overlapping riveted armor leaves.
Engine tuning|Increases movement speed.|Large ducted propulsion engine.
Dash capacitor|Reduces dash cooldown.|Twin reservoirs coupled to a discharge nozzle.
Vector thruster|Legacy: extends dash distance.|Swept thruster vanes around a central exhaust.
Repair foam|Legacy: increases healing efficiency; does not itself trigger healing.|Angled dispensing bottle with broad nozzle.
Targeting bus|Legacy: increases damage; does not add homing.|Exposed processor and connection pins.
Accelerator coil|Legacy: increases projectile speed.|Open longitudinal acceleration coil.
Range focusing|Legacy: increases weapon range.|Long telescoping barrel with a small front lens.
Rapid feed|Legacy: increases fire rate.|Curved ammunition feed and sprocket.
Combat gyro|Legacy: reduces spread.|Nested gimbal and central stabilizer axle.
Scrap sorter|Legacy: increases harvest yield and pickup radius.|Branching sorting chute with scrap tray.
Return container|Increases the cargo fraction preserved by emergency return; does not initiate return.|Reinforced container with recessed carry handle.
Radar amplifier|Extends radar scan radius; retains existing discovery rules.|Wide dish on a pedestal.
Active cooler|Reduces active equipment recharge cooldown.|Compact fan housing with coolant connection.
Bulkhead cargo frame|Legacy: cargo and maximum HP bonuses; not a structural profile.|Armored cargo cage with a broad central bulkhead.
Collection route|Legacy: movement speed and pickup radius bonuses.|Collector fork fitted with offset thruster.
Cutting ammunition|Increases damage and harvest-object damage.|Single chisel-tipped cartridge.
Longshot stabilizer|Legacy: projectile speed and weapon range bonuses.|Long rail with a detached stabilization collar.
Survival protocol|Legacy: maximum HP and healing efficiency.|Layered armor plate carrying a repair reservoir.
Lightweight cargo|Legacy: cargo and movement speed bonuses.|Slotted cargo frame with a small side drive.
Return protocol|Legacy: dash cooldown reduction and improved emergency cargo preservation.|Return spool mounted to a cargo latch.
Standard upgrade|Legacy: damage and maximum HP bonuses.|Cross-braced armor and weapon regulator.
Sustained harvest fire|MG: fire rate and harvest-object damage bonuses.|Feed rack integrated into a toothed cutting barrel.
Guidance control|MG: increases homing angle and search radius.|Articulated sensor head over a steering coil.
Stable feed|MG: fire rate bonus and spread reduction.|Two guide rails holding one straight ammunition belt.
Salvage sweep|MG: projectile speed and pickup radius bonuses; no extra ammunition or yield.|Broad collector fork with accelerator rail.
Midrange pressure|MG: damage and range bonuses.|Long pressure chamber and reinforced muzzle.
Choke barrel|Shotgun: reduces pellet spread.|Tapered choke sleeve with a narrow central bore.
Extra pellet|Shotgun: adds projectile count and reduces spread.|Offset cluster of cartridge chambers.
Breaching drive|Shotgun: dash distance and maximum HP bonuses.|Broad armored drive with twin side nozzles.
Close harvest burst|Shotgun: damage and harvest-object damage bonuses.|Short cutting muzzle with toothed front collar.
Taunt resonator|Shotgun: movement speed and radar taunt duration bonuses.|Wide speaker pair around a drive core.
Charge accelerator|Sniper: reduces required charge time.|Diagonal charging contacts feeding a capacitor.
Piercing amplifier|Sniper: increases pierce count; maximum level removes pierce damage falloff.|Single needle through spaced conductor hoops.
Focus lens|Sniper: charge damage and radar scan radius bonuses.|Lens supported by a wide dish rim.
High output core|Sniper: increases charged damage.|Exposed crystal in heavy four-prong containment.
Stealth scan|Sniper: extends radar stealth duration through existing stealth consumer.|Recessed scanner under a faceted hood.
Sector barrier|Hidden boss: periodic one-hit barrier protocol with nearby bullet clearing; not permanent immunity.|Segmented sector shield emitter with recharge hub.
Matter reconstructor|Hidden boss: cargo capacity plus temporary Armor on cargo increase.|Compression jaws feeding an armor plate.
Phase afterimage|Hidden boss: dash-start decoy attracts enemies; not teleportation.|Solid emitter with offset dotted hull echo.
Semi-auto laser|Sniper: semi-auto firing mode and fire-rate modifier.|Short laser emitter with a distinct trigger module.
Curse|Story: persistent corrupting equipment status, not a beneficial upgrade or new ability.|Fractured asymmetric data core and detached corrupted blocks.
Close-quarters overpressure|Shotgun: conditional close-range enemy damage bonus; not harvest damage.|Broad pressure vessel with a short reinforced bore.
Terminal guidance|MG: existing conditional terminal-guidance upgrade plus homing modifiers; prerequisite still owned by progression.|Forward seeker and bent steering fin.
Periodic reflector|Periodically readies a brief projectile reflection window; no permanent immunity or guaranteed laser reflection.|Angled mirror on a recharge pivot.
Dash missile salvo|MG: dash-triggered homing missile salvo and damage modifier; not continuous launch.|Compact rack of three stub missiles with a dash actuator.
Dash echo shot|Sniper: dash-position echo reproduces the next sniper shot once, plus charge damage modifier.|Single emitter with an offset hollow echo barrel.
Traverse servo|MG: movement and projectile-speed bonuses.|Pivoting servo with a long output arm.
Heat exchanger|MG: faster cooling and shorter cooling-start delay; not unlimited sustained fire.|Broad open radiator fins and return pipe.
Line penetrator|MG: pierce count, projectile speed and range; no automatic falloff removal.|Long narrow penetrator passing three guide plates.
Target distributor|MG: successive eligible hostile targeting within existing cone, visibility and LOS; does not add bullets.|Rotary selector with one input and separated contacts.
Twin feed|MG: sustained-fire spread behavior; at max level periodic delayed follow-up after regular volleys, not permanent double bullets.|Two staggered feed channels into one breech.
Cycle actuator|Shotgun: fire-rate bonus.|Exposed cam with offset crank and return spring.
Pellet penetrator|Shotgun: pierce count and projectile-speed bonuses.|Broad central pellet with forward tapered guide plates.
Impact ejector|Shotgun: one designated carrier displaces on its first effective hit; not every pellet.|Offset hammer and compressed ejector spring.
Breach compensator|Shotgun: brief damage reduction after completed dash; not invulnerability.|Vented armor baffle around a small dash nozzle.
Slug coupler|Shotgun: two central pellets become one heavier slug; other pellets remain and base volley damage is conserved.|Y-shaped coupler joining two short chambers into one barrel.
Breach sequencer|Shotgun: completed dash arms one valid shot with shorter following recovery; no automatic shot or cooldown reset.|Stepped mechanical sequencer with a single output cam.
Ballistic alignment|Sniper: projectile speed and range bonuses.|Long parallel alignment rails with a central guide.
Mobile charge coupler|Sniper: improves charging while moving; stationary charging unchanged.|Articulated joint between engine shoe and capacitor.
Charge aperture|Sniper: charged projectile width scales with charge; ordinary/semi-auto taps unchanged.|Large iris with three broad shutter blades.
Anchor optics|Sniper: stationary-charge camera assistance; not extra radar or weapon range.|Supported scope on a heavy stationary mounting foot.
Reserve capacitor|Sniper: an unassisted full charge briefly banks a portion for the next charge; no perpetual rebanking.|Upright split reservoir with one return contact.
Lightweight frame|Structural: immutable fitted profile combination favors mobility with HP/cargo tradeoffs; no independent level stack.|Open triangular strut frame.
Standard frame|Structural: fitted combination provides the standard profile; no independent level stack.|Open rectangular ribbed frame.
Heavy frame|Structural: fitted combination favors HP/cargo with mobility/cooldown tradeoffs; no independent level stack.|Broad H-frame with heavy side plates.
Sector stabilization|Research Special: HP, healing efficiency and emergency cargo preservation; not the hidden boss barrier.|Shielded maintenance core with cargo latch.
Matter compression|Research Special: cargo capacity, harvest yield and pickup radius; no boss Armor trigger.|Four clamp arms around a compact cargo core.
Phase navigation|Research Special: radar radius, range and spread reduction; no teleportation.|Asymmetric navigation array with two optical heads.'''
R='''Emergency return anchor|Existing held-input emergency return with limited preserved cargo; not instant teleport or full cargo insurance.|Anchored return transmitter with a winding spool.
Emergency repair kit|Restores HP immediately through the healing-efficiency consumer.|Small shallow repair case with inset tool slot.
Large repair pack|Restores a larger amount of HP; rechargeable.|Tall service pack with handle and two reservoirs.
Shield cell|Immediately adds Armor; not HP or invulnerability.|Single shield-shaped energy cell.
Burst barrier|Grants a short invulnerability duration; rechargeable.|Three-segment burst emitter around an open core.
EMP bomb|Clears nearby enemy projectiles and damages nearby enemies.|Round pulse canister with a capped trigger.
Projectile cleaner|Clears nearby enemy projectiles; no damage effect.|Open capture ring with collection prongs.
Magnetic burst|Temporarily increases movement speed; no attraction effect in current implementation.|Wide propulsion coil with directional exhaust vanes.
Overdrive injector|Active equipment: temporarily increases damage and movement speed; stale description says one-shot.|Long injector with plunger and separate boost chamber.
Coolant canister|Active equipment: temporary fire-rate increase; not MG heat removal.|Short canister with a feed-rate regulator.
Thruster ampoule|Rechargeable temporary movement-speed increase.|Narrow ampoule with a flared thruster tip.
Dash coolant|Rechargeable temporary dash cooldown reduction.|Squat flask with two coolant ports.
Decoy beacon|Spawns the existing temporary attraction beacon for ordinary enemies.|Tall tripod beacon with a narrow directional head.
Gravity mine|Spawns a timed field slowing ordinary enemies; does not explode or pull them in.|Low three-foot field generator with recessed well.
Auto turret pod|Deploys existing allied support turret with its configured aim, fire and attraction behavior.|Single-barrel turret on a compact round pedestal.
Repair drone|Immediate HP healing plus a repair presentation drone; no continuous healing aura.|Small repair drone with downward service pincers.
Guard drone|Clears nearby bullets on deployment then intercepts contacts while orbiting briefly.|Broad guard drone with flanking interception plates.
Phase cloak|Temporary invulnerability; current effect is not teleportation.|Angular cloak projector enclosing a recessed core.
Armor foam|Rechargeable immediate Armor reinforcement; not HP healing.|Wide pressure bottle with an armor-shaped nozzle.
Core stabilizer|Adds Armor and a brief invulnerability duration.|Heavy core inside three stabilizing braces.
Scanner pulse|Temporarily reveals radar targets in its radius without ordinary weapon-specific radar side effects.|Small expanding-pulse dish with crossbar.
Hunter jammer|Disrupts ordinary enemy tracking, knocks back nearby enemies and clears nearby bullets.|Split jamming antenna with a low pulse emitter.
Warp flare|Temporary movement speed and invulnerability; no teleportation in current implementation.|Flare cartridge beside a shielded thruster.
Scrap compressor|Temporarily increases obtained scrap amount.|Mechanical press holding a compressed scrap bale.
Credit converter|Consumes current run credits to heal after transaction preflight; healing efficiency applies.|Slotted intake feeding a maintenance reservoir.
Return marker|Places a marker; re-use returns to that marker under existing rules.|Marked return anchor with an offset return loop.
MG cooling core|MG-only temporary damage and fire-rate increase; not a heat-system override.|Three-fin core attached to an ammunition guide.
MG guidance drone|MG-only support drone and temporary damage increase; current item does not add homing modifiers.|Sensor drone with one side-mounted amplifier.
Suppression turret|MG-only allied turret configured for faster suppression fire.|Twin-support turret with long staggered barrels.
Ammunition capacitor|MG-only rechargeable temporary damage and fire-rate increase.|Horizontal capacitor cartridge with exposed feed contacts.
Lock-on array|MG-only temporary homing-angle and search-radius modifiers.|Three small sensor heads on a forked array.
Breach shield|Shotgun-only rechargeable brief invulnerability and Armor.|Wide forward shield with side grip and capacitor.
Cone EMP|Shotgun-only aimed-cone projectile clearing and damage; retain runtime cone/range.|Wedge emitter with an open fan mouth.
Taunt beacon|Shotgun-only short attraction beacon for ordinary enemies.|Low wide speaker beacon on two splayed feet.
Impact booster|Shotgun-only temporary damage increase; not automatic knockback.|Short ram-shaped boost cartridge.
Escape thruster|Shotgun-only temporary movement speed and invulnerability.|Long engine shielded by swept upper armor.
Focus lens equipment|Sniper-only temporary damage increase; no extra zoom or guaranteed charge.|Wide optic attached to a power pack.
Rail overcharge|Sniper-only rechargeable temporary damage increase.|Long energized rail with narrow center conductor.
Low-signature infiltration|Sniper-only temporary radar jamming and enemy vision/state reveal; direct sight, gunfire and damage still expose the player.|Hooded sensor with open side receiver fins.
Stasis anchor|Sniper-only timed field reducing ordinary enemy movement to configured fraction; not a complete time stop.|Four-foot anchor surrounding a constrained field core.
Pierce compressor|Sniper-only temporary additional pierce count; no falloff removal effect is configured.|Single pointed rod through a compression sleeve.'''
T=[x.split('|') for x in T.splitlines()];R=[x.split('|') for x in R.splitlines()];assert len(T)==72 and len(R)==41

class Art:
 def __init__(self,a,al):
  self.a=a;self.al=al;self.layers=[Image.new('RGBA',(32,32)) for _ in NAMES];self.ds=[ImageDraw.Draw(z) for z in self.layers]
 def rect(self,l,x,y,w,h,c):
  if w>0 and h>0:self.ds[l].rectangle((x,y,x+w-1,y+h-1),fill=C[c])
 def poly(self,l,pts,c):self.ds[l].polygon(pts,fill=C[c])
 def line(self,l,pts,c,w=1):self.ds[l].line(pts,fill=C[c],width=w)
 def oct(self,l,x,y,w,h,c,k=2):
  if w<=0 or h<=0:return
  k=min(k,(w-1)//2,(h-1)//2);self.poly(l,[(x+k,y),(x+w-k-1,y),(x+w-1,y+k),(x+w-1,y+h-k-1),(x+w-k-1,y+h-1),(x+k,y+h-1),(x,y+h-k-1),(x,y+k)],c)
 def body(self,x,y,w,h,k=2):
  self.oct(0,x,y,w,h,'outline',k);self.oct(1,x+1,y+1,w-2,h-2,'steel',max(1,k-1));self.oct(1,x+2,y+3,w-4,h-4,'shadow',max(1,k-1));self.line(4,[(x+k,y+1),(x+w-k-2,y+1)],'light')
 def plate(self,pts):
  self.poly(0,pts,'outline');cx=sum(p[0] for p in pts)/len(pts);cy=sum(p[1] for p in pts)/len(pts);inner=[(round(x+(cx-x)*.15),round(y+(cy-y)*.15))for x,y in pts];self.poly(1,inner,'steel');self.line(4,inner[:2],'light');return self
 def slot(self,x,y,w,h):self.rect(2,x,y,w,h,'outline');self.rect(2,x+1,y+1,max(1,w-2),max(1,h-2),'dark')
 def energy(self,x,y,w,h):self.rect(3,x,y,w,h,self.a);self.rect(4,x,y,max(1,w-1),1,self.al)
 def ring(self,x,y,r,inner=3):
  self.oct(0,x-r,y-r,2*r+1,2*r+1,'outline',max(2,r//2));self.oct(1,x-r+1,y-r+1,2*r-1,2*r-1,'steel',max(1,r//2-1));self.oct(2,x-inner,y-inner,2*inner+1,2*inner+1,'dark',max(1,inner//2));self.line(4,[(x-r//2,y-r+1),(x+r//2,y-r+1)],'light')
 def bolt(self,x,y):self.rect(2,x,y,2,2,'dark');self.rect(4,x,y,1,1,'shine')
 def vent(self,x,y,n,vertical=False):
  for i in range(n):self.rect(2,x+(i*3 if vertical else 0),y+(0 if vertical else i*3),1 if vertical else 5,5 if vertical else 1,'outline')
 def rail(self,x,y,w,h):self.body(x,y,w,h,1);self.energy(x+2,y+2,max(1,w-4),max(1,h-4))
 def shield(self,x,y,w,h):
  self.plate([(x,y),(x+w-1,y),(x+w-1,y+h-6),(x+w//2,y+h-1),(x,y+h-6)]);self.poly(2,[(x+3,y+3),(x+w-4,y+3),(x+w-4,y+h-7),(x+w//2,y+h-4),(x+3,y+h-7)],'dark');self.energy(x+w//2-1,y+4,3,h-9)
 def engine(self,x,y,w,h):
  self.body(x,y,w,h);self.rect(2,x+2,y+3,max(1,w-4),3,'dark')
  for i in range(max(1,(h-10)//3)):self.rect(2,x+2,y+7+i*3,max(1,w-4),1,'outline')
  self.body(x-2,y+h-5,w+4,6,1);self.energy(x+1,y+h-3,max(1,w-2),2)
 def can(self,x,y,w,h):
  self.body(x,y,w,h);self.rect(2,x+2,y+4,w-4,2,'outline');self.rect(2,x+2,y+h-5,w-4,2,'outline');self.energy(x+3,y+7,max(2,w-6),max(2,h-13))
 def lens(self,x,y,r):self.ring(x,y,r,max(1,r-3));self.oct(3,x-r+3,y-r+3,2*r-5,2*r-5,self.a,1);self.line(4,[(x-1,y-r+3),(x-r+3,y-1)],self.al,2)
 def feet(self,y=25):self.body(5,y,8,4,1);self.body(20,y,8,4,1)
 def strut(self,p,q):self.line(0,[p,q],'outline',5);self.line(1,[p,q],'steel',3);self.line(4,[(p[0]-1,p[1]),(q[0]-1,q[1])],'light')

def trait(n,a):
 b=a.body;r=a.rect;p=a.poly;l=a.line;e=a.energy;s=a.slot;g=a.ring;sh=a.shield;en=a.engine;ca=a.can;le=a.lens;st=a.strut
 if n==1:
  b(5,7,22,20);s(9,10,14,13);b(3,11,5,13,1);b(24,11,5,13,1);r(2,10,23,12,2,'steel');e(11,7,10,2);a.bolt(5,12)
 elif n==2:
  b(8,7,16,19);p(0,[(3,8),(9,4),(9,15),(3,18)],'outline');p(1,[(4,9),(7,7),(7,14),(4,16)],'steel');b(11,25,14,4,1);e(12,10,7,6);s(12,20,7,3)
 elif n==3:
  p(0,[(4,5),(11,5),(11,20),(21,20),(21,5),(28,5),(28,23),(23,28),(9,28),(4,23)],'outline');p(1,[(6,7),(9,7),(9,22),(23,22),(23,7),(26,7),(26,22),(22,26),(10,26),(6,22)],'steel');e(6,7,4,6);e(22,7,4,6);r(2,11,23,10,2,'shadow')
 elif n==4:
  a.plate([(5,5),(19,4),(25,13),(18,25),(5,22)]);a.plate([(15,9),(27,12),(26,25),(17,28),(12,20)]);l(2,[(15,10),(12,20),(17,27)],'dark',2);a.bolt(8,9);a.bolt(20,17);e(16,19,3,4)
 elif n==5:en(9,5,14,23);b(4,12,5,10,1);b(23,10,5,12,1);a.vent(12,10,3,True)
 elif n==6:ca(5,6,10,20);ca(18,6,10,20);b(11,22,11,7,1);e(14,24,5,3);st((13,9),(20,9))
 elif n==7:
  a.plate([(3,7),(9,4),(13,17),(9,25),(3,23)]);a.plate([(22,4),(28,8),(28,23),(22,26),(19,17)]);en(11,7,10,21)
 elif n==8:ca(5,12,14,17);b(9,7,8,6,1);st((15,8),(24,9));b(22,7,6,6,1);e(24,13,3,4)
 elif n==9:
  b(7,7,19,19,3);s(11,11,11,11);e(14,14,5,5)
  for z in [10,15,20]:r(2,3,z,4,2,'light');r(2,26,z,3,2,'steel');r(2,z,3,2,4,'steel');r(2,z,26,2,3,'steel')
 elif n==10:
  st((4,22),(25,7))
  for x,y in [(8,20),(14,16),(20,12)]:g(x,y,5,2);e(x-1,y-2,2,4)
 elif n==11:b(5,18,12,10);b(10,12,12,9);b(16,6,11,10);le(23,7,5);e(8,21,5,2)
 elif n==12:
  g(12,20,8,3);p(0,[(13,5),(25,4),(29,12),(24,18),(16,16)],'outline');p(1,[(14,7),(23,6),(26,12),(22,15),(16,14)],'steel')
  for x,y in [(16,7),(21,8),(23,12)]:e(x,y,3,3)
  e(10,18,4,4)
 elif n==13:
  st((6,6),(6,26));st((26,6),(26,26));g(16,16,7,3);st((6,16),(9,16));st((23,16),(26,16));e(14,14,5,5)
 elif n==14:
  b(11,4,11,10);st((14,13),(7,23));st((18,13),(25,23));b(3,23,11,5,1);b(20,21,9,7,1);e(14,7,5,4);r(2,6,21,4,3,'light')
 elif n==15:b(4,9,21,19);b(23,5,6,20,1);s(25,8,2,6);s(8,12,13,12);r(2,15,11,3,14,'steel');e(9,16,4,4);a.bolt(21,24)
 elif n==16:
  b(11,22,11,6,1);st((16,14),(16,24));p(0,[(3,6),(8,3),(27,21),(21,26)],'outline');p(1,[(5,7),(8,5),(24,21),(21,23)],'steel');p(2,[(7,7),(21,20),(14,20),(7,14)],'dark');st((15,15),(23,7));e(22,5,4,4)
 elif n==17:
  b(5,6,21,21);g(15,16,8,5)
  for pts in [[(15,15),(10,10),(17,10)],[(16,15),(22,13),(20,20)],[(15,16),(16,23),(10,20)]]:p(2,pts,'light')
  e(14,14,4,4);b(24,17,5,9,1)
 elif n==18:b(4,7,25,22);s(9,10,15,15);b(12,5,9,24,1);e(14,12,5,8);a.bolt(6,10);a.bolt(25,24)
 elif n==19:
  a.plate([(4,4),(9,5),(11,19),(6,25),(3,23)]);a.plate([(18,5),(22,4),(24,22),(19,25),(16,18)]);b(6,21,17,7,1);en(23,11,5,17);e(8,23,10,2)
 elif n==20:
  a.plate([(4,24),(19,7),(28,3),(26,12),(12,28)]);p(3,[(8,23),(19,11),(23,14),(12,26)],'amber');l(4,[(8,22),(18,12)],'amberLight',2);l(2,[(17,10),(24,17)],'dark',3)
 elif n==21:b(5,5,8,22,1);b(18,7,8,17,1);st((8,24),(23,7));e(7,7,3,14);a.bolt(20,11)
 elif n==22:sh(4,5,20,24);ca(18,13,11,16);e(8,9,7,2)
 elif n==23:
  b(4,7,17,22,1);s(8,10,9,14);r(2,8,17,9,2,'steel');en(22,11,6,18);e(8,7,8,2)
 elif n==24:g(12,13,9,4);b(14,20,14,8);s(17,20,8,4);e(10,11,5,5);st((10,23),(18,23))
 elif n==25:sh(7,4,18,25);b(4,13,24,9,1);s(8,15,16,5);e(13,15,6,5)
 elif n==26:
  b(9,7,14,18);b(5,4,22,7,1);s(10,5,12,3);a.vent(12,12,4);r(2,5,23,22,4,'steel')
  for x in [6,12,18,24]:r(0,x,26,3,3,'outline')
  e(20,13,3,8)
 elif n==27:st((9,23),(19,14));g(10,23,6,2);b(17,5,10,16,2);le(22,10,5);e(8,22,4,3)
 elif n==28:
  b(5,6,6,22,1);b(23,6,5,22,1);r(2,11,9,12,16,'dark')
  for y in [10,16,22]:b(11,y,12,4,1);e(14,y+1,6,2)
 elif n==29:
  a.plate([(3,5),(8,5),(10,21),(22,21),(24,5),(29,5),(27,27),(5,27)]);b(13,9,7,19,1);e(15,11,3,13)
 elif n==30:b(8,5,15,23);b(5,3,21,7,1);b(11,24,9,5,1);a.vent(11,12,3);e(20,12,2,9)
 elif n==31:
  a.plate([(4,4),(28,4),(25,15),(21,27),(11,27),(7,15)]);s(10,7,12,6);s(13,18,6,7);e(9,14,14,3)
 elif n==32:
  b(5,7,22,20)
  for x,y in [(11,11),(22,14),(12,23)]:le(x,y,5)
 elif n==33:sh(6,4,20,23);en(3,13,7,15);en(23,13,6,15);e(13,8,6,4)
 elif n==34:
  b(8,7,16,19);b(4,4,24,7,1);e(12,14,8,7)
  for x,y in [(3,8),(24,8),(4,21),(24,21)]:b(x,y,5,7,1)
 elif n==35:le(7,15,5);le(25,15,5);b(11,5,10,23);e(14,10,4,11)
 elif n==36:ca(10,10,13,18);st((5,6),(13,15));st((26,4),(21,15));e(4,4,5,4);e(24,3,4,4);a.feet(26)
 elif n==37:
  st((5,27),(26,5))
  for x,y in [(10,22),(17,15),(23,9)]:g(x,y,5,2)
  l(3,[(6,26),(26,5)],a.a,2);l(4,[(6,25),(25,5)],a.al)
 elif n==38:g(15,14,11,7);le(15,14,6);b(11,23,12,6,1);a.bolt(6,18);e(23,10,4,6)
 elif n==39:
  for pts in [[(3,6),(10,3),(11,12),(7,14)],[(22,3),(28,6),(25,14),(21,12)],[(4,24),(8,19),(13,24),(10,29)],[(22,20),(28,24),(22,29),(19,24)]]:a.plate(pts)
  p(0,[(16,5),(23,15),(16,26),(10,16)],'outline');p(3,[(16,8),(20,15),(16,23),(13,16)],a.a);l(4,[(16,9),(14,15),(16,20)],a.al,2)
 elif n==40:
  a.plate([(4,14),(12,3),(21,3),(28,14),(24,27),(9,27)]);s(9,12,14,11);le(16,18,5);r(2,10,10,13,5,'shadow');e(12,25,9,2)
 elif n==41:
  g(16,17,7,3)
  for pts in [[(3,7),(10,3),(15,8),(10,13),(4,13)],[(19,4),(27,8),(27,14),(22,13),(18,9)],[(6,19),(12,22),(15,29),(8,27)],[(21,21),(27,18),(26,25),(18,29)]]:a.plate(pts)
  e(14,15,5,5)
 elif n==42:
  b(4,6,6,20,1);b(23,6,6,20,1);st((9,11),(24,11));sh(11,12,12,16);e(12,6,9,4)
 elif n==43:
  b(4,5,15,21);s(8,9,7,13);e(9,11,4,7)
  for x,y,w,h in [(22,10,5,3),(26,15,3,7),(21,26,6,3),(20,21,3,4)]:r(2,x,y,w,h,'steel');r(3,x,y,w,1,a.a)
 elif n==44:b(5,12,23,13);b(7,7,14,7,1);b(10,24,6,5,1);le(25,18,4);e(10,16,8,4)
 elif n==45:
  a.plate([(10,4),(24,5),(25,13),(20,15),(25,24),(14,28),(7,22),(9,17),(4,12)]);p(2,[(12,8),(21,8),(18,14),(22,21),(15,24),(11,19),(13,14)],'dark');p(3,[(14,9),(19,9),(15,14),(19,18),(15,22),(12,18),(15,14)],a.a);r(4,14,10,3,3,a.al)
  for x,y in [(3,4),(27,16),(5,26)]:r(0,x-1,y-1,4,4,'outline');e(x,y,2,2)
 elif n==46:b(4,9,25,15);s(8,13,17,6);e(10,14,13,4);b(10,4,13,6,1);b(10,23,13,6,1)
 elif n==47:
  b(9,7,15,21);le(16,9,7);a.plate([(3,21),(8,15),(11,24),(6,28)]);a.plate([(23,19),(28,24),(25,28),(21,24)]);e(14,21,5,4)
 elif n==48:
  b(11,23,14,6,1);st((17,25),(15,16));a.plate([(5,5),(24,9),(27,22),(8,18)]);p(2,[(8,8),(21,11),(24,18),(11,16)],'dark');l(3,[(9,9),(22,13)],a.a,2);l(4,[(10,9),(19,11)],a.al)
 elif n==49:
  b(5,21,23,8,1)
  for x,y in [(6,8),(14,3),(22,8)]:b(x,y,6,17,1);p(1,[(x+1,y+4),(x+3,y),(x+4,y+4)],'light');e(x+2,y+9,2,4)
 elif n==50:
  b(5,5,10,21);e(8,8,4,11);b(4,24,13,5,1);l(2,[(20,12),(27,12),(27,28),(20,28),(20,12)],'steel',2);e(22,17,3,5)
 elif n==51:a.feet();g(15,18,8,4);st((18,13),(26,5));b(22,3,7,7,1);e(13,16,5,5)
 elif n==52:
  b(5,5,21,23);s(8,8,15,16)
  for x in [8,12,16,20]:r(2,x,8,2,16,'steel');r(4,x,8,1,14,'light')
  l(3,[(27,9),(29,9),(29,25),(23,25)],a.a,2)
 elif n==53:
  b(13,3,6,26,1)
  for y in [8,16,24]:b(5,y,22,4,1)
  e(15,5,2,22)
 elif n==54:
  g(16,19,7,3);st((15,12),(8,5));st((18,12),(25,7));b(4,3,7,6,1);b(23,4,6,7,1);b(12,25,8,4,1);e(14,17,5,5)
 elif n==55:
  b(11,19,12,10,1)
  for x,y in [(4,4),(20,8)]:b(x,y,9,16,1);s(x+2,y+3,5,10);e(x+3,y+4,3,6)
  st((9,18),(15,23));st((24,21),(20,23))
 elif n==56:g(12,20,9,4);st((14,17),(24,9));b(19,4,10,9,1);e(10,18,5,5);a.vent(22,7,2)
 elif n==57:
  a.plate([(8,6),(16,3),(24,6),(23,26),(9,26)]);b(5,14,22,6,1);e(14,7,5,17);r(4,14,7,3,2,a.al)
 elif n==58:
  b(4,22,24,7,1);b(11,4,10,7,1);st((16,9),(16,24));b(5,15,11,5,1);a.vent(19,12,4);e(6,16,6,2)
 elif n==59:
  sh(5,7,23,22);en(11,4,11,19);a.vent(7,12,3);a.vent(22,12,3)
 elif n==60:
  b(4,4,9,11,1);b(20,4,9,11,1);a.plate([(5,13),(12,12),(16,17),(22,12),(28,13),(21,23),(21,29),(11,29),(11,23)]);s(14,21,5,6);e(7,6,3,6);e(23,6,3,6)
 elif n==61:
  a.plate([(4,5),(15,5),(15,10),(26,10),(26,27),(4,27)]);s(8,9,5,8);e(9,10,3,5);g(20,21,5,2);l(2,[(10,21),(15,21)],'light',2)
 elif n==62:
  b(5,4,6,24,1);b(22,4,6,24,1);b(8,9,17,4,1);b(8,23,17,4,1);e(15,3,3,26)
 elif n==63:
  en(4,15,9,13);g(15,16,6,3);ca(19,4,10,18);e(14,15,3,3)
 elif n==64:
  g(16,16,12,8)
  for pts in [[(9,9),(20,8),(17,14),(12,15)],[(23,11),(24,21),(18,19),(17,14)],[(20,24),(9,22),(12,16),(17,19)]]:p(2,pts,'light')
  e(14,14,5,5)
 elif n==65:
  b(7,25,22,4,1);st((17,24),(19,13));b(9,7,20,12);le(9,13,6);e(18,10,7,4)
 elif n==66:ca(10,4,14,24);b(5,20,7,8,1);s(13,8,8,15);e(14,9,6,4);e(14,18,6,4);l(2,[(6,20),(6,13),(11,13)],'light',2)
 elif n==67:
  for u,v in [((16,4),(5,27)),((5,27),(27,27)),((27,27),(16,4))]:st(u,v)
  b(12,17,8,7,1);e(14,19,4,3)
 elif n==68:
  for u,v in [((6,5),(25,5)),((6,5),(6,27)),((25,5),(25,27)),((6,27),(25,27))]:st(u,v)
  b(8,13,16,6,1);e(12,15,8,2)
 elif n==69:
  b(3,4,9,25);b(21,4,9,25);b(9,12,15,9,1);e(13,15,6,3);a.vent(5,9,5);a.vent(23,9,5)
 elif n==70:sh(6,4,20,24);ca(9,7,13,16);b(4,23,10,6,1);b(20,23,8,6,1);e(14,11,4,6)
 elif n==71:
  for u,v in [((4,5),(12,13)),((27,5),(20,13)),((4,27),(12,20)),((27,27),(20,20))]:st(u,v)
  b(9,9,15,15);s(12,12,9,9);e(14,14,5,5)
 elif n==72:
  st((11,17),(23,8));st((11,17),(24,25));le(10,17,7);le(24,7,4);b(19,21,10,7,1);e(21,23,5,3)
 else:raise ValueError(n)
 # Visible couplings/collars stay on their own mechanical layer.
 if n==29:s(14,10,5,16)
 if n==34:s(10,12,12,11)
 if n==39:l(2,[(11,15),(16,25),(22,16)],'steel',2)
 if n==49:s(9,24,16,3)
 if n==53:
  for y in [9,17,25]:r(2,8,y,4,1,'dark');r(2,22,y,3,1,'dark')
 if n==57:s(11,7,10,17)
 if n==62:s(11,10,10,2);s(11,24,10,2)
 if n==67:a.bolt(15,6);a.bolt(6,26);a.bolt(25,26)
 if n==68:s(10,14,12,4)
 if n==11:s(13,15,5,2)
 if n==32:s(18,18,3,5)
 if n==35:s(12,9,2,15)
 if n==44:s(7,21,12,2)
 if n==47:s(13,18,7,2)
 if n==53:
  for y in [10,18,26]:r(2,8,y,4,1,'dark');r(2,22,y,3,1,'dark')
 if n==65:s(17,15,9,2)
 if n==72:s(20,26,8,1)

def reinforcement(n,a):
 b=a.body;r=a.rect;p=a.poly;l=a.line;e=a.energy;s=a.slot;g=a.ring;sh=a.shield;en=a.engine;ca=a.can;le=a.lens;st=a.strut
 if n==0:
  st((16,5),(16,26));g(16,13,7,3);a.plate([(4,19),(9,23),(16,24),(24,22),(28,18),(27,27),(16,30),(4,26)]);e(14,11,5,5)
 elif n==1:b(4,13,25,14);b(11,8,12,6,1);s(14,10,6,3);s(8,17,18,6);e(10,18,5,4);r(2,19,17,2,6,'light')
 elif n==2:b(6,6,22,23);b(11,3,12,5,1);ca(8,10,8,16);ca(18,10,8,16);e(10,14,4,7);e(20,14,4,7)
 elif n==3:sh(7,5,18,24);b(11,3,10,4,1);e(13,10,6,8)
 elif n==4:
  g(16,16,7,3)
  for pts in [[(3,9),(9,3),(13,6),(8,14)],[(20,4),(28,9),(26,15),(21,13)],[(10,23),(21,22),(24,27),(8,28)]]:a.plate(pts)
  e(14,14,5,5)
 elif n==5:g(16,19,10,6);b(11,4,10,9,1);e(13,6,6,4);e(12,17,8,5);a.bolt(8,20);a.bolt(23,22)
 elif n==6:
  g(16,17,10,7);b(4,7,6,11,1);b(23,7,6,11,1);b(11,24,11,5,1);e(6,9,2,6);e(25,9,2,6);r(2,14,13,4,2,'light')
 elif n==7:
  g(16,13,9,4);en(10,14,13,15);a.plate([(3,19),(8,16),(9,26),(4,28)]);a.plate([(24,16),(29,19),(28,28),(23,26)]);e(14,10,5,4)
 elif n==8:
  st((6,26),(25,6));a.plate([(5,19),(18,6),(25,13),(12,26)]);l(3,[(10,21),(21,10)],a.a,4);l(4,[(9,19),(18,10)],a.al,2);b(20,3,9,6,1)
 elif n==9:ca(6,9,19,20);b(11,4,9,6,1);b(23,14,6,11,1);e(10,17,9,5);a.vent(9,13,3,True)
 elif n==10:ca(11,4,10,21);b(8,23,16,6,1);e(14,10,4,10);b(13,3,6,4,1)
 elif n==11:b(5,13,23,16);b(9,6,7,9,1);b(22,8,6,7,1);s(9,18,15,7);e(12,19,9,4);a.bolt(7,16)
 elif n==12:
  st((16,15),(6,28));st((16,15),(27,28));st((16,15),(16,28));b(10,3,13,14);le(16,9,4);e(14,17,5,4)
 elif n==13:
  for u,v in [((15,16),(5,26)),((15,16),(27,26)),((15,16),(16,4))]:st(u,v)
  g(16,17,9,5);le(16,17,4)
 elif n==14:g(16,23,7,3);b(5,14,22,10);b(13,4,7,16,1);s(14,5,5,4);e(9,17,5,3);a.bolt(23,17)
 elif n==15:
  st((8,13),(25,13));b(10,6,13,16);g(5,13,3,1);g(27,13,3,1);st((12,22),(8,27));st((21,22),(25,27));e(14,11,5,7)
 elif n==16:
  b(10,8,13,16);sh(3,6,8,21);sh(23,6,7,21);e(14,11,5,9);r(2,13,25,7,3,'steel')
 elif n==17:
  a.plate([(4,7),(12,3),(23,4),(29,12),(25,27),(6,28)]);s(10,10,13,13);e(13,12,6,9);l(2,[(6,9),(9,21),(6,25)],'light',2)
 elif n==18:ca(4,14,15,15);b(8,8,9,8,1);st((14,10),(24,10));sh(21,6,8,13);e(8,20,7,4)
 elif n==19:
  g(16,16,8,4)
  for u,v in [((5,7),(11,12)),((26,7),(21,12)),((16,22),(16,29))]:st(u,v)
  b(3,4,7,9,1);b(23,4,6,9,1);e(13,13,7,7)
 elif n==20:
  a.plate([(3,6),(28,6),(25,15),(19,21),(12,21),(6,15)]);s(8,9,16,6);st((16,16),(16,26));b(10,25,13,4,1);l(3,[(9,11),(16,16),(23,11)],a.a,2);e(14,11,5,4)
 elif n==21:
  b(8,18,17,11);st((10,19),(6,6));st((23,19),(27,6));b(3,4,7,7,1);b(24,4,6,7,1);g(16,21,5,2);e(14,19,5,4)
 elif n==22:en(15,8,12,21);sh(13,5,17,16);ca(3,12,9,16);e(5,8,5,4)
 elif n==23:
  b(4,4,6,25,1);b(24,4,5,25,1);b(7,6,19,6,1);b(7,23,19,6,1);st((16,11),(16,17));b(10,16,13,7,1);e(12,18,8,3)
 elif n==24:b(4,5,14,20);s(7,9,8,3);ca(19,15,10,14);st((15,19),(22,21));e(8,16,6,5)
 elif n==25:
  b(10,13,13,16);st((16,16),(16,5));b(10,3,13,6,1);l(2,[(6,8),(3,15),(3,23),(8,27)],'steel',2);l(2,[(26,5),(29,13),(29,19),(26,24)],'steel',2);e(14,18,5,7)
 elif n==26:
  ca(12,6,12,23)
  for y in [7,14,21]:b(5,y,12,4,1)
  e(17,12,3,9);b(25,9,4,17,1)
 elif n==27:
  b(10,6,14,20);le(16,10,5);st((11,19),(4,22));b(3,17,6,10,1);b(24,12,6,13,1);e(14,18,5,4)
 elif n==28:
  a.feet();b(6,14,21,10);b(8,4,6,14,1);b(20,7,6,13,1);e(15,17,4,4);st((16,23),(16,27))
 elif n==29:ca(4,9,24,16);b(7,6,6,4,1);b(21,6,6,4,1);e(9,15,14,4);r(2,13,26,8,3,'steel')
 elif n==30:
  st((7,11),(16,24));st((25,11),(16,24));b(11,23,11,6,1)
  for x,y in [(6,9),(17,5),(26,12)]:le(x,y,4)
 elif n==31:sh(4,5,24,23);b(2,11,6,12,1);b(23,10,7,15,1);e(12,9,9,9)
 elif n==32:
  a.plate([(3,4),(28,4),(22,20),(18,28),(12,28),(8,20)]);s(8,7,16,5);l(3,[(8,8),(14,20),(18,20),(23,8)],a.a,2);b(11,23,10,6,1)
 elif n==33:st((16,17),(5,27));st((16,17),(27,27));b(5,7,24,13);le(11,13,5);le(23,13,5);b(11,21,11,5,1)
 elif n==34:b(4,11,24,13);b(18,5,10,6,1);b(18,24,10,5,1);s(7,14,14,7);e(9,15,10,5)
 elif n==35:en(11,6,12,23);a.plate([(4,4),(24,4),(28,18),(24,23),(20,13),(9,12),(4,18)]);e(8,6,13,3)
 elif n==36:ca(18,8,11,20);le(11,14,9);b(8,22,10,6,1);e(22,13,3,10)
 elif n==37:
  b(12,3,8,26,1);b(5,8,23,5,1);b(5,22,23,5,1);e(15,5,3,22);a.bolt(6,10);a.bolt(24,24)
 elif n==38:
  a.plate([(9,4),(23,4),(27,18),(23,25),(9,25),(6,18)]);b(2,12,6,17,1);b(25,10,5,17,1);s(10,10,13,12);le(16,17,5);r(2,9,9,15,5,'shadow')
 elif n==39:
  for u,v in [((5,5),(12,12)),((26,5),(21,12)),((5,27),(12,20)),((26,27),(21,20))]:st(u,v)
  g(16,16,8,4);e(14,12,5,9)
 elif n==40:
  b(7,11,18,16);b(12,3,8,26,1);a.plate([(12,6),(16,2),(20,6)]);e(14,8,4,18);a.vent(9,15,3)
 else:raise ValueError(n)
 if n==8:l(2,[(12,10),(21,19)],'dark',2)
 if n==23:s(11,17,11,5);r(2,15,12,3,4,'light')
 if n==28:s(9,5,4,4);s(21,8,4,4);s(10,18,12,3)
 if n==12:s(12,14,9,2)
 if n==27:s(26,16,2,5)
 if n==30:s(14,25,5,2)
 if n==33:s(14,23,5,1)

def main():
 layers=OUT/'Evidence/LayerIntermediates';layers.mkdir(exist_ok=True)
 for row in M['entries']:
  n=int(row['fileStem'].split('_')[0]);tr=row['kind']=='Trait';info=T[n-1] if tr else R[n]
  family='purple' if (row['id'].startswith('sn_') or row['id'].startswith('rf_sn_') or row['id']=='pixel_curse' or n==43 and tr) else 'amber' if row['id'].startswith(('sg_','rf_sg_')) else 'cyan' if row['id'].startswith(('mg_','rf_mg_')) else 'green'
  a=Art(family,family+'Light');(trait if tr else reinforcement)(n,a)
  full=Image.new('RGBA',(32,32))
  for i,im in enumerate(a.layers):
   assert im.getbbox(),(row['id'],NAMES[i],'empty')
   full.alpha_composite(im);im.resize((64,64),Image.Resampling.NEAREST).save(layers/(row['fileStem']+'__'+str(i)+'.png'))
  full=full.resize((64,64),Image.Resampling.NEAREST);full.save(layers/(row['fileStem']+'__composite.png'))
  row.update({'reviewNameEnglish':info[0],'verifiedMeaning':info[1],'visualConcept':info[2],'paletteFamily':family,'constructionGrid':2,'canvas':[64,64],'pivot':[.5,.5],'layers':NAMES,'frames':1,'animationTags':[],'productionStatus':'authored; pending reopened-source verification','expectedImport':{'textureType':'Sprite (2D and UI)','spriteMode':'Single','pixelsPerUnit':row['expectedPPU'],'spriteMeshType':'Full Rect','pivot':[.5,.5],'filterMode':'Point','wrapMode':'Clamp','mipmaps':False,'compression':'None','npotScale':'None','maxTextureSize':64,'alphaIsTransparency':True,'sRGB':True}})
 M['meaningNotes']=['English review names are explanatory translations, not edits to localized production names. Actual serialized names and localization keys remain in each entry.','Mechanical illustration does not encode level, state, duration, reward certainty, immunity uptime, projectile count, or availability. Runtime owners and localized details remain authoritative.','rf_overdrive_injector description says one-shot but current useType=2 means ActiveEquipment. Illustration follows the current consumer; stale prose is recorded, not a new mechanic.']
 save('manifest.json',M);print('Prepared',len(M['entries']),'distinct layered mechanisms')
if __name__=='__main__':main()
