using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public class ChargingEnemyQaTests
{
    readonly List<GameObject> objects = new List<GameObject>();
    static T Get<T>(object o, string n) => EnemyRosterRenderProbe.Get<T>(o, n);
    static void Set(object o, string n, object v) => EnemyRosterRenderProbe.Set(o, n, v);
    static object Call(object o, string n, params object[] v) => EnemyRosterRenderProbe.Call(o, n, v);
    PlayerHealth player;
    EnemyBaseAI ai;
    EnemyMeleeChargeController2D melee;
    GameObject Make(string name) { var g = new GameObject(name); objects.Add(g); return g; }
    void Setup(string id = "melee_charger")
    {
        var definition = EnemyRosterAudit.Definitions.Single(d => d.EnemyId == id);
        var prefab = id == "shop_security_melee"
            ? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Enemy/PF_Enemy_MeleeCharger 1.prefab")
            : definition.EnemyPrefab;
        var root = Object.Instantiate(prefab); objects.Add(root); root.transform.position = Vector3.zero;
        ai = root.GetComponent<EnemyBaseAI>(); Call(ai, "Awake"); ai.ApplyDefinition(definition);
        Call(root.GetComponent<EnemyHealth>(), "Awake"); Call(root.GetComponent<EnemyHealth>(), "OnEnable");
        var target = Make("QA target"); target.layer = LayerMask.NameToLayer("Player");
        target.AddComponent<Rigidbody2D>().gravityScale = 0; target.AddComponent<CircleCollider2D>().radius = .2f;
        player = target.AddComponent<PlayerHealth>(); Set(player, "autoCreateSpriteHitFlash", false); Call(player, "Awake"); player.ResetHealth();
        target.transform.position = Vector3.right * 4; ai.SetTarget(target.transform); ai.CommandSetFacingDirection(Vector2.right);
        var sensor = root.GetComponent<EnemyVisionSensor>(); Call(sensor, "Awake"); sensor.SetTarget(target.transform); sensor.ForceDetectTarget();
        Set(ai, "currentState", EnemyState.Combat); Set(ai, "bossEncounterIsolated", false);
        melee = root.GetComponent<EnemyMeleeChargeController2D>();
        if (melee != null) Call(melee, "Awake");
        Physics2D.SyncTransforms();
    }
    [TearDown] public void Cleanup()
    {
        foreach (var g in objects) if (g != null) Object.DestroyImmediate(g);
        objects.Clear(); Physics2D.SyncTransforms();
    }
    void LoseSight()
    {
        player.transform.position = Vector3.up * 4;
        Call(ai.GetComponent<EnemyVisionSensor>(), "UpdateVisualAwareness", .02f);
        Assert.That(ai.CanSeePlayerForRole(), Is.False);
    }
    [Test] public void CommonMeleeCommitmentSurvivesSightLossAndKeepsRecovery()
    {
        Setup(); melee.TryHandleCombat(ai, player.transform, .02f); Call(melee, "UpdateCharging", .66f);
        // EditMode's deltaTime depends on earlier tests. Hold each phase while testing AI dispatch.
        Set(melee, "stateTimer", 1000f);
        LoseSight(); Call(ai, "UpdateCombat");
        Assert.That(melee.IsCharging, Is.True, "final locked warning must not cancel");
        Call(melee, "BeginDash"); Set(melee, "stateTimer", 1000f); Call(ai, "UpdateCombat");
        Assert.That(melee.IsDashing, Is.True, "dodge must not skip dash and recovery");
        Call(melee, "BeginRecovery"); Set(melee, "stateTimer", 1000f); Call(ai, "UpdateCombat");
        Assert.That(Get<object>(melee, "state").ToString(), Is.EqualTo("Recovering"));
        Call(melee, "UpdateRecovery", 1000f); Assert.That(melee.IsBusy, Is.False);
    }
    [Test] public void EarlyMeleeChargeStillCancelsWhenSightIsLost()
    {
        Setup(); melee.TryHandleCombat(ai, player.transform, .02f); LoseSight(); Call(ai, "UpdateCombat");
        Assert.That(melee.IsBusy, Is.False);
    }
    [TestCase(false)] [TestCase(true)]
    public void MissingOrInactiveMeleeTargetClearsWarningAndVelocity(bool inactive)
    {
        Setup(); melee.TryHandleCombat(ai, player.transform, .02f);
        if (inactive) player.gameObject.SetActive(false);
        melee.TryHandleCombat(ai, inactive ? player.transform : null, .02f);
        Assert.That(melee.IsBusy, Is.False);
        Assert.That(Get<LineRenderer>(melee, "pathRenderer").enabled, Is.False);
        Assert.That(Get<SpriteRenderer>(melee, "chargePulseRenderer").enabled, Is.False);
        Assert.That(ai.GetComponent<Rigidbody2D>().linearVelocity, Is.EqualTo(Vector2.zero));
    }
    [Test] public void LosingAiTargetCancelsMeleeBeforeEnteringSearch()
    {
        Setup(); melee.TryHandleCombat(ai, player.transform, .02f);
        ai.SetTarget(null); Call(ai, "UpdateCombat");
        Assert.That(ai.CurrentState, Is.EqualTo(EnemyState.Search));
        Assert.That(melee.IsBusy, Is.False);
        Assert.That(Get<LineRenderer>(melee, "pathRenderer").enabled, Is.False);
    }
    [Test] public void ShopMeleeRetainsItsExistingSightLossPolicy()
    {
        Setup("shop_security_melee"); melee.TryHandleCombat(ai, player.transform, .02f);
        Call(melee, "UpdateCharging", .66f);
        Set(ai.GetComponent<EnemyVisionSensor>(), "confirmedDirectSight", false);
        Set(ai, "radarCanTrackExactPlayerPosition", false);
        Call(ai, "UpdateCombat"); Assert.That(melee.IsBusy, Is.False);
    }
    [Test] public void SweptDashPreservesPlayerInvulnerability()
    {
        Setup(); player.transform.position = Vector3.right * .1f;
        Set(melee, "target", player.transform); Set(melee, "lockedDirection", Vector2.right);
        player.SetDashInvincible(true); Call(melee, "BeginDash"); Call(melee, "UpdateDashing", .02f);
        Assert.That(player.CurrentHp, Is.EqualTo(20));
    }
    [TestCase("melee_charger", false)] [TestCase("melee_charger", true)]
    [TestCase("shop_security_melee", false)] [TestCase("shop_security_melee", true)]
    public void DashSweepsBetweenSamplesWithoutExpandingAuthoredHitRadius(string id, bool movingTarget)
    {
        Setup(id); float halfStep = 7f / .36f * .02f * .5f;
        ai.transform.position = Vector3.left * halfStep;
        player.transform.position = new Vector3(movingTarget ? .06f : 0, .52f, 0);
        Set(melee, "target", player.transform); Set(melee, "lockedDirection", Vector2.right); Call(melee, "BeginDash");
        Call(melee, "UpdateDashing", .02f);
        ai.transform.position = Vector3.right * halfStep;
        if (movingTarget) player.transform.position = new Vector3(-.06f, .52f, 0);
        Physics2D.SyncTransforms(); Call(melee, "UpdateDashing", .02f);
        Assert.That(player.CurrentHp, Is.EqualTo(15), "a valid crossing cannot be lost between 50Hz samples");
        Set(player, "invincibleTimer", 0f); Call(melee, "UpdateDashing", .02f);
        Assert.That(player.CurrentHp, Is.EqualTo(15), "one hit per dash even after target invulnerability expires");
    }
    [Test] public void SweepOutsideRadiusDoesNotDamageColliderEdge()
    {
        Setup(); ai.transform.position = Vector3.left * .2f; player.transform.position = new Vector3(0, .56f, 0);
        Set(melee, "target", player.transform); Set(melee, "lockedDirection", Vector2.right); Call(melee, "BeginDash");
        ai.transform.position = Vector3.right * .2f; Physics2D.SyncTransforms(); Call(melee, "UpdateDashing", .02f);
        Assert.That(player.CurrentHp, Is.EqualTo(20), "preserve existing center-distance threshold, not enlarge it by target collider radius");
    }
    [Test] public void CommonMeleeObstacleProbeStopsAtSolidCornerButIgnoresTrigger()
    {
        Setup(); var wall = Make("solid corner"); wall.layer = LayerMask.NameToLayer("WorldSolid");
        var c = wall.AddComponent<BoxCollider2D>(); c.size = new Vector2(.4f, 2); wall.transform.position = new Vector3(.6f, 1.1f, 0);
        Set(melee, "lockedDirection", Vector2.right); Physics2D.SyncTransforms();
        var bodyCollider = ai.GetComponentsInChildren<Collider2D>().Single(x => !x.isTrigger);
        Assert.That(bodyCollider.bounds.extents.y, Is.GreaterThan(.1f), "physical actor overlaps corner height though center ray is clear");
        Assert.That(Physics2D.GetIgnoreLayerCollision(ai.gameObject.layer, wall.layer), Is.False);
        Assert.That((bool)Call(melee, "WillHitObstacle", .4f), Is.True);
        c.isTrigger = true; Physics2D.SyncTransforms(); Assert.That((bool)Call(melee, "WillHitObstacle", .4f), Is.False);
    }
    [Test] public void AuthoredMeleeWarningContainsItsDamageDiameter()
    {
        Setup(); melee.TryHandleCombat(ai, player.transform, .02f);
        var line = Get<LineRenderer>(melee, "pathRenderer");
        float width = Vector3.Distance(line.GetPosition(0), line.GetPosition(3));
        Assert.That(width, Is.GreaterThanOrEqualTo(Get<float>(melee, "dashHitRadius") * 2f));
    }
    [TestCase("charge_enemy", true)] [TestCase("charge_enemy", false)]
    [TestCase("elite_charging", true)] [TestCase("elite_charging", false)]
    public void AiDeathOrDisableCancelsOwnedRangedChargeExactlyOnce(string id, bool death)
    {
        Setup(id); var attack = ai.GetComponent<EnemyAttackController>();
        Set(attack, "isCharging", true); Set(attack, "isAttacking", true); Set(attack, "chargeAimCommitted", true);
        int canceled = 0, finished = 0; attack.ChargeCanceled += _ => canceled++; attack.AttackFinished += _ => finished++;
        if (death) Call(ai, "HandleDied", ai.GetComponent<EnemyHealth>()); else Call(ai, "OnDisable");
        Assert.That(attack.IsCharging || attack.IsAttacking || attack.IsCommittedCharge, Is.False);
        Call(ai, "OnDisable"); Assert.That(canceled, Is.EqualTo(1)); Assert.That(finished, Is.EqualTo(1));
    }
    [TestCase("Charging")] [TestCase("Dashing")] [TestCase("Recovering")]
    public void MeleeDisableClearsEveryPhaseAndReuseRestartsCleanly(string phase)
    {
        Setup(); melee.TryHandleCombat(ai, player.transform, .02f);
        if (phase != "Charging") Call(melee, "BeginDash");
        if (phase == "Recovering") Call(melee, "BeginRecovery");
        Call(melee, "OnDisable"); Assert.That(melee.IsBusy, Is.False);
        Assert.That(Get<LineRenderer>(melee, "pathRenderer").enabled, Is.False);
        Assert.That(Get<SpriteRenderer>(melee, "chargePulseRenderer").enabled, Is.False);
        melee.TryHandleCombat(ai, player.transform, .02f); Assert.That(melee.IsCharging, Is.True);
        Assert.That(Get<bool>(melee, "damagedTargetThisDash"), Is.False);
    }
}
