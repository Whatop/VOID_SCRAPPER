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
public static class ParallaxJitterProbe
{
    const string Key="ParallaxJitter.Probe";
    static string Dir => SessionState.GetString("ParallaxJitter.Output", "Logs/ParallaxJitter/Probe/");
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly List<string> notes=new List<string>(), errors=new List<string>(), audio=new List<string>();
    static IEnumerator<float> sequence;
    static double next, deadline;
    static bool finishing;
    static PlayerHealth player;
    static InputSettings.UpdateMode previousInputUpdate;
    static ParallaxJitterProbe()
    {
        EditorApplication.playModeStateChanged+=Changed;
        if(SessionState.GetBool(Key,false)) Application.logMessageReceived+=Logged;
    }
    public static void Run(string label)
    {
        ApprovedVisualIntegration.Guard();
        SessionState.SetString("ParallaxJitter.Output", "Logs/ParallaxJitter/"+label+"/");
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
            SessionState.SetBool(Key,false); ParallaxJitterValidation.Restore();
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
        Camera.onPreCull -= PreCull;
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= BeginRender;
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
    static string stage;
    static int sample, beginFrame=-1, preCullFrame=-1;
    static SpriteRenderer[] observed;
    static StreamWriter telemetry;
    static void BeginRender(UnityEngine.Rendering.ScriptableRenderContext context, Camera camera) { if(camera==Camera.main)beginFrame=Time.frameCount; }
    static void PreCull(Camera camera) { if(camera==Camera.main)preCullFrame=Time.frameCount; }
    static void Rendered(UnityEngine.Rendering.ScriptableRenderContext context, Camera camera)
    {
        if(stage==null||camera!=Camera.main||observed==null)return;
        Vector3 c=camera.transform.position, render=camera.cameraToWorldMatrix.MultiplyPoint(Vector3.zero);
        foreach(var layer in observed)
        {
            Vector3 p=layer.transform.position, screen=camera.WorldToScreenPoint(p);
            telemetry.WriteLine(string.Join(",",stage,Time.frameCount,Time.time.ToString("R"),layer.name,c.x.ToString("R"),c.y.ToString("R"),render.x.ToString("R"),render.y.ToString("R"),p.x.ToString("R"),p.y.ToString("R"),screen.x.ToString("R"),screen.y.ToString("R"),camera.orthographicSize.ToString("R"),layer.size.x,layer.size.y,beginFrame,preCullFrame));
        }
        telemetry.Flush();
        // Consecutive actual GameView frames for the first 48 renders of every movement case.
        if(sample<(stage=="07-wrap"?240:48) && Screen.width==480 && Screen.height==270)
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(Dir+"Rendered/"+stage+"-"+sample.ToString("D3")+".png"));
        sample++;
    }
    static IEnumerable<float> Observe(string name,Vector2 velocity,float seconds)
    {
        stage=name;sample=0;
        foreach(var d in Walk(velocity,seconds))yield return d;
        stage=null;
    }
    static IEnumerable<float> Check()
    {
        foreach(var d in Until(()=>PermanentProgress.Instance!=null&&SceneFlowManager.Instance!=null,"Boot ready"))yield return d;
        Note("Assisted Play Mode: disposable save, dialogue advance, production velocity override, invulnerability, seam teleports, region shortcuts. No saved gameplay changes.");
        PermanentProgress.Instance.TryMarkTutorialCompleted();
        SceneFlowManager.Instance.LoadSettlement();foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);
        foreach(var d in Scene("Expedition"))yield return d;foreach(var d in Dialogue())yield return d;
        player=Object.FindFirstObjectByType<PlayerHealth>();Call(player,"SetInvincibleTime",9999f);
        ValidateBackground(1);observed=Layers();
        var camera=Camera.main;
        Note("CAMERA components="+string.Join(",",camera.GetComponents<Component>().Select(c=>c.GetType().FullName)));
        Note("CAMERA ancestors="+string.Join(",",camera.GetComponentsInParent<MonoBehaviour>().Select(c=>c.GetType().Name+" enabled="+c.enabled)));
        Note("ALL CAMERA DRIVERS="+string.Join(",",Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(c=>c.GetType().Name.Contains("PixelPerfect")||c.GetType().Name.Contains("Cinemachine")||c is CameraZoomController2D||c is GungeonStyleCamera2D).Select(c=>c.GetType().FullName+" enabled="+c.enabled)));
        foreach(var layer in observed)Note("TRANSFORM "+layer.name+" scale="+layer.transform.lossyScale+" rotation="+layer.transform.eulerAngles+" tile="+layer.sprite.bounds.size+" rect="+layer.sprite.rect);
        telemetry=new StreamWriter(Dir+"frames.csv");telemetry.WriteLine("stage,frame,time,layer,cameraX,cameraY,renderX,renderY,layerX,layerY,screenX,screenY,ortho,sizeX,sizeY,beginFrame,preCullFrame");
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=BeginRender;
        Camera.onPreCull+=PreCull;
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=Rendered;
        foreach(var d in Capture("00-scene"))yield return d;
        foreach(var d in Observe("01-still",Vector2.zero,1.2f))yield return d;
        foreach(var d in Observe("02-slow-horizontal",new Vector2(.35f,0),3f))yield return d;
        foreach(var d in Observe("03-slow-vertical",new Vector2(0,.35f),3f))yield return d;
        foreach(var d in Observe("04-diagonal",new Vector2(.5f,.4f),3f))yield return d;
        foreach(var d in Observe("05-rapid",new Vector2(7,0),2f))yield return d;
        foreach(var d in Observe("06-reversal",new Vector2(-7,0),2f))yield return d;
        Move(new Vector3(24,24,0));yield return 1;
        foreach(var d in Observe("07-wrap",new Vector2(3,3),3f))yield return d;
        foreach(var d in Observe("08-long",new Vector2(-3,-2),12f))yield return d;
        var zoom=Object.FindFirstObjectByType<CameraZoomController2D>();
        zoom.SetZoomMultiplier(1.2f);foreach(var d in Observe("09-zoom",Vector2.zero,1.5f))yield return d;
        zoom.SetZoomMultiplier(1f);foreach(var d in Observe("10-zoom-return",Vector2.zero,1.5f))yield return d;
        background.enabled=false;Require(observed.All(l=>!l.enabled),"disable hides layers");background.enabled=true;
        yield return .3f;
        foreach(var depth in new[]{ExpeditionDepth.DeepZone1,ExpeditionDepth.DeepZone2,ExpeditionDepth.FinalNetwork})
        {
            Call(RunManager.Instance,"PrepareNextRegionState",depth);SceneFlowManager.Instance.LoadExpedition();
            foreach(var d in Scene("Expedition"))yield return d;foreach(var d in Dialogue())yield return d;
            player=Object.FindFirstObjectByType<PlayerHealth>();Call(player,"SetInvincibleTime",9999f);
            ValidateBackground(SpaceBackgroundGenerator2D.RegionPlateIndex(false,depth));observed=Layers();
            foreach(var d in Observe("region-"+depth,new Vector2(.35f,.2f),1))yield return d;
        }
        RunManager.Instance.CompleteRun(RunEndReason.EmergencyReturn);yield return 3;
        var result=Object.FindFirstObjectByType<RunResultPanelUI>();if(result!=null)result.Close();
        foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        Require(Object.FindObjectsByType<SpaceBackgroundGenerator2D>(FindObjectsSortMode.None).Length==0,"Settlement has no background owner");
        SceneFlowManager.Instance.LoadTutorial();foreach(var d in Scene("Tutorial"))yield return d;foreach(var d in Dialogue())yield return d;
        player=Object.FindFirstObjectByType<PlayerHealth>();Call(player,"SetInvincibleTime",9999f);
        ValidateBackground(0);observed=Layers();foreach(var d in Observe("tutorial",new Vector2(.3f,.2f),1.5f))yield return d;
        SceneFlowManager.Instance.LoadSettlement();foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        RunManager.Instance.StartNewRunAndLoadExpedition(WeaponTreeType.MachineGun);foreach(var d in Scene("Expedition"))yield return d;foreach(var d in Dialogue())yield return d;
        player=Object.FindFirstObjectByType<PlayerHealth>();Call(player,"SetInvincibleTime",9999f);
        ValidateBackground(1);observed=Layers();foreach(var d in Observe("reentry",Vector2.zero,1))yield return d;
        RunManager.Instance.CompleteRun(RunEndReason.EmergencyReturn);yield return 3;
        result=Object.FindFirstObjectByType<RunResultPanelUI>();if(result!=null)result.Close();
        foreach(var d in Scene("Settlement"))yield return d;foreach(var d in Dialogue())yield return d;
        telemetry.Dispose();telemetry=null;
        Note("PASS movement, wrap, zoom, regions, Settlement and reentry");
    }
}
