using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

// Firing-only adapter for the existing isolated-save and native real-time recorder.
public static partial class PlayerMuzzleOrientationQaProbe
{
    const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly Type Harness = typeof(DefenseOverseerQaProbe);
    static object Q(string n) => Harness.GetField(n, Static).GetValue(null);
    static void Set(string n, object v) => Harness.GetField(n, Static).SetValue(null, v);
    static object Call(string n, params object[] v) => Harness.GetMethod(n, Static).Invoke(null, v);
    static IEnumerable<float> Steps(string n, params object[] v) => (IEnumerable<float>)Call(n, v);
    static object Get(object o, string n) => Call("Get", o, n);
    static string Dir => (string)Harness.GetProperty("Dir", Static).GetValue(null);
    static PlayerHealth Player => (PlayerHealth)Q("player");
    static void Note(string s) => Call("Note", s);
    static void Require(bool ok, string s) { if (!ok) throw new Exception(s); }
    static string label = "setup";
    static int shots, reused, heldSamples, movedAimSamples;
    static bool rapid;
    static Vector2 aimDirection = Vector2.right;
    static float aimDistance = 3f;
    static int sampledFrame = -1;
    static readonly HashSet<int> leases = new HashSet<int>();
    static readonly Dictionary<PooledMuzzleFlash, Quaternion> rotations = new Dictionary<PooledMuzzleFlash, Quaternion>();
    static readonly List<string> rows = new List<string> { "scene,weapon,stage,shot,time,instance,reused,aimX,aimY,flashX,flashY,signedError,lifetime,bulletDirections" };
    static readonly HashSet<string> captures = new HashSet<string>();
    static void StopInput() { Set("desiredFire", false); Set("desiredDash", false); Call("Keys", (object)new Key[0]); }
    public static string State() => label;
    public static void DriveCombat() { }
    public static void SampleCombat()
    {
        if (InputSystem.devices.OfType<Keyboard>().Any(k => k != (Keyboard)Q("qaKeyboard") && k.escapeKey.isPressed))
        { InputSystem.onBeforeUpdate -= RefreshAim; StopInput(); Note("USER ESCAPE: cancelled; no automatic retry"); throw new OperationCanceledException("User Escape"); }
        if (sampledFrame == Time.frameCount) return;
        sampledFrame = Time.frameCount;
        foreach (var pair in rotations.ToArray())
        {
            if (pair.Key == null || !pair.Key.IsPlaying) { rotations.Remove(pair.Key); continue; }
            Require(Quaternion.Angle(pair.Value, pair.Key.transform.rotation) < .01f, "Flash rotated after the shot");
            heldSamples++;
            if (Player != null && Vector2.Angle(Player.GetComponent<PlayerController2D>().AimDirection, pair.Value * Vector3.up) > 30) movedAimSamples++;
        }
    }
    public static void Run()
    {
        string group = "Before"; var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-muzzleQaGroup") group = args[i + 1];
        DefenseOverseerQaProbe.RunScenario(typeof(PlayerMuzzleOrientationQaProbe), "Logs/PlayerMuzzleOrientationQA/", group);
    }
    public static void RunAttachments() => DefenseOverseerQaProbe.RunScenario(typeof(PlayerMuzzleOrientationQaProbe), "Logs/SpacecraftAttachmentQA/", "Native");
    public static void RunAttachmentCleanup() => DefenseOverseerQaProbe.RunScenario(typeof(PlayerMuzzleOrientationQaProbe), "Logs/SpacecraftAttachmentQA/", "Cleanup");

