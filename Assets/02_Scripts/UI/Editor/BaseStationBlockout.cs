using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

// Isolated review entry; the approved compounds now inherit their production parents.
[InitializeOnLoad]
public static partial class BaseStationBlockout
{
    public const string Root = "Assets/Development/BaseStationBlockout/";
    public const string ScenePath = Root + "Expedition.unity";
    public const string BootPath = Root + "Boot.unity";
    public const string Station = Root + "CivilianServiceHub.prefab";
    public const string BaseA = Root + "SalvageRedoubt_A.prefab";
    public const string BaseB = Root + "SalvageRedoubt_B.prefab";
    public const string MeshRoot = BaseStationProductionPromotion.RuntimeRoot + "Meshes/";
    const string Evidence = "Logs/BaseStationBlockout/";
    const string Proposal = "ArtTools/Aseprite/Concepts/2026-10-07_BaseStationLayouts/layout_proposals.json";
    static double smokeDeadline;
    static bool smokeCaptured;
    static BaseStationBlockout()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("BaseStationBlockout.Manual",false))EditorApplication.update+=LaunchManual;
            if(state==PlayModeStateChange.ExitingPlayMode){EditorApplication.update-=LaunchManual;SessionState.EraseBool("BaseStationBlockout.Manual");}
            if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool("BaseStationBlockout.SmokeFinished",false))
            {SessionState.EraseBool("BaseStationBlockout.SmokeFinished");EditorApplication.Exit(0);}
        };
    }
    [MenuItem("VOID SCRAPPER/Blockout/Open Preview Scene")]
    public static void OpenPreview(){ApprovedVisualIntegration.Guard();EditorSceneManager.OpenScene(ScenePath);}
    [MenuItem("VOID SCRAPPER/Blockout/Play Isolated Preview")]
    public static void PlayPreview()
    {
        ApprovedVisualIntegration.Guard();string folder=Evidence+"Manual-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"/";Directory.CreateDirectory(folder);
        SessionState.SetString("BaseStationBlockout.ManualFolder",folder);
        if(Environment.GetCommandLineArgs().Contains("-blockoutManualSmoke"))
            typeof(DefenseOverseerQaProbe).GetMethod("SetNativeGameView",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,null);
        File.Copy("Logs/SectorAdministrator/fresh-save.json",folder+"probe-save.json");
        var scene=EditorSceneManager.OpenScene(BootPath);
        var save=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<SaveManager>(true)).Single();
        var so=new SerializedObject(save);so.FindProperty("fileName").stringValue=Path.GetFullPath(folder+"probe-save.json");so.ApplyModifiedPropertiesWithoutUndo();
        SessionState.SetBool("BaseStationBlockout.Manual",true);EditorApplication.EnterPlaymode();
    }
    static void LaunchManual()
    {
        if(RunManager.Instance==null||SceneFlowManager.Instance==null||SceneFlowManager.Instance.IsLoading)return;
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path==BootPath)
        {SceneFlowManager.Instance.LoadSettlement();return;}
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Settlement")return;
        EditorApplication.update-=LaunchManual;
        UnityEngine.Random.InitState(74201);RunManager.Instance.StartNewRun(WeaponTreeType.MachineGun,ExpeditionDepth.Normal);
        GameStateManager.Instance.ChangeState(GameState.ExpeditionLoading);
        EditorSceneManager.LoadSceneInPlayMode(ScenePath,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        GameStateManager.Instance.ChangeState(GameState.Expedition);
        if(Environment.GetCommandLineArgs().Contains("-blockoutManualSmoke"))
        {smokeDeadline=EditorApplication.timeSinceStartup+8;EditorApplication.update+=CheckManualSmoke;}
    }
    static void CheckManualSmoke()
    {
        if(EditorApplication.timeSinceStartup<smokeDeadline)return;
        if(!smokeCaptured)
        {
            var shop=Object.FindFirstObjectByType<ShopStructure>();var player=Object.FindFirstObjectByType<PlayerHealth>();
            string folder=SessionState.GetString("BaseStationBlockout.ManualFolder",Evidence);
            File.WriteAllText(folder+"manual-launch.txt","scene="+UnityEngine.SceneManagement.SceneManager.GetActiveScene().path+
                "\nstationCopy="+(shop!=null&&shop.transform.Find("BlockoutGeometry")!=null)+"\nbaseCount="+Object.FindObjectsByType<FieldBaseController>(FindObjectsSortMode.None).Length+
                "\nplayerHP="+(player!=null?player.CurrentHp:0)+"\ninputAutomation=false\n");
            ScreenCapture.CaptureScreenshot(folder+"manual-launch.png");smokeCaptured=true;smokeDeadline=EditorApplication.timeSinceStartup+1;return;
        }
        EditorApplication.update-=CheckManualSmoke;SessionState.SetBool("BaseStationBlockout.SmokeFinished",true);EditorApplication.ExitPlaymode();
    }
    [DrawGizmo(GizmoType.Selected|GizmoType.NonSelected)]
    static void ShopVolume(ShopStructure shop,GizmoType type)
    {
        if(!IsPreview(shop))return;
        Gizmos.color=new Color(.2f,.85f,1,.7f);var zone=shop.GetComponentInChildren<ShopNeutralZone2D>();
        if(zone!=null){var b=zone.GetComponent<Collider2D>().bounds;Gizmos.DrawWireCube(b.center,b.size);}
        Gizmos.color=new Color(1,.8f,.25f,.5f);Gizmos.DrawWireCube(shop.transform.position,new Vector3(28,28));
    }
    [DrawGizmo(GizmoType.Selected|GizmoType.NonSelected)]
    static void BaseVolume(FieldBaseController owner,GizmoType type)
    {
        if(!IsPreview(owner))return;
        var b=Ref<Collider2D>(owner,"baseBoundsCollider").bounds;Gizmos.color=new Color(.2f,.85f,1,.7f);Gizmos.DrawWireCube(b.center,b.size);
        Gizmos.color=new Color(.2f,1,.5f,.7f);Gizmos.DrawWireCube(b.center,b.size-new Vector3(1.5f,1.5f));
        Gizmos.color=new Color(1,.8f,.25f,.5f);Gizmos.DrawWireCube(owner.transform.position,new Vector3(28,28));
    }
    static bool IsPreview(Component c)=>c.gameObject.scene.path==ScenePath||PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(c).StartsWith(Root);
    [Serializable] public class Document { public Layout[] layouts; }
    [Serializable] public class Layout { public string id; public Module[] modules; public Deck[] decks; public Box[] walls; public Gate[] gates; public Route[] paths; public Module[] guards; }
    [Serializable] public class Module { public string id; public Vector2 center, canvasWorld; }
    [Serializable] public class Deck { public string id; public Vector2[] polygon; }
    [Serializable] public class Box { public float xMin,yMin,xMax,yMax; }
    [Serializable] public class Gate { public string id; public Vector2 a,b; }
    [Serializable] public class Route { public string id; public Vector2[] points; }
    public static Layout ReadLayout(string id)
    {
        // JsonUtility does not support nested numeric arrays. Adapt only the proposal's XY/rectangle tuples.
        const string n = @"(-?\d+(?:\.\d+)?)";
        string json=File.ReadAllText(Proposal);
        json=Regex.Replace(json,@"\[\s*"+n+@"\s*,\s*"+n+@"\s*,\s*"+n+@"\s*,\s*"+n+@"\s*\]", "{\"xMin\":$1,\"yMin\":$2,\"xMax\":$3,\"yMax\":$4}");
        json=Regex.Replace(json,@"\[\s*"+n+@"\s*,\s*"+n+@"\s*\]", "{\"x\":$1,\"y\":$2}");
        return JsonUtility.FromJson<Document>(json).layouts.Single(l=>l.id==id);
    }
    public static T Ref<T>(Object owner,string name) where T:Object => (T)new SerializedObject(owner).FindProperty(name).objectReferenceValue;
    public static T[] Refs<T>(Object owner,string name) where T:Object
    {
        var p=new SerializedObject(owner).FindProperty(name);
        return Enumerable.Range(0,p.arraySize).Select(i=>(T)p.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
    }
    static void Bind(Object owner,string field,Object value)
    { var so=new SerializedObject(owner);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo(); }
    static void Append(Object owner,string field,Object value)
    { var so=new SerializedObject(owner);var p=so.FindProperty(field);p.arraySize++;p.GetArrayElementAtIndex(p.arraySize-1).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo(); }
    static void Place(Transform root,Transform target,Vector2 worldOffset)
    { target.position=root.position+(Vector3)worldOffset; }
    static void SizeVisual(SpriteRenderer r,Vector2 size)
    {
        // Renderer size only: do not resize the owner's colliders by scaling their transform.
        r.drawMode=SpriteDrawMode.Sliced;
        r.size=new Vector2(size.x/Mathf.Abs(r.transform.lossyScale.x),size.y/Mathf.Abs(r.transform.lossyScale.y));
    }
    static void SizeChild(SpriteRenderer r,Vector2 size)
    {
        r.transform.rotation=Quaternion.identity;
        Vector3 scale=r.transform.parent.lossyScale;
        r.transform.localScale=new Vector3(size.x/r.sprite.bounds.size.x/Mathf.Abs(scale.x),size.y/r.sprite.bounds.size.y/Mathf.Abs(scale.y),1);
    }
    static Transform Child(Transform parent,string name)
    { var t=parent.Find(name);if(t==null){t=new GameObject(name).transform;t.SetParent(parent,false);}return t; }
    static void SaveMesh(Mesh mesh,string name)
    {
        // Collider.CreateMesh returns HideAndDontSave; clear it before persisting a preview asset.
        mesh.hideFlags=HideFlags.None;
        string path=MeshRoot+name+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old==null)AssetDatabase.CreateAsset(mesh,path);
        else {EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);}
    }
    static void Polygon(Transform root,string name,Vector2[] points,Color color,int order)
    {
        // Unity triangulates the temporary construction polygon. No deck collider is saved.
        var temporary=new GameObject("Temporary triangulation");
        var polygon=temporary.AddComponent<PolygonCollider2D>();polygon.points=points;
        var mesh=polygon.CreateMesh(false,false);Object.DestroyImmediate(temporary);
        mesh.colors=Enumerable.Repeat(color,mesh.vertexCount).ToArray();mesh.name=name;
        SaveMesh(mesh,name);
        var t=Child(root,name);t.localScale=new Vector3(1/root.lossyScale.x,1/root.lossyScale.y,1);
        var filter=t.gameObject.AddComponent<MeshFilter>();filter.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshRoot+name+".asset");
        if(filter.sharedMesh==null)throw new Exception("Preview mesh was not persisted: "+name);
        var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");renderer.sortingOrder=order;
    }
    static void TemporaryGeometry(GameObject root,Layout layout)
    {
        var shapes=Child(root.transform,"BlockoutGeometry");
        foreach(var d in layout.decks)Polygon(shapes,layout.id+"_deck_"+d.id,d.polygon,new Color(.095f,.13f,.155f),-4);
        for(int i=0;i<layout.walls.Length;i++)
        {
            Box b=layout.walls[i];string name=layout.id+"_wall_"+i.ToString("00");
            Polygon(shapes,name,new[]{new Vector2(b.xMin,b.yMin),new Vector2(b.xMax,b.yMin),new Vector2(b.xMax,b.yMax),new Vector2(b.xMin,b.yMax)},new Color(.27f,.32f,.35f),2);
            var wall=shapes.Find(name);wall.gameObject.layer=LayerMask.NameToLayer("WorldSolid");
            var collider=wall.gameObject.AddComponent<BoxCollider2D>();collider.size=new Vector2(b.xMax-b.xMin,b.yMax-b.yMin);collider.offset=new Vector2((b.xMin+b.xMax)/2,(b.yMin+b.yMax)/2);
        }
    }
    static void RetireLegacyGeometry(GameObject root,bool station)
    {
        bool IsLegacy(Transform t)
        {
            string path=Relative(root.transform,t);
            if(station)return path.StartsWith("Top/")||path=="Top"||path.StartsWith("Bottom")||path.StartsWith("Left")||path.StartsWith("Right");
            return path.StartsWith("Visual/Wall_Coll")||path.StartsWith("Visual/Walls_Trigger")&&
                !path.StartsWith("Visual/Walls_Trigger/NPC Prison Machine")&&!path.StartsWith("Visual/Walls_Trigger/Center");
        }
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))if(IsLegacy(r.transform)||r is TilemapRenderer)r.enabled=false;
        foreach(var c in root.GetComponentsInChildren<Collider2D>(true))if(IsLegacy(c.transform))c.enabled=false;
        foreach(var motion in root.GetComponentsInChildren<FieldBaseWallChainMotion2D>(true))motion.enabled=false;
        if(!station)foreach(Transform t in root.transform)if(t.name.StartsWith("PF_DestroyedHull"))t.gameObject.SetActive(false);
    }
    static void PlaceGate(Transform root,FieldBaseLaserGate gate,Gate spec)
    {
        // Retain the gate component/state/array identity; each copied gate needs its own local blocker.
        Vector2 midpoint=(spec.a+spec.b)/2;
        Place(root,gate.transform,midpoint);
        gate.transform.rotation=Quaternion.identity;
        var box=gate.GetComponent<BoxCollider2D>();if(box==null)box=gate.gameObject.AddComponent<BoxCollider2D>();
        // The proposed free-standing segment replaces the old physical corner on this copy.
        // Otherwise its PolygonCollider remains solid even when the gate-owned box opens.
        foreach(var old in gate.GetComponents<Collider2D>())if(old!=box)old.enabled=false;
        foreach(var old in gate.GetComponents<SpriteRenderer>())old.enabled=false;
        box.enabled=true;box.isTrigger=false;box.offset=Vector2.zero;
        var size=new Vector2(Mathf.Max(.14f,Mathf.Abs(spec.b.x-spec.a.x)),Mathf.Max(.14f,Mathf.Abs(spec.b.y-spec.a.y)));
        box.size=new Vector2(size.x/Mathf.Abs(gate.transform.lossyScale.x),size.y/Mathf.Abs(gate.transform.lossyScale.y));
        Bind(gate,"blockingCollider",box);
        var start=Ref<Transform>(gate,"beamStartPoint");var end=Ref<Transform>(gate,"beamEndPoint");
        if(start==null)start=Child(gate.transform,"BlockoutStart");if(end==null)end=Child(gate.transform,"BlockoutEnd");
        Place(root,start,spec.a);Place(root,end,spec.b);Bind(gate,"beamStartPoint",start);Bind(gate,"beamEndPoint",end);
    }
    static void BuildStation(GameObject root,Layout layout)
    {
        RetireLegacyGeometry(root,true);
        var shop=root.GetComponent<ShopStructure>();var hull=root.transform.Find("Visual").GetComponent<SpriteRenderer>();
        Place(root.transform,hull.transform,new Vector2(0,.5f));SizeChild(hull,new Vector2(3,3));
        Place(root.transform,root.transform.Find("ShopBodySolid"),new Vector2(0,.5f));
        Place(root.transform,root.transform.Find("WarningRing"),new Vector2(0,.5f));
        foreach(var c in root.GetComponents<Collider2D>())c.offset+=new Vector2(0,.5f/root.transform.localScale.y);
        Place(root.transform,shop.PortalArrivalPoint,new Vector2(0,-2));
        Place(root.transform,Ref<BoxCollider2D>(shop,"serviceArea").transform,new Vector2(0,-2));
        var defense=root.GetComponent<ShopDefenseController2D>();var so=new SerializedObject(defense);var groups=so.FindProperty("powerGroups");
        for(int i=0;i<groups.arraySize;i++)
        {
            var group=groups.GetArrayElementAtIndex(i);string prefix=i==0?"A":"B";
            var node=(FieldBaseSecurityNode)group.FindPropertyRelative("PowerNode").objectReferenceValue;
            Vector2 power=layout.modules.Single(m=>m.id=="P"+prefix).center;Place(root.transform,node.transform,power);
            var positions=group.FindPropertyRelative("TurretSpawnPoints");
            for(int j=0;j<positions.arraySize;j++)
            {
                var point=(Transform)positions.GetArrayElementAtIndex(j).objectReferenceValue;
                Place(root.transform,point,layout.modules.Single(m=>m.id==prefix+j).center);
                foreach(string property in new[]{"PowerLinkStartPoints","PowerLinkEndPoints"})
                {
                    var links=group.FindPropertyRelative(property);if(j>=links.arraySize)continue;
                    var link=(Transform)links.GetArrayElementAtIndex(j).objectReferenceValue;
                    if(link!=null&&link!=point)Place(root.transform,link,power);
                }
            }
        }
        var gates=root.GetComponentsInChildren<FieldBaseLaserGate>(true);
        if(gates.Length!=4)throw new Exception("Expected four existing station barriers");
        for(int i=0;i<gates.Length;i++)PlaceGate(root.transform,gates[i],layout.gates[i]);
        TemporaryGeometry(root,layout);
    }
    static void BuildBase(GameObject root,Layout layout)
    {
        RetireLegacyGeometry(root,false);var owner=root.GetComponent<FieldBaseController>();
        var node=Refs<FieldBaseSecurityNode>(owner,"securityNodes")[0];Place(root.transform,node.transform,layout.modules.Single(m=>m.id=="SEC").center);
        // The old root and offset energized renderers duplicated the same machine.
        var body=node.GetComponent<SpriteRenderer>();body.enabled=false;
        var energized=node.transform.Find("VisualRoot").GetComponent<SpriteRenderer>();energized.transform.position=node.transform.position;SizeChild(energized,Vector2.one*2);
        var offline=Child(node.transform,"BlockoutOfflineBody");var offlineRenderer=offline.gameObject.AddComponent<SpriteRenderer>();EditorUtility.CopySerialized(body,offlineRenderer);offlineRenderer.enabled=true;SizeChild(offlineRenderer,Vector2.one*2);
        Append(node,"disabledVisuals",offline.gameObject);offline.gameObject.SetActive(false);
        foreach(string n in new[]{"PowerEnergized","PowerOffline"}){var r=node.transform.Find(n).GetComponent<SpriteRenderer>();r.transform.position=node.transform.position;SizeChild(r,Vector2.one*2);}
        var chest=Refs<HarvestObjectHealth>(owner,"resourceChests")[0];Place(root.transform,chest.transform,layout.modules.Single(m=>m.id=="STO").center);SizeVisual(chest.GetComponent<SpriteRenderer>(),Vector2.one*2.5f);
        var command=root.transform.Find("Visual/Walls_Trigger/Center");Place(root.transform,command,layout.modules.Single(m=>m.id=="CMD").center);
        var prison=Ref<HarvestObjectHealth>(owner,"npcPrisonMachine");Place(root.transform,prison.transform,layout.modules.Single(m=>m.id=="PRI").center);
        var badge=Ref<SpriteRenderer>(owner,"preRescueRouteBadge");badge.transform.position=prison.transform.position+new Vector3(1.875f,.875f);
        Place(root.transform,Ref<FieldNpcObjective>(owner,"captiveNpc").transform,layout.modules.Single(m=>m.id=="NPC").center);
        Place(root.transform,Ref<Transform>(owner,"portalSpawnPoint"),layout.modules.Single(m=>m.id=="POR").center);
        Place(root.transform,Ref<Transform>(owner,"npcPortalInteractionPoint"),new Vector2(3.5f,.75f));
        var turrets=Refs<Transform>(owner,"turretSpawnPoints");string[] names={"TW","TE","TSW","TSE"};
        for(int i=0;i<turrets.Length;i++)Place(root.transform,turrets[i],layout.modules.Single(m=>m.id==names[i]).center);
        var guards=Refs<Transform>(owner,"defenderZoneAnchors");for(int i=0;i<guards.Length;i++)Place(root.transform,guards[i],layout.guards[i].center);
        foreach(var route in Refs<FieldBaseCargoRoute2D>(owner,"cargoRoutes"))
        {
            var points=layout.paths.Single(p=>p.id==route.name).points;
            for(int i=0;i<route.WaypointCount;i++)Place(root.transform,route.GetWaypoint(i),points[i]);
        }
        foreach(string group in new[]{"storageGates","portalCornerGates","perimeterGates"})
        {
            string prefix=group=="storageGates"?"ST":group=="portalCornerGates"?"PT":"PER";
            var gates=Refs<FieldBaseLaserGate>(owner,group);
            for(int i=0;i<gates.Length;i++)PlaceGate(root.transform,gates[i],layout.gates.Single(g=>g.id==prefix+i));
        }
        TemporaryGeometry(root,layout);
        AlignPreviewMachines(root);
    }
    static void Variant(string source,string target,Action<GameObject> configure)
    {
        var scene=EditorSceneManager.NewPreviewScene();
        var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(source),scene);
        try
        {
            root.transform.position=Vector3.zero;configure(root);
            foreach(var t in root.GetComponentsInChildren<Transform>(true))PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
            foreach(var c in root.GetComponentsInChildren<Component>(true))if(c!=null)PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            PrefabUtility.SaveAsPrefabAsset(root,target);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
    [MenuItem("VOID SCRAPPER/Blockout/Author Preview Copies")]
    public static void Author()
    {
        if(AssetDatabase.LoadAssetAtPath<GameObject>(BaseStationProductionPromotion.Station).transform.Find("BlockoutGeometry")!=null)
            throw new InvalidOperationException("The saved redesign is promoted. Edit its production parents; rebuilding the historical temporary blockout would overwrite shared modular meshes and current preview/UI state.");
        ApprovedVisualIntegration.Guard();Directory.CreateDirectory(Root+"Meshes");AssetDatabase.Refresh();
        var station=ReadLayout("station");var redoubt=ReadLayout("base");
        Variant("Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab",Station,r=>BuildStation(r,station));
        Variant(EnemyRosterAuthoring.BaseA,BaseA,r=>BuildBase(r,redoubt));
        Variant(EnemyRosterAuthoring.BaseB,BaseB,r=>BuildBase(r,redoubt));
        var scene=EditorSceneManager.OpenScene("Assets/01_Scenes/Expedition.unity");
        var generator=Object.FindFirstObjectByType<ExpeditionMapGenerator>();
        Bind(generator,"shopPrefab",AssetDatabase.LoadAssetAtPath<GameObject>(Station));
        var so=new SerializedObject(generator);var bases=so.FindProperty("fieldBasePrefabs");
        var shops=so.FindProperty("shopZonePrefabs");
        for(int i=0;i<shops.arraySize;i++)
        {
            if(AssetDatabase.GetAssetPath(shops.GetArrayElementAtIndex(i).objectReferenceValue)!="Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab")
                throw new Exception("Unexpected station variant in preview scene");
            shops.GetArrayElementAtIndex(i).objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>(Station);
        }
        for(int i=0;i<bases.arraySize;i++)
        {
            var old=bases.GetArrayElementAtIndex(i).objectReferenceValue;
            string path=AssetDatabase.GetAssetPath(old);
            if(path==EnemyRosterAuthoring.BaseA)bases.GetArrayElementAtIndex(i).objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>(BaseA);
            else if(path==EnemyRosterAuthoring.BaseB)bases.GetArrayElementAtIndex(i).objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>(BaseB);
            else throw new Exception("Unexpected base variant "+path);
        }
        so.ApplyModifiedPropertiesWithoutUndo();Bind(generator,"fieldBasePrefab",AssetDatabase.LoadAssetAtPath<GameObject>(BaseA));
        EditorSceneManager.SaveScene(scene,ScenePath,true);
        scene=EditorSceneManager.OpenScene("Assets/01_Scenes/Boot.unity");
        var save=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<SaveManager>(true)).Single();
        var saveData=new SerializedObject(save);saveData.FindProperty("fileName").stringValue="void_scrapper_blockout_preview.json";saveData.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene,BootPath,true);AssetDatabase.SaveAssets();
        Debug.Log("BLOCKOUT AUTHORING COMPLETE: production assets untouched; preview uses production generator/components.");
    }
    public static string Relative(Transform root, Transform child) => child == root ? "." : AnimationUtility.CalculateTransformPath(child, root);
    public static void Inspect()
    {
        ApprovedVisualIntegration.Guard(); Directory.CreateDirectory(Evidence);
        var text = new StringBuilder();
        foreach (string path in new[] { "Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab", EnemyRosterAuthoring.BaseA, EnemyRosterAuthoring.BaseB })
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                text.AppendLine("PREFAB " + path + " rootScale=" + root.transform.localScale);
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    text.AppendLine(Relative(root.transform,t)+" pos="+(t.position-root.transform.position)+" scale="+t.lossyScale+" active="+t.gameObject.activeSelf);
                    foreach(var c in t.GetComponents<Collider2D>())text.AppendLine("  COLLIDER "+c.GetType().Name+" layer="+LayerMask.LayerToName(t.gameObject.layer)+" trigger="+c.isTrigger+" enabled="+c.enabled+" bounds="+c.bounds+" localOffset="+c.offset);
                    foreach(var r in t.GetComponents<SpriteRenderer>())text.AppendLine("  SPRITE "+(r.sprite!=null?r.sprite.name:"none")+" order="+r.sortingOrder+" size="+r.bounds.size+" enabled="+r.enabled);
                }
                foreach(var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if(component==null)continue;
                    text.AppendLine("OWNER "+component.GetType().Name+" "+Relative(root.transform,component.transform));
                    var p=new SerializedObject(component).GetIterator();
                    while(p.NextVisible(true))if(p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceValue!=null)
                    {
                        Object value=p.objectReferenceValue;
                        Transform t=value is GameObject g?g.transform:value is Component c?c.transform:null;
                        text.AppendLine("  "+p.propertyPath+" -> "+(t!=null&&t.IsChildOf(root.transform)?Relative(root.transform,t):AssetDatabase.GetAssetPath(value)));
                    }
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        File.WriteAllText(Evidence+"production-inspection.txt",text.ToString());
        Debug.Log("BLOCKOUT_INSPECTION COMPLETE");
    }
}
