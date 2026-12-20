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
public static class ParallaxBackgroundProbe
{
    const string Key="ParallaxBackground.Probe";
    static string Dir => SessionState.GetString("ParallaxBackground.Output", "Logs/ParallaxBackground/Native/Attempt-1/");
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly List<string> notes=new List<string>(), errors=new List<string>(), audio=new List<string>();
    static IEnumerator<float> sequence;
    static double next, deadline;
    static bool finishing;
    static PlayerHealth player;
    static InputSettings.UpdateMode previousInputUpdate;
    static ParallaxBackgroundProbe()
    {
        EditorApplication.playModeStateChanged+=Changed;
        if(SessionState.GetBool(Key,false)) Application.logMessageReceived+=Logged;
    }
    public static void Run()
    {
        ApprovedVisualIntegration.Guard();
        int attempt=1;while(Directory.Exists("Logs/ParallaxBackground/Native/Attempt-"+attempt))attempt++;
        SessionState.SetString("ParallaxBackground.Output","Logs/ParallaxBackground/Native/Attempt-"+attempt+"/");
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
        Note("CAPTURE actual GameView "+name+" "+Screen.width+"x"+Screen.height);
        Require(Screen.width==480&&Screen.height==270,"Native GameView must be 480x270");
        foreach(var d in Until(()=>File.Exists(Dir+"Rendered/"+name+".png"),"Saved "+name))yield return d;
    }
    static object Call(object o,string method,params object[] args)
    {for(var t=o.GetType();t!=null;t=t.BaseType){var m=t.GetMethod(method,Flags);if(m!=null)return m.Invoke(o,args);}throw new Exception(method);}
    static void Move(Vector3 position) { player.transform.position=position;player.GetComponent<Rigidbody2D>().position=position;player.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero; }
    static SpaceBackgroundGenerator2D background;
    static SpriteRenderer[] Layers() => new[] { "farSpace", "midStars", "nearDebris" }
        .Select(n => (SpriteRenderer)Get(background, n)).ToArray();
    static void ValidateBackground(int identity)
    {
        background=Object.FindObjectsByType<SpaceBackgroundGenerator2D>(FindObjectsSortMode.None).Single();
        Require(background.UsesRegionParallax && background.CurrentRegionBackgroundIndex==identity,"region identity "+identity);
        var layers=Layers();
        Require(layers[0].transform.parent.GetComponentsInChildren<SpriteRenderer>().Count(r=>r.enabled)==3,"three active parallax renderers");
        foreach(var other in background.GetComponentsInChildren<SpriteRenderer>())
        {
            if(layers.Contains(other))continue;
            Note("OTHER background renderer "+other.name+" sprite="+(other.sprite!=null?other.sprite.name:"none")+" enabled="+other.enabled+" alpha="+other.color.a);
            Require(other.sprite==null||!other.enabled||other.color.a<=.001f,"no visible legacy renderer "+other.name);
        }
        Require(!((SpriteRenderer)Get(background,"regionPlate")).gameObject.activeInHierarchy,"old fixed plate hidden");
        var camera=Camera.main;Vector2 c=camera.transform.position;
        foreach(var layer in layers)
        {
            Require(layer.drawMode==SpriteDrawMode.Tiled&&layer.transform.localScale==Vector3.one,"unscaled repeating tile "+layer.name);
            var bounds=layer.bounds;Vector2 half=new Vector2(camera.orthographicSize*camera.aspect,camera.orthographicSize);
            Require(bounds.min.x<c.x-half.x&&bounds.max.x>c.x+half.x&&bounds.min.y<c.y-half.y&&bounds.max.y>c.y+half.y,"full coverage "+layer.name);
            Note("LAYER "+identity+" "+layer.name+" sprite="+AssetDatabase.GetAssetPath(layer.sprite)+" tint="+layer.color+" position="+layer.transform.position.ToString("F4")+" size="+layer.size);
        }
    }
    static IEnumerable<float> Walk(Vector2 velocity,float seconds)
    {
        var controller=player.GetComponent<PlayerController2D>();
        controller.SetMovementVelocityOverride(velocity);
        float end=Time.time+seconds;
        while(Time.time<end)yield return .02f;
        controller.ClearMovementVelocityOverride();
        yield return .6f; // Let the production camera settle before comparing samples.
    }
    static IEnumerable<float> Check()
    {
        foreach(var d in Until(()=>PermanentProgress.Instance!=null&&SceneFlowManager.Instance!=null,"Boot ready"))yield return d;
        Note("Assisted real Play Mode: disposable save, dialogue advance, velocity override through production movement, seam-position teleports, and region-state shortcuts. No saved gameplay/progression changes.");
        SceneFlowManager.Instance.LoadTutorial();foreach(var d in Scene("Tutorial"))yield return d;
        foreach(var d in Dialogue())yield return d;
        ValidateBackground(0);foreach(var d in Capture("01-tutorial"))yield return d;
        PermanentProgress.Instance.TryMarkTutorialCompleted();
        SceneFlowManager.Instance.LoadSettlement();foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        Require(Object.FindObjectsByType<SpaceBackgroundGenerator2D>(FindObjectsSortMode.None).Length==0,"Settlement has no gameplay background owner");
        foreach(var d in Capture("02-settlement"))yield return d;
        RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);
        foreach(var d in Scene("Expedition"))yield return d;foreach(var d in Dialogue())yield return d;
        player=Object.FindFirstObjectByType<PlayerHealth>();Call(player,"SetInvincibleTime",9999f);
        ValidateBackground(1);foreach(var d in Capture("03-region-a"))yield return d;
        var layers=Layers();var ids=layers.Select(r=>r.GetInstanceID()).ToArray();
        Vector2 initialCamera=Camera.main.transform.position;
        Vector2[] initialPhase=layers.Select(r=>(Vector2)r.transform.position-initialCamera).ToArray();
        foreach(var d in Walk(new Vector2(5,2),1.8f))yield return d;
        ValidateBackground(1);foreach(var d in Capture("04-movement-right-up"))yield return d;
        Vector2 movedCamera=Camera.main.transform.position;Vector2 displacement=movedCamera-initialCamera;
        Require(displacement.magnitude>3,"actual production player/camera moved");
        float[] factors={.08f,.28f,.60f};
        for(int i=0;i<3;i++)
        {
            Vector2 actual=(Vector2)layers[i].transform.position-movedCamera-initialPhase[i];
            Vector2 expected=-displacement*factors[i];Vector2 tile=layers[i].sprite.bounds.size;
            Vector2 error=actual-expected;
            error.x-=Mathf.Round(error.x/tile.x)*tile.x;error.y-=Mathf.Round(error.y/tile.y)*tile.y;
            Require(error.magnitude<.08f,"measured parallax factor "+layers[i].name);
            Note("MOTION "+layers[i].name+" cameraDelta="+displacement.ToString("F4")+" relativeDelta="+actual.ToString("F4")+" factor="+factors[i]+" wrappedError="+error.magnitude);
        }
        foreach(var d in Walk(new Vector2(-4,-4),1.4f))yield return d;
        ValidateBackground(1);foreach(var d in Capture("05-movement-left-down"))yield return d;
        // Straddle a near-layer wrap, then a mid-layer wrap with the production camera following the player.
        Move(new Vector3(25,25,0));yield return 1.5f;ValidateBackground(1);
        foreach(var d in Capture("06-repeat-before"))yield return d;
        foreach(var d in Walk(new Vector2(3,3),1.5f))yield return d;
        ValidateBackground(1);foreach(var d in Capture("07-repeat-after"))yield return d;
        Require(ids.SequenceEqual(Layers().Select(r=>r.GetInstanceID())),"renderers reused throughout movement and wrapping");
        int childCount=background.GetComponentsInChildren<Transform>(true).Length;
        // Disable/re-enable the owner without replacing its serialized objects.
        background.enabled=false;Require(layers.All(r=>!r.enabled),"disable hides all layers");
        background.enabled=true;yield return .2f;ValidateBackground(1);
        Require(childCount==background.GetComponentsInChildren<Transform>(true).Length,"no re-enable object churn");
        foreach(var depth in new[]{ExpeditionDepth.DeepZone1,ExpeditionDepth.DeepZone2,ExpeditionDepth.FinalNetwork})
        {
            Call(RunManager.Instance,"PrepareNextRegionState",depth);SceneFlowManager.Instance.LoadExpedition();
            foreach(var d in Scene("Expedition"))yield return d;foreach(var d in Dialogue())yield return d;
            player=Object.FindFirstObjectByType<PlayerHealth>();Call(player,"SetInvincibleTime",9999f);
            int index=SpaceBackgroundGenerator2D.RegionPlateIndex(false,depth);ValidateBackground(index);
            foreach(var d in Capture(index==2?"08-region-b":index==3?"09-region-c":"10-final-region"))yield return d;
        }
        RunManager.Instance.CompleteRun(RunEndReason.EmergencyReturn);yield return 3;
        var result=Object.FindFirstObjectByType<RunResultPanelUI>();if(result!=null)result.Close();
        foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        Require(Object.FindObjectsByType<SpaceBackgroundGenerator2D>(FindObjectsSortMode.None).Length==0,"Settlement cleanup leaves no background");
        foreach(var d in Capture("11-settlement-return"))yield return d;
        RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);
        foreach(var d in Scene("Expedition"))yield return d;foreach(var d in Dialogue())yield return d;
        ValidateBackground(1);foreach(var d in Capture("12-region-a-reentry"))yield return d;
        RunManager.Instance.CompleteRun(RunEndReason.EmergencyReturn);yield return 3;
        result=Object.FindFirstObjectByType<RunResultPanelUI>();if(result!=null)result.Close();
        foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        Note("PASS five identities, measured movement, seamless repeat coverage, stable object count, disable/reset, Settlement and fresh-run re-entry.");
    }
}
