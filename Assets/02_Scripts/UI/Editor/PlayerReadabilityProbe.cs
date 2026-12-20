using System;
using DG.Tweening;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PixelCrushers.DialogueSystem;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Explicit opt-in fixture: real Boot/Expedition Play Mode, disposable save, no saved scene writes.
[InitializeOnLoad]
public static class PlayerReadabilityProbe
{
    const string Key="PlayerReadability.Probe";
    static string Dir => SessionState.GetString("PlayerReadability.Output", "Logs/PlayerReadability/Probe/");
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly List<string> notes=new List<string>(), errors=new List<string>(), audio=new List<string>();
    static IEnumerator<float> sequence;
    static double next, deadline;
    static bool finishing;
    static PlayerHealth player;
    static InputSettings.UpdateMode previousInputUpdate;
    static PlayerReadabilityProbe()
    {
        EditorApplication.playModeStateChanged+=Changed;
        if(SessionState.GetBool(Key,false)) Application.logMessageReceived+=Logged;
    }
    public static void Run(string label)
    {
        ApprovedVisualIntegration.Guard();
        SessionState.SetString("PlayerReadability.Output", "Logs/PlayerReadability/"+label+"/");
        Directory.CreateDirectory(Dir+"Rendered");
        typeof(CommonPresentationProbe).GetMethod("SetNativeGameView",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
        File.Copy("Logs/SectorAdministrator/fresh-save.json",Dir+"probe-save.json",true);
        File.Copy("Logs/SectorAdministrator/fresh-save.json",Dir+"probe-save.json.bak",true);
        var scene=EditorSceneManager.OpenScene("Assets/01_Scenes/Boot.unity");
        var save=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<SaveManager>(true)).Single();
        var so=new SerializedObject(save); so.FindProperty("fileName").stringValue=Path.GetFullPath(Dir+"probe-save.json"); so.ApplyModifiedPropertiesWithoutUndo();
        SessionState.SetBool(Key,true); EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {
            Application.runInBackground=true;SetupDevices(); sequence=Check().GetEnumerator(); deadline=EditorApplication.timeSinceStartup+900;
            EditorApplication.update+=Tick;
        }
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            InputSystem.settings.updateMode=previousInputUpdate;
            Note("Console errors including teardown="+errors.Count); Flush();
            SessionState.SetBool(Key,false); PlayerReadabilityValidation.Restore();
        }
    }
    static void Logged(string message,string stack,LogType type)
    {
        if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);
        if(message.StartsWith("[Audio]"))audio.Add(Time.time.ToString("F3")+" "+message);
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        if(finishing)return;
        try
        {
            if(errors.Count>0){Finish();return;}
            if(EditorApplication.timeSinceStartup<next)return;
            Require(EditorApplication.timeSinceStartup<deadline,"Fixture deadline");
            if(sequence.MoveNext())next=EditorApplication.timeSinceStartup+sequence.Current;else Finish();
        }
        catch(Exception e){errors.Add(e.ToString());Finish();}
    }
    static void Finish()
    {
        finishing=true; EditorApplication.update-=Tick;
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= Rendered;
        CleanupDevices(); Time.timeScale=1;
        Flush(); EditorApplication.ExitPlaymode();
    }
    static void Note(string text){notes.Add(DateTime.UtcNow.ToString("HH:mm:ss")+" "+text);Flush();}
    static void Flush(){File.WriteAllLines(Dir+"playmode.txt",notes);File.WriteAllLines(Dir+"errors.txt",errors);File.WriteAllLines(Dir+"audio-events.txt",audio);}
    static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    static object Get(object o,string field)
    {
        for(var type=o.GetType();type!=null;type=type.BaseType)
        { var info=type.GetField(field,Flags);if(info!=null)return info.GetValue(o); }
        throw new MissingFieldException(o.GetType().Name,field);
    }
    static void Set(object o,string field,object value) { for(var t=o.GetType();t!=null;t=t.BaseType) {var f=t.GetField(field,Flags);if(f!=null){f.SetValue(o,value);return;}}throw new Exception(field); }
    static IEnumerable<float> Until(Func<bool> condition,string label,float timeout=60)
    {
        double limit=EditorApplication.timeSinceStartup+timeout;
        while(!condition()){Require(EditorApplication.timeSinceStartup<limit,label);yield return .01f;}
        Note("PASS "+label);
    }
    static IEnumerable<float> Scene(string name)
    {
        foreach(var d in Until(()=>SceneManager.GetActiveScene().name==name&&!SceneFlowManager.Instance.IsLoading,name))yield return d;
        yield return 2;
    }
    static IEnumerable<float> Dialogue()
    {
        double limit=EditorApplication.timeSinceStartup+90;
        while(DialogueManager.isConversationActive)
        {
            Require(EditorApplication.timeSinceStartup<limit,"Dialogue completion");
            var ui=DialogueManager.dialogueUI as StandardDialogueUI;
            if(ui!=null)
            {
                var choices=ui.GetComponentsInChildren<StandardUIResponseButton>(true).Where(x=>x.gameObject.activeInHierarchy&&x.response!=null).ToArray();
                if(choices.Length>0)choices[choices.Length-1].OnClick();else ui.OnContinue();
            }
            yield return .3f;
        }
    }
    static IEnumerable<float> Capture(string name)
    {
        // Editor layout restoration can resize GameView after EnteredPlayMode. Require
        // consecutive native rendered frames before requesting a real screen capture.
        int stableFrames=0, lastFrame=Time.renderedFrameCount;
        double nativeDeadline=EditorApplication.timeSinceStartup+30;
        while(stableFrames<5)
        {
            Require(EditorApplication.timeSinceStartup<nativeDeadline,"Stable native GameView");
            if(Screen.width!=480||Screen.height!=270)
            {
                stableFrames=0;
                Note("Restoring QA GameView size from "+Screen.width+"x"+Screen.height);
                typeof(CommonPresentationProbe).GetMethod("SetNativeGameView",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
                yield return .1f;
            }
            else if(Time.renderedFrameCount!=lastFrame)stableFrames++;
            lastFrame=Time.renderedFrameCount;
            EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Repaint();
            yield return .02f;
        }
        Canvas.ForceUpdateCanvases();
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Dir+"Rendered/"+name+".png"));
        var texts=Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Where(t=>t.isActiveAndEnabled&&!string.IsNullOrWhiteSpace(t.text)).ToArray();
        File.WriteAllLines(Dir+"Rendered/"+name+"-text.txt",texts.Select(t=>t.name+" overflow="+t.isTextOverflowing+" "+t.text.Replace('\n','|')));
        Require(texts.All(t=>!t.isTextOverflowing),"No active TMP overflow "+name);
        Note("CAPTURE actual GameView "+name+" "+Screen.width+"x"+Screen.height);
        Require(Screen.width==480&&Screen.height==270,"Native GameView must be 480x270");
        foreach(var d in Until(()=>File.Exists(Dir+"Rendered/"+name+".png"),"Saved "+name))yield return d;
    }
    static object Call(object o,string method,params object[] args)
    {for(var t=o.GetType();t!=null;t=t.BaseType){var m=t.GetMethod(method,Flags);if(m!=null)return m.Invoke(o,args);}throw new Exception(method);}
    static void Move(Vector3 position) { player.transform.position=position;player.GetComponent<Rigidbody2D>().position=position;player.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero; }
    static Mouse qaMouse;
    static Keyboard qaKeyboard;
    static InputAction fixtureFire, fixtureDash, fixtureMove;
    static bool desiredFire, desiredDash, inputInstalled;
    static Vector2 desiredAim=new Vector2(360,135);
    static KeyboardState keys;
    static InputSettings.BackgroundBehavior oldBackground;
    static InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;
    static UnityEngine.LowLevel.PlayerLoopSystem oldLoop;
    static PlayerVisualStateController visual;
    static string stage;
    static readonly HashSet<string> seen=new HashSet<string>(), captured=new HashSet<string>();
    static int sequenceFrame;
    static void SetupDevices()
    {
        previousInputUpdate=InputSystem.settings.updateMode;InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        oldBackground=InputSystem.settings.backgroundBehavior;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        oldEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        qaMouse=InputSystem.AddDevice<Mouse>("ReadabilityQAMouse");qaKeyboard=InputSystem.AddDevice<Keyboard>("ReadabilityQAKeyboard");
        oldLoop=UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();var loop=UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();
        for(int i=0;i<loop.subSystemList.Length;i++)if(loop.subSystemList[i].type==typeof(UnityEngine.PlayerLoop.Update))
        {
            var old=loop.subSystemList[i].subSystemList;var n=new UnityEngine.LowLevel.PlayerLoopSystem[old.Length+1];
            n[0]=new UnityEngine.LowLevel.PlayerLoopSystem{type=typeof(PlayerReadabilityProbe),updateDelegate=Feed};Array.Copy(old,0,n,1,old.Length);loop.subSystemList[i].subSystemList=n;
        }
        UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop);inputInstalled=true;
    }
    static void CleanupDevices()
    {
        if(inputInstalled)UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(oldLoop);inputInstalled=false;
        fixtureFire?.Dispose();fixtureMove?.Dispose();fixtureDash?.Dispose();fixtureFire=fixtureMove=fixtureDash=null;
        if(qaMouse!=null)InputSystem.RemoveDevice(qaMouse);if(qaKeyboard!=null)InputSystem.RemoveDevice(qaKeyboard);
        InputSystem.settings.updateMode=previousInputUpdate;InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditorInput;
    }
    static void Feed()
    {
        if(finishing||qaMouse==null)return;
        if(player!=null&&fixtureFire!=null)
        {
            Set(player.GetComponent<PlayerWeaponController>(),"fireAction",fixtureFire);
            Set(player.GetComponent<PlayerDash>(),"dashAction",fixtureDash);Set(player.GetComponent<PlayerController2D>(),"moveAction",fixtureMove);
        }
        qaKeyboard.MakeCurrent();InputSystem.QueueStateEvent(qaKeyboard,keys);
        qaMouse.MakeCurrent();InputSystem.QueueStateEvent(qaMouse,new MouseState{position=desiredAim}.WithButton(MouseButton.Left,desiredFire).WithButton(MouseButton.Right,desiredDash));InputSystem.Update();
    }
    static void Ready()
    {
        player=Object.FindFirstObjectByType<PlayerHealth>();visual=player.GetComponent<PlayerVisualStateController>();
        Call(player,"SetInvincibleTime",9999f);
        player.GetComponent<PlayerController2D>().InputActions.devices=new InputDevice[]{qaMouse,qaKeyboard};
        fixtureFire?.Dispose();fixtureDash?.Dispose();fixtureMove?.Dispose();
        fixtureFire=((InputAction)Get(player.GetComponent<PlayerWeaponController>(),"fireAction")).Clone();fixtureFire.Enable();
        fixtureDash=((InputAction)Get(player.GetComponent<PlayerDash>(),"dashAction")).Clone();fixtureDash.Enable();
        fixtureMove=((InputAction)Get(player.GetComponent<PlayerController2D>(),"moveAction")).Clone();fixtureMove.Enable();
        keys=new KeyboardState();desiredFire=desiredDash=false;
    }
    static void MissingReferences()
    {
        int missing=0;
        foreach(var c in Object.FindObjectsByType<Component>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(c==null){missing++;continue;}var it=new SerializedObject(c).GetIterator();
            while(it.NextVisible(true))if(it.propertyType==SerializedPropertyType.ObjectReference&&it.objectReferenceValue==null&&it.objectReferenceInstanceIDValue!=0){
                missing++;
                Note("MISSING "+c.name+" "+it.propertyPath+" active="+c.gameObject.activeInHierarchy);
            }
        }
        Require(missing==0,"No broken serialized references");Note("PASS missing references=0");
    }
    static void Rendered(UnityEngine.Rendering.ScriptableRenderContext context,Camera camera)
    {
        if(camera!=Camera.main||stage==null||Screen.width!=480||Screen.height!=270)return;
        sequenceFrame++;
        var sprites=Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
        foreach(var r in sprites)
        {
            if(!r.enabled||r.sprite==null||r.color.a<.02f)continue;
            var point=camera.WorldToViewportPoint(r.bounds.center);if(point.x<0||point.x>1||point.y<0||point.y>1)continue;
            string path=AssetDatabase.GetAssetPath(r.sprite);if(!path.StartsWith(PlayerReadabilityAuthoring.Art))continue;
            string kind=Path.GetFileNameWithoutExtension(path);seen.Add(kind);
            // Record flight after the shot has cleared the muzzle, not on its spawn frame.
            if(kind.StartsWith("Shot_Player_") && player!=null && Vector2.Distance(r.transform.position,player.transform.position)<1f)continue;
            var animation=r.GetComponent<Animator>();
            if(kind.StartsWith("VFX_Player_ShotImpact_") && animation!=null && animation.GetCurrentAnimatorStateInfo(0).normalizedTime<.22f)continue;
            string key=stage+"-"+kind;
            if(captured.Add(key))
            {
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(Dir+"Rendered/"+key+".png"));
                Note("OBSERVED "+key+" renderer="+r.name+" scale="+r.transform.lossyScale+" sorting="+r.sortingOrder);
            }
        }
        if(stage=="curse-activation"&&sequenceFrame<=20)
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(Dir+"Rendered/curse-frames-"+sequenceFrame.ToString("D2")+".png"));
    }
    static IEnumerable<float> Seconds(float seconds)
    {float until=Time.time+seconds;while(Time.time<until)yield return .01f;}
    static Dictionary<string,int> PoolCounts()
    {
        var entries=(Dictionary<GameObject,GameObject>)Get(PoolManager.Instance,"instanceToPrefab");
        return entries.Where(p=>p.Key!=null&&AssetDatabase.GetAssetPath(p.Value).StartsWith(PlayerReadabilityAuthoring.Vfx))
            .GroupBy(p=>AssetDatabase.GetAssetPath(p.Value)).ToDictionary(g=>g.Key,g=>g.Count());
    }
    static IEnumerable<float> Shoot(WeaponTreeType tree)
    {
        var wc=player.GetComponent<PlayerWeaponController>();wc.EquipWeapon(tree);yield return .3f;
        stage="weapon-"+tree;Time.timeScale=.35f;
        for(int attempt=0;attempt<3;attempt++)
        {
            GameObject target;
            if(Dir.Contains("impacts"))
            {
                target=new GameObject("QA invisible collision fixture");target.layer=10;target.transform.position=player.transform.position+Vector3.right*3;
                target.AddComponent<BoxCollider2D>().size=new Vector2(.2f,3);Physics2D.SyncTransforms();
            }
            else target=PoolManager.Instance.Get(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/PF_Meteor_Small_1.prefab"),player.transform.position+Vector3.right*3,Quaternion.identity);
            var rb=target.GetComponent<Rigidbody2D>();if(rb!=null)rb.linearVelocity=Vector2.zero;
            desiredAim=Camera.main.WorldToScreenPoint(target.transform.position);desiredFire=true;
            foreach(var d in Seconds(tree==WeaponTreeType.Sniper?1.25f:.6f))yield return d;
            desiredFire=false;foreach(var d in Seconds(.5f))yield return d;
            if(Dir.Contains("impacts"))Object.Destroy(target);else if(target!=null&&target.activeSelf)PoolManager.Instance.Release(target);
        }
        Time.timeScale=1;foreach(var d in Capture("shoot-"+tree))yield return d;stage=null;
    }
    static IEnumerable<float> Settlement()
    {
        yield return 3;var result=Object.FindFirstObjectByType<RunResultPanelUI>();if(result!=null)result.Close();
        foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        Require(Object.FindObjectsByType<PhaseCombatVfx>(FindObjectsSortMode.None).All(x=>!x.IsVisible),"No lingering attached Curse or muzzle in Settlement");
    }
    static IEnumerable<float> Check()
    {
        foreach(var d in Until(()=>PermanentProgress.Instance!=null&&SceneFlowManager.Instance!=null,"Boot ready"))yield return d;
        Note("Assisted production Play Mode: disposable save, tutorial flag/dialogue advance, virtual input, invulnerability except deliberate damage/death, pooled meteor/pickup fixtures, slow-motion captures, save-snapshot Curse removal.");
        PermanentProgress.Instance.TryMarkTutorialCompleted();SceneFlowManager.Instance.LoadSettlement();foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);foreach(var d in Scene("Expedition"))yield return d;foreach(var d in Dialogue())yield return d;
        Ready();MissingReferences();UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=Rendered;
        var body=(SpriteRenderer)Get(visual,"baseSpriteRenderer");Note("BODY world scale="+body.transform.lossyScale+" sprite="+AssetDatabase.GetAssetPath(body.sprite)+" collider="+player.GetComponent<Collider2D>().bounds.size);
        stage="idle";foreach(var d in Capture("01-idle"))yield return d;
        stage="movement";keys=new KeyboardState(UnityEngine.InputSystem.Key.D);yield return .5f;foreach(var d in Capture("02-movement"))yield return d;
        desiredDash=true;yield return .1f;desiredDash=false;foreach(var d in Capture("03-dash"))yield return d;keys=new KeyboardState();yield return .5f;
        var poolBefore=PoolCounts();Require(poolBefore.Count==6&&poolBefore.All(kv=>kv.Value>=8),"Six new effects prewarmed by production pool owner");
        foreach(var tree in new[]{WeaponTreeType.MachineGun,WeaponTreeType.Shotgun,WeaponTreeType.Sniper})foreach(var d in Shoot(tree))yield return d;
        foreach(var name in new[]{"MachineGun","Shotgun","Sniper"})Require(seen.Contains("Shot_Player_"+name+"_Flying")&&seen.Contains("VFX_Player_CompactMuzzle_"+name),"Production shot and muzzle "+name);
        foreach(var kind in new[]{"Light","Heavy","Precision"})Require(seen.Contains("VFX_Player_ShotImpact_"+kind),"Actual collision impact "+kind);
        var poolAfter=PoolCounts();foreach(var kv in poolBefore){Require(poolAfter[kv.Key]==kv.Value,"Stable prewarmed pool "+kv.Key);Note("POOL stable "+kv.Key+"="+kv.Value);}
        if(Dir.Contains("impacts"))
        {
            RunManager.Instance.CompleteRun(RunEndReason.EmergencyReturn);foreach(var d in Settlement())yield return d;
            Note("PASS isolated physical wall impacts and all six authored pools stable; no rendered target artwork");yield break;
        }
        stage="hit";Call(player,"SetInvincibleTime",0f);player.TakeDamage(1);foreach(var d in Capture("04-hit"))yield return d;Call(player,"SetInvincibleTime",9999f);
        var progress=PermanentProgress.Instance;var snapshot=progress.CreateSaveData();var trait=(TraitDefinition)Get(visual,"curseTraitDefinition");
        stage="curse-activation";sequenceFrame=0;Time.timeScale=.25f;
        Require(progress.TryAcquirePersistentStoryTrait(trait),"Actual Curse acquisition");Require(visual.CurseStage==PlayerVisualStateController.CursePresentationStage.Activation,"Activation boundary");
        foreach(var d in Seconds(.4f))yield return d;stage="curse-loop";foreach(var d in Capture("05-curse-loop"))yield return d;
        Require(visual.CurseStage==PlayerVisualStateController.CursePresentationStage.Loop,"Loop stable");
        Require(!((SpriteRenderer)Get(visual,"rectTraceRenderer")).enabled,"Trace yields to Curse");
        stage="curse-level";progress.RegisterCampaignBossDefeat(CampaignBossId.SectorAdministrator);Require(visual.CurseStage==PlayerVisualStateController.CursePresentationStage.Tick,"Real level update pulse");
        foreach(var d in Seconds(.3f))yield return d;
        stage="curse-shooting";player.GetComponent<PlayerWeaponController>().EquipWeapon(WeaponTreeType.MachineGun);desiredFire=true;keys=new KeyboardState(UnityEngine.InputSystem.Key.W);
        foreach(var d in Seconds(.6f))yield return d;foreach(var d in Capture("06-curse-moving-shooting"))yield return d;desiredFire=false;keys=new KeyboardState();
        stage="pickup";var pickup=PoolManager.Instance.Get(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/RewardPickup.prefab"),player.transform.position+Vector3.up*.8f,Quaternion.identity);
        foreach(var d in Capture("07-curse-pickup"))yield return d;foreach(var d in Seconds(.8f))yield return d;Require(!pickup.activeSelf,"Existing pickup collection remains functional");
        stage="curse-release";progress.LoadFromSave(snapshot);Require(visual.CurseStage==PlayerVisualStateController.CursePresentationStage.Release,"Real clear boundary via disposable profile restore");
        foreach(var d in Seconds(.4f))yield return d;Time.timeScale=1;Require(visual.CurseStage==PlayerVisualStateController.CursePresentationStage.Hidden,"Release complete");foreach(var d in Capture("08-curse-cleared"))yield return d;
        stage="death";progress.TryAcquirePersistentStoryTrait(trait);yield return .4f;
        Call(player,"SetInvincibleTime",0f);player.TakeDamage(10000);Require(player.IsDead,"Real death");
        Require(visual.CurseStage==PlayerVisualStateController.CursePresentationStage.Hidden&&!((SpriteRenderer)Get(visual,"rectTraceRenderer")).enabled,"Immediate death presentation cleanup");
        foreach(var d in Capture("09-death-cleanup"))yield return d;stage=null;
        foreach(var d in Settlement())yield return d;foreach(var d in Capture("10-settlement"))yield return d;
        progress.LoadFromSave(snapshot);RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);foreach(var d in Scene("Expedition"))yield return d;foreach(var d in Dialogue())yield return d;Ready();
        Require(visual.CurseStage==PlayerVisualStateController.CursePresentationStage.Hidden,"Fresh non-Curse reentry");MissingReferences();foreach(var d in Capture("11-reentry"))yield return d;
        progress.TryAcquirePersistentStoryTrait(trait);yield return .4f;RunManager.Instance.CompleteRun(RunEndReason.EmergencyReturn);
        Require(visual.CurseStage==PlayerVisualStateController.CursePresentationStage.Hidden,"Run-ended clears attached VFX");foreach(var d in Settlement())yield return d;
        SceneFlowManager.Instance.LoadTutorial();foreach(var d in Scene("Tutorial"))yield return d;foreach(var d in Dialogue())yield return d;Ready();
        stage="tutorial";foreach(var d in Capture("12-tutorial"))yield return d;MissingReferences();stage=null;
        SceneFlowManager.Instance.LoadSettlement();foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        File.WriteAllLines(Dir+"observed-art.txt",seen.OrderBy(x=>x));Note("PASS idle/movement/Dash, three weapon families and collision impacts, hit, Curse apply/level/loop/remove, pickup, death, run end, reentry, Tutorial/Settlement cleanup");
    }
}
