using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Opt-in adapter for the existing isolated profile, input and native recorder.
public static class ChargingEnemyQaProbe
{
    const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly Type Harness = typeof(DefenseOverseerQaProbe);
    static object Q(string n) => Harness.GetField(n, Static).GetValue(null);
    static void Set(string n, object v) => Harness.GetField(n, Static).SetValue(null, v);
    static object Call(string n, params object[] v) => Harness.GetMethod(n, Static).Invoke(null, v);
    static IEnumerable<float> Steps(string n, params object[] v) => (IEnumerable<float>)Call(n, v);
    static object Get(object o, string n) => Call("Get", o, n);
    static object Invoke(object o, string n, params object[] a) => EnemyRosterRenderProbe.Call(o, n, a);
    static void Note(string s) => Call("Note", s);
    static string Dir => (string)Harness.GetProperty("Dir", Static).GetValue(null);
    static PlayerHealth Player => (PlayerHealth)Q("player");
    static Camera View => (Camera)Q("camera");
    static EnemyBaseAI actor;
    static string label = "setup", previousState = "";
    static StreamWriter samples;
    static int emissions;
    static EnemyAttackController observedAttack;
    static Action<EnemyAttackController> emissionHandler;
    static bool orbit, dodge;
    static float started, dashAt;
    static Vector2 origin;
    static EnemyDefinition Definition(bool melee) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(
        "Assets/02_Scripts/Config/EnemyDefinition/" + (melee ? "Melee_Charger" : "Charge_enemy") + ".asset");
    public static void Run()
    {
        string group = "Baseline"; var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-chargingQaGroup") group = args[i + 1];
        DefenseOverseerQaProbe.RunScenario(typeof(ChargingEnemyQaProbe), "Logs/ChargingEnemyQA/", group);
    }
    public static void AuthorVerifiedBindings()
    {
        ApprovedVisualIntegration.Guard();
        string path = AssetDatabase.GetAssetPath(Definition(true).EnemyPrefab);
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var melee = root.GetComponent<EnemyMeleeChargeController2D>();
            var so = new SerializedObject(melee);
            so.FindProperty("pathWidth").floatValue = so.FindProperty("dashHitRadius").floatValue * 2;
            int mask = LayerMask.GetMask("Meteor", "HarvestObject", "Shop", "WorldSolid", "BaseLaser", "FieldBaseGate") & Physics2D.GetLayerCollisionMask(root.layer);
            so.FindProperty("dashObstacleMask").intValue = mask;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            File.WriteAllText("Logs/ChargingEnemyQA/authored.txt", path + "\npathWidth=1.1\ndashObstacleMask=" + mask);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    public static string State() => label;
    public static void DriveCombat() { }
    static void Keys(params Key[] k) => Call("Keys", (object)k);
    static void StopInput() { orbit = dodge = false; Keys(); Set("desiredFire", false); Set("desiredDash", false); }
    static void CheckResult(bool pass, string description) => Note((pass ? "PASS " : "FAIL ") + description);
    public static void SampleCombat()
    {
        if (InputSystem.devices.OfType<Keyboard>().Any(k => k != (Keyboard)Q("qaKeyboard") && k.escapeKey.isPressed))
        { StopInput(); samples?.Dispose(); Note("USER ESCAPE: cancelled; no automatic retry"); throw new OperationCanceledException("User Escape"); }
        if (Player == null || actor == null || !actor.gameObject.activeInHierarchy) return;
        var melee = actor.GetComponent<EnemyMeleeChargeController2D>();
        var ranged = actor.GetComponent<EnemyAttackController>();
        string state = melee != null ? Get(melee, "state").ToString() : ranged.IsCharging ? (ranged.IsCommittedCharge ? "Locked" : "Charging") : "Reposition";
        if (state != previousState)
        {
            Note(label + " STATE " + previousState + " -> " + state + " t=" + Time.time + " actor=" + actor.transform.position + " hp=" + Player.CurrentHp);
            previousState = state;
            Call("Capture", label + "-" + state + "-" + Time.frameCount);
        }
        if (dodge && !Player.IsDead)
        {
            // Normal W after the existing commitment point. No actor-position writes.
            bool committed = melee != null ? (bool)Get(melee, "directionLocked") : ranged.IsCommittedCharge;
            if (committed || state == "Dashing") Keys(Key.W);
        }
        if (orbit && !Player.IsDead && !actor.GetComponent<EnemyHealth>().IsDead)
        {
            Vector2 delta = (Vector2)Player.transform.position - (Vector2)actor.transform.position;
            Vector2 radial = delta.sqrMagnitude > .01f ? delta.normalized : Vector2.down;
            Vector2 move = new Vector2(-radial.y, radial.x) + radial * Mathf.Clamp(4 - delta.magnitude, -1, 1);
            Call("SetMove", move); Set("desiredAim", (Vector2)View.WorldToScreenPoint(actor.transform.position));
            Set("desiredFire", Time.time - started > 3);
            if (Time.time - dashAt > 3.5f && (state == "Dashing" || ranged.IsCommittedCharge)) dashAt = Time.time;
            Set("desiredDash", Time.time - dashAt < .1f);
        }
        var rb = actor.GetComponent<Rigidbody2D>(); var sensor = actor.GetComponent<EnemyVisionSensor>();
        var p = Player.transform.position; var a = actor.transform.position;
        Vector2 direction = melee != null ? (Vector2)Get(melee, "lockedDirection") : ranged.CurrentChargeDirection;
        samples?.WriteLine($"{label},{Time.frameCount},{Time.realtimeSinceStartupAsDouble:F6},{Time.time:F6},{Time.timeScale},{state},{actor.CurrentState},{a.x},{a.y},{rb.linearVelocity.x},{rb.linearVelocity.y},{actor.FacingDirection.x},{actor.FacingDirection.y},{sensor.HasConfirmedDirectSight},{p.x},{p.y},{Player.CurrentHp},{Player.IsInvincible},{Player.MinimumHealthFloor},{emissions},{direction.x},{direction.y}");
        if (Time.frameCount % 60 == 0) samples?.Flush();
    }
    static IEnumerable<float> StartRun(int seed, bool isolated)
    {
        StopInput(); actor = null; SceneFlowManager.Instance.LoadSettlement();
        foreach (var d in Steps("Scene", "Settlement")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        UnityEngine.Random.InitState(seed); RunManager.Instance.StartNewRun(WeaponTreeType.MachineGun, ExpeditionDepth.Normal);
        SceneFlowManager.Instance.LoadExpedition(); foreach (var d in Steps("Scene", "Expedition")) yield return d;
        Call("Ready"); foreach (var d in Steps("Dialogue")) yield return d;
        Set("walking", true); origin = Player.transform.position;
        File.WriteAllText(Dir + "run-" + seed + ".json", JsonUtility.ToJson(RunManager.Instance.CurrentRun, true));
        Note("SETUP seed=" + seed + " production Expedition; assisted access from fresh-save; MG ship=" + RunManager.Instance.CurrentRun.SelectedShipId + " HP=" + Player.CurrentHp + " armor=" + Player.GetComponent<PlayerArmor>().CurrentArmor + "; no equipment/health/stat changes; isolated=" + isolated);
        var generator = Object.FindFirstObjectByType<ExpeditionMapGenerator>();
        foreach (var f in new[] { "meleeChargerDefinition", "chargingEnemyDefinition" })
        {
            var def = (EnemyDefinition)Get(generator, f);
            Note("BINDING " + f + "=" + AssetDatabase.GetAssetPath(def) + " prefab=" + AssetDatabase.GetAssetPath(def.EnemyPrefab));
        }
        if (isolated)
        {
            int count = 0;
            foreach (var ai in Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None)) { ai.gameObject.SetActive(false); count++; }
            Note("ISOLATED DIAGNOSIS: disabled " + count + " unrelated generated AI before spawning test actor; not generated-combat acceptance");
            // Spawn area is production-authored clear arrival space. Keep all world geometry.
        }
    }
    static EnemyBaseAI Spawn(bool melee, Vector2 offset, bool pooled = false)
    {
        var def = Definition(melee); GameObject root;
        if (pooled) root = PoolManager.Instance.Get(def.EnemyPrefab, origin + offset, Quaternion.identity);
        else root = (GameObject)Invoke(Object.FindFirstObjectByType<ExpeditionMapGenerator>(), "SpawnConfiguredEnemy", def, origin + offset, "QA " + def.name, null);
        if (root == null) throw new Exception("Production spawn clearance rejected " + offset);
        var ai = root.GetComponent<EnemyBaseAI>(); ai.ApplyDefinition(def); ai.SetTarget(Player.transform);
        ai.CommandSetFacingDirection((origin - (Vector2)root.transform.position).normalized);
        ai.GetComponent<EnemyVisionSensor>().ForceDetectTarget(Player.transform); ai.EngagePlayer();
        if (observedAttack != null && emissionHandler != null) observedAttack.ProjectileFired -= emissionHandler;
        emissions = 0; observedAttack = ai.GetComponent<EnemyAttackController>();
        emissionHandler = source =>
        {
            emissions++; Note(label + " EMISSION " + emissions + " dead=" + ai.GetComponent<EnemyHealth>().IsDead);
            foreach (var bullet in Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Where(b => b.SourceRoot == ai.transform))
                Note("PROJECTILE direction=" + bullet.MoveDirection + " chargeDirection=" + source.CurrentChargeDirection + " angleError=" + Vector2.Angle(bullet.MoveDirection, source.CurrentChargeDirection));
        };
        observedAttack.ProjectileFired += emissionHandler;
        actor = ai; previousState = "";
        Note("FIXTURE " + (pooled ? "PoolManager.Get" : "generator.SpawnConfiguredEnemy") + " target acquisition seeded; HP=" + root.GetComponent<EnemyHealth>().CurrentHp + " scale=" + root.transform.lossyScale);
        foreach (var c in root.GetComponentsInChildren<Collider2D>()) Note("COLLIDER " + c.name + " " + c.GetType().Name + " trigger=" + c.isTrigger + " layer=" + LayerMask.LayerToName(c.gameObject.layer) + " bounds=" + c.bounds);
        return ai;
    }
    static void Begin(string name) { StopInput(); label = name; started = Time.time; previousState = ""; Call("BeginRecording", name); }
    static void End() { StopInput(); Call("EndRecording"); samples?.Flush(); }
    static IEnumerable<float> Observe(float seconds)
    { float until = Time.time + seconds; while (Time.time < until && !Player.IsDead) yield return .015f; }
    static IEnumerable<float> Until(Func<bool> predicate, float seconds)
    { float until = Time.time + seconds; while (!predicate() && Time.time < until && !Player.IsDead) yield return .01f; }
    public static IEnumerable<float> Check()
    {
        foreach (var d in Steps("Until", (Func<bool>)(() => PermanentProgress.Instance != null && SceneFlowManager.Instance != null), "Boot owners", 80f)) yield return d;
        samples = new StreamWriter(Dir + "charging-telemetry.csv");
        samples.WriteLine("case,frame,realtime,gametime,timescale,attack,ai,x,y,vx,vy,fx,fy,sight,px,py,hp,invincible,floor,emissions,aimx,aimy");
        if (SessionState.GetString("DefenseOverseerQA.Group", "").StartsWith("SweptContact"))
        {
            foreach (var d in StartRun(84111, true)) yield return d;
            Begin("swept-contact-component-fixture");
            float halfStep = 7f / .36f * .02f * .5f;
            Spawn(true, new Vector2(-halfStep, -.52f), true); actor.enabled = false;
            var melee = actor.GetComponent<EnemyMeleeChargeController2D>();
            EnemyRosterRenderProbe.Set(melee, "target", Player.transform);
            EnemyRosterRenderProbe.Set(melee, "lockedDirection", Vector2.right);
            Physics2D.SyncTransforms();
            var solid = actor.GetComponentsInChildren<Collider2D>().Single(c => !c.isTrigger);
            foreach (var c in Player.GetComponentsInChildren<Collider2D>())
                Note("REAL COLLIDER GAP " + c.GetType().Name + "=" + solid.Distance(c).distance + " playerBounds=" + c.bounds + " enemyBounds=" + solid.bounds);
            Note("CONTROLLED COMPONENT FIXTURE: manually step the existing dash at 20ms with real production actors; AI disabled, actor position advanced once; not normal gameplay acceptance");
            float before = Player.CurrentHp;
            Invoke(melee, "BeginDash"); Invoke(melee, "UpdateDashing", .02f);
            CheckResult(Player.CurrentHp == before, "first endpoint outside unchanged .55 radius does not hit");
            Call("Capture", "sweep-start"); yield return .15f;
            var nextPosition = origin + new Vector2(halfStep, -.52f);
            actor.GetComponent<Rigidbody2D>().position = nextPosition; actor.transform.position = nextPosition; Physics2D.SyncTransforms();
            float endpointDistance = Vector2.Distance(actor.transform.position, Player.transform.position);
            Invoke(melee, "UpdateDashing", .02f);
            CheckResult(endpointDistance > .55f && Player.CurrentHp == before - 5, "swept real-actor crossing damages once although both sampled endpoints are outside");
            Note("endpointDistance=" + endpointDistance + " hp=" + Player.CurrentHp + "; old point-only test would miss both endpoints");
            Call("Capture", "sweep-crossing-hit"); yield return .4f;
            Invoke(melee, "UpdateDashing", .02f); CheckResult(Player.CurrentHp == before - 5, "same dash cannot damage twice after ordinary invulnerability expires");
            PoolManager.Instance.Release(actor.gameObject); actor = null; End();
            SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
            samples.Dispose(); samples = null; Note("Swept contact fixture complete"); yield break;
        }
        if (SessionState.GetString("DefenseOverseerQA.Group", "").StartsWith("Lifecycle"))
        {
            foreach (var d in LifecycleChecks()) yield return d;
            SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
            CheckResult(!Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Any(), "scene teardown clears active projectiles");
            CheckResult(!Object.FindObjectsByType<PooledMuzzleFlash>(FindObjectsSortMode.None).Any(f => f.IsPlaying), "scene teardown clears firing flashes");
            CheckResult(!Object.FindObjectsByType<EnemyThrusterVFX2D>(FindObjectsSortMode.None).Any(), "scene teardown clears enemy thruster owners");
            CheckResult(!Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Any(l => l.enabled && (l.name == "DashPathWarning" || l.name == "ChargeAimLine")), "scene teardown clears charge warnings");
            Call("Capture", "lifecycle-settlement"); yield return .3f; samples.Dispose(); samples = null;
            Note("Lifecycle sequence complete"); yield break;
        }
        foreach (var d in StartRun(84101, true)) yield return d;
        Begin("melee-stationary"); Spawn(true, Vector2.left * 4);
        foreach (var d in Observe(3.5f)) yield return d;
        End();
        foreach (var d in StartRun(84102, true)) yield return d;
        Begin("melee-committed-dodge"); Spawn(true, Vector2.left * 4); dodge = true;
        foreach (var d in Observe(3)) yield return d;
        End();
        foreach (var d in StartRun(84103, true)) yield return d;
        Begin("melee-corner"); Spawn(true, Vector2.left * 4);
        var wall = new GameObject("QA WorldSolid corner", typeof(BoxCollider2D), typeof(SpriteRenderer));
        wall.layer = LayerMask.NameToLayer("WorldSolid"); wall.transform.position = origin + new Vector2(-1, 1.1f);
        wall.GetComponent<BoxCollider2D>().size = new Vector2(.4f, 2);
        var sprite = actor.GetComponent<SpriteRenderer>().sprite;
        wall.GetComponent<SpriteRenderer>().sprite = sprite; wall.GetComponent<SpriteRenderer>().color = Color.gray;
        Note("CONTROLLED CORNER: solid WorldSolid box x=-1+/-0.2 y=0.1..2.1 relative to player; center ray clear, actor radius intersects");
        foreach (var d in Observe(3)) yield return d;
        End(); Object.Destroy(wall);
        foreach (var d in StartRun(84104, true)) yield return d;
        Begin("ranged-tracking-and-reposition"); Spawn(false, Vector2.left * 4); dodge = true;
        foreach (var d in Observe(8)) yield return d;
        CheckResult(emissions > 0, "ordinary ranged completes charge and emits"); End();
        foreach (var d in StartRun(84105, true)) yield return d;
        Begin("ranged-death-before-release"); Spawn(false, Vector2.left * 4, true);
        var attack = actor.GetComponent<EnemyAttackController>();
        foreach (var d in Until(() => attack.IsCharging, 3)) yield return d;
        float attackBegan = Time.time;
        foreach (var d in Until(() => Time.time - attackBegan >= 1.36f, 2)) yield return d;
        Note("INTERRUPTION FIXTURE: authoritative lethal enemy damage at charge age=" + (Time.time - attackBegan));
        var old = actor; var health = actor.GetComponent<EnemyHealth>(); health.TakeDamage(health.CurrentHp);
        foreach (var d in Observe(.5f)) yield return d;
        CheckResult(emissions == 0, "dead ranged actor emits no projectile during delayed release");
        CheckResult(!old.gameObject.activeSelf, "normal death releases pooled actor");
        Spawn(false, Vector2.left * 4, true);
        CheckResult(actor == old, "PoolManager reused same instance");
        CheckResult(!actor.GetComponent<EnemyHealth>().IsDead, "reused health restored");
        foreach (var d in Observe(2)) yield return d;
        CheckResult(emissions == 1, "one emission after reused charge");
        PoolManager.Instance.Release(actor.gameObject); CheckResult(!attack.IsCharging && !attack.IsAttacking, "release clears attack flags"); End();
        foreach (bool melee in new[] { true, false })
        {
            foreach (var d in StartRun(melee ? 84106 : 84107, false)) yield return d;
            Begin(melee ? "generated-mixed-melee" : "generated-mixed-ranged");
            actor = Object.FindObjectsByType<EnemyBaseAI>(FindObjectsSortMode.None).FirstOrDefault(a => (EnemyDefinition)Get(a, "enemyDefinition") == Definition(melee));
            if (actor == null) { Note("UNCOVERED generated target absent"); End(); continue; }
            Call("SetupMove", actor.transform.position + Vector3.down * 4);
            Note("GENERATED COMBAT: precombat relocation only; all generated AI/world active; state-aware WASD/fire/Dash; no victory guarantee");
            orbit = true; foreach (var d in Observe(20)) yield return d;
            Note("OUTCOME hp=" + Player.CurrentHp + " targetDead=" + (actor == null || actor.GetComponent<EnemyHealth>().IsDead)); End();
            if (Player.IsDead) foreach (var d in ContinueDeath()) yield return d;
        }
        foreach (var d in StartRun(84108, true)) yield return d;
        Begin("normal-player-death"); Spawn(false, Vector2.left * 3);
        foreach (var d in Observe(25)) yield return d;
        CheckResult(Player.IsDead, "normal enemy projectiles kill stationary player without health writes"); End();
        if (Player.IsDead) foreach (var d in ContinueDeath()) yield return d;
        SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
        Call("Capture", "final-settlement"); yield return .3f;
        CheckResult(!Object.FindObjectsByType<EnemyMeleeChargeController2D>(FindObjectsSortMode.None).Any(), "no active melee after scene teardown");
        CheckResult(!Object.FindObjectsByType<EnemyAttackController>(FindObjectsSortMode.None).Any(), "no active ranged after scene teardown");
        samples.Dispose(); samples = null; Note("QA sequence complete; errors checked by shared harness through ExitPlaymode");
    }
    static IEnumerable<float> ContinueDeath()
    {
        yield return 2;
        var result = Object.FindFirstObjectByType<RunResultPanelUI>(FindObjectsInactive.Include);
        var button = (Button)Get(result, "continueButton");
        foreach (var d in Steps("ClickUi", button)) yield return d;
        foreach (var d in Steps("Scene", "Settlement")) yield return d;
        Note("NORMAL DEATH result Continue reached Settlement");
    }
    static IEnumerable<float> LifecycleChecks()
    {
        foreach (bool isMelee in new[] { true, false })
        {
            foreach (var d in StartRun(isMelee ? 84109 : 84110, true)) yield return d;
            foreach (var c in Player.GetComponentsInChildren<Collider2D>())
                Note("PLAYER COLLIDER " + c.GetType().Name + " layer=" + LayerMask.LayerToName(c.gameObject.layer) + " bounds=" + c.bounds + " trigger=" + c.isTrigger);
            Begin((isMelee ? "melee" : "ranged") + "-approach-range"); Spawn(isMelee, Vector2.left * 8.5f);
            foreach (var d in Observe(.8f)) yield return d;
            CheckResult(Vector2.Distance(actor.transform.position, Player.transform.position) < 8.5f, "approach closes distance at production speed");
            PoolManager.Instance.Release(actor.gameObject); actor = null; End(); yield return .2f;
            Begin(isMelee ? "melee-minimum-range" : "ranged-early-tracking");
            Spawn(isMelee, Vector2.left * (isMelee ? .8f : 4));
            if (!isMelee) Keys(Key.W);
            foreach (var d in Observe(isMelee ? .6f : .5f)) yield return d;
            StopInput(); foreach (var d in Observe(.3f)) yield return d;
            PoolManager.Instance.Release(actor.gameObject); actor = null; End(); yield return .2f;
            foreach (string phase in isMelee ? new[] { "Charging", "Dashing", "Recovering" } : new[] { "Charging", "Locked", "Reposition" })
            {
                Begin((isMelee ? "melee-" : "ranged-") + phase + "-disable-reuse");
                Call("SetupMove", (Vector3)origin); Spawn(isMelee, Vector2.left * 4, true);
                var instance = actor; var melee = actor.GetComponent<EnemyMeleeChargeController2D>(); var ranged = actor.GetComponent<EnemyAttackController>();
                foreach (var d in Until(() => isMelee ? Get(melee, "state").ToString() == phase : phase == "Charging" ? ranged.IsCharging : phase == "Locked" ? ranged.IsCommittedCharge : emissions > 0, 4)) yield return d;
                CheckResult(isMelee ? Get(melee, "state").ToString() == phase : phase == "Charging" ? ranged.IsCharging : phase == "Locked" ? ranged.IsCommittedCharge : emissions > 0, "reached interruption phase " + phase);
                int before = emissions;
                Note("INTERRUPTION FIXTURE: disable only AI component in " + phase); actor.enabled = false;
                CheckResult((melee == null || !melee.IsBusy) && !ranged.IsAttacking && !ranged.IsCharging, "AI disable cancels owned attacks");
                var warning = (LineRenderer)Get(ranged, "aimLineRenderer");
                CheckResult(warning == null || !warning.enabled, "AI disable hides ranged warning");
                if (melee != null) CheckResult(!((LineRenderer)Get(melee, "pathRenderer")).enabled && !((SpriteRenderer)Get(melee, "chargePulseRenderer")).enabled, "AI disable hides melee path and pulse");
                foreach (var d in Observe(.4f)) yield return d;
                CheckResult(emissions == before, "no stale emission after AI disable");
                CheckResult(actor.GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude < .001f, "AI disable stops body");
                PoolManager.Instance.Release(actor.gameObject); actor.enabled = true;
                Spawn(isMelee, Vector2.left * 4, true); CheckResult(actor == instance, "same pooled instance reused after " + phase);
                foreach (var d in Observe(.2f)) yield return d;
                CheckResult(isMelee ? actor.GetComponent<EnemyMeleeChargeController2D>().IsCharging : actor.GetComponent<EnemyAttackController>().IsCharging, "reused instance starts fresh charge");
                PoolManager.Instance.Release(actor.gameObject); actor = null; End(); yield return .2f;
            }
            Begin((isMelee ? "melee" : "ranged") + "-target-loss");
            Call("SetupMove", (Vector3)origin); Spawn(isMelee, Vector2.left * 4, true); yield return .2f;
            EnemyRosterRenderProbe.Set(actor, "playerTag", ""); actor.SetTarget(null); yield return .1f;
            CheckResult(isMelee ? !actor.GetComponent<EnemyMeleeChargeController2D>().IsBusy : !actor.GetComponent<EnemyAttackController>().IsCharging, "target loss clears warning through AI owner");
            PoolManager.Instance.Release(actor.gameObject); actor = null; End();
            if (!isMelee)
            {
                foreach (bool committed in new[] { false, true })
                {
                    Begin(committed ? "ranged-obstacle-after-lock" : "ranged-obstacle-before-lock");
                    Call("SetupMove", (Vector3)origin); Spawn(false, Vector2.left * 4, true);
                    var attack = actor.GetComponent<EnemyAttackController>();
                    foreach (var d in Until(() => committed ? attack.IsCommittedCharge : attack.IsCharging, 3)) yield return d;
                    var wall = new GameObject("QA visible WorldSolid wall", typeof(BoxCollider2D), typeof(SpriteRenderer));
                    wall.layer = LayerMask.NameToLayer("WorldSolid"); wall.transform.position = origin + Vector2.left * 2;
                    wall.transform.localScale = new Vector3(.4f, 3, 1);
                    wall.GetComponent<SpriteRenderer>().sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 2, 2), Vector2.one * .5f, 2);
                    wall.GetComponent<SpriteRenderer>().color = Color.gray;
                    Note("OBSTACLE INTERRUPTION FIXTURE: insert solid collision after " + (committed ? "commitment" : "charge start") + "; production projectile/vision owners remain active");
                    float hp = Player.CurrentHp; foreach (var d in Observe(1)) yield return d;
                    CheckResult(emissions == (committed ? 1 : 0), "obstacle preserves early cancel / committed emission policy");
                    CheckResult(Player.CurrentHp == hp, "solid wall blocks actual projectile");
                    Call("Capture", label + "-wall"); yield return .1f;
                    Object.Destroy(wall); PoolManager.Instance.Release(actor.gameObject); actor = null; End(); yield return .2f;
                }
            }
        }
    }
}