    // Pack 50 shares these untrimmed body-space ports in both styles and all player hulls.
    static readonly Vector3 CenterPort = new Vector3(0, .4336f, 0);
    static readonly Vector3 LeftPort = new Vector3(-.2864f, .2592f, 0);
    static readonly Vector3 RightPort = new Vector3(.2896f, .264f, 0);
    static Vector3 ExhaustPort(Transform point) => point.name == "Exhaust_Left"
        ? new Vector3(-.196f, -.3664f, 0) : new Vector3(.1848f, -.372f, 0);
    public static void CorrectAttachmentBindings()
    {
        ApprovedVisualIntegration.Guard();
        var report = new List<string>();
        foreach (string name in new[] { "Tutorial", "Expedition", "Settlement" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/" + name + ".unity");
            var owner = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerWeaponController>(true)).Single();
            var body = owner.GetComponent<PlayerShipVisualController>().TargetSpriteRenderer.transform;
            Transform Port(string portName, Vector3 local)
            {
                var point = body.Find(portName);
                if (point == null) { point = new GameObject(portName).transform; point.SetParent(body, false); }
                point.localPosition = local;
                return point;
            }
            var center = Port("MuzzleVisual_Center", CenterPort);
            var left = Port("MuzzleVisual_Left", LeftPort);
            var right = Port("MuzzleVisual_Right", RightPort);
            foreach (var weapon in owner.GetComponentsInChildren<PlayerWeaponBase>(true))
            {
                PlayerReadabilityAuthoring.Set(weapon, "muzzleVisualPoint", center);
                if (weapon is MachineGunWeapon)
                {
                    PlayerReadabilityAuthoring.Set(weapon, "leftMuzzleVisualPoint", left);
                    PlayerReadabilityAuthoring.Set(weapon, "rightMuzzleVisualPoint", right);
                }
            }
            var thruster = owner.GetComponent<PlayerThrusterVFX>();
            foreach (var point in (Transform[])Get(thruster, "exhaustPoints"))
            {
                Require(point.name == "Exhaust_Left" || point.name == "Exhaust_Right", "Unrecognized exhaust binding");
                report.Add(name + " " + point.name + " " + point.localPosition.ToString("F6") + " -> body " + ExhaustPort(point).ToString("F6"));
                point.position = body.TransformPoint(ExhaustPort(point));
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        File.WriteAllLines("Logs/SpacecraftAttachmentQA/authoring.txt", report);
    }
    static void Aim(Vector2 d, float distance = 3f)
    {
        aimDirection = d;
        aimDistance = distance;
        fixedShotgunPointer = null;
        Set("desiredAim", (Vector2)Camera.main.WorldToScreenPoint(Player.transform.position + (Vector3)d * aimDistance));
    }
    static void RefreshAim()
    {
        var mouse = (Mouse)Q("qaMouse");
        if (Player == null || !(bool)Q("walking") || mouse == null || !mouse.added || Camera.main == null) return;
        // Reproject before input processing so camera lead/recoil cannot skew the requested axes.
        var position = fixedShotgunPointer ?? (Vector2)Camera.main.WorldToScreenPoint(Player.transform.position + (Vector3)aimDirection * aimDistance);
        InputSystem.QueueDeltaStateEvent(mouse.position, position);
    }
    public static void CorrectBindings()
    {
        ApprovedVisualIntegration.Guard();
        var report = new List<string>();
        foreach (string name in new[] { "Tutorial", "Expedition" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/" + name + ".unity");
            foreach (var weapon in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerWeaponBase>(true)))
            {
                var prefab = PlayerReadabilityAuthoring.Get<GameObject>(weapon, "muzzleEffectPrefab");
                Require(AssetDatabase.GetAssetPath(prefab).StartsWith(PlayerReadabilityAuthoring.Vfx), "Unexpected production muzzle binding");
                report.Add(name + " " + weapon.GetType().Name + " " + Get(weapon, "muzzleEffectRotationOffset") + " -> -90; " + AssetDatabase.GetAssetPath(prefab));
                PlayerReadabilityAuthoring.BindMuzzle(weapon, prefab);
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        File.WriteAllLines("Logs/PlayerMuzzleOrientationQA/correction.txt", report);
    }
    static void Fired(PlayerWeaponBase weapon, float power)
    {
        var aim = Player.GetComponent<PlayerController2D>().AimDirection;
        var prefab = (GameObject)Get(weapon, "muzzleEffectPrefab");
        var flash = Object.FindObjectsByType<PooledMuzzleFlash>(FindObjectsSortMode.None)
            .Where(f => f.IsPlaying && f.name.StartsWith(prefab.name) && (float)Get(f, "elapsed") < .001f).Single();
        int id = flash.GetInstanceID(); bool reuse = !leases.Add(id); if (reuse) reused++;
        shots++; rotations[flash] = flash.transform.rotation;
        Vector2 forward = flash.transform.up;
        float error = Vector2.SignedAngle(aim, forward);
        var bullets = Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None)
            .Where(b => b.SourceRoot == Player.transform && Vector2.Distance(b.transform.position, flash.transform.position) < .6f)
            .Select(b => b.MoveDirection.x.ToString("F4") + ":" + b.MoveDirection.y.ToString("F4"));
        rows.Add(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "," + weapon.GetType().Name + "," + label + "," + shots + "," + Time.time.ToString("F4") + "," + id + "," + reuse + "," + aim.x + "," + aim.y + "," + forward.x + "," + forward.y + "," + error + "," + flash.Lifetime + "," + string.Join(";", bullets));
        File.WriteAllLines(Dir + "shots.csv", rows);
        Require(Mathf.Abs(error - (Dir.Contains("Before") ? 90 : 0)) < .05f, "Unexpected muzzle axis: " + error);
        if (captures.Add(label)) Call("Capture", label);
        if (rapid) Aim(-aim);
    }
    static IEnumerable<float> Fire(WeaponTreeType tree)
    {
        int before = shots;
        Set("desiredFire", true);
        yield return tree == WeaponTreeType.Sniper ? .65f : .08f;
        Set("desiredFire", false);
        yield return tree == WeaponTreeType.MachineGun ? .25f : .95f;
        Require(shots > before, "No input-driven shot: " + label);
    }
    static IEnumerable<float> CheckScene(string scene)
    {
        Call("Ready"); Set("walking", true); StopInput(); InputSystem.onBeforeUpdate += RefreshAim;
        var wc = Player.GetComponent<PlayerWeaponController>();
        Note("SCENE " + scene + " player=" + Player.transform.position + " HP=" + Player.CurrentHp + " production weapon bindings; no equipment grant, damage or invulnerability");
        foreach (var tree in new[] { WeaponTreeType.MachineGun, WeaponTreeType.Shotgun, WeaponTreeType.Sniper })
        {
            Require(wc.EquipWeapon(tree), "Existing scene weapon selection"); yield return .4f;
            var weapon = wc.CurrentWeapon; weapon.Fired += Fired;
            int start = shots, oldReuse = reused, oldHeld = heldSamples, oldMoved = movedAimSamples;
            label = scene + "-" + tree; Call("BeginRecording", label);
            Note(label + " prefab=" + AssetDatabase.GetAssetPath((Object)Get(weapon, "muzzleEffectPrefab")) + " offset=" + Get(weapon, "muzzleEffectRotationOffset"));
            // A steady circuit followed by aim reversals during each flash lease.
            for (int circuit = 0; circuit < 2; circuit++) for (int direction = 0; direction < 8; direction++)
            {
                rapid = circuit == 1;
                label = scene + "-" + tree + "-" + (rapid ? "rapid-" : "axis-") + (direction * 45);
                float a = direction * Mathf.PI / 4;
                Aim(new Vector2(Mathf.Cos(a), Mathf.Sin(a))); yield return .15f;
                foreach (var d in Fire(tree)) yield return d;
                Require(!Player.IsDead, "Player survived firing fixture");
            }
            if (tree == WeaponTreeType.MachineGun)
            {
                rapid = false; label = scene + "-MachineGun-continuous-turns";
                Set("desiredFire", true);
                for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 4; Aim(new Vector2(Mathf.Cos(a), Mathf.Sin(a))); yield return .12f; }
            }
            rapid = false; StopInput(); yield return .3f;
            Require(reused > oldReuse, "No pooled reuse observed");
            Require(heldSamples > oldHeld && movedAimSamples > oldMoved, "Missing live shot-direction retention samples");
            Require(!Object.FindObjectsByType<PooledMuzzleFlash>(FindObjectsSortMode.None).Any(f => f.IsPlaying && f.name.StartsWith(tree.ToString())), "Muzzle did not expire");
            Note("PASS " + scene + " " + tree + " shots=" + (shots - start) + " reused=" + (reused - oldReuse) + " heldSamples=" + (heldSamples - oldHeld) + " changedAimSamples=" + (movedAimSamples - oldMoved));
            weapon.Fired -= Fired; Call("EndRecording");
        }
        InputSystem.onBeforeUpdate -= RefreshAim; Set("walking", false); StopInput();
    }
    public static IEnumerable<float> Check()
    {
        foreach (var d in Steps("Until", (Func<bool>)(() => PermanentProgress.Instance != null && SceneFlowManager.Instance != null), "Boot owners", 80f)) yield return d;
        if (Dir.Contains("ShotgunAimQA")) { foreach (var d in CheckShotgunAim()) yield return d; yield break; }
        if (Dir.Contains("SpacecraftAttachmentQA")) { foreach (var d in CheckAttachments()) yield return d; yield break; }
        Call("InstallInputLoop");
        Note("PRESENTATION FIXTURE: disposable copy of existing fresh-save.json (seeded unlocks/history, empty equipment/trait loadout), direct scene access, Tutorial Dash checkpoint, existing weapon selection via EquipWeapon, state-aware virtual fire/aim. No combat acceptance. timeScale=1, no equipment injection, no health assistance or trajectory overrides.");
        SceneFlowManager.Instance.LoadTutorial(); foreach (var d in Steps("Scene", "Tutorial")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        Object.FindFirstObjectByType<TutorialFlowController>().SetStep(TutorialStep.Dash);
        foreach (var d in Steps("Dialogue")) yield return d;
        foreach (var d in CheckScene("Tutorial")) yield return d;
        PermanentProgress.Instance.TryMarkTutorialCompleted();
        RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);
        foreach (var d in Steps("Scene", "Expedition")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        foreach (var d in CheckScene("Expedition")) yield return d;
        SceneFlowManager.Instance.LoadSettlement(); foreach (var d in Steps("Scene", "Settlement")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        Require(!Object.FindObjectsByType<PooledMuzzleFlash>(FindObjectsSortMode.None).Any(f => f.IsPlaying), "Flash leaked across scene exit");
        Call("Capture", "Settlement-cleanup"); yield return .2f;
        Note("PASS all three weapons / eight directions / rapid changes / reuse / lifetime / scene cleanup");
    }

    static void AttachmentFired(PlayerWeaponBase weapon, float power)
    {
        Fired(weapon, power);
        var body = Player.GetComponent<PlayerShipVisualController>().TargetSpriteRenderer.transform;
        Vector3 port = CenterPort;
        if (weapon is MachineGunWeapon mg) port = mg.LastShotSide == MachineGunShotSide.Left ? LeftPort : RightPort;
        var prefab = (GameObject)Get(weapon, "muzzleEffectPrefab");
        var flash = rotations.Keys.Single(f => f != null && f.name.StartsWith(prefab.name) && (float)Get(f, "elapsed") < .001f);
        Require(Vector3.Distance(flash.transform.position, body.TransformPoint(port)) < .0001f, "Flash at current visible hull port");
        Require(((Transform)Get(flash, "anchor")).parent == body, "Flash follows visual recoil hierarchy");
    }
    static IEnumerable<float> CheckAttachments()
    {
        Call("InstallInputLoop"); InputSystem.onBeforeUpdate += RefreshAim;
        bool cleanupOnly = Dir.Contains("Cleanup");
        Note("ASSISTED ATTACHMENT FIXTURE: disposable reset save, direct Tutorial/Expedition entry, Tutorial Dash checkpoint, saved canonical ship/weapon selection, existing EquipWeapon, virtual movement/aim/fire/dash and explicit Curse grant. No projectile origin, collision, damage, invulnerability or balance overrides; no campaign/feel acceptance.");
        var curse = AssetDatabase.LoadAssetAtPath<TraitDefinition>("Assets/02_Scripts/Config/TraitDefinition/Story/45_pixel_curse.asset");
        foreach (string scene in cleanupOnly ? new[] { "Tutorial" } : new[] { "Tutorial", "Expedition" })
        foreach (var tree in cleanupOnly ? new[] { WeaponTreeType.MachineGun } : new[] { WeaponTreeType.MachineGun, WeaponTreeType.Shotgun, WeaponTreeType.Sniper })
        {
            StopInput(); Set("walking", false);
            SceneFlowManager.Instance.LoadBoot(); foreach (var d in Steps("Scene", "Boot")) yield return d;
            Require(GameBootstrap.Instance.TryResetProgress(), "isolated progress reset");
            string shipId = tree == WeaponTreeType.MachineGun ? "muchingun_ship" : tree == WeaponTreeType.Shotgun ? "shotgun_ship" : "sniper_ship";
            PermanentProgress.Instance.SetLastSelectedWeaponTree(tree); PermanentProgress.Instance.SetSelectedShipId(shipId);
            if (scene == "Tutorial") SceneFlowManager.Instance.LoadTutorial();
            else { RunManager.Instance.StartNewRun(tree, shipId); SceneFlowManager.Instance.LoadExpedition(); }
            foreach (var d in Steps("Scene", scene)) yield return d;
            foreach (var d in Steps("Dialogue")) yield return d;
            if (scene == "Tutorial")
            {
                Object.FindFirstObjectByType<TutorialFlowController>().SetStep(TutorialStep.Dash);
                foreach (var d in Steps("Dialogue")) yield return d;
            }
            Call("Ready"); Set("walking", true);
            var wc = Player.GetComponent<PlayerWeaponController>(); Require(wc.EquipWeapon(tree), "existing weapon selection");
            var weapon = wc.CurrentWeapon; weapon.Fired += AttachmentFired;
            var body = Player.GetComponent<PlayerShipVisualController>().TargetSpriteRenderer.transform;
            var thruster = Player.GetComponent<PlayerThrusterVFX>();
            foreach (var point in (Transform[])Get(thruster, "exhaustPoints"))
                Require(Vector3.Distance(body.InverseTransformPoint(point.position), ExhaustPort(point)) < .0001f, "Exhaust nozzle " + point.name);
            int start = shots;
            foreach (bool cursed in cleanupOnly ? new[] { false } : new[] { false, true })
            {
                if (cursed) Require(PermanentProgress.Instance.TryAcquirePersistentStoryTrait(curse), "fixture Curse grant");
                string prefix = scene + "-" + tree + (cursed ? "-pixel" : "-smooth");
                label = prefix; Call("BeginRecording", prefix);
                for (int direction = 0; direction < (cleanupOnly ? 1 : 8); direction++)
                {
                    label = prefix + "-" + direction * 45;
                    float a = direction * Mathf.PI / 4; Aim(new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
                    // Opposing short strokes exercise moving/recoiling hulls without changing gameplay transforms.
                    Call("Keys", (object)(direction % 2 == 0 ? new[] { Key.W } : new[] { Key.S }));
                    Set("desiredDash", direction == 1); yield return .16f; Set("desiredDash", false);
                    foreach (var d in Fire(tree)) yield return d;
                    Require(!Player.IsDead, "alive during attachment fixture");
                }
                StopInput(); yield return .3f; Call("EndRecording");
                Note("PASS " + prefix + (cleanupOnly ? " cleanup smoke" : " eight directions") + ", muzzle port, recoil anchor, movement, exhaust body registration");
            }
            Require(shots > start, "firing observed"); weapon.Fired -= AttachmentFired;
        }
        StopInput(); Set("walking", false); InputSystem.onBeforeUpdate -= RefreshAim;
        RunManager.Instance.AbandonActiveRunWithoutRewards(); SceneFlowManager.Instance.LoadSettlement();
        foreach (var d in Steps("Scene", "Settlement")) yield return d;
        foreach (var d in Steps("Dialogue")) yield return d;
        // Settlement's defense rig is authored under an inactive RouteCoreDeck, not a walkable player.
        label = "Settlement-cleanup"; Call("BeginRecording", label);
        yield return .5f; Call("Capture", label); yield return .5f; Call("EndRecording");
        Require(!Object.FindObjectsByType<PooledMuzzleFlash>(FindObjectsSortMode.None).Any(f => f.IsPlaying), "No flash after scene exit");
        Note("COMPLETE attachment fixture; shots=" + shots + " pooled reuse=" + reused + "; normal Settlement cleanup before Editor stop");
    }
}
