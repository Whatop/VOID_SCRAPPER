using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// One explicit migration of the approved, saved variants. Never saves a descendant over its parent.
public static class BaseStationProductionPromotion
{
    public const string Station = "Assets/03_Prefabs/Enemy/PF_ShopStructure.prefab";
    public const string RuntimeRoot = "Assets/Art/ApprovedIntegration/BaseStation/Compound/";
    const string Evidence = "Logs/BaseStationProduction/";
    static readonly string[] Sources = { BaseStationBlockout.Station, BaseStationBlockout.BaseA, BaseStationBlockout.BaseB };
    static readonly string[] Targets = { Station, EnemyRosterAuthoring.BaseA, EnemyRosterAuthoring.BaseB };
    static readonly HashSet<string> Identity = new HashSet<string> { "m_ObjectHideFlags", "m_CorrespondingSourceObject", "m_PrefabInstance", "m_PrefabAsset", "m_GameObject", "m_Father", "m_Children", "m_RootOrder" };
    static readonly List<string> audit = new List<string>();

    static string Key(Transform root, Transform t)
    {
        if (root == t) return ".";
        int occurrence = 0;
        foreach (Transform sibling in t.parent) { if (sibling == t) break; if (sibling.name == t.name) occurrence++; }
        return Key(root, t.parent) + "/" + t.name + "[" + occurrence + "]";
    }
    static Dictionary<string, Transform> Hierarchy(GameObject root) => root.GetComponentsInChildren<Transform>(true).ToDictionary(t => Key(root.transform, t));
    static Dictionary<Object, string> Identities(GameObject root)
    {
        var result = new Dictionary<Object, string>();
        foreach (var pair in Hierarchy(root))
        {
            result[pair.Value.gameObject] = pair.Key;
            foreach (var group in pair.Value.GetComponents<Component>().GroupBy(c => c != null ? c.GetType() : throw new Exception("Missing script: " + pair.Key)))
            { int i = 0; foreach (var c in group) result[c] = pair.Key + ":" + group.Key.FullName + "[" + i++ + "]"; }
        }
        return result;
    }
    static string Reference(Object value, Dictionary<Object, string> ids)
    {
        if (value == null) return "null";
        if (ids.TryGetValue(value, out string id)) return id;
        if (!EditorUtility.IsPersistent(value)) throw new Exception("Reference outside compound: " + value);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(value, out string guid, out long fileId);
        return guid + ":" + fileId;
    }
    // Compare all serialized component leaves, including local references, against an independent saved snapshot.
    public static string[] Differences(GameObject source, GameObject target)
    {
        var a = Identities(source); var b = Identities(target); var byId = b.ToDictionary(p => p.Value, p => p.Key);
        var differences = new List<string>();
        foreach (var pair in a)
        {
            if (!byId.TryGetValue(pair.Value, out var other)) { differences.Add("Missing " + pair.Value); continue; }
            if (pair.Key is GameObject go)
            {
                var g = (GameObject)other;
                if (go.activeSelf != g.activeSelf || go.layer != g.layer || go.tag != g.tag) differences.Add("Object state " + pair.Value);
                continue;
            }
            var left = new SerializedObject(pair.Key); var right = new SerializedObject(other); var p = left.GetIterator();
            bool descend = true;
            while (p.Next(descend))
            {
                descend = p.propertyType != SerializedPropertyType.ObjectReference && !Identity.Contains(p.propertyPath);
                if (Identity.Contains(p.propertyPath) || p.propertyPath.StartsWith("m_Children.") || p.propertyType == SerializedPropertyType.Generic) continue;
                if (pair.Key == source.transform && p.propertyPath.StartsWith("m_LocalPosition")) continue;
                var q = right.FindProperty(p.propertyPath);
                bool equal = q != null && (p.propertyType == SerializedPropertyType.ObjectReference
                    ? Reference(p.objectReferenceValue, a) == Reference(q.objectReferenceValue, b) : SerializedProperty.DataEquals(p, q));
                if (!equal) differences.Add(pair.Value + "." + p.propertyPath);
            }
        }
        foreach (string extra in byId.Keys.Except(a.Values)) differences.Add("Extra " + extra);
        return differences.ToArray();
    }
    static void Transfer(GameObject source, GameObject target)
    {
        var old = Hierarchy(target); var src = Hierarchy(source); var map = new Dictionary<Object, Object>();
        foreach (var pair in src)
        {
            var s = pair.Value;
            if (!old.TryGetValue(pair.Key, out var t))
            {
                t = new GameObject(s.name).transform; t.SetParent((Transform)map[s.parent], false);
                audit.Add("ADD object " + target.name + " " + pair.Key);
            }
            map[s] = t; map[s.gameObject] = t.gameObject;
            t.gameObject.layer = s.gameObject.layer; t.gameObject.tag = s.gameObject.tag; t.gameObject.SetActive(s.gameObject.activeSelf);
            t.localPosition = s == source.transform ? target.transform.localPosition : s.localPosition;
            t.localRotation = s.localRotation; t.localScale = s.localScale;
            foreach (var group in s.GetComponents<Component>().Where(c => !(c is Transform)).GroupBy(c => c.GetType()))
            {
                var existing = t.GetComponents(group.Key); int i = 0;
                foreach (var c in group)
                {
                    var destination = i < existing.Length ? existing[i] : t.gameObject.AddComponent(group.Key);
                    if (i >= existing.Length) audit.Add("ADD component " + target.name + " " + pair.Key + " " + group.Key.Name);
                    map[c] = destination; i++;
                }
            }
        }
        foreach (var pair in map.Where(p => p.Key is Component && !(p.Key is Transform)))
        {
            var input = new SerializedObject(pair.Key); var output = new SerializedObject(pair.Value); var p = input.GetIterator();
            for (bool next = p.Next(true); next; next = p.Next(false))
                if (!Identity.Contains(p.propertyPath)) output.CopyFromSerializedProperty(p);
            p = output.GetIterator();
            while (p.Next(true))
            {
                if (Identity.Contains(p.propertyPath) || p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue == null) continue;
                if (map.TryGetValue(p.objectReferenceValue, out var mapped)) p.objectReferenceValue = mapped;
                else if (!EditorUtility.IsPersistent(p.objectReferenceValue)) throw new Exception("Unmapped " + pair.Key + " " + p.propertyPath);
            }
            output.ApplyModifiedPropertiesWithoutUndo();
        }
        // Only the replaced machine boxes are absent from the approved snapshots.
        foreach (var pair in old)
        {
            if (!src.ContainsKey(pair.Key)) throw new Exception("Unexpected removed object: " + pair.Key);
            foreach (var c in pair.Value.GetComponents<Component>())
                if (!map.ContainsValue(c))
                {
                    if (!(c is BoxCollider2D)) throw new Exception("Unexpected removed component: " + c);
                    audit.Add("REMOVE superseded box " + target.name + " " + pair.Key);
                    Object.DestroyImmediate(c);
                }
        }
    }
    static void AssertGraph()
    {
        for (int i = 0; i < Sources.Length; i++)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Sources[i]);
            string parent = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(source));
            if (parent != Targets[i]) throw new Exception("Unexpected inheritance: " + Sources[i] + " -> " + parent);
            audit.Add(Sources[i] + " -> " + parent + " GUID=" + AssetDatabase.AssetPathToGUID(parent));
        }
        var b = AssetDatabase.LoadAssetAtPath<GameObject>(Targets[2]);
        if (AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(b)) != Targets[1]) throw new Exception("Base B must inherit A");
    }
    [MenuItem("VOID SCRAPPER/Blockout/Promote Saved Compounds To Production")]
    public static void Promote()
    {
        ApprovedVisualIntegration.Guard(); Directory.CreateDirectory(Evidence); AssertGraph();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Station).transform.Find("BlockoutGeometry") != null)
            throw new InvalidOperationException("Already promoted; use saved production authoring, not the historical migration.");
        var snapshots = new List<GameObject>(); var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            foreach (string path in Sources)
            {
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), scene);
                PrefabUtility.UnpackPrefabInstance(copy, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); snapshots.Add(copy);
            }
            Directory.CreateDirectory(RuntimeRoot); AssetDatabase.Refresh();
            foreach (string folder in new[] { "Meshes", "ModularArt" })
            {
                string from = BaseStationBlockout.Root + folder, to = RuntimeRoot + folder;
                if (!AssetDatabase.IsValidFolder(from) && AssetDatabase.IsValidFolder(to)) { audit.Add("ALREADY MOVED " + to); continue; }
                string error = AssetDatabase.MoveAsset(from, to);
                if (!string.IsNullOrEmpty(error)) throw new Exception(error);
                audit.Add("MOVE GUID-preserving " + from + " -> " + to);
            }
            for (int i = 0; i < Targets.Length; i++)
            {
                var target = PrefabUtility.LoadPrefabContents(Targets[i]);
                try
                {
                    Transfer(snapshots[i], target);
                    string[] delta = Differences(snapshots[i], target);
                    if (delta.Length != 0) throw new Exception("Transfer differs: " + string.Join("\n", delta));
                    PrefabUtility.SaveAsPrefabAsset(target, Targets[i]);
                }
                finally { PrefabUtility.UnloadPrefabContents(target); }
            }
            // Every preview customization is now in its own parent. Retain the variant root identity and launcher.
            for (int i = 0; i < Sources.Length; i++)
            {
                var preview = PrefabUtility.LoadPrefabContents(Sources[i]);
                try
                {
                    string name = preview.name;
                    PrefabUtility.RevertPrefabInstance(preview, InteractionMode.AutomatedAction);
                    preview.name = name; preview.transform.position = Vector3.zero;
                    PrefabUtility.SaveAsPrefabAsset(preview, Sources[i]);
                }
                finally { PrefabUtility.UnloadPrefabContents(preview); }
            }
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); AssertGraph();
            for (int i = 0; i < Sources.Length; i++) foreach (string path in new[] { Targets[i], Sources[i] })
            {
                var reloaded = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var delta = Differences(snapshots[i], reloaded);
                    if (delta.Length > 0) throw new Exception(path + " reload differs: " + string.Join("\n", delta));
                    audit.Add("EXACT serialized snapshot match after reload: " + path);
                }
                finally { PrefabUtility.UnloadPrefabContents(reloaded); }
            }
            audit.Add("PROMOTION PASSED");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); File.WriteAllLines(Evidence + "promotion-audit.txt", audit); }
    }
}
