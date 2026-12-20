using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class BaseStationFollowupTests
{
    static object Get(object o, string n) => EnemyRosterRenderProbe.Get<object>(o, n);
    static object Call(object o, string n, params object[] args) => EnemyRosterRenderProbe.Call(o, n, args);
    [TestCase(EnemyRosterAuthoring.BaseA)]
    [TestCase(EnemyRosterAuthoring.BaseB)]
    [TestCase(BaseStationBlockout.BaseA)]
    [TestCase(BaseStationBlockout.BaseB)]
    public void SavedAutomaticRescueLeavesPlayerControlAvailable(string path)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var owner = root.GetComponent<FieldBaseController>();
            Assert.That(Get(owner, "lockPlayerDuringNpcPortalCutscene"), Is.False);
            Assert.That(Get(owner, "autoCreatePortalAfterNpcRescue"), Is.True);
            Assert.That((float)Get(owner, "npcMoveToPortalDuration"), Is.GreaterThan(0));
            Assert.That((float)Get(owner, "npcPortalInteractionDuration"), Is.GreaterThan(0));
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    [TestCase(BaseStationBlockout.BaseA)]
    [TestCase(BaseStationBlockout.BaseB)]
    [TestCase(EnemyRosterAuthoring.BaseA)]
    [TestCase(EnemyRosterAuthoring.BaseB)]
    public void ReloadedChassisShareDamageSurfaceAndRetainInteractionAndLifecycle(string path)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        var production = PrefabUtility.LoadPrefabContents(EnemyRosterAuthoring.BaseA);
        try
        {
            var owner = root.GetComponent<FieldBaseController>();
            var node = root.GetComponentInChildren<FieldBaseSecurityNode>();
            var body = node.transform.Find("BodyCollision").GetComponent<PolygonCollider2D>();
            var damage = node.transform.Find("DamageHitbox").GetComponent<PolygonCollider2D>();
            Assert.That(body, Is.Not.Null); Assert.That(body.isTrigger, Is.False);
            Assert.That(body.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("Default")));
            Assert.That(damage.isTrigger, Is.True);
            Assert.That(damage.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("HarvestObject")));
            Assert.That(node.GetComponentsInChildren<Collider2D>().Length, Is.EqualTo(3), "One physical, one damage, one interaction collider");
            var a = body.points.Select(p => body.transform.TransformPoint(p)).ToArray();
            var b = damage.points.Select(p => damage.transform.TransformPoint(p)).ToArray();
            Assert.That(a.Length, Is.EqualTo(b.Length));
            for (int i = 0; i < a.Length; i++) Assert.That(Vector3.Distance(a[i], b[i]), Is.LessThan(.0001f));
            Assert.That(body.OverlapPoint(node.transform.position), Is.True);
            Assert.That(body.OverlapPoint(node.transform.position + Vector3.right * 2), Is.False, "Old invisible extension removed");
            var area = node.transform.Find("InteractionArea").GetComponent<BoxCollider2D>();
            var oldArea = production.GetComponentInChildren<FieldBaseSecurityNode>().transform.Find("InteractionArea").GetComponent<BoxCollider2D>();
            Assert.That(area.size, Is.EqualTo(oldArea.size)); Assert.That(area.offset, Is.EqualTo(oldArea.offset));
            Assert.That(area.transform.localPosition, Is.EqualTo(oldArea.transform.localPosition));
            Assert.That(area.transform.localScale, Is.EqualTo(oldArea.transform.localScale));
            Assert.That(node.HoldDuration, Is.EqualTo(1)); Assert.That(node.CancelHoldOnDamage, Is.True);
            var disabled = BaseStationBlockout.Refs<Collider2D>(node, "collidersToDisable");
            Assert.That(disabled.Contains(body), Is.False); Assert.That(disabled, Does.Contain(damage));
            Assert.That(disabled, Does.Contain(area));
            var chest = BaseStationBlockout.Refs<HarvestObjectHealth>(owner, "resourceChests")[0];
            var chestBody = chest.GetComponent<PolygonCollider2D>();
            Assert.That(chest.GetComponents<Collider2D>().Length, Is.EqualTo(1));
            Assert.That(chestBody.isTrigger, Is.False);
            Assert.That(chestBody.OverlapPoint(chest.transform.position + Vector3.left * .8f), Is.True, "Solid enlarged left column is hittable");
            Assert.That(chestBody.OverlapPoint(chest.transform.position + Vector3.up * .65f), Is.False, "Transparent upper notch is not a wall");
            Assert.That(BaseStationBlockout.Refs<Collider2D>(chest, "collidersToDisableOnDeath"), Does.Contain(chestBody));
            node.ForceDisable(false);
            Assert.That(body.enabled, Is.True, "The visible offline chassis remains solid, as before");
            Assert.That(damage.enabled || area.enabled, Is.False); Assert.That(node.CanInteract(root), Is.False);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); PrefabUtility.UnloadPrefabContents(production); }
    }
    [TestCase(false)]
    [TestCase(true)]
    public void AutomaticCleanupReleasesNpcHoldWithoutAcquiringOrClearingPlayerLocks(bool external)
    {
        var player = new GameObject("Followup Player"); player.AddComponent<Rigidbody2D>();
        var control = player.AddComponent<PlayerController2D>(); var weapon = player.AddComponent<PlayerWeaponController>();
        var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BaseStationBlockout.BaseA));
        var externalOwner = new object();
        try
        {
            control.SetExternalControlLocked(externalOwner, external); weapon.SetExternalInputLocked(externalOwner, external);
            var owner = root.GetComponent<FieldBaseController>();
            var mover = BaseStationBlockout.Ref<FieldNpcObjective>(owner, "captiveNpc").GetComponent<FieldNpcInertialMover2D>();
            var routine = (IEnumerator)Call(owner, "NpcPortalCutsceneRoutine"); Assert.That(routine.MoveNext(), Is.True);
            Assert.That(Get(owner, "portalLockedPlayer"), Is.Null); Assert.That(Get(owner, "portalLockedWeapon"), Is.Null);
            Assert.That(Get(mover, "forcedHold"), Is.True);
            Assert.That(control.ControlEnabled, Is.EqualTo(!external)); Assert.That(weapon.ExternalInputLocked, Is.EqualTo(external));
            Call(owner, "OnDisable");
            Assert.That(Get(mover, "forcedHold"), Is.False);
            Assert.That(control.ControlEnabled, Is.EqualTo(!external)); Assert.That(weapon.ExternalInputLocked, Is.EqualTo(external));
            control.SetExternalControlLocked(externalOwner, false); weapon.SetExternalInputLocked(externalOwner, false);
            Assert.That(control.ControlEnabled, Is.True); Assert.That(weapon.ExternalInputLocked, Is.False);
        }
        finally { Object.DestroyImmediate(root); Object.DestroyImmediate(player); }
    }
    [Test] public void ManualPreparationStillLocksAndReleasesOnlyItsOwnSources()
    {
        var player = new GameObject("Followup Player"); player.AddComponent<Rigidbody2D>();
        var control = player.AddComponent<PlayerController2D>(); var weapon = player.AddComponent<PlayerWeaponController>();
        var root = new GameObject("Followup Base"); var owner = root.AddComponent<FieldBaseController>(); var external = new object();
        try
        {
            var routine = (IEnumerator)Call(owner, "PortalActivationRoutine", player); Assert.That(routine.MoveNext(), Is.True);
            Assert.That(control.ControlEnabled, Is.False); Assert.That(weapon.ExternalInputLocked, Is.True);
            control.SetExternalControlLocked(external, true); weapon.SetExternalInputLocked(external, true);
            Call(owner, "OnDisable");
            Assert.That(control.ControlEnabled, Is.False); Assert.That(weapon.ExternalInputLocked, Is.True);
            control.SetExternalControlLocked(external, false); weapon.SetExternalInputLocked(external, false);
            Assert.That(control.ControlEnabled, Is.True); Assert.That(weapon.ExternalInputLocked, Is.False);
        }
        finally { Object.DestroyImmediate(root); Object.DestroyImmediate(player); }
    }
}
