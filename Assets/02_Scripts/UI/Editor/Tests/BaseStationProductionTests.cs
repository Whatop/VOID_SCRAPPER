using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class BaseStationProductionTests
{
    [TestCase(BaseStationProductionPromotion.Station, BaseStationBlockout.Station, "6b9e8b585d8db024d85b2a451a6bd7f2")]
    [TestCase(EnemyRosterAuthoring.BaseA, BaseStationBlockout.BaseA, "018cbc91281d97f46b0483cdc54f3c91")]
    [TestCase(EnemyRosterAuthoring.BaseB, BaseStationBlockout.BaseB, "d373fae6a2ea47e48a9737ba6d31fc3f")]
    public void ProductionAndReviewReloadWithIdenticalBindingsAndProductionDependencies(string path, string preview, string guid)
    {
        Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid));
        var root = PrefabUtility.LoadPrefabContents(path); var copy = PrefabUtility.LoadPrefabContents(preview);
        try
        {
            Assert.That(BaseStationProductionPromotion.Differences(copy, root), Is.Empty);
            Assert.That(root.GetComponentsInChildren<Transform>(true).Count(t => t.name == "BlockoutGeometry"), Is.EqualTo(1));
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), Is.Zero, t.name);
                foreach (var group in t.GetComponents<MonoBehaviour>().GroupBy(c => c.GetType()))
                    Assert.That(group.Count(), Is.EqualTo(1), t.name + " duplicate " + group.Key);
            }
            Assert.That(AssetDatabase.GetDependencies(path, true).Any(p => p.StartsWith("Assets/Development/")), Is.False);
            var variant = AssetDatabase.LoadAssetAtPath<GameObject>(preview);
            Assert.That(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(variant)), Is.EqualTo(path));
            Assert.That(PrefabUtility.GetAddedGameObjects(copy), Is.Empty, "No duplicate preview geometry");
            Assert.That(PrefabUtility.GetAddedComponents(copy), Is.Empty, "No duplicate preview colliders");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); PrefabUtility.UnloadPrefabContents(copy); }
    }
    [Test] public void BaseBRetainsItsProductionParent()
    {
        var b = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyRosterAuthoring.BaseB);
        Assert.That(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(b)), Is.EqualTo(EnemyRosterAuthoring.BaseA));
    }
    [Test] public void ProductionGeneratorUsesBothPrimaryArraysAndFallbacksWithUnchangedReservations()
    {
        var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/Expedition.unity", OpenSceneMode.Additive);
        try
        {
            var generator = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ExpeditionMapGenerator>(true)).Single();
            Assert.That(AssetDatabase.GetAssetPath(BaseStationBlockout.Ref<GameObject>(generator, "shopPrefab")), Is.EqualTo(BaseStationProductionPromotion.Station));
            Assert.That(BaseStationBlockout.Refs<GameObject>(generator, "shopZonePrefabs").Select(AssetDatabase.GetAssetPath), Is.All.EqualTo(BaseStationProductionPromotion.Station));
            Assert.That(BaseStationBlockout.Refs<GameObject>(generator, "fieldBasePrefabs").Select(AssetDatabase.GetAssetPath), Is.EqualTo(new[] { EnemyRosterAuthoring.BaseA, EnemyRosterAuthoring.BaseB }));
            Assert.That(AssetDatabase.GetAssetPath(BaseStationBlockout.Ref<GameObject>(generator, "fieldBasePrefab")), Is.EqualTo(EnemyRosterAuthoring.BaseA));
            var data = new SerializedObject(generator);
            foreach (string field in new[] { "fieldBaseReservationSize", "shopZoneReservationSize" }) Assert.That(data.FindProperty(field).vector2Value, Is.EqualTo(Vector2.one * 28));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }
    [Test] public void HistoricalTemporaryAuthorCannotOverwritePromotedMeshesOrScenes()
    {
        Assert.Throws<System.InvalidOperationException>(() => BaseStationBlockout.Author());
    }
}
