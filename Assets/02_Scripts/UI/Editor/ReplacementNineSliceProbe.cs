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
public static class ReplacementNineSliceProbe
{
    const string Key="ReplacementNineSlice.Probe";
    static string Dir => SessionState.GetString("ReplacementNineSlice.Output", "Logs/ReplacementNineSlice/Native/Attempt-1/");
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly List<string> notes=new List<string>(), errors=new List<string>(), audio=new List<string>();
    static IEnumerator<float> sequence;
    static double next, deadline;
    static bool finishing;
    static Camera camera;
    static RenderTexture target;
    static PlayerHealth player;
    static InputSettings.UpdateMode previousInputUpdate;
    static ReplacementNineSliceProbe()
    {
        EditorApplication.playModeStateChanged+=Changed;
        if(SessionState.GetBool(Key,false)) Application.logMessageReceived+=Logged;
    }
    public static void RunTutorial() { SessionState.SetBool("ReplacementNineSlice.Tutorial",true); Run(); }
    public static void Run()
    {
        ApprovedVisualIntegration.Guard();
        int attempt=1;while(Directory.Exists("Logs/ReplacementNineSlice/Native/Attempt-"+attempt))attempt++;
        SessionState.SetString("ReplacementNineSlice.Output","Logs/ReplacementNineSlice/Native/Attempt-"+attempt+"/");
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
        if(name.Contains("replacement-"))
        {
            var group=(CanvasGroup)Get(Object.FindFirstObjectByType<InteractionPromptUI>(),"lootEntranceGroup");
            Note(name+" scale="+group.transform.localScale.x+" alpha="+group.alpha);
        }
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
    static InteractionPromptUI prompt;
    static GameObject panel;
    static Image panelImage;
    static CanvasGroup panelGroup;
    static Sprite sourceSprite;
    static IEnumerable<float> Check()
    {
        foreach(var d in Until(()=>PermanentProgress.Instance!=null&&SceneFlowManager.Instance!=null,"Boot ready"))yield return d;
        Note("Read-only production verification. Disposable save, fixture pickups, assisted positioning/invulnerability. Real entrance tween held at authored timestamps for native captures. No production authoring.");
        PermanentProgress.Instance.TryMarkTutorialCompleted();
        SceneFlowManager.Instance.LoadSettlement();foreach(var d in Scene("Settlement"))yield return d;
        foreach(var d in Dialogue())yield return d;
        RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);
        foreach(var d in Scene("Expedition"))yield return d;foreach(var d in Dialogue())yield return d;
        yield return .4f;
        player=Object.FindFirstObjectByType<PlayerHealth>();Call(player,"SetInvincibleTime",9999f);
        prompt=Object.FindFirstObjectByType<InteractionPromptUI>();
        panel=(GameObject)Get(prompt,"lootDetailRoot");panelImage=panel.GetComponent<Image>();panelGroup=(CanvasGroup)Get(prompt,"lootEntranceGroup");sourceSprite=panelImage.sprite;
        Describe();
        var controller=player.GetComponent<PlayerReinforcementController>();
        var definitions=AssetDatabase.FindAssets("t:ReinforcementDefinition",new[]{"Assets/02_Scripts/Config/ReinforcementDefinition"})
            .Select(g=>AssetDatabase.LoadAssetAtPath<ReinforcementDefinition>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(d=>d!=null).OrderBy(d=>Summary(d).Length+d.DisplayName.Length).ToArray();
        var shortDefinition=definitions.First();var longDefinition=definitions.Last();
        Note("SHORT source="+AssetDatabase.GetAssetPath(shortDefinition)+" characters="+Summary(shortDefinition).Length);
        Note("LONG source="+AssetDatabase.GetAssetPath(longDefinition)+" characters="+Summary(longDefinition).Length);
        // Both content cases must show an actual old/new comparison, not an already-owned item.
        var equippedDefinition=definitions.First(d=>d!=shortDefinition&&d!=longDefinition);
        controller.EquipWithoutDropping(equippedDefinition);
        Note("EQUIPPED source="+AssetDatabase.GetAssetPath(equippedDefinition));
        var origin=player.transform.position;var pickup=Pickup(shortDefinition,origin+Vector3.up*3);
        foreach(var d in Until(()=>!panel.activeSelf,"closed panel"))yield return d;
        Verify("closed",false);foreach(var d in Capture("01-closed"))yield return d;
        Move(pickup.transform.position+Vector3.down*.4f);
        foreach(var d in Until(()=>panel.activeSelf,"replacement opens from proximity"))yield return d;
        yield return .25f;
        Call(prompt,"SetLootDetailVisible",false);Call(prompt,"SetLootDetailVisible",true);
        Call(prompt,"RefreshPromptText",pickup);
        var tween=(Sequence)Get(prompt,"lootEntrance");
        foreach(var sample in new[]{0f,.03f,.09f})
        {
            tween.Goto(sample,false);yield return .04f;
            string label=sample==0?"02-scale-start":sample==.03f?"03-opening":"04-mid-scale";
            Verify(label,true);foreach(var d in Capture(label))yield return d;
        }
        tween.Play();yield return .3f;Verify("settled-short",true);
        Require(panel.transform.localScale==Vector3.one&&Mathf.Approximately(panelGroup.alpha,1),"settled scale and alpha one");
        foreach(var d in Capture("05-settled-short"))yield return d;
        // The actual existing longest reinforcement summary stresses the same panel, not synthetic art or a new UI.
        pickup.Initialize(longDefinition,-1,0);yield return .25f;
        Verify("settled-long",true);foreach(var d in Capture("06-settled-long"))yield return d;
        int acknowledgements=0;controller.AcquisitionAcknowledged+=_=>acknowledgements++;
        var previous=controller.EquippedDefinition;int charges=controller.CurrentCharges;
        pickup.Interact(player.gameObject);yield return .12f;
        Require(acknowledgements==1&&controller.EquippedDefinition==longDefinition,"one actual swap acknowledgement");
        Require(pickup.ReinforcementDefinition==previous&&pickup.StoredCharges==charges,"old item and charges preserved in same pickup");
        Verify("after-swap",true);foreach(var d in Capture("07-after-swap"))yield return d;
        // Reopening must retain one entrance owner and return to the same final geometry.
        for(int i=0;i<3;i++)
        {
            Move(origin+Vector3.down*5);
            foreach(var d in Until(()=>!panel.activeSelf,"repeat closes "+i))yield return d;
            Move(pickup.transform.position+Vector3.down*.4f);
            foreach(var d in Until(()=>panel.activeSelf,"repeat opens "+i))yield return d;
        }
        yield return .3f;Verify("reopened",true);Require(Get(prompt,"lootEntrance")==null,"repeated opening has no stale tween");
        Move(origin+Vector3.down*5);yield return .3f;Verify("closed-after-swap",false);
        foreach(var d in Capture("08-closed-cleanup"))yield return d;
        Note("PASS all replacement geometry/content/callback checks. Broader presentation was not changed.");
    }
    static string Summary(ReinforcementDefinition definition)
        =>(string)typeof(InteractionPromptUI).GetMethod("BuildReinforcementSummary",BindingFlags.Static|BindingFlags.NonPublic)
            .Invoke(null,new object[]{definition,definition.MaxCharges});
    static void Describe()
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sourceSprite));
        Note("SPRITE "+AssetDatabase.GetAssetPath(sourceSprite)+" size="+sourceSprite.rect.size+" PPU="+sourceSprite.pixelsPerUnit+" border="+sourceSprite.border);
        Note("IMAGE type="+panelImage.type+" preserveAspect="+panelImage.preserveAspect+" multiplier="+panelImage.pixelsPerUnitMultiplier+" filtering="+importer.filterMode+" compression="+importer.textureCompression);
        for(var t=panel.transform;t!=null;t=t.parent)
        {
            Note("PARENT "+t.name+" scale="+t.localScale+" rect="+(t is RectTransform r?r.rect.ToString():"none"));
            var canvas=t.GetComponent<Canvas>();if(canvas!=null)Note("CANVAS "+canvas.renderMode+" scaleFactor="+canvas.scaleFactor+" referencePPU="+canvas.referencePixelsPerUnit);
            var scaler=t.GetComponent<CanvasScaler>();if(scaler!=null)Note("SCALER mode="+scaler.uiScaleMode+" reference="+scaler.referenceResolution+" match="+scaler.matchWidthOrHeight);
            var layout=t.GetComponent<LayoutGroup>();var fitter=t.GetComponent<ContentSizeFitter>();
            Note("LAYOUT "+t.name+" group="+(layout!=null?layout.GetType().Name+" enabled="+layout.enabled:"none")+" fitter="+(fitter!=null?fitter.enabled.ToString():"none"));
        }
    }
    static void Verify(string stage,bool visible)
    {
        Require(panel.activeSelf==visible,stage+" visibility");
        Require(panelImage.sprite==sourceSprite&&panelImage.overrideSprite==sourceSprite,stage+" no runtime frame swap");
        Require(panelImage.type==Image.Type.Sliced,stage+" sliced Image");
        var border=ReplacementNineSliceTests.MeshBorder(panelImage);
        Require(Vector2.Distance(border,new Vector2(24,24))<.001f,stage+" 24x24 corner patch");
        var scale=panel.transform.lossyScale;
        Require(Mathf.Abs(scale.x-scale.y)<.001f,stage+" uniform scale");
        var texts=panel.GetComponentsInChildren<TMP_Text>().Where(t=>t.isActiveAndEnabled).ToArray();
        foreach(var t in texts)t.ForceMeshUpdate();
        Require(!texts.Any(t=>t.isTextOverflowing),stage+" no TMP overflow: "+string.Join(",",texts.Where(t=>t.isTextOverflowing).Select(t=>t.name)));
        Note("GEOMETRY "+stage+" rect="+panelImage.rectTransform.rect+" localScale="+panel.transform.localScale.ToString("F4")+" alpha="+panelGroup.alpha.ToString("F4")+" localBorder="+border+" screenBorder="+(border*scale.x)+" activeText="+texts.Length+" TMPoverflow=0");
    }
}
