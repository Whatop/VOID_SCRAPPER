using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PixelCrushers.DialogueSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using TMPro;
using Object = UnityEngine.Object;

// Explicit opt-in Play Mode fixture. Never saves scenes or the user's save.
[InitializeOnLoad]
public static class DefenseOverseerQaProbe
{
    const string SessionKey = "DefenseOverseerQA.Probe", PresentationKey = "DefenseOverseerQA.Group";
    const string ScenarioKey = "DefenseOverseerQA.ExternalScenario", RootKey = "DefenseOverseerQA.OutputRoot";
    static string Root => SessionState.GetString(RootKey, "Logs/DefenseOverseerQA/");
    static string Dir => Root + SessionState.GetString(PresentationKey, "A") + "/";
    static Type Scenario => Type.GetType(SessionState.GetString(ScenarioKey, ""));
    static object ScenarioCall(string method) => Scenario.GetMethod(method, BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
    // Reuse input, save isolation, raw recording and real UI flow for a narrow encounter adapter.
    public static void RunScenario(Type scenario, string outputRoot, string group)
    {
        SessionState.SetString(ScenarioKey, scenario.AssemblyQualifiedName);
        SessionState.SetString(RootKey, outputRoot);
        BeginRun(group);
    }
    static readonly List<string> log = new List<string>(), errors = new List<string>(), motion = new List<string>();
    static IEnumerator<float> sequence;
    static double next, end;

    static Camera camera;
    static PlayerHealth player;
    static Component boss;
    static EnemyHealth bossHealth;
    static bool autoFire;
    static readonly HashSet<string> captured = new HashSet<string>();
    static bool finishing;
    static bool clickingUi;
    static int patrolSign = 1;
    static double nextDialogue;
    static UnityEngine.InputSystem.Mouse qaMouse;
    static Keyboard qaKeyboard;
    static InputSettings.BackgroundBehavior previousBackgroundBehavior;
    static InputAction fixtureFire;
    static bool desiredFire, desiredDash;
    static KeyboardState keyboardState;
    static InputAction fixtureDash,fixtureMove;
    static Vector2 desiredAim=new Vector2(240,135);
    static InputSettings.UpdateMode previousUpdateMode;
    static InputSettings.EditorInputBehaviorInPlayMode previousEditorBehavior;
    static UnityEngine.LowLevel.PlayerLoopSystem previousLoop;
    static bool inputLoopInstalled;
    static void InstallInputLoop()
    {
        if(inputLoopInstalled)return;
        previousLoop=UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();
        var loop=UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();
        for(int i=0;i<loop.subSystemList.Length;i++)
        {
            if(loop.subSystemList[i].type!=typeof(UnityEngine.PlayerLoop.Update))continue;
            var old=loop.subSystemList[i].subSystemList;
            var updated=new UnityEngine.LowLevel.PlayerLoopSystem[old.Length+1];
            updated[0]=new UnityEngine.LowLevel.PlayerLoopSystem {type=typeof(DefenseOverseerQaProbe),updateDelegate=FeedGameFrame};
            System.Array.Copy(old,0,updated,1,old.Length);loop.subSystemList[i].subSystemList=updated;
        }
        UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop);inputLoopInstalled=true;
    }
    public static void FeedGameFrame()
    {
        if(finishing||qaMouse==null)return;
        if(autoFire && player!=null && !player.IsDead && bossHealth!=null && !bossHealth.IsDead)
        { if (Scenario != null) ScenarioCall("DriveCombat"); else DriveCombat(); }
        else if(!walking && !clickingUi) {desiredFire=false;desiredDash=false;}
        if(player!=null && fixtureFire!=null)
            typeof(PlayerWeaponController).GetField("fireAction",Flags).SetValue(player.GetComponent<PlayerWeaponController>(),fixtureFire);
        if(player!=null && fixtureDash!=null)
        {
            typeof(PlayerDash).GetField("dashAction",Flags).SetValue(player.GetComponent<PlayerDash>(),fixtureDash);
            typeof(PlayerController2D).GetField("moveAction",Flags).SetValue(player.GetComponent<PlayerController2D>(),fixtureMove);
        }
        qaKeyboard.MakeCurrent();InputSystem.QueueStateEvent(qaKeyboard,keyboardState);
        qaMouse.MakeCurrent();
        InputSystem.QueueStateEvent(qaMouse,new MouseState{position=desiredAim}.WithButton(MouseButton.Left,desiredFire).WithButton(MouseButton.Right,desiredDash));
        InputSystem.Update();
    }
    static DefenseOverseerQaProbe()
    {
        EditorApplication.playModeStateChanged += Changed;
        if (SessionState.GetBool(SessionKey, false)) Application.logMessageReceived += OnLog;
    }
    static void OnLog(string m, string s, LogType t)
    { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) errors.Add(m + "\n" + s); }
    public static void Run()
    {
        SessionState.EraseString(ScenarioKey); SessionState.EraseString(RootKey);
        var args=Environment.GetCommandLineArgs(); string group="Baseline";
        for(int i=0;i<args.Length-1;i++)if(args[i]=="-defenseQaGroup")group=args[i+1];
        BeginRun(group);
    }
    static void BeginRun(string region)
    {
        string label=region; int revision=2; while(File.Exists(Root+label+"/attempts.csv"))label=region+"-"+(revision++); SessionState.SetString(PresentationKey,label);
        ApprovedVisualIntegration.Guard(); Directory.CreateDirectory(Dir + "Rendered");
        SetNativeGameView();
        File.Copy("Logs/SectorAdministrator/fresh-save.json", Dir + "probe-save.json", true);
        File.Copy("Logs/SectorAdministrator/fresh-save.json", Dir + "probe-save.json.bak", true);
        var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/Boot.unity");
        var save = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SaveManager>(true)).Single();
        var so = new SerializedObject(save); so.FindProperty("fileName").stringValue = Path.GetFullPath(Dir + "probe-save.json"); so.ApplyModifiedPropertiesWithoutUndo();
        SessionState.SetBool(SessionKey, true); EditorApplication.EnterPlaymode();
    }
    static void SetNativeGameView()
    {
        var assembly = typeof(Editor).Assembly;
        var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { 0 });
        var sizeType = assembly.GetType("UnityEditor.GameViewSize");
        var kind = assembly.GetType("UnityEditor.GameViewSizeType");
        var size = Activator.CreateInstance(sizeType, new object[] { Enum.ToObject(kind, 1), 480, 270, "Combat QA native" });
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
        int count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
        var view = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
        view.GetType().GetProperty("selectedSizeIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(view, count - 1);
    }
    static void Changed(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(SessionKey, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            Application.runInBackground = true;
            previousEditorBehavior=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            qaMouse = InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>("SectorQAMouse");
            qaKeyboard = InputSystem.AddDevice<Keyboard>("SectorQAKeyboard");
            previousUpdateMode=InputSystem.settings.updateMode; InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            sequence = (Scenario != null ? (IEnumerable<float>)ScenarioCall("Check") : Check()).GetEnumerator(); end = EditorApplication.timeSinceStartup + 14400; EditorApplication.update += Tick;
        }
        if (state == PlayModeStateChange.EnteredEditMode)
        { Note("Console errors including teardown=" + errors.Count); Flush(); SessionState.SetBool(SessionKey, false); EditorApplication.Exit(errors.Count == 0 ? 0 : 1); }
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        if (finishing) return;
        try
        {
            if(errors.Count>0) { Finish(); return; }
            if (DialogueManager.isConversationActive && EditorApplication.timeSinceStartup >= nextDialogue)
            {
                nextDialogue = EditorApplication.timeSinceStartup + .4;
                var ui = DialogueManager.dialogueUI as StandardDialogueUI;
                if (ui != null) ui.OnContinue();
            }
            if (Scenario != null) ScenarioCall("SampleCombat"); else SampleCombat();
            if (EditorApplication.timeSinceStartup < next) return;
            if (EditorApplication.timeSinceStartup > end) throw new Exception("Probe timeout");
            if (sequence.MoveNext()) next = EditorApplication.timeSinceStartup + sequence.Current;
            else Finish();
        }
        catch (Exception e) { errors.Add(e.ToString()); Finish(); }
    }
    static void Finish()
    {
        EndRecording(); finishing = true; EditorApplication.update -= Tick; if(inputLoopInstalled)UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(previousLoop); inputLoopInstalled=false; InputSystem.settings.updateMode=previousUpdateMode;InputSystem.settings.editorInputBehaviorInPlayMode=previousEditorBehavior; fixtureFire?.Dispose(); fixtureFire=null;fixtureDash?.Dispose();fixtureMove?.Dispose();fixtureDash=fixtureMove=null;
        if (qaMouse != null) InputSystem.RemoveDevice(qaMouse);
        if (qaKeyboard != null) InputSystem.RemoveDevice(qaKeyboard);
        InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
        Flush(); EditorApplication.ExitPlaymode();
    }
    static void Flush() { File.WriteAllLines(Dir + "playmode.txt", log); File.WriteAllLines(Dir + "errors.txt", errors); File.WriteAllLines(Dir + "combat-timing.csv", motion); File.WriteAllLines(Dir+"attempts.csv",results); File.WriteAllLines(Dir+"hits.csv",hits); }
    static void Note(string value) { log.Add(DateTime.UtcNow.ToString("HH:mm:ss") + " " + value); Flush(); }
    static void Require(bool value, string message) { if (!value) throw new Exception(message);  }
    static IEnumerable<float> Until(Func<bool> check, string label, float seconds = 80)
    { double deadline = EditorApplication.timeSinceStartup + seconds; while (!check()) { if (EditorApplication.timeSinceStartup > deadline) throw new Exception(label); yield return .02f; } Note("REACHED " + label); }
    static IEnumerable<float> Scene(string name)
    { foreach (var d in Until(() => SceneManager.GetActiveScene().name == name && !SceneFlowManager.Instance.IsLoading, name)) yield return d; yield return 3; BindCamera(); }
    static void BindCamera()
    {
        camera = Camera.main ?? Object.FindFirstObjectByType<Camera>();
        // Raw Game View capture: preserve production Overlay canvases and camera targets.
    }
    static void Capture(string name)
    {
        BindCamera();
        ScreenCapture.CaptureScreenshot(Dir + "Rendered/" + name + ".png");
        File.WriteAllLines(Dir + "Rendered/" + name + "-text.txt", Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None)
            .Where(t => !string.IsNullOrWhiteSpace(t.text)).Select(t => t.name + " overflow=" + t.isTextOverflowing + " rect=" + t.rectTransform.rect + " text=" + t.text.Replace('\n', '|')));
        Note("RAW CAPTURE " + name + " Screen=" + Screen.width + "x" + Screen.height);
    }
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static object Get(object o,string n) {for(var t=o.GetType();t!=null;t=t.BaseType){var f=t.GetField(n,Flags);if(f!=null)return f.GetValue(o);}return null;}
    static void Keys(params Key[] k)=>keyboardState=new KeyboardState(k);
    static readonly List<string> results=new List<string>{"attempt,boss,weapon,outcome,duration,startHp,endHp,hits,bossHp,furthestState"};
    static readonly List<string> hits=new List<string>{"attempt,time,hp,state,source"};
    static string caseLabel,kind,lastState,furthest;
    static int hitCount;
    static float fightStart,startHp,nextDecision,nextSample,lastCapture,dashAt;
    static bool observing,walking,inCombat;
    static WeaponTreeType weaponTree;

    static FrigateTriadBossController triad;





    static FrigateBossPart[] parts;
    static Transform aimTarget;
    static int attemptSerial;
    static void Ready()
    {
        Keys(); player=Object.FindFirstObjectByType<PlayerHealth>();Require(player!=null,"authored player");
        player.GetComponent<PlayerController2D>().InputActions.devices=new InputDevice[]{qaMouse,qaKeyboard};
        var wc=player.GetComponent<PlayerWeaponController>();
        fixtureFire?.Dispose();fixtureFire=((InputAction)Get(wc,"fireAction")).Clone();fixtureFire.Enable();
        fixtureDash?.Dispose();fixtureMove?.Dispose();
        fixtureDash=((InputAction)Get(player.GetComponent<PlayerDash>(),"dashAction")).Clone();fixtureDash.Enable();
        fixtureMove=((InputAction)Get(player.GetComponent<PlayerController2D>(),"moveAction")).Clone();fixtureMove.Enable();
        InstallInputLoop();
    }
    static void SetupMove(Vector3 p)
    {
        Require(!inCombat,"No combat teleport permitted");
        var rb=player.GetComponent<Rigidbody2D>();rb.position=p;player.transform.position=p;rb.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
        Note("PRECOMBAT navigation position="+p);
    }
    static string State() => Scenario != null ? (string)ScenarioCall("State") : triad != null ? triad.CurrentDefenseStage + "-parts" + triad.AlivePartCount + "-" + triad.State + "-final" + triad.FinalSequenceState : "none";
    static void Damage(float hp,float maximum)
    {
        if(!observing)return;hitCount++;
        string stack=new System.Diagnostics.StackTrace().ToString().Replace('\n','|').Replace('\r',' ');
        hits.Add(caseLabel+","+(Time.time-fightStart).ToString("F3")+","+hp+","+State()+",\""+stack.Replace("\"","'")+"\"");
        Note("HIT "+caseLabel+" t="+(Time.time-fightStart).ToString("F3")+" HP="+hp+" "+State());
    }
    static Bounds PlayBounds()
    {
        var corridor=Object.FindFirstObjectByType<SalvageDevourerCorridorController>();
        if(corridor!=null && corridor.TryGetConstrainedPlayerViewportBounds(out var bounds)) return bounds;
        return new Bounds(camera.transform.position,new Vector3(camera.orthographicSize*camera.aspect*2,camera.orthographicSize*2,0));
    }
    static void ChooseTarget()
    {
        aimTarget=boss!=null?boss.transform:null;
        if(triad!=null&&parts!=null)
        {float best=float.MaxValue;foreach(var part in parts)if(part!=null&&part.IsAlive){float d=Vector2.Distance(player.transform.position,part.transform.position);if(d<best){best=d;aimTarget=part.transform;}}}
    }
    // Disposable test driver only: decisions every 120ms, normal movement/fire/Dash actions.
    // Reads actor positions and published visible state; never writes combat transforms or health.
    static void DriveCombat()
    {
        if(DialogueManager.isConversationActive){Keys();desiredFire=desiredDash=false;return;}
        ChooseTarget();if(aimTarget==null)return;
        desiredAim=camera.WorldToScreenPoint(aimTarget.position);
        float age=Time.time-fightStart;
        if (SessionState.GetString(PresentationKey, "").StartsWith("Patrol")) { DrivePatrol(age); return; }
        float cycle=age%2.0f;
        desiredFire=weaponTree==WeaponTreeType.MachineGun || (weaponTree==WeaponTreeType.Shotgun?age%.9f<.2f:cycle<1.25f);
        desiredDash=Time.time-dashAt<.1f;
        if(Time.time<nextDecision)return;nextDecision=Time.time+.12f;
        Vector2 p=player.transform.position, b=aimTarget.position,delta=p-b;
        float distance=delta.magnitude;Vector2 radial=distance>.01f?delta/distance:Vector2.down;
        float preferred=weaponTree==WeaponTreeType.Shotgun?2.2f:3.2f;
        // Counter-clockwise orbit uses real WASD and leaves committed target lines.
        Vector2 tangent=new Vector2(-radial.y,radial.x);
        Vector2 move=tangent*.7f+radial*Mathf.Clamp((preferred-distance)*1.5f,-1.4f,1.4f);
        Bounds bounds=PlayBounds();
        if(bounds.size.x>1)
        {
            if(p.x<bounds.min.x+.9f)move.x=Mathf.Max(.8f,move.x);
            if(p.x>bounds.max.x-.9f)move.x=Mathf.Min(-.8f,move.x);
            if(p.y<bounds.min.y+.9f)move.y=Mathf.Max(.8f,move.y);
            if(p.y>bounds.max.y-.9f)move.y=Mathf.Min(-.8f,move.y);
        }
        // Sniper's authored movement cancellation requires a deliberate charge/step rhythm.
        if(weaponTree==WeaponTreeType.Sniper && cycle<1.32f)move=Vector2.zero;
        if(move.sqrMagnitude>.01f)SetMove(move);else Keys();
        if(weaponTree!=WeaponTreeType.Sniper && age>2 && Time.time-dashAt>3.4f)dashAt=Time.time;
    }
    // A second, explicitly labelled normal-input policy. Only visible projectile/marker
    // positions guide evasion; no health writes, combat teleport, equipment or timing edits.
    static void DrivePatrol(float age)
    {
        float cycle=age%2.1f;
        desiredFire=weaponTree==WeaponTreeType.MachineGun || (weaponTree==WeaponTreeType.Shotgun?age%.9f<.2f:cycle<1.3f);
        desiredDash=Time.time-dashAt<.1f;
        if(Time.time<nextDecision)return;nextDecision=Time.time+.12f;
        Vector2 p=player.transform.position;Bounds bounds=PlayBounds();
        if(p.x>bounds.max.x-.85f)patrolSign=-1;
        if(p.x<bounds.min.x+.85f)patrolSign=1;
        float targetY=camera.transform.position.y+(weaponTree==WeaponTreeType.Shotgun?.45f:weaponTree==WeaponTreeType.Sniper?-1.3f:-.55f);
        float dy=targetY-p.y;
        Vector2 move=new Vector2(patrolSign,Mathf.Abs(dy)>.3f?Mathf.Sign(dy):0);
        bool danger=false;
        var zone=Object.FindObjectsByType<DefenseBarrageZone>(FindObjectsSortMode.None).FirstOrDefault(z=>z.IsVisible);
        if(zone!=null && Vector2.Distance(p,zone.CommittedPosition)<zone.Radius+.6f)
        {
            float direction=p.x-zone.CommittedPosition.x;
            if(p.x<bounds.min.x+1.1f)direction=1;
            if(p.x>bounds.max.x-1.1f)direction=-1;
            patrolSign=direction>=0?1:-1;move.x=patrolSign;danger=true;
        }
        foreach(var bullet in Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None))
        {
            if(bullet.SourceRoot!=boss.transform)continue;
            Vector2 offset=p-(Vector2)bullet.transform.position;
            if(offset.magnitude<1.5f && Vector2.Dot(offset,bullet.MoveDirection)>.1f) {danger=true;break;}
        }
        if(weaponTree==WeaponTreeType.Sniper && cycle<1.35f && !danger)move=Vector2.zero;
        if(move.sqrMagnitude>.01f)SetMove(move);else Keys();
        if(danger && move.sqrMagnitude>.01f && Time.time-dashAt>3.4f)dashAt=Time.time;
    }
    static void SetMove(Vector2 d)
    {if(Mathf.Abs(d.x)<.32f)Keys(d.y>0?Key.W:Key.S);else if(Mathf.Abs(d.y)<.32f)Keys(d.x>0?Key.D:Key.A);else Keys(d.x>0?Key.D:Key.A,d.y>0?Key.W:Key.S);}
    static void SampleCombat()
    {
        if(!observing||player==null||bossHealth==null||Time.time<nextSample)return;nextSample=Time.time+.1f;
        string s=State();float age=Time.time-fightStart;
        if (triad != null && triad.IsGameplayActive)
        {
            var operation = Object.FindFirstObjectByType<ExpeditionOperationController>();
            var label = operation != null ? Get(operation, "runOperationLabel") as TextMeshProUGUI : null;
            Require(label == null || !label.gameObject.activeInHierarchy, "Region B operation label stays suppressed");
        }
        if(s!=lastState){lastState=s;furthest=s;Note("STATE "+caseLabel+" "+age.ToString("F3")+" "+s);}
        Vector3 p=player.transform.position,b=boss.transform.position;
        int bullets=Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Count(x=>x.SourceRoot==boss.transform);
        motion.Add(caseLabel+","+age.ToString("F3")+","+s+","+player.CurrentHp+","+bossHealth.CurrentHp+","+p.x+","+p.y+","+b.x+","+b.y+","+camera.orthographicSize+","+bullets+","+player.IsInvincible+","+player.MinimumHealthFloor);
        if(age>3 && captured.Add(caseLabel+"-pressure"))Capture(caseLabel+"-pressure");
        bool escalated=triad!=null && triad.AlivePartCount<3;
        if(escalated&&captured.Add(caseLabel+"-escalated"))Capture(caseLabel+"-escalated");
        if(hitCount>0&&Time.time-lastCapture>20&&captured.Add(caseLabel+"-hit")){lastCapture=Time.time;Capture(caseLabel+"-hit");}
    }
    static IEnumerable<float> Dialogue()
    {
        double limit=EditorApplication.timeSinceStartup+70;
        while(DialogueManager.isConversationActive)
        {
            Require(EditorApplication.timeSinceStartup<limit,"Dialogue completion");
            var ui=DialogueManager.dialogueUI as StandardDialogueUI;
            if(ui!=null){var choices=ui.GetComponentsInChildren<StandardUIResponseButton>(true).Where(x=>x.gameObject.activeInHierarchy&&x.response!=null).ToArray();
            if(choices.Length>0)choices[choices.Length-1].OnClick();else ui.OnContinue();}
            yield return .4f;
        }
    }
    static IEnumerable<float> Check()
    {
        motion.Add("attempt,time,state,playerHp,bossHp,playerX,playerY,bossX,bossY,ortho,liveBossBullets,naturalInvincibility,healthFloor");
        foreach(var d in Until(()=>PermanentProgress.Instance!=null&&SceneFlowManager.Instance!=null,"Boot owners"))yield return d;
        SceneFlowManager.Instance.LoadSettlement();foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        bool interruptFixture=SessionState.GetString(PresentationKey, "").StartsWith("Interruption");
        bool singleWeapon = interruptFixture || SessionState.GetString(PresentationKey, "") == "PatrolFinalMG";
        foreach(var tree in singleWeapon?new[]{WeaponTreeType.MachineGun}:new[]{WeaponTreeType.MachineGun,WeaponTreeType.Shotgun,WeaponTreeType.Sniper})
        {
            patrolSign=1;kind="B";weaponTree=tree;caseLabel="B-"+tree+"-"+(++attemptSerial);lastState=furthest="";hitCount=0;nextSample=nextDecision=0;dashAt=-100;observing=autoFire=inCombat=walking=false;
            boss=null;bossHealth=null;triad=null;parts=null;Keys();
            PermanentProgress.Instance.LoadFromSave(JsonUtility.FromJson<SaveData>(File.ReadAllText("Logs/SectorAdministrator/fresh-save.json")));
            PermanentProgress.Instance.RegisterCampaignBossDefeat(CampaignBossId.SectorAdministrator);PermanentProgress.Instance.TryAuthorizeAnalyzedRegion();
            UnityEngine.Random.InitState(61002+attemptSerial);
            RunManager.Instance.StartNewRun(tree,ExpeditionDepth.DeepZone1);SceneFlowManager.Instance.LoadExpedition();foreach(var d in Scene("Expedition"))yield return d;Ready();
            Note("SETUP "+caseLabel+" isolated Region B; A authorization seeded; selectedShip="+RunManager.Instance.CurrentRun.SelectedShipId+" HP="+player.CurrentHp+" max="+player.MaxHp+" armor="+player.GetComponent<PlayerArmor>().CurrentArmor+" weapon="+player.GetComponent<PlayerWeaponController>().CurrentWeaponTree);
            File.WriteAllText(Dir+caseLabel+"-run.json",JsonUtility.ToJson(RunManager.Instance.CurrentRun,true));
            var core=Object.FindFirstObjectByType<CoreObject>();Require(core!=null,"generated Core");
            var tracking=Object.FindFirstObjectByType<CoreTrackingSignalController>();
            if(tracking!=null&&tracking.IsTrackingActive)foreach(var wreck in Object.FindObjectsByType<HarvestObjectHealth>(FindObjectsSortMode.None))
            {if(tracking.IsCoreRevealed)break;if(wreck.ObjectKind==HarvestObjectKind.HighValueWreck)wreck.TakeDamage(99999);}
            Note("SETUP ONLY Core signals revealed via wrecks; no boss damage or combat skipped; one precombat relocation");
            SetupMove(core.transform.position+Vector3.down*.6f);yield return .2f;
            BeginRecording(caseLabel);core.Interact(player.gameObject);
            foreach(var d in Until(()=>
            {
                if(!(bool)Get(core,"activated")&&core.CanInteract(player.gameObject))core.Interact(player.gameObject);
                triad=Object.FindFirstObjectByType<FrigateTriadBossController>();boss=triad;return boss!=null;
            },"actual production Region B boss spawned"))yield return d;
            bossHealth=boss.GetComponent<EnemyHealth>();
            foreach(var d in Until(()=>triad.IsGameplayActive&&triad.DefenseCycle>0,"normal intro and combat handoff"))yield return d;
            parts=(FrigateBossPart[])Get(triad,"parts");
            inCombat=true;fightStart=Time.time;startHp=player.CurrentHp;player.Damaged+=Damage;observing=autoFire=true;
            Note("START "+caseLabel+" gameTime="+Time.time+" boss="+boss.GetType().Name+" hp="+bossHealth.CurrentHp+" player="+startHp+" floor="+player.MinimumHealthFloor);
            if(interruptFixture)
            {
                foreach(var d in Until(()=>triad.CurrentDefenseStage==FrigateTriadBossController.DefenseStage.BarrageWarning,"fixture interruption during live barrage warning",30))yield return d;
                Capture("fixture-before-disable");yield return .12f;float hp=bossHealth.CurrentHp;
                autoFire=observing=inCombat=false;Keys();desiredFire=desiredDash=false;player.Damaged-=Damage;
                triad.gameObject.SetActive(false);yield return .15f;
                CheckCleanup("fixture-disable");
                Require(!bossHealth.IsDead && bossHealth.CurrentHp==hp && !RunManager.Instance.CurrentRun.BossDefeated,"interruption cannot grant victory or rewards");
                Capture("fixture-after-disable");Note("FIXTURE disable during warning: no victory, no health mutation, no boss reward");
                SceneFlowManager.Instance.LoadSettlement();foreach(var d in Scene("Settlement"))yield return d;
                EndRecording();continue;
            }
            double limit=EditorApplication.timeSinceStartup+180;
            while(!player.IsDead&&bossHealth!=null&&!bossHealth.IsDead&&EditorApplication.timeSinceStartup<limit) yield return .05f;
            float elapsed=Time.time-fightStart;string outcome=player.IsDead?"death":bossHealth==null||bossHealth.IsDead?"victory":"timeout";
            results.Add(caseLabel+",B,"+tree+","+outcome+","+elapsed.ToString("F3")+","+startHp+","+player.CurrentHp+","+hitCount+","+(bossHealth!=null?bossHealth.CurrentHp:0)+","+furthest);
            Note("RESULT "+results[results.Count-1]);autoFire=observing=inCombat=false;Keys();desiredFire=desiredDash=false;player.Damaged-=Damage;Capture(caseLabel+"-"+outcome);
            yield return 2;
            CheckCleanup(outcome);
            if(outcome=="victory") {yield return 6; foreach(var d in RewardFlow(false))yield return d;}
            else if(outcome=="death")
            {
                foreach(var d in Until(()=>RunManager.Instance.IsCompletingRun||!RunManager.Instance.HasActiveRun,"death result",30))yield return d;yield return 4;Capture(caseLabel+"-death-result");foreach(var d in ClickUi((UnityEngine.UI.Button)Get(Object.FindFirstObjectByType<RunResultPanelUI>(),"continueButton")))yield return d;
            }
            else {Note("Timeout: no victory claimed");SceneFlowManager.Instance.LoadSettlement();}
            foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
            Capture(caseLabel+"-settlement");EndRecording();
        }
    }
    static IEnumerable<float> WalkTo(Transform destination)
    {
        walking=true;double limit=EditorApplication.timeSinceStartup+25;
        while(destination!=null&&Vector2.Distance(player.transform.position,destination.position)>.2f&&EditorApplication.timeSinceStartup<limit)
        {SetMove((Vector2)(destination.position-player.transform.position));yield return .04f;}
        Keys();walking=false;Require(destination!=null&&Vector2.Distance(player.transform.position,destination.position)<1.1f,"walk reached interaction");yield return .2f;
    }
    static IEnumerable<float> RewardFlow(bool deeper)
    {
        Require(RunManager.Instance.CurrentRun.BossDefeated,"authoritative boss defeat");Capture(caseLabel+"-reward");
        var capsule=Object.FindObjectsByType<RewardCapsule>(FindObjectsSortMode.None).FirstOrDefault(c=>c.PayloadType==RewardCapsulePayloadType.BossReward);
        Require(capsule!=null,"boss reward capsule");foreach(var d in Until(()=>capsule.CanInteract(player.gameObject),"capsule landed",25))yield return d;
        foreach(var d in WalkTo(capsule.transform))yield return d;foreach(var d in PressInteract())yield return d;
        var choices=Object.FindFirstObjectByType<RunLevelTraitSelectionUI>();foreach(var d in Until(()=>choices.IsShowing,"authored reward choices",20))yield return d;
        foreach(var d in Until(()=>(bool)Get(choices,"entranceReady"),"reward entrance ready",10))yield return d;
        Capture(caseLabel+"-reward-choice");var buttons=(RunTraitChoiceButtonUI[])Get(choices,"choiceButtons");
        foreach(var d in ClickUi((UnityEngine.UI.Button)Get(buttons[0],"button")))yield return d;
        foreach(var d in Until(()=>!choices.IsShowing,"reward selected",10))yield return d;
        Note("FLOW reward choice selected through real pointer input");
        {
            foreach(var d in Until(()=>Object.FindFirstObjectByType<ReturnBeacon>()!=null,"Return Beacon",20))yield return d;var beacon=Object.FindFirstObjectByType<ReturnBeacon>();
            foreach(var d in Until(()=>beacon.PresentationReady,"Beacon reveal",20))yield return d;foreach(var d in WalkTo(beacon.transform))yield return d;foreach(var d in PressInteract())yield return d;yield return .3f;
            var ui=Object.FindFirstObjectByType<ReturnChoiceUI>();for(int press=0;press<5&&!ui.IsOpen;press++){yield return .5f;foreach(var d in PressInteract())yield return d;}Require(ui.IsOpen,"safe return confirmation");Capture(caseLabel+"-beacon-confirm");
            yield return .4f;foreach(var d in ClickUi((UnityEngine.UI.Button)Get(ui,"yesButton")))yield return d;yield return 6;
            Capture(caseLabel+"-safe-result");Note("FLOW safe return result reached");foreach(var d in ClickUi((UnityEngine.UI.Button)Get(Object.FindFirstObjectByType<RunResultPanelUI>(),"continueButton")))yield return d;
        }
    }
    static IEnumerable<float> PressInteract()
    {Note("FLOW before F nearest="+player.GetComponent<PlayerInteractor>().CurrentTarget);Keys(Key.F);yield return .15f;Keys();yield return .2f;Note("FLOW real F interaction input");}
    static IEnumerable<float> ClickUi(UnityEngine.UI.Button button)
    {
        Require(button!=null && button.IsInteractable(),"visible interactive button");
        clickingUi=true;desiredFire=false;desiredDash=false;
        desiredAim=RectTransformUtility.WorldToScreenPoint(null,button.transform.position);
        yield return .1f;desiredFire=true;yield return .1f;desiredFire=false;yield return .25f;clickingUi=false;
    }

    static DefenseOverseerQaRecorder recorder;
    static void BeginRecording(string name)
    {
        var root=new GameObject("Defense QA raw recorder");Object.DontDestroyOnLoad(root);
        recorder=root.AddComponent<DefenseOverseerQaRecorder>();recorder.Begin(Dir+"Video/"+name);
    }
    static void EndRecording()
    {
        if(recorder==null)return;
        recorder.End();Object.Destroy(recorder.gameObject);recorder=null;
    }
    static void CheckCleanup(string outcome)
    {
        if(outcome=="timeout")return;
        Require(FrigateTriadBossController.ActiveDefenseEncounter==null,"encounter isolation released after "+outcome);
        Require(!Object.FindObjectsByType<DefenseBarrageZone>(FindObjectsSortMode.None).Any(z=>z.IsVisible||z.IsDamaging),"barrage cleared after "+outcome);
        Require(boss==null || !Object.FindObjectsByType<Bullet>(FindObjectsSortMode.None).Any(b=>b.SourceRoot==boss.transform),"boss bullets cleared after "+outcome);
        Require(triad==null || ((GameObject[])Get(triad,"defenseFlashes")).All(f=>f==null || !f.activeSelf),"battery flashes cleared after "+outcome);
        Require(!Object.FindObjectsByType<MeteorObstacle>(FindObjectsSortMode.None).Any(m=>m.IsSectorEncounterPaused),"meteor isolation released after "+outcome);
        Note("CLEANUP passed "+outcome);
        var operation = Object.FindFirstObjectByType<ExpeditionOperationController>();
        var label = operation != null ? Get(operation, "runOperationLabel") as TextMeshProUGUI : null;
        Note("CLEANUP operation label active="+(label != null && label.gameObject.activeInHierarchy));
    }
}

