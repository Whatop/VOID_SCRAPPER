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

// Explicit opt-in fixture: real Boot/Expedition Play Mode, disposable save, no saved scene writes.
[InitializeOnLoad]
public static class RegionPresentationProbe
{
    const string Key="RegionPresentation.Probe";
    static string Dir => SessionState.GetString("RegionPresentation.Output", "Logs/RegionPresentation/Native/Attempt-1/");
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly List<string> notes=new List<string>(), errors=new List<string>(), audio=new List<string>();
    static IEnumerator<float> sequence;
    static double next, deadline;
    static bool finishing;
    static Camera camera;
    static RenderTexture target;
    static PlayerHealth player;
    static InputSettings.UpdateMode previousInputUpdate;
    static RegionPresentationProbe()
    {
        EditorApplication.playModeStateChanged+=Changed;
        if(SessionState.GetBool(Key,false)) Application.logMessageReceived+=Logged;
    }
    public static void RunTutorial() { SessionState.SetBool("RegionPresentation.Tutorial",true); Run(); }
    public static void Run()
    {
        ApprovedVisualIntegration.Guard();
        int attempt=1;while(Directory.Exists("Logs/RegionPresentation/Native/Attempt-"+attempt))attempt++;
        SessionState.SetString("RegionPresentation.Output","Logs/RegionPresentation/Native/Attempt-"+attempt+"/");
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
            Application.runInBackground=true;previousInputUpdate=InputSystem.settings.updateMode;InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually; sequence=Check().GetEnumerator(); deadline=EditorApplication.timeSinceStartup+900;
            EditorApplication.update+=Tick;
        }
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            InputSystem.settings.updateMode=previousInputUpdate;
            Note("Console errors including teardown="+errors.Count); Flush();
            SessionState.SetBool(Key,false); EditorApplication.Exit(errors.Count==0?0:1);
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
    static void Set(object o,string field,object value)=>o.GetType().GetField(field,Flags).SetValue(o,value);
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
    static void BindCamera() { camera=Camera.main; }
    static IEnumerable<float> Capture(string name)
    {
        if(Screen.width!=480||Screen.height!=270)
        {
            Note("Restoring QA GameView size from "+Screen.width+"x"+Screen.height);
            typeof(CommonPresentationProbe).GetMethod("SetNativeGameView",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
            foreach(var d in Until(()=>Screen.width==480&&Screen.height==270,"Native GameView restored"))yield return d;
        }
        var view=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));view.Repaint();
        // Wait for real rendered frames, not only editor wall time, before reading the GameView.
        int ready=Time.renderedFrameCount+2;
        foreach(var d in Until(()=>Time.renderedFrameCount>=ready,"Rendered "+name))yield return d;
        Canvas.ForceUpdateCanvases();
        if(name.Contains("replacement-"))
        {
            var group=(CanvasGroup)Get(Object.FindFirstObjectByType<InteractionPromptUI>(),"lootEntranceGroup");
            Note(name+" scale="+group.transform.localScale.x+" alpha="+group.alpha);
        }
        foreach(var modal in Object.FindObjectsByType<ExpeditionTravelConfirmationUI>(FindObjectsSortMode.None))
            if(modal.IsOpen)Note(name+" "+modal.GetType().Name+" scale="+((GameObject)Get(modal,"panelRoot")).transform.localScale.x+" alpha="+((CanvasGroup)Get(modal,"canvasGroup")).alpha);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Dir+"Rendered/"+name+".png"));
        var texts=Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Where(t=>t.isActiveAndEnabled&&!string.IsNullOrWhiteSpace(t.text)).ToArray();
        File.WriteAllLines(Dir+"Rendered/"+name+"-text.txt",texts.Select(t=>t.name+" overflow="+t.isTextOverflowing+" "+t.text.Replace('\n','|')));
        Note("CAPTURE actual GameView "+name+" "+Screen.width+"x"+Screen.height);
        Require(Screen.width==480&&Screen.height==270,"Native GameView must be 480x270");
        foreach(var d in Until(()=>File.Exists(Dir+"Rendered/"+name+".png"),"Saved "+name))yield return d;
    }
    static object Call(object o,string method,params object[] args)
    {for(var t=o.GetType();t!=null;t=t.BaseType){var m=t.GetMethod(method,Flags);if(m!=null)return m.Invoke(o,args);}throw new Exception(method);}
    static void Move(Vector3 position) { player.transform.position=position;player.GetComponent<Rigidbody2D>().position=position;player.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero; }
    const string Common="Assets/02_Scripts/Config/ReinforcementDefinition/Common/";
    static ReinforcementDefinition Def(string name)=>AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>(Common+name+".asset");
    static ReinforcementPickup Pickup(ReinforcementDefinition def, Vector3 position)
    {
        string path=AssetDatabase.GUIDToAssetPath("68a782fdd93f485418b72f76aa265798");
        var p=PoolManager.Instance.Get(AssetDatabase.LoadAssetAtPath<GameObject>(path),position,Quaternion.identity).GetComponent<ReinforcementPickup>();
        p.Initialize(def,-1,0);return p;
    }
    static IEnumerable<float> Check()
    {
        foreach(var d in Until(()=>PermanentProgress.Instance!=null&&SceneFlowManager.Instance!=null,"Boot initialized"))yield return d;
        Note("Disposable save; assisted objective completion, fixture pickups, regional unlocks and invulnerability. Not a normal full campaign. Entrance screenshots hold the real tween at 60 ms; Dash/Hit snapshots briefly hold gameplay time, then resume for cleanup checks.");
        SceneFlowManager.Instance.LoadTutorial();foreach(var d in Scene("Tutorial"))yield return d;
        foreach(var d in Dialogue())yield return d;
        foreach(var d in Capture("01-tutorial"))yield return d;yield return .3f;
        Require(!Object.FindObjectsByType<ExpeditionOperationController>(FindObjectsSortMode.None).Any(o=>(bool)Get(o,"enableRunBriefing")),"Tutorial has no added Operation briefing");
        PermanentProgress.Instance.TryMarkTutorialCompleted();
        SceneFlowManager.Instance.LoadSettlement();foreach(var d in Scene("Settlement"))yield return d;
        foreach(var d in Dialogue())yield return d;foreach(var d in Capture("02-settlement-before-run"))yield return d;yield return .3f;
        RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);
        foreach(var d in Until(()=>SceneManager.GetActiveScene().name=="Expedition","Expedition scene"))yield return d;
        yield return .05f;foreach(var d in Capture("03-entry-before-briefing"))yield return d;yield return .1f;
        foreach(var d in Until(()=>DialogueManager.isConversationActive&&DialogueManager.lastConversationStarted==ExpeditionOperationController.BriefingConversation,"Operator briefing"))yield return d;
        yield return 1.7f;foreach(var d in Capture("04-operator-communication"))yield return d;yield return .3f;
        foreach(var d in Dialogue())yield return d;
        foreach(var d in Scene("Expedition"))yield return d;
        player=Object.FindFirstObjectByType<PlayerHealth>();Require(player!=null,"Production player");
        player.SetMinimumHealthFloor(1f);Call(player,"SetInvincibleTime",9999f);
        var run=RunManager.Instance.CurrentRun;var op=Object.FindFirstObjectByType<ExpeditionOperationController>();
        Require(run.RecoveryOperationAssigned&&run.RecoveryOperationBriefed,"One run operation established and briefed");
        foreach(var d in Capture("05-region-a-objective"))yield return d;yield return .3f;
        var trace=player.GetComponent<PlayerVisualStateController>();foreach(var d in Capture("06-player-idle"))yield return d;yield return .3f;
        Require(player.GetComponent<PlayerDash>().TryDash(),"Production Dash action");Time.timeScale=0;yield return .08f;foreach(var d in Capture("07-player-dash"))yield return d;yield return .15f;Time.timeScale=1;yield return .3f;
        Require(trace.RectTraceFrame<2,"Dash trace cleans to idle");
        Set(player,"invincibleTimer",0f);player.GetComponent<PlayerArmor>().SetArmor(0);
        player.TakeDamage(1);Time.timeScale=0;yield return .08f;foreach(var d in Capture("08-player-hit"))yield return d;yield return .15f;Time.timeScale=1;yield return .3f;
        Require(trace.RectTraceFrame<2,"Hit trace cleans to idle");Call(player,"SetInvincibleTime",9999f);
        var ctrl=player.GetComponent<PlayerReinforcementController>();
        var defs=AssetDatabase.FindAssets("t:ReinforcementDefinition",new[]{"Assets/02_Scripts/Config/ReinforcementDefinition/Common"}).Select(g=>AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>(AssetDatabase.GUIDToAssetPath(g))).Where(x=>x!=null).Take(2).ToArray();
        Require(defs.Length==2,"Existing reinforcement examples");ctrl.EquipWithoutDropping(defs[0]);
        var pickup=Pickup(defs[1],player.transform.position+Vector3.up*.4f);
        var prompt=Object.FindFirstObjectByType<InteractionPromptUI>();
        foreach(var d in Until(()=>((GameObject)Get(prompt,"lootDetailRoot")).activeSelf,"Replacement comparison visible"))yield return d;
        Call(prompt,"SetLootDetailVisible",false);Call(prompt,"SetLootDetailVisible",true);
        var lootTween=(Sequence)Get(prompt,"lootEntrance");lootTween.Goto(.06f,false);
        yield return .1f;foreach(var d in Capture("09-replacement-opening"))yield return d;yield return .15f;lootTween.Play();yield return .25f;foreach(var d in Capture("10-replacement-settled"))yield return d;yield return .2f;
        pickup.Interact(player.gameObject);yield return .2f;
        Require(ctrl.EquippedDefinition==defs[1]&&pickup.ReinforcementDefinition==defs[0],"Immediate swap retains old field item");
        Move(player.transform.position+Vector3.down*4);yield return .3f;
        var panel=Object.FindFirstObjectByType<PlayerBuildStatusPanelUI>(FindObjectsInactive.Include);
        var menu=Object.FindFirstObjectByType<ExpeditionMenuController>(FindObjectsInactive.Include);
        Set(panel,"passiveListMode",PassiveStorageListMode.CatalogWithOwnedCount);
        menu.OpenInventory();yield return .3f;panel.ShowEquipmentTab();yield return .3f;
        var slots=((System.Collections.IEnumerable)Get(panel,"passiveSlotInstances")).Cast<BuildStatusSlotButtonUI>().Where(s=>s.gameObject.activeInHierarchy).ToArray();
        Require(slots.Length>0,"Existing equipment list");var slot=slots[0];
        // Fixture drives the production presenter to cover focus/availability combinations independently of save ownership.
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        slot.SetOwned(true);slot.SetEquipped(false);slot.SetSelected(false);yield return .08f;foreach(var d in Capture("11-equipment-idle"))yield return d;yield return .2f;
        slot.SetSelected(true);yield return .08f;foreach(var d in Capture("12-equipment-selected"))yield return d;yield return .2f;
        slot.SetEquipped(true);slot.SetSelected(false);yield return .08f;foreach(var d in Capture("13-equipment-equipped"))yield return d;yield return .2f;
        slot.SetEquipped(false);slot.SetLocked(true);slot.SetSelected(false);yield return .08f;foreach(var d in Capture("14-equipment-locked"))yield return d;yield return .2f;
        int[] ids=slots.Select(s=>s.GetInstanceID()).ToArray();panel.RebuildPassiveSection();
        var refreshed=((System.Collections.IEnumerable)Get(panel,"passiveSlotInstances")).Cast<BuildStatusSlotButtonUI>().Take(ids.Length).Select(s=>s.GetInstanceID()).ToArray();
        Require(ids.SequenceEqual(refreshed),"Refresh reuses existing slot objects");menu.Close();yield return .3f;
        // Long-list behavior uses the actual ScrollRect/content and the same cached slots.
        menu.OpenInventory();panel.ShowEquipmentTab();yield return .2f;
        var scroll=(ScrollRect)Get(panel,"passiveScrollRect");
        Require(scroll!=null&&scroll.content.rect.height>scroll.viewport.rect.height,"Catalog remains scrollable");
        scroll.verticalNormalizedPosition=0f;yield return .15f;
        Require(scroll.verticalNormalizedPosition<.01f,"Equipment scroll reaches bottom");
        foreach(var d in Capture("14b-equipment-scroll-bottom"))yield return d;yield return .2f;
        scroll.verticalNormalizedPosition=1f;menu.Close();yield return .2f;
        Note("Equipment cached slots="+ids.Length+"; long-list scroll verified");
        int before=run.Wallet.PendingStabilizedAlloy;
        var wreck=Get(op,"targetHarvestObject") as HarvestObjectHealth;
        var field=Get(op,"targetFieldBase") as FieldBaseController;
        var evt=Get(op,"targetEventObject") as ExpeditionEventObject;
        if(wreck!=null)wreck.TakeDamage(999999);
        else if(field!=null)Call(field,"ResolveSecurityOffline");
        else if(evt!=null)Call(evt,"Finish",false);
        else throw new Exception("No existing operation objective target");
        yield return .25f;foreach(var d in Capture("15-operation-complete"))yield return d;yield return .2f;
        Require(run.RecoveryOperationCompleted,"Completion from actual target event");
        Require(run.Wallet.PendingStabilizedAlloy==before+1,"Existing authored alloy bonus applied once");
        Call(op,"CompleteOperation");Require(run.Wallet.PendingStabilizedAlloy==before+1,"Duplicate target callback cannot pay again");
        Note("Reward actual pending stabilized alloy: "+before+" -> "+run.Wallet.PendingStabilizedAlloy);
        menu.OpenInventory();yield return .3f;panel.ShowCargoTab();yield return .2f;foreach(var d in Capture("16-operation-reward-cargo"))yield return d;yield return .2f;menu.Close();
        var beacon=new GameObject("QA route beacon").AddComponent<ReturnBeacon>();Set(beacon,"requireBossDefeated",false);
        var safe=Object.FindFirstObjectByType<ReturnChoiceUI>();safe.Open(beacon);safe.Open(beacon);safe.Open(beacon);
        ((Button)Get(safe,"yesButton")).onClick.Invoke();Require(!RunManager.Instance.IsCompletingRun,"Entrance rejects early confirmation");
        var safeTween=(Sequence)Get(safe,"entranceTween");safeTween.Goto(.06f,false);
        yield return .1f;foreach(var d in Capture("17-safe-return-opening"))yield return d;yield return .15f;safeTween.Play();yield return .25f;foreach(var d in Capture("18-safe-return-settled"))yield return d;yield return .2f;
        ((Button)Get(safe,"yesButton")).onClick.Invoke();yield return .1f;((Button)Get(safe,"yesButton")).onClick.Invoke();
        yield return 3;var result=Object.FindFirstObjectByType<RunResultPanelUI>();if(result!=null)result.Close();
        foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        Require(!RunManager.Instance.HasActiveRun,"Safe Return ends run");foreach(var d in Capture("19-safe-return-settlement"))yield return d;yield return .2f;
        RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);foreach(var d in Scene("Expedition"))yield return d;
        foreach(var d in Dialogue())yield return d;
        player=Object.FindFirstObjectByType<PlayerHealth>();Call(player,"SetInvincibleTime",9999f);
        run=RunManager.Instance.CurrentRun;Require(!run.RecoveryOperationCompleted&&run.RecoveryOperationBriefed,"New run reset and fresh briefing");
        PermanentProgress.Instance.RegisterCampaignBossDefeat(CampaignBossId.SectorAdministrator);PermanentProgress.Instance.TryAuthorizeAnalyzedRegion();run.MarkBossDefeated();
        var portal=new GameObject("QA next route").AddComponent<WormholePortal>();var nextModal=Object.FindFirstObjectByType<WormholeChoiceUI>();
        nextModal.Open(portal);var routeTween=(Sequence)Get(nextModal,"entranceTween");routeTween.Goto(.06f,false);yield return .1f;foreach(var d in Capture("20-next-region-opening"))yield return d;yield return .15f;routeTween.Play();yield return .25f;foreach(var d in Capture("21-next-region-settled"))yield return d;yield return .2f;
        ((Button)Get(nextModal,"yesButton")).onClick.Invoke();
        foreach(var d in Until(()=>RunManager.Instance.CurrentRun.ExpeditionDepth==ExpeditionDepth.DeepZone1&&!SceneFlowManager.Instance.IsLoading,"Region B"))yield return d;
        yield return 2;player=Object.FindFirstObjectByType<PlayerHealth>();Call(player,"SetInvincibleTime",9999f);foreach(var d in Capture("22-region-b"))yield return d;yield return .3f;
        Require(run==RunManager.Instance.CurrentRun&&run.RecoveryOperationBriefed&&!DialogueManager.isConversationActive,"Same run / no repeated briefing");
        Call(RunManager.Instance,"PrepareNextRegionState",ExpeditionDepth.DeepZone2);SceneFlowManager.Instance.LoadExpedition();foreach(var d in Scene("Expedition"))yield return d;
        foreach(var d in Dialogue())yield return d;player=Object.FindFirstObjectByType<PlayerHealth>();Call(player,"SetInvincibleTime",9999f);foreach(var d in Capture("23-region-c"))yield return d;yield return .3f;
        Call(RunManager.Instance,"PrepareNextRegionState",ExpeditionDepth.FinalNetwork);SceneFlowManager.Instance.LoadExpedition();foreach(var d in Scene("Expedition"))yield return d;
        foreach(var d in Dialogue())yield return d;foreach(var d in Capture("24-final-region"))yield return d;yield return .3f;
        Call(RunManager.Instance,"PrepareNextRegionState",ExpeditionDepth.Normal);SceneFlowManager.Instance.LoadExpedition();foreach(var d in Scene("Expedition"))yield return d;
        foreach(var d in Capture("25-reentry-region-a"))yield return d;yield return .3f;
        var bg=Object.FindFirstObjectByType<SpaceBackgroundGenerator2D>();Require(bg.CurrentRegionPlate.name=="BG_RegionA","No stale Final background on re-entry");
        RunManager.Instance.CompleteRun(RunEndReason.EmergencyReturn);yield return 3;
        result=Object.FindFirstObjectByType<RunResultPanelUI>();if(result!=null)result.Close();foreach(var d in Scene("Settlement"))yield return d;
        Note("Accepted assisted flow complete; user save untouched; no production gameplay values changed.");
    }
}
