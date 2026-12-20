using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class BaseStationBlockout
{
    // Hand-authored solid chassis outlines in source-pixel coordinates, top-left origin.
    // Omit antennae, cables and state overlays; these are simple gameplay shapes, not alpha tracing.
    static readonly Vector2[] SecurityChassis = {
        new Vector2(16,16), new Vector2(38,16), new Vector2(50,24), new Vector2(54,36),
        new Vector2(52,50), new Vector2(44,54), new Vector2(28,58), new Vector2(16,52),
        new Vector2(12,44), new Vector2(6,38), new Vector2(6,24)
    };
    static readonly Vector2[] StorageChassis = {
        new Vector2(16,20), new Vector2(40,20), new Vector2(40,38), new Vector2(56,38),
        new Vector2(56,20), new Vector2(80,20), new Vector2(84,40), new Vector2(82,66),
        new Vector2(68,70), new Vector2(68,80), new Vector2(24,80), new Vector2(14,66),
        new Vector2(14,48), new Vector2(12,38)
    };
    static PolygonCollider2D ReplaceBox(BoxCollider2D box, Object owner, string lifecycleField)
    {
        var polygon = box.gameObject.AddComponent<PolygonCollider2D>();
        polygon.enabled = box.enabled; polygon.isTrigger = box.isTrigger;
        polygon.sharedMaterial = box.sharedMaterial; polygon.density = box.density;
        polygon.includeLayers = box.includeLayers; polygon.excludeLayers = box.excludeLayers;
        polygon.layerOverridePriority = box.layerOverridePriority;
        polygon.forceSendLayers = box.forceSendLayers; polygon.forceReceiveLayers = box.forceReceiveLayers;
        polygon.contactCaptureLayers = box.contactCaptureLayers; polygon.callbackLayers = box.callbackLayers;
        var data = new SerializedObject(owner); var refs = data.FindProperty(lifecycleField);
        for (int i = 0; i < refs.arraySize; i++)
            if (refs.GetArrayElementAtIndex(i).objectReferenceValue == box) refs.GetArrayElementAtIndex(i).objectReferenceValue = polygon;
        data.ApplyModifiedPropertiesWithoutUndo();
        UnityEngine.Object.DestroyImmediate(box);
        return polygon;
    }
    static void Chassis(PolygonCollider2D collider, Vector3 center, float canvasSize, float pixels, Vector2[] outline)
    {
        collider.offset = Vector2.zero; collider.pathCount = 1;
        collider.SetPath(0, outline.Select(p => (Vector2)collider.transform.InverseTransformPoint(center +
            new Vector3(p.x / pixels - .5f, .5f - p.y / pixels) * canvasSize)).ToArray());
    }
    static void AlignPreviewMachines(GameObject root)
    {
        var owner = root.GetComponent<FieldBaseController>();
        var node = Refs<FieldBaseSecurityNode>(owner, "securityNodes")[0];
        var body = node.transform.Find("BodyCollision").GetComponent<PolygonCollider2D>();
        if (body == null) body = ReplaceBox(node.transform.Find("BodyCollision").GetComponent<BoxCollider2D>(), node, "collidersToDisable");
        Chassis(body, node.transform.position, 2, 64, SecurityChassis);
        Chassis(node.transform.Find("DamageHitbox").GetComponent<PolygonCollider2D>(), node.transform.position, 2, 64, SecurityChassis);
        var chest = Refs<HarvestObjectHealth>(owner, "resourceChests")[0];
        var chestBody = chest.GetComponent<PolygonCollider2D>();
        if (chestBody == null) chestBody = ReplaceBox(chest.GetComponent<BoxCollider2D>(), chest, "collidersToDisableOnDeath");
        Chassis(chestBody, chest.transform.position, 2.5f, 96, StorageChassis);
    }
    [MenuItem("VOID SCRAPPER/Blockout/Apply Approved Collider and Rescue Follow-up")]
    public static void ApplyApprovedFollowup()
    {
        ApprovedVisualIntegration.Guard();
        var production = PrefabUtility.LoadPrefabContents(EnemyRosterAuthoring.BaseA);
        try
        {
            var data = new SerializedObject(production.GetComponent<FieldBaseController>());
            data.FindProperty("lockPlayerDuringNpcPortalCutscene").boolValue = false; data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(production, EnemyRosterAuthoring.BaseA);
        }
        finally { PrefabUtility.UnloadPrefabContents(production); }
        foreach (string path in new[] { EnemyRosterAuthoring.BaseA, EnemyRosterAuthoring.BaseB })
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { AlignPreviewMachines(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        InspectFollowup("saved-after");
        Debug.Log("BASE_STATION_FOLLOWUP: saved production chassis and inherited automatic-rescue policy.");
    }
    public static void InspectFollowup(string suffix)
    {
        var lines = new List<string>();
        foreach (string path in new[] { EnemyRosterAuthoring.BaseA, EnemyRosterAuthoring.BaseB, BaseA, BaseB })
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var owner = root.GetComponent<FieldBaseController>();
                lines.Add("PREFAB " + path + " autoLock=" + new SerializedObject(owner).FindProperty("lockPlayerDuringNpcPortalCutscene").boolValue);
                foreach (var machine in new Component[] { Refs<FieldBaseSecurityNode>(owner, "securityNodes")[0], Refs<HarvestObjectHealth>(owner, "resourceChests")[0] })
                {
                    lines.Add("MACHINE " + Relative(root.transform, machine.transform) + " position=" + machine.transform.position.ToString("F5"));
                    foreach (var c in machine.GetComponentsInChildren<Collider2D>(true))
                    {
                        string shape = c is PolygonCollider2D p ? string.Join(";", p.points.Select(v => c.transform.TransformPoint(v + c.offset).ToString("F5"))) : c is BoxCollider2D b ? "size=" + b.size.ToString("F5") : "";
                        lines.Add("COLLIDER " + Relative(machine.transform, c.transform) + " type=" + c.GetType().Name + " layer=" + LayerMask.LayerToName(c.gameObject.layer) + " trigger=" + c.isTrigger + " enabled=" + c.enabled + " center=" + c.bounds.center.ToString("F5") + " extents=" + c.bounds.extents.ToString("F5") + " offset=" + c.offset.ToString("F5") + " " + shape);
                    }
                    foreach (var r in machine.GetComponentsInChildren<SpriteRenderer>(true))
                        lines.Add("SPRITE " + Relative(machine.transform, r.transform) + " enabled=" + r.enabled + " active=" + r.gameObject.activeSelf + " asset=" + AssetDatabase.GetAssetPath(r.sprite) + " center=" + r.bounds.center.ToString("F5") + " size=" + r.bounds.size.ToString("F5") + " spriteBounds=" + (r.sprite != null ? r.sprite.bounds.ToString("F5") : "none"));
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        Directory.CreateDirectory("Logs/BaseStationFollowup");
        File.WriteAllLines("Logs/BaseStationFollowup/bindings-" + suffix + ".txt", lines);
    }
}
