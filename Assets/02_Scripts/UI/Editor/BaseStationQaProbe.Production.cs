using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class BaseStationQaProbe
{
    static ExpeditionDepth productionFixtureDepth=ExpeditionDepth.Normal;
    static IEnumerable<float> ProductionRegions()
    {
        foreach(var depth in new[]{ExpeditionDepth.Normal,ExpeditionDepth.DeepZone1,ExpeditionDepth.DeepZone2})
        {
            productionFixtureDepth=depth;
            foreach(var d in StartRun(74211+(int)depth))yield return d;
            int shops=Object.FindObjectsByType<ShopStructure>(FindObjectsSortMode.None).Length;
            int bases=Object.FindObjectsByType<FieldBaseController>(FindObjectsSortMode.None).Length;
            int mini=Object.FindObjectsByType<MiniTrader>(FindObjectsSortMode.None).Length;
            var map=Object.FindFirstObjectByType<ExpeditionMapGenerator>();
            Note("GENERATION ONLY depth="+depth+" bases="+bases+" fullShops="+shops+" miniTraders="+mini+" firstVisitC="+map.UsesRegion3PhaseGatekeeperFoundation);
            if(depth!=ExpeditionDepth.Normal)Observed(shops==0,"full stations suppressed in "+depth);
            if(depth==ExpeditionDepth.DeepZone1)Observed(mini==1,"Region B retains MiniTrader generation");
            if(map.UsesRegion3PhaseGatekeeperFoundation)Observed(bases==0,"first-visit Region C retains its compound suppression");
            Capture("regional-placement-"+depth);yield return .3f;
        }
        productionFixtureDepth=ExpeditionDepth.Normal;
    }
    static void ProductionPlacementEvidence(int seed)
    {
        var result=Object.FindFirstObjectByType<RunResultPanelUI>(FindObjectsInactive.Include);
        Require(result==null || !((GameObject)Get(result,"panelRoot")).activeInHierarchy,"no stale result panel covers production run");
        string scene = SceneManager.GetActiveScene().path;
        Require(scene == "Assets/01_Scenes/Expedition.unity", "normal production Expedition scene loaded");
        var generator = Object.FindFirstObjectByType<ExpeditionMapGenerator>();
        var bases = BaseStationBlockout.Refs<GameObject>(generator, "fieldBasePrefabs");
        var shops = BaseStationBlockout.Refs<GameObject>(generator, "shopZonePrefabs");
        var lines = new List<string> { "scene=" + scene, "seed=" + seed, "setup=isolated seeded profile; production Boot -> Settlement -> StartNewRun -> SceneFlowManager.LoadExpedition", "base-array=" + string.Join(";", bases.Select(AssetDatabase.GetAssetPath)), "shop-array=" + string.Join(";", shops.Select(AssetDatabase.GetAssetPath)), "base-fallback=" + AssetDatabase.GetAssetPath(BaseStationBlockout.Ref<GameObject>(generator, "fieldBasePrefab")), "shop-fallback=" + AssetDatabase.GetAssetPath(BaseStationBlockout.Ref<GameObject>(generator, "shopPrefab")) };
        var reserved = (List<Bounds>)Get(generator, "reservedPlacementBounds");
        foreach (var b in reserved) lines.Add("reservation " + b);
        var compounds = Object.FindObjectsByType<FieldBaseController>(FindObjectsSortMode.None).Select(b => b.gameObject)
            .Concat(Object.FindObjectsByType<ShopStructure>(FindObjectsSortMode.None).Select(s => s.gameObject));
        foreach (var compound in compounds)
        {
            bool isBase = compound.GetComponent<FieldBaseController>() != null;
            // Spawn names retain the generator's array slot. Object.Instantiate may not retain an Editor prefab connection.
            int slot = int.Parse(compound.name.Substring(compound.name.LastIndexOf('_') + 1));
            var source = isBase ? bases[slot % bases.Length] : shops.Distinct().Single();
            string path = AssetDatabase.GetAssetPath(source);
            string connection = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(compound);
            lines.Add("instance=" + compound.name + " selectedSource=" + path + " directEditorConnection=" + connection + " position=" + compound.transform.position + " rotation=" + compound.transform.eulerAngles);
            var filters = compound.transform.Find("BlockoutGeometry").GetComponentsInChildren<MeshFilter>();
            Require(filters.Length == source.transform.Find("BlockoutGeometry").GetComponentsInChildren<MeshFilter>().Length, "generated mesh count matches selected production source " + compound.name);
            Bounds footprint = filters[0].GetComponent<Renderer>().bounds;
            foreach (var filter in filters)
            {
                Require(filter.sharedMesh == source.transform.Find("BlockoutGeometry/" + filter.name).GetComponent<MeshFilter>().sharedMesh, "persisted production mesh " + compound.name + "/" + filter.name);
                footprint.Encapsulate(filter.GetComponent<Renderer>().bounds);
                lines.Add("mesh " + filter.name + "=" + AssetDatabase.GetAssetPath(filter.sharedMesh));
            }
            bool covered = reserved.Any(r => r.min.x <= footprint.min.x && r.max.x >= footprint.max.x && r.min.y <= footprint.min.y && r.max.y >= footprint.max.y);
            Observed(covered, "generated compound stays inside reserved placement " + compound.name);
            var intruders = Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None).Where(c => c.enabled && !c.isTrigger && c.attachedRigidbody == null && !c.transform.IsChildOf(compound.transform) && c.bounds.Intersects(footprint)).ToArray();
            lines.Add("static external colliders intersecting deck/wall AABB=" + string.Join(";", intruders.Select(c => c.name + " " + c.bounds)));
            Observed(intruders.Length == 0, "generated footprint clear of unrelated static colliders " + compound.name);
        }
        File.WriteAllLines(Dir + "production-placement-" + seed + ".txt", lines);
        Note("PRODUCTION scene/source/reservation evidence: production-placement-" + seed + ".txt");
    }
}