// Opt-in real-time recording. No captureFramerate, fixed timestep or timeScale override.
public sealed class DefenseOverseerQaRecorder : MonoBehaviour
{
    string directory;StreamWriter times;int frame;bool active;
    public void Begin(string path)
    {
        directory=path;Directory.CreateDirectory(path);times=new StreamWriter(path+"/frames.csv");
        times.WriteLine("frame,realtime,gametime,timescale,width,height,stage,alive,shots");active=true;StartCoroutine(Record());
    }
    System.Collections.IEnumerator Record()
    {
        double next=0;
        while(active)
        {
            yield return new WaitForEndOfFrame();
            double now=Time.realtimeSinceStartupAsDouble;
            if(!active||!Application.isPlaying||now<next)continue;next=now+1.0/30;
            var texture=ScreenCapture.CaptureScreenshotAsTexture();
            if(texture==null)continue;
            File.WriteAllBytes(directory+"/"+frame.ToString("D06")+".png",texture.EncodeToPNG());
            var boss=FrigateTriadBossController.ActiveDefenseEncounter;
            times.WriteLine(frame+","+now.ToString("F6")+","+Time.time.ToString("F6")+","+Time.timeScale+","+texture.width+","+texture.height+","+(boss!=null?boss.CurrentDefenseStage.ToString():"none")+","+(boss!=null?boss.AlivePartCount:0)+","+(boss!=null?boss.DefenseShots:0));
            if(frame%60==0)times.Flush();frame++;Destroy(texture);
        }
    }
    public void End(){active=false;times?.Dispose();times=null;StopAllCoroutines();}
    void OnDestroy()=>End();
}
