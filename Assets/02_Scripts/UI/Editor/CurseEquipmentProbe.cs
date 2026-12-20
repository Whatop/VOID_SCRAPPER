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
public static class CurseEquipmentProbe
{
    const string Key="CurseEquipment.Probe";
    static string Dir => SessionState.GetString("CurseEquipment.Output", "Logs/CurseEquipmentPresentation/Probe/");
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly List<string> notes=new List<string>(), errors=new List<string>(), audio=new List<string>();
    static IEnumerator<float> sequence;
    static double next, deadline;
    static bool finishing;
    static PlayerHealth player;
    static InputSettings.UpdateMode previousInputUpdate;
    static CurseEquipmentProbe()
    {
        EditorApplication.playModeStateChanged+=Changed;
        if(SessionState.GetBool(Key,false)) Application.logMessageReceived+=Logged;
    }
    public static void Run(string label)
    {
        ApprovedVisualIntegration.Guard();
        SessionState.SetString("CurseEquipment.Output", "Logs/CurseEquipmentPresentation/"+label+"/");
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
            SessionState.SetBool(Key,false); CurseEquipmentValidation.Restore();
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
            n[0]=new UnityEngine.LowLevel.PlayerLoopSystem{type=typeof(CurseEquipmentProbe),updateDelegate=Feed};Array.Copy(old,0,n,1,old.Length);loop.subSystemList[i].subSystemList=n;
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
    static IEnumerable<float> Seconds(float seconds)
    {float until=Time.time+seconds;while(Time.time<until)yield return .01f;}
    static IEnumerable<float> Settlement()
    {
        yield return 3;var result=Object.FindFirstObjectByType<RunResultPanelUI>();if(result!=null)result.Close();
        foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        Require(Object.FindObjectsByType<PhaseCombatVfx>(FindObjectsSortMode.None).All(x=>!x.IsVisible),"No lingering attached Curse or muzzle in Settlement");
    }

    static void Layout(PlayerBuildStatusPanelUI panel)
    {
        Canvas.ForceUpdateCanvases();
        foreach(string[] pair in new[]{new[]{"activeIconImage","activeNameText"},new[]{"activeChargeText","activeStateText"},new[]{"activeStateText","activeFieldDropButton"},new[]{"selectedPassiveIconImage","selectedPassiveNameText"},new[]{"selectedPassiveIconImage","selectedPassiveRarityText"},new[]{"selectedPassiveLevelText","selectedPassiveRarityText"}}) {
            var a=((Component)Get(panel,pair[0])).transform as RectTransform;var b=((Component)Get(panel,pair[1])).transform as RectTransform;
            Require(!RectOf(a).Overlaps(RectOf(b)),"Separated "+pair[0]+" / "+pair[1]);
        }
        foreach(var slot in (List<BuildStatusSlotButtonUI>)Get(panel,"passiveSlotInstances")) {
            var icon=((Image)Get(slot,"iconImage")).rectTransform;
            Require(!RectOf(icon).Overlaps(RectOf(((TMP_Text)Get(slot,"kindText")).rectTransform)),"Storage icon / label separate");
        }
        Note("PASS visible icon/text regions separate; detail header, metadata row and Current Active footer");
    }
    static Rect RectOf(RectTransform t){var c=new Vector3[4];t.GetWorldCorners(c);return new Rect(c[0],c[2]-c[0]);}
    static void Language(string value)
    {
        typeof(GameSettingsRuntime).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
        typeof(GameSettingsRuntime).GetField("languageCode",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,value);
        Set(Object.FindFirstObjectByType<VoidScrapperLocalizationService>(),"currentLanguageCode",value);
    }
    static IEnumerable<float> Inventory()
    {
        var run=RunManager.Instance.CurrentRun;var store=RunRuntimeTraitStore.Instance;
        var catalog=AssetDatabase.LoadAssetAtPath<TraitCatalog>("Assets/02_Scripts/Config/Catalog/TraitCatalog_Main.asset");
        foreach(var trait in catalog.TraitDefinitions.Where(t=>t!=null&&t.IsAvailableFor(WeaponTreeType.MachineGun))) {
            run.AddTrait(trait.TraitId);store.AddOrUpgrade(trait);
        }
        var curseTrait=(TraitDefinition)Get(visual,"curseTraitDefinition");
        PermanentProgress.Instance.TryAcquirePersistentStoryTrait(curseTrait);
        var active=AssetDatabase.FindAssets("t:ReinforcementDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>(AssetDatabase.GUIDToAssetPath(g))).Where(t=>t.CanUseFor(WeaponTreeType.MachineGun)).OrderByDescending(t=>t.Description.Length).First();
        player.GetComponent<PlayerReinforcementController>().EquipWithoutDropping(active,1);
        var menu=Object.FindFirstObjectByType<ExpeditionMenuController>();var panel=(PlayerBuildStatusPanelUI)Get(menu,"inventoryPanel");
        foreach(var language in new[]{"ko","en"}) {
            Language(language);menu.OpenInventory();panel.ShowEquipmentTab();yield return .3f;
            Require(menu.IsOpen,"Production inventory opened");Call(panel,"SelectPassive",0);Layout(panel);
            foreach(var d in Capture("inventory-"+language+"-current-active"))yield return d;
            var entries=(System.Collections.IList)Get(panel,"passiveEntries");int longest=0,curseIndex=-1;float length=0;
            for(int i=0;i<entries.Count;i++){
                var trait=(TraitDefinition)entries[i].GetType().GetField("trait").GetValue(entries[i]);
                Call(panel,"SelectPassive",i);Canvas.ForceUpdateCanvases();
                var textHeight=((TMP_Text)Get(panel,"selectedPassiveDescriptionText")).preferredHeight+((TMP_Text)Get(panel,"selectedPassiveEffectText")).preferredHeight;
                if(textHeight>length){longest=i;length=textHeight;}
                if(trait!=null&&trait.TraitId==curseTrait.TraitId)curseIndex=i;
                foreach(var t in panel.GetComponentsInChildren<TMP_Text>(false)){t.ForceMeshUpdate();Require(!t.isTextOverflowing,"All equipment content overflow check "+language+" "+i+" "+t.name);}
            }
            Note("Checked "+entries.Count+" actual equipment entries in "+language+"; longest detail text height="+length);

            Call(panel,"SelectPassive",longest);yield return .2f;Layout(panel);
            foreach(var d in Capture("inventory-"+language+"-long-detail"))yield return d;
            var scroll=(ScrollRect)Get(panel,"equipmentDetailScrollRect");scroll.verticalNormalizedPosition=0;yield return .2f;
            foreach(var d in Capture("inventory-"+language+"-detail-bottom"))yield return d;
            var activeScroll=(ScrollRect)Get(panel,"activeEffectsScrollRect");activeScroll.verticalNormalizedPosition=0;yield return .2f;
            foreach(var d in Capture("inventory-"+language+"-active-effect"))yield return d;
            if(curseIndex>=0){Call(panel,"SelectPassive",curseIndex);yield return .2f;Layout(panel);foreach(var d in Capture("inventory-"+language+"-curse-badge"))yield return d;}
            var list=(List<BuildStatusSlotButtonUI>)Get(panel,"passiveSlotInstances");var ids=list.Select(x=>x.GetInstanceID()).ToArray();
            for(int i=0;i<20;i++){var slot=list[i%entries.Count];slot.Button.onClick.Invoke();Require(slot==list[i%entries.Count],"Actual button selection");}
            menu.Close();menu.OpenInventory();yield return .2f;
            Require(ids.SequenceEqual(((List<BuildStatusSlotButtonUI>)Get(panel,"passiveSlotInstances")).Select(x=>x.GetInstanceID())),"Slot instances stable over selection/reopen");
            Layout(panel);foreach(var d in Capture("inventory-"+language+"-reopened"))yield return d;
            menu.Close();yield return .2f;
        }
        Note("PASS production menu callbacks / repeated selection / reopen / storage instances stable; long authored content both languages");
    }
    static IEnumerable<float> BoundaryReference()
    {
        var boundary=Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Single(p=>p.name=="Boundary_Top");
        var renderer=boundary.GetComponent<ParticleSystemRenderer>();var main=boundary.main;
        Note("Boundary_Top actual production reference: lifetime="+main.startLifetime.constantMin+".."+main.startLifetime.constantMax+
            "; size="+main.startSize.constantMin+".."+main.startSize.constantMax+"; drift="+boundary.velocityOverLifetime.y.constant+
            "; noise="+boundary.noise.strength.constant+"; shader="+renderer.sharedMaterial.shader.name+"; renderer="+renderer.renderMode);
        File.WriteAllLines(Dir+"boundary-reference.txt",boundary.sizeOverLifetime.size.curve.keys.Select(k=>"size age="+k.time+" value="+k.value)
            .Concat(boundary.colorOverLifetime.color.gradient.alphaKeys.Select(k=>"alpha age="+k.time+" value="+k.alpha)));
        Vector3 original=player.transform.position;
        Move(boundary.transform.position-Vector3.up*1.5f);yield return 1.2f;
        foreach(var d in Capture("00-boundary-top-reference"))yield return d;
        Move(original);yield return 1.2f;
    }
    static IEnumerable<float> Check()
    {
        foreach(var d in Until(()=>PermanentProgress.Instance!=null&&SceneFlowManager.Instance!=null,"Boot ready"))yield return d;
        Note("Assisted actual Boot > Settlement > Expedition: disposable save, invulnerability, authored equipment grants, dialogue advance, time-scaled presentation captures. No production save writes.");
        var progress=PermanentProgress.Instance;progress.TryMarkTutorialCompleted();SceneFlowManager.Instance.LoadSettlement();foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);foreach(var d in Scene("Expedition"))yield return d;foreach(var d in Dialogue())yield return d;
        Ready();MissingReferences();foreach(var d in BoundaryReference())yield return d;var snapshot=progress.CreateSaveData();var trait=(TraitDefinition)Get(visual,"curseTraitDefinition");
        var squares=(ParticleSystem)Get(visual,"curseStatusParticles");int instance=squares.GetInstanceID();
        foreach(var d in Capture("01-no-curse"))yield return d;
        Time.timeScale=.15f;progress.TryAcquirePersistentStoryTrait(trait);
        foreach(var d in Capture("02-curse-activation"))yield return d;
        foreach(var d in Seconds(.4f))yield return d;
        for(int i=0;i<4;i++){foreach(var d in Capture("03-curse-hover-"+i))yield return d;foreach(var d in Seconds(.35f))yield return d;}
        Require(squares.particleCount==5,"Exactly five reusable fragments");Require(!((PhaseCombatVfx)Get(visual,"curseStatusVfx")).gameObject.activeSelf,"Old outline inactive");
        Require(!((SpriteRenderer)Get(visual,"rectTraceRenderer")).enabled,"Neutral trace suppressed");
        progress.RegisterCampaignBossDefeat(CampaignBossId.SectorAdministrator);Require(visual.CurseStage==PlayerVisualStateController.CursePresentationStage.Tick,"Real level acknowledgement");
        foreach(var d in Capture("04-curse-level-change"))yield return d;
        Time.timeScale=1;desiredFire=true;keys=new KeyboardState(UnityEngine.InputSystem.Key.D);yield return .5f;foreach(var d in Capture("05-curse-moving-firing"))yield return d;desiredFire=false;keys=new KeyboardState();
        Time.timeScale=.15f;progress.LoadFromSave(snapshot);foreach(var d in Capture("06-curse-release"))yield return d;foreach(var d in Seconds(.4f))yield return d;Time.timeScale=1;
        Require(squares.particleCount==0,"Removed Curse clears particles");foreach(var d in Capture("07-curse-removed"))yield return d;
        for(int i=0;i<12;i++){progress.TryAcquirePersistentStoryTrait(trait);yield return .04f;progress.LoadFromSave(snapshot);yield return .35f;}
        Require(squares.GetInstanceID()==instance&&squares.particleCount==0,"Stable attached particle owner over twelve cycles");
        foreach(var d in Inventory())yield return d;
        progress.TryAcquirePersistentStoryTrait(trait);yield return .4f;Call(player,"SetInvincibleTime",0f);player.TakeDamage(10000);
        Require(player.IsDead&&squares.particleCount==0,"Death immediately clears particles");foreach(var d in Capture("08-death-cleanup"))yield return d;
        foreach(var d in Settlement())yield return d;foreach(var d in Capture("09-settlement-cleanup"))yield return d;
        progress.LoadFromSave(snapshot);RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);foreach(var d in Scene("Expedition"))yield return d;foreach(var d in Dialogue())yield return d;Ready();
        Require(visual.CurseStage==PlayerVisualStateController.CursePresentationStage.Hidden,"New run clean");MissingReferences();foreach(var d in Capture("10-reentry-clean"))yield return d;
        progress.TryAcquirePersistentStoryTrait(trait);yield return .4f;RunManager.Instance.CompleteRun(RunEndReason.EmergencyReturn);
        Require(((ParticleSystem)Get(visual,"curseStatusParticles")).particleCount==0,"Run end clears fragments");foreach(var d in Settlement())yield return d;
        Note("PASS Curse real apply/level/remove, five stable fragments, twelve repeats, trace priority, death/run/scene cleanup; production inventory spacing, scrolling and callbacks");
    }
}
