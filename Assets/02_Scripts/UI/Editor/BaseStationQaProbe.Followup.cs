using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

public static partial class BaseStationQaProbe
{
    static IEnumerable<float> FollowupLifecycle()
    {
        foreach(string mode in new[]{"complete","disable","destroy","death"})
        {
            foreach(var d in StartRun(74205))yield return d;
            var owner=PreviewBase(true);var npc=(FieldNpcObjective)Get(owner,"captiveNpc");
            var mover=npc.GetComponent<FieldNpcInertialMover2D>();
            foreach(var d in Settle(At(owner,0,-16)))yield return d;
            label="lifecycle-fixture-"+mode;Call("BeginRecording",label);
            Note("ISOLATED LIFECYCLE FIXTURE: direct security/prison destruction, player positioned outside guard range; external lock and "+mode+" injection. Not normal rescue acceptance.");
            var control=Player.GetComponent<PlayerController2D>();var weapon=Player.GetComponent<PlayerWeaponController>();var external=new object();
            if(mode!="death"){control.SetExternalControlLocked(external,true);weapon.SetExternalInputLocked(external,true);}
            owner.GetComponentInChildren<FieldBaseSecurityNode>().ForceDisable(false);
            ((HarvestObjectHealth)Get(owner,"npcPrisonMachine")).TakeDamage(999);
            yield return .2f;
            Observed(Get(owner,"portalLockedPlayer")==null&&Get(owner,"portalLockedWeapon")==null,"automatic sequence acquires no player or weapon lock "+mode);
            Observed((bool)Get(mover,"forcedHold"),"NPC travel owns its forced hold "+mode);
            if(mode=="disable")owner.enabled=false;
            if(mode=="destroy")Object.Destroy(owner.gameObject);
            if(mode=="death"){Player.TakeDamage(999);Note("DEATH FIXTURE direct lethal damage during active automatic rescue");}
            yield return .3f;Capture(label);yield return .2f;
            if(mode=="complete")yield return 2.5f;
            if(mode!="death")
            {
                Observed(control.ControlEnabled==false&&weapon.ExternalInputLocked,"rescue cleanup preserves independent external lock "+mode);
                Observed(mover==null||!(bool)Get(mover,"forcedHold"),"rescue completion/interruption clears NPC forced hold "+mode);
                control.SetExternalControlLocked(external,false);weapon.SetExternalInputLocked(external,false);
                Observed(control.ControlEnabled&&!weapon.ExternalInputLocked,"no leaked rescue control lock "+mode);
            }
            else Observed(Player.IsDead,"incoming lethal damage remains effective during automatic rescue");
            Call("EndRecording");
            if(mode=="death")foreach(var d in BlockoutDeathResult())yield return d;
        }
    }
    static IEnumerable<float> FollowupGeometry(bool b)
    {
        foreach(var d in StartRun(74202))yield return d;
        var owner=PreviewBase(b);var node=owner.GetComponentInChildren<FieldBaseSecurityNode>();
        var chest=BaseStationBlockout.Refs<HarvestObjectHealth>(owner,"resourceChests")[0];
        label="geometry-after-"+(b?"B":"A");
        bool surfacesOnly=SessionState.GetString("DefenseOverseerQA.Group","").Contains("Surface");
        foreach(var d in Settle(At(owner,0,-16)))yield return d;Call("BeginRecording",label);
        Note("GEOMETRY FIXTURES: camera focus, initial player relocations and individually spawned production MG projectiles. Guards/normal health remain active; no player loadout changes.");
        foreach(var machine in new Component[]{node,chest})
        {
            GungeonStyleCamera2D.Instance.TrySetOwnedCinematicFocus(typeof(BaseStationQaProbe),machine.transform.position,true);
            yield return .6f;Capture(label+"-"+machine.GetType().Name+"-normal");yield return .2f;
            var overlay=ColliderOverlay(machine);yield return .2f;Capture(label+"-"+machine.GetType().Name+"-colliders");yield return .2f;Object.Destroy(overlay);
        }
        var def=AssetDatabase.LoadAssetAtPath<ProjectileDefinition>("Assets/02_Scripts/Config/ProjectileDefinition/Projectile_MachineGun.asset");
        float hp=(float)Get(node,"currentHp");
        var shot=FixtureShot(def,node.transform.position+Vector3.left*1.3f,Vector2.right);yield return .2f;
        Observed(Mathf.Approximately((float)Get(node,"currentHp"),hp-def.Damage),"security solid chassis receives exactly one production projectile damage");
        if(shot!=null&&shot.gameObject.activeInHierarchy)Object.Destroy(shot.gameObject);
        hp=(float)Get(node,"currentHp");shot=FixtureShot(def,node.transform.position+Vector3.right*1.1f,Vector2.up);yield return .1f;
        Observed(Mathf.Approximately((float)Get(node,"currentHp"),hp)&&shot!=null&&shot.gameObject.activeInHierarchy,"projectile crosses former invisible security extension");
        if(shot!=null)Object.Destroy(shot.gameObject);
        float storageHp=chest.CurrentHp;shot=FixtureShot(def,chest.transform.position+new Vector3(-1.4f,0),Vector2.right);yield return .2f;
        Observed(chest.CurrentHp==storageHp,"sealed storage retains production protection");if(shot!=null)Object.Destroy(shot.gameObject);
        GungeonStyleCamera2D.Instance.ReleaseOwnedCinematicFocus(typeof(BaseStationQaProbe),true);
        if(!surfacesOnly)
        {
        foreach(var d in Settle(node.transform.position+new Vector3(1.25f,-1.1f)))yield return d;
        foreach(var d in Navigate(node.transform.position+new Vector3(1.25f,1.1f),2))yield return d;
        Observed(Vector2.Distance(Player.transform.position,node.transform.position+new Vector3(1.25f,1.1f))<.3f,"normal movement passes removed security extension");Capture(label+"-security-edge");yield return .2f;
        }
        node.ForceDisable(false);Note("STATE FIXTURE shutdown for storage surface/lifecycle checks");
        Observed(node.transform.Find("BodyCollision").GetComponent<Collider2D>().enabled && !node.transform.Find("DamageHitbox").GetComponent<Collider2D>().enabled && !node.transform.Find("InteractionArea").GetComponent<Collider2D>().enabled,"shutdown preserves solid offline chassis and disables damage/interaction, matching prior lifecycle");
        Observed(!node.CanInteract(Player.gameObject),"offline security rejects interaction");
        if(!surfacesOnly)
        {
        foreach(var d in Settle(chest.transform.position+new Vector3(-1.25f,-1.1f)))yield return d;
        foreach(var d in Navigate(chest.transform.position+new Vector3(-1.25f,1.1f),2))yield return d;
        Observed(Vector2.Distance(Player.transform.position,chest.transform.position+new Vector3(-1.25f,1.1f))<.3f,"normal movement follows storage solid edge");Capture(label+"-storage-edge");yield return .2f;
        }
        foreach(var d in Settle(At(owner,0,-16)))yield return d;
        GungeonStyleCamera2D.Instance.TrySetOwnedCinematicFocus(typeof(BaseStationQaProbe),chest.transform.position,true);
        storageHp=chest.CurrentHp;shot=FixtureShot(def,chest.transform.position+Vector3.up*.8f,Vector2.up);yield return .1f;
        Observed(chest.CurrentHp==storageHp&&shot!=null&&shot.gameObject.activeInHierarchy,"projectile passes transparent storage upper notch");if(shot!=null)Object.Destroy(shot.gameObject);
        int hits=0;chest.Damaged+=_=>hits++;
        storageHp=chest.CurrentHp;shot=FixtureShot(def,chest.transform.position+new Vector3(-1.4f,0),Vector2.right);yield return .2f;
        Observed(chest.CurrentHp==storageHp-def.Damage&&hits==1,"enlarged storage solid body receives one hit without duplicate damage");if(shot!=null)Object.Destroy(shot.gameObject);
        Capture(label+"-storage-unsealed-hit");yield return .2f;
        int drops=Object.FindObjectsByType<RewardPickup>(FindObjectsSortMode.None).Length;
        var collider=chest.GetComponent<Collider2D>();
        for(int i=0;i<8&&!chest.IsDead;i++){shot=FixtureShot(def,chest.transform.position+new Vector3(-1.4f,0),Vector2.right);yield return .2f;if(shot!=null)Object.Destroy(shot.gameObject);}
        yield return .4f;
        Observed(chest==null||chest.IsDead,"production projectiles destroy storage");
        Observed(collider==null||!collider.enabled||!collider.gameObject.activeInHierarchy,"storage death removes collision");
        Observed(Object.FindObjectsByType<RewardPickup>(FindObjectsSortMode.None).Length>drops,"storage death emits existing reward pickups");
        Capture(label+"-storage-destroyed");yield return .2f;
        GungeonStyleCamera2D.Instance.ReleaseOwnedCinematicFocus(typeof(BaseStationQaProbe),true);Call("EndRecording");
    }
    static Bullet FixtureShot(ProjectileDefinition def,Vector3 origin,Vector2 direction)
    {
        var bullet=Object.Instantiate(def.ProjectilePrefab,origin,Quaternion.identity).GetComponent<Bullet>();
        bullet.Initialize(direction,ProjectileOwner.Player,def);return bullet;
    }
    static IEnumerable<float> FollowupRescue(bool b)
    {
        bool pulsed=SessionState.GetString("DefenseOverseerQA.Group","").Contains("Pulsed");
        foreach(var d in StartRun(74202))yield return d;
        var owner=PreviewBase(b);var node=owner.GetComponentInChildren<FieldBaseSecurityNode>();
        label="normal-rescue-"+(b?"B":"A");
        FixtureMove(At(owner,0,-4.4f));yield return .3f;Call("BeginRecording",label);
        Note("NORMAL INPUT ATTEMPT: isolated seeded access; single initial relocation to security approach. Production MG/HP20/armor0/default equipment. No forced shutdown/prison damage, healing, floor, invulnerability or later teleport. Live guards; state-aware WASD/F/fire/dash driver.");
        Capture(label+"-start");Keys(Key.F);double limit=EditorApplication.timeSinceStartup+4;
        while(!node.IsDisabled&&!Player.IsDead&&EditorApplication.timeSinceStartup<limit)yield return .03f;
        StopInput();Observed(node.IsDisabled,"normal F hold shuts down security "+label);
        if(node.IsDisabled&&!Player.IsDead)
        {
            foreach(var d in Navigate(At(owner,1.3f,-1.2f),3))yield return d;
            foreach(var d in Navigate(At(owner,3.5f,.7f),3))yield return d;
            var prison=(HarvestObjectHealth)Get(owner,"npcPrisonMachine");var npc=(FieldNpcObjective)Get(owner,"captiveNpc");
            aim=prison.transform;firing=true;limit=EditorApplication.timeSinceStartup+8;
            bool manageHeat=SessionState.GetString("DefenseOverseerQA.Group","").Contains("ManagedHeat"), cooling=false;
            if(manageHeat)Note("INPUT DRIVER: release fire at MG heat 72 until ordinary cooling reaches 20; no heat/stat mutation.");
            while(!prison.IsDead&&!Player.IsDead&&EditorApplication.timeSinceStartup<limit)
            {
                if(manageHeat && Player.GetComponent<PlayerWeaponController>().CurrentWeapon is MachineGunWeapon heatWeapon)
                {
                    if(heatWeapon.CurrentHeat>=72)cooling=true;
                    if(heatWeapon.CurrentHeat<=20)cooling=false;
                    firing=!cooling;if(cooling)Set("desiredFire",false);
                }
                yield return .02f;
            }
            StopInput();Observed(prison.IsDead,"normal weapon fire starts rescue "+label);
            if(prison.IsDead&&!Player.IsDead)
            {
                var control=Player.GetComponent<PlayerController2D>();var weapon=Player.GetComponent<PlayerWeaponController>();
                var dash=Player.GetComponent<PlayerDash>();int travelShots=0,prepShots=0;float hp=Player.CurrentHp;
                float rescueObservedAt=Time.time,travelDuration=(float)Get(owner,"npcMoveToPortalDuration");
                var mg=weapon.CurrentWeapon as MachineGunWeapon;
                Note("RESCUE START weaponLocked="+weapon.ExternalInputLocked+" heat="+mg?.CurrentHeat+" overheated="+mg?.IsOverheated);
                var target=(Transform)Get(owner,"npcPortalInteractionPoint");var start=Player.transform.position;
                System.Action<PlayerWeaponBase,float> fired=(_,power)=>
                {float elapsed=Time.time-rescueObservedAt;if(elapsed<travelDuration-.1f)travelShots++;else if(elapsed>=travelDuration+.1f)prepShots++;};
                weapon.CurrentWeapon.Fired+=fired;
                var guard=owner.GetComponentsInChildren<EnemyHealth>().FirstOrDefault(g=>!g.IsDead);
                aim=guard!=null?guard.transform:owner.transform;firing=true;Keys(Key.A);Set("desiredDash",true);
                yield return .09f;Observed(dash.IsDashing||dash.RemainingCooldown>0,"normal dash activates during automatic travel "+label);Set("desiredDash",false);
                Capture(label+"-travel-control");yield return .2f;
                Observed(control.ControlEnabled&&!weapon.ExternalInputLocked,"movement and weapon remain available during travel "+label);
                Observed(Vector2.Distance(start,Player.transform.position)>.2f,"real player displacement during automatic travel "+label);
                if(pulsed){firing=false;Set("desiredFire",false);Note("INPUT releases fire during remaining travel to allow normal cooling; no heat reset");}
                Keys(Key.D);limit=EditorApplication.timeSinceStartup+4;
                bool preparing=false,prepDash=false;Vector3 prepStart=Vector3.zero;
                while((bool)Get(owner,"npcRescueCutsceneRunning")&&!Player.IsDead&&EditorApplication.timeSinceStartup<limit)
                {
                    // Proximity can occur during the eased end of travel. Wait past the
                    // saved travel duration before claiming preparation input evidence.
                    bool atPreparation=Time.time-rescueObservedAt>=travelDuration+.1f && Vector2.Distance(npc.transform.position,target.position)<.01f;
                    if(atPreparation&&!preparing)
                    {
                        preparing=true;prepStart=Player.transform.position;
                        Capture(label+"-preparation-control");
                        Note("PREPARATION elapsed="+(Time.time-rescueObservedAt)+" savedTravel="+travelDuration+" control="+control.ControlEnabled+" weaponLocked="+weapon.ExternalInputLocked+" heat="+mg?.CurrentHeat+" overheated="+mg?.IsOverheated);
                        if(pulsed){Keys(Key.S);firing=true;}else Keys();
                    }
                    if(pulsed&&preparing&&!prepDash&&dash.RemainingCooldown<=0)
                    {Set("desiredDash",true);yield return .06f;prepDash=dash.IsDashing||dash.RemainingCooldown>0;Set("desiredDash",false);Capture(label+"-preparation-dash");}
                    yield return .04f;
                }
                StopInput();weapon.CurrentWeapon.Fired-=fired;
                if(pulsed)
                {
                    Observed(prepDash,"normal dash activates during portal preparation "+label);
                    Observed(preparing&&Vector2.Distance(prepStart,Player.transform.position)>.15f,"real player movement during portal preparation "+label);
                }
                Observed(travelShots>0&&prepShots>0,"real weapon Fired events during both travel and preparation "+label+" travel="+travelShots+" prep="+prepShots);
                Observed(owner.IsPortalSpawned,"automatic rescue prepares valid portal "+label);
                Note("RESCUE HP "+hp+" -> "+Player.CurrentHp+" livingDefenders="+owner.GetComponentsInChildren<EnemyRoleController>().Count(g=>g.RoleType==EnemyRoleType.Defender&&!g.GetComponent<EnemyHealth>().IsDead)+" heat="+mg?.CurrentHeat+" overheated="+mg?.IsOverheated);
                Capture(label+"-portal-ready");yield return .2f;
                if(owner.IsPortalSpawned&&!Player.IsDead)
                {
                    var portal=((GameObject)Get(owner,"activePortal")).GetComponent<FieldBaseTransferPortal>();
                    foreach(var d in Navigate(portal.transform.position+Vector3.down*.4f,3))yield return d;
                    foreach(var d in Steps("PressInteract"))yield return d;yield return 1;
                    Observed(Vector2.Distance(Player.transform.position,portal.DestinationPoint.position)<.7f,"normal portal F reaches actual station "+label);Capture(label+"-arrival");yield return .2f;
                    if(pulsed&&!Player.IsDead&&Vector2.Distance(Player.transform.position,portal.DestinationPoint.position)<.7f)
                    {
                        var arrival=Player.transform.position;
                        foreach(var d in Navigate(arrival+Vector3.right*3,2))yield return d;
                        Observed(Vector2.Distance(Player.transform.position,arrival)>2,"normal WASD clears station arrival after real portal transfer");Capture(label+"-station-departure");yield return .2f;
                    }
                }
            }
        }
        Capture(label+"-outcome");yield return .2f;Call("EndRecording");
        if(Player.IsDead)foreach(var d in BlockoutDeathResult())yield return d;
    }
    static GameObject ColliderOverlay(Component machine)
    {
        var overlay = new GameObject("QA collider overlay");
        foreach (var c in machine.GetComponentsInChildren<Collider2D>().Where(c => c.enabled))
        {
            var line = new GameObject(c.name).AddComponent<LineRenderer>(); line.transform.SetParent(overlay.transform);
            line.material = new Material(Shader.Find("Sprites/Default")); line.useWorldSpace = true; line.loop = true;
            line.startWidth = line.endWidth = .025f; line.sortingOrder = 300;
            line.startColor = line.endColor = c.isTrigger ? Color.magenta : Color.green;
            Vector2[] points;
            if (c is PolygonCollider2D p) points = p.points.Select(v => (Vector2)c.transform.TransformPoint(v + c.offset)).ToArray();
            else if (c is BoxCollider2D b)
                points = new[] { new Vector2(-1,-1), new Vector2(-1,1), new Vector2(1,1), new Vector2(1,-1) }.Select(v => (Vector2)c.transform.TransformPoint(c.offset + Vector2.Scale(v, b.size * .5f))).ToArray();
            else continue;
            line.positionCount = points.Length; line.SetPositions(points.Select(v => (Vector3)v).ToArray());
        }
        return overlay;
    }
    static IEnumerable<float> FollowupBefore()
    {
        foreach (bool b in new[] { false, true })
        {
            foreach (var d in StartRun(74202)) yield return d;
            var owner = PreviewBase(b); label = "before-" + (b ? "B" : "A");
            foreach (var d in Settle(At(owner, 0, -16))) yield return d;
            Call("BeginRecording", label);
            foreach (var machine in new Component[] { owner.GetComponentInChildren<FieldBaseSecurityNode>(), BaseStationBlockout.Refs<HarvestObjectHealth>(owner,"resourceChests")[0] })
            {
                GungeonStyleCamera2D.Instance.TrySetOwnedCinematicFocus(typeof(BaseStationQaProbe), machine.transform.position, true);
                yield return .6f; Capture(label + "-" + machine.GetType().Name + "-normal"); yield return .2f;
                var overlay = ColliderOverlay(machine); yield return .2f; Capture(label + "-" + machine.GetType().Name + "-colliders"); yield return .2f; Object.Destroy(overlay);
            }
            GungeonStyleCamera2D.Instance.ReleaseOwnedCinematicFocus(typeof(BaseStationQaProbe), true);
            owner.GetComponentInChildren<FieldBaseSecurityNode>().ForceDisable(false);
            foreach (var d in Settle(At(owner, 3.5f, .6f))) yield return d;
            var prison = (HarvestObjectHealth)Get(owner, "npcPrisonMachine");
            prison.TakeDamage(999);
            Note("BEFORE STATE FIXTURE: security/prison direct damage, initial positioning, live guards, normal HP. Input attempts during real automatic NPC travel/preparation.");
            Keys(Key.A); Set("desiredDash", true); firing = true; aim = owner.transform;
            yield return .25f; Set("desiredDash", false); Capture(label + "-automatic-lock");
            Note("AUTOMATIC control=" + Player.GetComponent<PlayerController2D>().ControlEnabled + " weaponLocked=" + Player.GetComponent<PlayerWeaponController>().ExternalInputLocked);
            yield return 3.5f; StopInput(); Capture(label + "-rescue-finished"); yield return .2f;
            Call("EndRecording");
        }
    }
}
