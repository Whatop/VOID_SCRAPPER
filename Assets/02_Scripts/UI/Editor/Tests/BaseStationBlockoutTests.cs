using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class BaseStationBlockoutTests
{
    [Test] public void PreviewBootRetainsAuthorizedNameAndAnIsolatedSaveFile()
    {
        var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(BaseStationBlockout.BootPath,UnityEditor.SceneManagement.OpenSceneMode.Additive);
        try
        {
            Assert.That(GameBootstrap.IsAuthorizedBootSceneForEditorAndTests(scene),Is.True);
            var save=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<SaveManager>(true)).Single();
            Assert.That(new SerializedObject(save).FindProperty("fileName").stringValue,Is.EqualTo("void_scrapper_blockout_preview.json"));
        }
        finally {UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);}
    }
    [Test] public void PreviewSceneRoutesBothPrimaryArraysAndFallbacksToCopies()
    {
        var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene(BaseStationBlockout.ScenePath,UnityEditor.SceneManagement.OpenSceneMode.Additive);
        try
        {
            var generator=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ExpeditionMapGenerator>(true)).Single();
            Assert.That(AssetDatabase.GetAssetPath(Ref<GameObject>(generator,"shopPrefab")),Is.EqualTo(BaseStationBlockout.Station));
            Assert.That(Refs<GameObject>(generator,"shopZonePrefabs").Select(AssetDatabase.GetAssetPath),Is.All.EqualTo(BaseStationBlockout.Station));
            Assert.That(Refs<GameObject>(generator,"fieldBasePrefabs").Select(AssetDatabase.GetAssetPath),Is.EqualTo(new[]{BaseStationBlockout.BaseA,BaseStationBlockout.BaseB}));
            Assert.That(AssetDatabase.GetAssetPath(Ref<GameObject>(generator,"fieldBasePrefab")),Is.EqualTo(BaseStationBlockout.BaseA));
        }
        finally {UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);}
    }
    static T Ref<T>(Object o,string field) where T:Object=>BaseStationBlockout.Ref<T>(o,field);
    static T[] Refs<T>(Object o,string field) where T:Object=>BaseStationBlockout.Refs<T>(o,field);
    [TestCase(BaseStationBlockout.Station,"Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab")]
    [TestCase(BaseStationBlockout.BaseA,EnemyRosterAuthoring.BaseA)]
    [TestCase(BaseStationBlockout.BaseB,EnemyRosterAuthoring.BaseB)]
    public void PreviewInheritsOwnSourceAndOnlyDeckIsDecorative(string copy,string source)
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(copy);
        Assert.That(asset,Is.Not.Null);
        Assert.That(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(asset)),Is.EqualTo(source));
        Assert.That(asset.transform.localScale,Is.EqualTo(AssetDatabase.LoadAssetAtPath<GameObject>(source).transform.localScale));
        var root=PrefabUtility.LoadPrefabContents(copy);
        try
        {
            var geometry=root.transform.Find("BlockoutGeometry");Assert.That(geometry,Is.Not.Null);
            foreach(Transform child in geometry)
            {
                var mesh=child.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh,Is.Not.Null,child.name+" saved geometry");
                Assert.That(EditorUtility.IsPersistent(mesh),Is.True);
                Assert.That(mesh.hideFlags,Is.EqualTo(HideFlags.None));
                Assert.That(mesh.vertexCount,Is.GreaterThanOrEqualTo(4));
                bool wall=child.name.Contains("_wall_");
                Assert.That(child.GetComponent<Collider2D>()!=null,Is.EqualTo(wall),child.name);
                if(wall)Assert.That(child.gameObject.layer,Is.EqualTo(LayerMask.NameToLayer("WorldSolid")));
            }
        }
        finally {PrefabUtility.UnloadPrefabContents(root);}
    }
    [Test] public void StationPreservesAreaAndNeutralVolumeWhileMovingVisualHull()
    {
        var root=PrefabUtility.LoadPrefabContents(BaseStationBlockout.Station);
        var old=PrefabUtility.LoadPrefabContents("Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab");
        try
        {
            var shop=root.GetComponent<ShopStructure>();var area=Ref<BoxCollider2D>(shop,"serviceArea");
            Assert.That(Vector2.Distance(area.bounds.size,new Vector2(3,2)),Is.LessThan(.001));
            Assert.That(Vector2.Distance(shop.PortalArrivalPoint.position-root.transform.position,new Vector2(0,-2)),Is.LessThan(.001));
            var neutral=root.GetComponentInChildren<ShopNeutralZone2D>().GetComponent<BoxCollider2D>();
            var oldNeutral=old.GetComponentInChildren<ShopNeutralZone2D>().GetComponent<BoxCollider2D>();
            Assert.That(neutral.size,Is.EqualTo(oldNeutral.size));Assert.That(neutral.offset,Is.EqualTo(oldNeutral.offset));
            Assert.That(neutral.transform.localPosition,Is.EqualTo(oldNeutral.transform.localPosition));
            Assert.That(root.transform.Find("Visual").GetComponent<SpriteRenderer>().bounds.size.x,Is.EqualTo(3).Within(.001));
            Assert.That(root.GetComponentsInChildren<FieldBaseLaserGate>(true).Select(g=>Ref<Collider2D>(g,"blockingCollider")).Distinct().Count(),Is.EqualTo(4));
            var defense=root.GetComponent<ShopDefenseController2D>();var previous=old.GetComponent<ShopDefenseController2D>();
            foreach(string n in new[]{"region1TurretCount","region2TurretCount","region3TurretCount","finalNetworkTurretCount","droneArrivalRadius"})
            {
                var a=new SerializedObject(defense).FindProperty(n);var b=new SerializedObject(previous).FindProperty(n);
                Assert.That(a.propertyType==SerializedPropertyType.Float?a.floatValue:a.intValue,Is.EqualTo(b.propertyType==SerializedPropertyType.Float?b.floatValue:b.intValue));
            }
        }
        finally {PrefabUtility.UnloadPrefabContents(root);PrefabUtility.UnloadPrefabContents(old);}
    }
    [TestCase(BaseStationBlockout.BaseA,EnemyRosterAuthoring.BaseA,4,3,3)]
    [TestCase(BaseStationBlockout.BaseB,EnemyRosterAuthoring.BaseB,3,4,0)]
    [TestCase(EnemyRosterAuthoring.BaseA,EnemyRosterAuthoring.BaseA,4,3,3)]
    [TestCase(EnemyRosterAuthoring.BaseB,EnemyRosterAuthoring.BaseB,3,4,0)]
    public void BasesPreserveDistinctRosterRoutesGateOwnersAndBounds(string copy,string source,int guards,int turrets,int endpoints)
    {
        var root=PrefabUtility.LoadPrefabContents(copy);var old=PrefabUtility.LoadPrefabContents(source);
        try
        {
            var b=root.GetComponent<FieldBaseController>();var original=old.GetComponent<FieldBaseController>();
            Assert.That(Refs<Transform>(b,"defenderZoneAnchors").Length,Is.EqualTo(guards));Assert.That(Refs<Transform>(b,"turretSpawnPoints").Length,Is.EqualTo(turrets));
            Assert.That(Refs<EnemyRoleController>(b,"defenders"),Is.EqualTo(Refs<EnemyRoleController>(original,"defenders")));
            Assert.That(new SerializedObject(b).FindProperty("turretPowerLinkEndpoints").arraySize,Is.EqualTo(endpoints));
            var bounds=Ref<BoxCollider2D>(b,"baseBoundsCollider");var prior=Ref<BoxCollider2D>(original,"baseBoundsCollider");
            Assert.That(bounds.size,Is.EqualTo(prior.size));Assert.That(bounds.offset,Is.EqualTo(prior.offset));Assert.That(bounds.transform.localPosition,Is.EqualTo(prior.transform.localPosition));
            foreach(string group in new[]{"storageGates","portalCornerGates","perimeterGates","prisonGates"})
            {
                var gates=Refs<FieldBaseLaserGate>(b,group);Assert.That(gates.Length,Is.EqualTo(Refs<FieldBaseLaserGate>(original,group).Length));
                foreach(var gate in gates)
                {
                    var blocker=Ref<Collider2D>(gate,"blockingCollider");Assert.That(blocker.transform,Is.SameAs(gate.transform));
                    Assert.That(blocker.enabled,Is.True);Assert.That(gate.Mode,Is.EqualTo(FieldBaseLaserGate.GateMode.PlayerBarrier));
                    Assert.That(gate.GetComponents<Collider2D>().Where(c=>c!=blocker).All(c=>!c.enabled),Is.True,"legacy corner must not block an open preview gate");
                    gate.SetGateOpen(true,true);
                    Assert.That(gate.GetComponents<Collider2D>().All(c=>!c.enabled),Is.True);
                    gate.SetGateOpen(false,true);
                    var start=Ref<Transform>(gate,"beamStartPoint");var end=Ref<Transform>(gate,"beamEndPoint");
                    Assert.That(Vector2.Distance(blocker.bounds.center,(start.position+end.position)/2),Is.LessThan(.001));
                }
            }
            foreach(var route in Refs<FieldBaseCargoRoute2D>(b,"cargoRoutes"))
            {
                Assert.That(route.WaypointCount,Is.EqualTo(4));Assert.That(route.RouteId,Is.EqualTo("CargoRoute"));Assert.That(route.WaypointArrivalDistance,Is.EqualTo(.55f));
                var points=BaseStationBlockout.ReadLayout("base").paths.Single(p=>p.id==route.name).points;
                for(int i=0;i<4;i++)Assert.That(Vector2.Distance(route.GetWaypoint(i).position-root.transform.position,points[i]),Is.LessThan(.001));
            }
            Assert.That(b.ResourceDepositArrivalDistance,Is.EqualTo(original.ResourceDepositArrivalDistance));
            var trigger=Ref<Collider2D>(b,"resourceDepositTrigger");var oldTrigger=Ref<Collider2D>(original,"resourceDepositTrigger");
            Assert.That(Vector3.Distance(trigger.bounds.size,oldTrigger.bounds.size),Is.LessThan(.001));
            // The proposed entry remains inside the unchanged protected interior: this is an existing rule, not art.
            Assert.That(b.CanExteriorTurretTargetPlayer(root.transform.position+Vector3.down*7),Is.False);
            Assert.That(b.CanExteriorTurretTargetPlayer(root.transform.position+Vector3.down*12),Is.True);
        }
        finally {PrefabUtility.UnloadPrefabContents(root);PrefabUtility.UnloadPrefabContents(old);}
    }
}
