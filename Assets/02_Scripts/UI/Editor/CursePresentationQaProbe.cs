using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PixelCrushers.DialogueSystem;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Uses the established isolated save / raw recorder and the existing Tutorial input driver.
public static partial class CursePresentationQaProbe
{
    const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly Type Harness = typeof(DefenseOverseerQaProbe);
    static object Q(string n) => Harness.GetField(n, Static).GetValue(null);
    static void Set(string n, object v) => Harness.GetField(n, Static).SetValue(null, v);
    static object H(string n, params object[] v) => Harness.GetMethod(n, Static).Invoke(null, v);
    static IEnumerable<float> Steps(string n, params object[] v) => (IEnumerable<float>)H(n, v);
    static object Get(object o, string n) => H("Get", o, n);
    static object Call(object o, string n, params object[] v) => EnemyRosterRenderProbe.Call(o, n, v);
    static string Dir => (string)Harness.GetProperty("Dir", Static).GetValue(null);
    static PlayerHealth player => (PlayerHealth)Q("player");
    static Camera camera => Camera.main;
    static Keyboard qaKeyboard => (Keyboard)Q("qaKeyboard");
    static bool walking { set => Set("walking", value); }
    static bool desiredFire { set => Set("desiredFire", value); }
    static bool desiredDash { set => Set("desiredDash", value); }
    static Vector2 desiredAim { set => Set("desiredAim", value); }
    static bool desiredScan;
    static bool NativeCapture => true;
    static string label = "Boot";
    static void Note(string s) => H("Note", s);
    static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); Note("PASS " + message); }
    static void Keys(params Key[] keys) => H("Keys", (object)keys);
    static void SetMove(Vector2 direction) => H("SetMove", direction);
    static IEnumerable<float> Until(Func<bool> check, string label, float seconds = 80) => Steps("Until", check, label, seconds);
    static IEnumerable<float> Scene(string name) => Steps("Scene", name);
    static IEnumerable<float> Dialogue() => Steps("Dialogue");
    static void StopInput() { Keys(); desiredFire = desiredDash = desiredScan = false; walking = false; }
    public static string State() => label;
    public static void DriveCombat() { }
    public static void SampleCombat()
    {
        if (InputSystem.devices.OfType<Keyboard>().Any(k => k != qaKeyboard && k.escapeKey.isPressed))
        { StopInput(); InputSystem.onBeforeUpdate -= FeedScan; Note("USER ESCAPE: stopped; no automatic retry"); throw new OperationCanceledException("User Escape"); }
        if (Dir.Contains("PreCurseCombatIntegrationQA")) AuditCombatFrames();
        if (Dir.Contains("PairedSpacecraftIntegrationQA") && CursePresentation.TryGetState(out _))
        {
            var visual = Object.FindFirstObjectByType<PlayerVisualStateController>();
            if (visual != null && visual.isActiveAndEnabled)
            {
                var body = (SpriteRenderer)Get(visual, "baseSpriteRenderer");
                if (body != null && body.gameObject.activeInHierarchy && body.sprite != CursePresentation.ResolveBody(visual.CanonicalBodySprite))
                    throw new InvalidOperationException("Observed a stale craft body during scene entry or state change.");
            }
        }
    }
    static void FeedScan()
    {
        var mouse = (Mouse)Q("qaMouse");
        if (mouse != null && mouse.added) InputSystem.QueueStateEvent(mouse,
            new UnityEngine.InputSystem.LowLevel.MouseState { position = (Vector2)Q("desiredAim") }
                .WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, (bool)Q("desiredFire"))
                .WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right, (bool)Q("desiredDash"))
                .WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Back, desiredScan));
    }
    public static void Run() => DefenseOverseerQaProbe.RunScenario(typeof(CursePresentationQaProbe), "Logs/CursePresentationIntegrationQA/", "Native");
    static void Capture(string name)
    {
        Canvas.ForceUpdateCanvases();
        bool known = CursePresentation.TryGetState(out bool cursed);
        var expected = cursed ? CursePresentation.Palette.pixelFont : CursePresentation.Palette.ordinaryFont;
        var lines = new List<string> { "Known=" + known + " cursed=" + cursed + " Screen=" + Screen.width + "x" + Screen.height + " display=" + Screen.currentResolution };
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            lines.Add("Camera " + c.name + " target=" + c.targetTexture + " pixelRect=" + c.pixelRect + " rect=" + c.rect + " dynamic=" + c.allowDynamicResolution + " ortho=" + c.orthographicSize);
        var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        lines.Add("URP renderScale=" + (pipeline != null ? pipeline.renderScale.ToString() : "none"));
        foreach (var binding in Object.FindObjectsByType<CurseSpritePresentation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var renderer = (SpriteRenderer)Get(binding, "spriteRenderer"); var image = (Image)Get(binding, "image");
            Sprite current = renderer != null ? renderer.sprite : image != null ? image.sprite : null;
            if (binding.isActiveAndEnabled && known) Require(current == (Sprite)Get(binding, cursed ? "pixelSprite" : "smoothSprite"), "live paired binding " + binding.name);
            lines.Add("Pair " + binding.name + " active=" + binding.isActiveAndEnabled + " sprite=" + AssetDatabase.GetAssetPath(current) + " filter=" + (current != null ? current.texture.filterMode.ToString() : "null") + " material=" + (renderer != null ? renderer.sharedMaterial.name : image != null ? image.material.name : "none"));
        }
        var playerVisual = Object.FindFirstObjectByType<PlayerVisualStateController>();
        if (playerVisual != null)
        {
            var ship = (PlayerShipVisualController)Get(playerVisual, "shipVisualController");
            var body = (SpriteRenderer)Get(playerVisual, "baseSpriteRenderer");
            Sprite original = playerVisual.CurrentWeaponTree == WeaponTreeType.MachineGun ? (Sprite)Get(playerVisual, "normalMachineGunSprite") : ship.GetSprite(playerVisual.CurrentWeaponTree);
            Require(body.sprite == CursePresentation.ResolveBody(original), "final player appearance follows resolved ship and weapon");
            lines.Add("Player ship=" + ship.CurrentShipDefinition.ShipId + " weapon=" + playerVisual.CurrentWeaponTree + " sprite=" + AssetDatabase.GetAssetPath(body.sprite) + " filter=" + body.sprite.texture.filterMode + " material=" + body.sharedMaterial.name);
        }
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            lines.Add("Canvas " + canvas.name + " mode=" + canvas.renderMode + " scale=" + canvas.scaleFactor + " rect=" + canvas.pixelRect);
        foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            text.ForceMeshUpdate();
            Require(!known || text.font == expected, "synchronized font " + text.name);
            lines.Add("Text " + text.name + " font=" + text.font.name + " size=" + text.fontSize + " overflow=" + text.isTextOverflowing + " rect=" + text.rectTransform.rect + " text=" + text.text.Replace('\n', '|'));
        }
        File.WriteAllLines(Dir + name + "-render-state.txt", lines); H("Capture", name);
    }
    static Key ActionKey(string action)
    {
        var a = player.GetComponent<PlayerController2D>().InputActions.FindAction("Player/" + action);
        foreach (var b in a.bindings)
        {
            if (!b.effectivePath.StartsWith("<Keyboard>/")) continue;
            if (qaKeyboard[b.effectivePath.Substring(11)] is UnityEngine.InputSystem.Controls.KeyControl key) return key.keyCode;
        }
        throw new Exception("No keyboard binding for " + action);
    }
    static IEnumerable<float> Tap(string action, float duration = .15f)
    { walking = true; Keys(ActionKey(action)); yield return duration; Keys(); yield return .2f; }
    static Transform Target(object value) => value is GameObject g ? g.transform : value is Component c ? c.transform : null;
    static void Steer(Vector2 destination, float stopDistance = .5f)
    {
        walking = true; Vector2 delta = destination - (Vector2)player.transform.position;
        desiredAim = camera.WorldToScreenPoint(destination);
        if (delta.magnitude > stopDistance) SetMove(delta.normalized); else Keys();
    }
    static void ShootAt(Transform target, float range = 3f)
    { if (target == null) { desiredFire = false; return; } Steer(target.position, range); desiredFire = true; }
    public static IEnumerable<float> Check()
    {
        foreach (var d in Until(() => GameBootstrap.Instance != null && GameBootstrap.Instance.IsProgressLoaded, "Boot loaded")) yield return d;
        if (Dir.Contains("PreCurseCombatIntegrationQA")) { foreach (var d in CombatPresentation()) yield return d; yield break; }
        if (Dir.Contains("CraftFixtures")) { foreach (var d in SpacecraftFixtures()) yield return d; yield break; }
        if (Dir.Contains("SavedPairs")) { foreach (var d in SpacecraftSaved()) yield return d; yield break; }
        if (Dir.Contains("Crafts")) { foreach (var d in Crafts()) yield return d; yield break; }
        if (Dir.Contains("Fixtures")) { foreach (var d in Fixtures()) yield return d; yield break; }
        H("InstallInputLoop"); InputSystem.onBeforeUpdate += FeedScan;
        Note("Normal Tutorial input driver: isolated seeded Boot save followed by actual New Game reset. MG default loadout. No combat relocation, equipment injection, forced damage, grant, victory or attack disabling. Existing Tutorial safety floor retained. Menus use real pointer input; dialogue auto-continues. State-aware navigation copied from existing PlayAcceptanceProbe.");
        H("BeginRecording", "boot-uncursed"); yield return 2; Capture("00-boot-uncursed"); yield return .2f; H("EndRecording");
        var menu = Object.FindFirstObjectByType<BootMainMenuView>();
        foreach (var d in Steps("ClickUi", menu.NewGameButton)) yield return d;
        if (menu != null && menu.NewGameConfirmationRoot.activeSelf)
            foreach (var d in Steps("ClickUi", menu.ConfirmNewGameButton)) yield return d;
        foreach (var d in Scene("Tutorial")) yield return d; H("Ready");
        var flow = Object.FindFirstObjectByType<TutorialFlowController>();
        // Existing Tutorial input loop is inserted below; no production checkpoint writes.
        foreach (var d in Tutorial(flow)) yield return d;
        StopInput(); InputSystem.onBeforeUpdate -= FeedScan; H("EndRecording");
        Require(PermanentProgress.Instance.HasPersistentStoryTrait(PixelCurseProgressionIds.TraitId), "real persistent Curse acquired");
        foreach (var d in Scene("Settlement")) yield return d; foreach (var d in Dialogue()) yield return d;
        H("BeginRecording", "return-menu-cursed"); SceneFlowManager.Instance.LoadBoot();
        foreach (var d in Scene("Boot")) yield return d; yield return 1; Capture("menu-after-acquisition"); yield return 2; H("EndRecording");
        Require(Object.FindFirstObjectByType<PlayerHealth>() == null, "menu resolves Curse with no player");
        Note("COMPLETE normal-input Tutorial acquisition and menu return; no boss QA.");
    }
    static IEnumerable<float> Tutorial(TutorialFlowController flow)
    {
        int previous = -1; double stepAt = EditorApplication.timeSinceStartup; float tapAt = 0; bool stepAction = false;
        while(SceneManager.GetActiveScene().name=="Tutorial"&&flow!=null)
        {
            int step=(int)flow.CurrentStep;
            if(step!=previous){H("EndRecording"); label=flow.CurrentStep.ToString(); H("BeginRecording", "tutorial-"+step.ToString("00")+"-"+label); StopInput();previous=step;stepAt=EditorApplication.timeSinceStartup;stepAction=false;Note("TUTORIAL step="+flow.CurrentStep+" hp="+player.CurrentHp+" floor="+player.MinimumHealthFloor);yield return .25f;Capture("tutorial-"+step.ToString("00")+"-"+flow.CurrentStep);}
            if(DialogueManager.isConversationActive){StopInput();foreach(var d in Dialogue())yield return d;yield return .3f;continue;}
            if(EditorApplication.timeSinceStartup-stepAt>100)
            {Note("DRIVER STOP: Tutorial step "+flow.CurrentStep+" exceeded 100 seconds; investigate before declaring progression blocked.");Capture("tutorial-driver-stall");StopInput();yield break;}
            var panel=Object.FindFirstObjectByType<ExpeditionMenuController>();
            if(panel!=null&&panel.IsOpen&&flow.CurrentStep!=TutorialStep.Map&&flow.CurrentStep!=TutorialStep.RoutePing){panel.Close();yield return .2f;}
            walking=true;desiredDash=desiredScan=desiredFire=false;
            Transform target=null;
            switch(flow.CurrentStep)
            {
                case TutorialStep.Move: Keys(Key.W);break;
                case TutorialStep.AimAndFire: Keys();desiredAim=new Vector2(380,160);desiredFire=true;break;
                case TutorialStep.Dash:
                    if(!stepAction){Steer((Vector2)Get(flow,"dashPracticeCenter"),.25f);if(Vector2.Distance(player.transform.position,(Vector2)Get(flow,"dashPracticeCenter"))<.3f){Keys(Key.D);desiredAim=camera.WorldToScreenPoint(player.transform.position+Vector3.right*3);desiredDash=true;stepAction=true;}}
                    else Keys();break;
                case TutorialStep.RadarDiscoverSalvage:
                    // The production focus waits for the entire salvage inside its safe viewport.
                    // Stopping four units away can leave a vertically placed target at the edge.
                    target=Target(Get(flow,"harvestTarget"));Steer(target.position,2.5f);
                    var radar=player.GetComponent<PlayerRadarScanner>();
                    if(!radar.IsRadarActive&&Time.time>tapAt){foreach(var d in Tap("Radar"))yield return d;tapAt=Time.time+1;}
                    if(Time.time>tapAt){desiredScan=true;tapAt=Time.time+1;}break;
                case TutorialStep.Map:
                    if(!stepAction){foreach(var d in Tap("Map"))yield return d;stepAction=true;}break;
                case TutorialStep.RoutePing:
                case TutorialStep.TravelNormalSalvage:
                    if(panel!=null&&panel.IsOpen)panel.Close();target=Target(Get(flow,"harvestTarget"));Steer(target.position,2);break;
                case TutorialStep.DestroyNormalSalvage: ShootAt(Target(Get(flow,"harvestTarget")),2.7f);break;
                case TutorialStep.CollectResources:
                    var rewards=Object.FindObjectsByType<RewardPickup>(FindObjectsSortMode.None);var reward=rewards.OrderBy(x=>Vector2.Distance(player.transform.position,x.transform.position)).FirstOrDefault();if(reward!=null)Steer(reward.transform.position,.05f);else Keys();break;
                case TutorialStep.Cargo: Keys();break;
                case TutorialStep.TravelHighValue: Steer(Target(Get(flow,"highValueSalvageInstance")).position,3);desiredScan=Time.time%1f<.2f;break;
                case TutorialStep.DestroyHighValue: ShootAt(Target(Get(flow,"highValueSalvageInstance")),2.7f);break;
                case TutorialStep.EquipDefensiveActive:
                case TutorialStep.AcquireEmergencyReturn:
                    var pickup=Object.FindObjectsByType<ReinforcementPickup>(FindObjectsSortMode.None).OrderBy(x=>Vector2.Distance(player.transform.position,x.transform.position)).FirstOrDefault();
                    if(pickup!=null){Steer(pickup.transform.position,.2f);if(Vector2.Distance(player.transform.position,pickup.transform.position)<.7f&&Time.time>tapAt){Capture("tutorial-pickup-card-"+step);if(NativeCapture)yield return .12f;foreach(var d in Tap("Interact"))yield return d;tapAt=Time.time+1;}}break;
                case TutorialStep.UseDefensiveActive:
                    if(!stepAction){foreach(var d in Tap("UseReinforcement"))yield return d;stepAction=true;}break;
                case TutorialStep.Combat:
                    var enemy=Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None).Where(x=>!x.IsDead).OrderBy(x=>Vector2.Distance(player.transform.position,x.transform.position)).FirstOrDefault();
                    if(enemy!=null){ShootAt(enemy.transform,3);Vector2 d=(Vector2)(player.transform.position-enemy.transform.position);SetMove(new Vector2(-d.y,d.x));}else Keys();break;
                case TutorialStep.FindSignalDevice:Steer(Target(Get(flow,"radarTarget")).position,3);desiredScan=Time.time%1f<.2f;break;
                case TutorialStep.InteractSignalDevice:
                    target=Target(Get(flow,"interactionTarget"));Steer(target.position,.3f);if(Vector2.Distance(player.transform.position,target.position)<.8f&&Time.time>tapAt){foreach(var d in Tap("Interact"))yield return d;tapAt=Time.time+1;}break;
                case TutorialStep.TravelSearchArea:Steer((Vector2)Call(flow,"ResolveUnknownSearchAreaPosition"),1);break;
                case TutorialStep.RevealPurpleCore:Keys();desiredScan=Time.time%1f<.2f;break;
                case TutorialStep.TravelPurpleCore:Steer(Target(Get(flow,"alienSignal")).position,1.8f);break;
                case TutorialStep.InteractPurpleCore:
                    target=Target(Get(flow,"alienSignal"));Steer(target.position,.3f);if(Vector2.Distance(player.transform.position,target.position)<.8f&&Time.time>tapAt){foreach(var d in Tap("Interact"))yield return d;tapAt=Time.time+1;}break;
                case TutorialStep.EmergencyReturn:
                    if(player.GetComponent<EmergencyReturnController>().GaugeFilled&&!stepAction){Capture("tutorial-return-ready");if(NativeCapture)yield return .2f;stepAction=true;}
                    if(stepAction)Keys();else Keys(ActionKey("UseReinforcement"));break;
                case TutorialStep.Complete:
                    StopInput();if(!stepAction){yield return 3;Capture("tutorial-return-result");yield return .2f;Object.FindFirstObjectByType<RunResultPanelUI>().Close();stepAction=true;}yield return .3f;break;
                default:Keys();break;
            }
            yield return .12f;
        }
    }
}
