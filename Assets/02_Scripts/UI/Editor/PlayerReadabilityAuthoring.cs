using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object = UnityEngine.Object;

// Explicit, guarded saved-state authoring. Copies approved PNG bytes; never generates artwork.
public static class PlayerReadabilityAuthoring
{
    public const string Art = "Assets/Art/ApprovedIntegration/PlayerReadability/";
    public const string Vfx = "Assets/03_Prefabs/VFX/PlayerReadability/";
    public const string Log = "Logs/PlayerReadability/";
    public static readonly string[] Weapons = { "MachineGun", "Shotgun", "Sniper" };
    static readonly List<string> audit = new List<string>();
    public static void Set(Object obj, string name, Object value)
    { var so = new SerializedObject(obj); so.FindProperty(name).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    public static T Get<T>(Object obj, string name) where T : Object => (T)new SerializedObject(obj).FindProperty(name).objectReferenceValue;
    static void Number(Object obj, string name, float value)
    { var so = new SerializedObject(obj); so.FindProperty(name).floatValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    internal static void BindMuzzle(PlayerWeaponBase weapon, GameObject prefab)
    {
        Set(weapon,"muzzleEffectPrefab",prefab);
        // Pack 38 points along local +Y; the shot angle is measured from +X.
        Number(weapon,"muzzleEffectRotationOffset",-90f);
    }
    static void Frames(Object obj, string name, Sprite[] frames)
    { var so = new SerializedObject(obj); var a = so.FindProperty(name); a.arraySize = frames.Length; for (int i=0;i<frames.Length;i++) a.GetArrayElementAtIndex(i).objectReferenceValue=frames[i]; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void Durations(Object obj, string name, float[] durations)
    { var so = new SerializedObject(obj); var a = so.FindProperty(name); a.arraySize = durations.Length; for (int i=0;i<durations.Length;i++) a.GetArrayElementAtIndex(i).floatValue=durations[i]; so.ApplyModifiedPropertiesWithoutUndo(); }

    public static Sprite[] Import(string folder, string name, int cell, Vector2 pivot)
    {
        string source = "ArtTools/Aseprite/Output/"+folder+"/"+name+".png", path = Art+name+".png";
        byte[] bytes=File.ReadAllBytes(source);
        if (File.Exists(path) && !File.ReadAllBytes(path).SequenceEqual(bytes)) throw new Exception("Different existing art: "+path);
        if (!File.Exists(path)) File.WriteAllBytes(path,bytes);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var ti=(TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType=TextureImporterType.Sprite; ti.spriteImportMode=SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit=32; ti.filterMode=FilterMode.Point; ti.textureCompression=TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled=false; ti.anisoLevel=1; ti.wrapMode=TextureWrapMode.Clamp; ti.alphaIsTransparency=true;
        var settings=new TextureImporterSettings();ti.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;ti.SetTextureSettings(settings);
        ti.GetSourceTextureWidthAndHeight(out int w,out int h);
        if (h!=cell || w%cell!=0) throw new Exception("Unexpected sheet dimensions: "+path);
        var factory=new SpriteDataProviderFactories();factory.Init();
        var provider=factory.GetSpriteEditorDataProviderFromObject(ti);provider.InitSpriteEditorDataProvider();
        var prior=provider.GetSpriteRects();var rects=new SpriteRect[w/cell];
        for(int i=0;i<rects.Length;i++)
        {
            string key=name+"_"+i.ToString("D2");var old=prior.FirstOrDefault(r=>r.name==key);
            rects[i]=new SpriteRect{name=key,rect=new Rect(i*cell,0,cell,cell),pivot=pivot,alignment=SpriteAlignment.Custom,spriteID=old!=null?old.spriteID:GUID.Generate()};
        }
        provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();ti.SaveAndReimport();
        audit.Add(source+" -> "+path);
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
    }
    static AnimatorController Animation(string name,Sprite[] frames,float[] durations,bool loop)
    {
        string path=Art+name+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
        clip.frameRate=200;var keys=new ObjectReferenceKeyframe[frames.Length+1];float t=0;
        for(int i=0;i<frames.Length;i++){keys[i]=new ObjectReferenceKeyframe{time=t,value=frames[i]};t+=durations[i];}
        keys[frames.Length]=new ObjectReferenceKeyframe{time=t,value=loop?frames[0]:frames[frames.Length-1]};
        AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},keys);
        var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);
        path=Art+name+".controller";var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if(controller==null)controller=AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm=controller.layers[0].stateMachine;var state=sm.states.Length>0?sm.states[0].state:sm.AddState("Play");state.motion=clip;sm.defaultState=state;EditorUtility.SetDirty(controller);
        return controller;
    }
    static GameObject Effect(string name,Sprite[] frames,float[] durations,bool muzzle,Material material)
    {
        var g=new GameObject(name);
        try
        {
            var r=g.AddComponent<SpriteRenderer>();r.sprite=frames[0];r.sharedMaterial=material;r.sortingOrder=15;
            if(muzzle)
            {
                var sampler=g.AddComponent<PhaseCombatVfx>();Set(sampler,"visual",r);Frames(sampler,"frames",frames);Durations(sampler,"frameDurations",durations);
                Number(g.AddComponent<PooledMuzzleFlash>(),"lifetime",durations.Sum());
            }
            else { var animator=g.AddComponent<Animator>();animator.runtimeAnimatorController=Animation(name,frames,durations,false);animator.cullingMode=AnimatorCullingMode.AlwaysAnimate; }
            return PrefabUtility.SaveAsPrefabAsset(g,Vfx+name+".prefab");
        }
        finally { Object.DestroyImmediate(g); }
    }
    // Compare all pre-existing gameplay serialized fields before saving (visual reference exceptions only).
    static Dictionary<string,uint> Gameplay(GameObject[] roots)
    {
        var result=new Dictionary<string,uint>();
        foreach(var c in roots.SelectMany(g=>g.GetComponentsInChildren<Component>(true)))
        {
            if(!(c is Collider2D || c is Rigidbody2D || c is PlayerController2D || c is PlayerHealth || c is PlayerWeaponBase || c is Bullet || c is PlayerDash || c is PlayerInteractor || c is PlayerCargoController))continue;
            var it=new SerializedObject(c).GetIterator();
            while(it.NextVisible(true))
            {
                if(it.propertyPath.StartsWith("m_SpriteTilingProperty")||it.propertyPath.StartsWith("muzzleEffect")||it.propertyPath=="projectileVisualRoot"||it.propertyPath.StartsWith("impactEffect"))continue;
                result[c.GetInstanceID()+":"+it.propertyPath]=it.contentHash;
            }
        }
        return result;
    }
    static void Verify(Dictionary<string,uint> before,GameObject[] roots)
    {
        var after=Gameplay(roots);
        foreach(var item in before)if(!after.TryGetValue(item.Key,out var value)||value!=item.Value)throw new Exception("Gameplay field changed: "+item.Key);
    }
    public static void Author()
    {
        ApprovedVisualIntegration.Guard();audit.Clear();Directory.CreateDirectory(Art);Directory.CreateDirectory(Vfx);Directory.CreateDirectory(Log);
        AssetDatabase.Refresh();
        var flashes=new GameObject[3];var impacts=new GameObject[3];
        float[][] muzzleTimes={new[]{.03f,.04f,.03f},new[]{.035f,.055f,.03f},new[]{.03f,.05f,.04f}};
        float[][] impactTimes={new[]{.03f,.045f,.055f,.03f},new[]{.035f,.055f,.07f,.04f},new[]{.03f,.05f,.06f,.04f}};
        for(int i=0;i<3;i++)
        {
            string name=Weapons[i],path="Assets/03_Prefabs/Bullet/PF_Bullet_Player_"+name+".prefab";
            var g=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var before=Gameplay(new[]{g});var old=g.GetComponentInChildren<SpriteRenderer>(true);var material=old.sharedMaterial;
                var frames=Import("38_PlayerProjectiles","Shot_Player_"+name+"_Flying",16,Vector2.one*.5f);
                var mf=Import("38_PlayerProjectiles","VFX_Player_CompactMuzzle_"+name,16,new Vector2(.5f,.1875f));
                var hf=Import("38_PlayerProjectiles","VFX_Player_ShotImpact_"+new[]{"Light","Heavy","Precision"}[i],32,Vector2.one*.5f);
                flashes[i]=Effect(name+"Muzzle",mf,muzzleTimes[i],true,material);
                impacts[i]=Effect(name+"Impact",hf,impactTimes[i],false,material);
                // Keep root scale and collision exactly as authored. Only the renderer gets a local fitting child.
                SpriteRenderer r;
                if(old.transform==g.transform)
                {
                    Object.DestroyImmediate(old);
                    var child=new GameObject("ApprovedProjectileVisual");child.transform.SetParent(g.transform,false);child.transform.SetAsFirstSibling();r=child.AddComponent<SpriteRenderer>();
                }
                else r=old;
                r.transform.localScale=new Vector3(1/g.transform.localScale.x,1/g.transform.localScale.y,1);
                r.sprite=frames[0];r.color=Color.white;r.sharedMaterial=material;r.sortingOrder=15;
                var animator=r.GetComponent<Animator>();if(animator==null)animator=r.gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController=Animation("Shot_"+name,frames,Enumerable.Repeat(i==0?.08f:i==1?.10f:.06f,2).ToArray(),true);animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                var streak=g.transform.Find("SniperStreak");if(streak!=null)streak.gameObject.SetActive(false);
                var bullet=g.GetComponent<Bullet>();Set(bullet,"projectileVisualRoot",r.transform);Set(bullet,"impactEffectPrefab",impacts[i]);Number(bullet,"impactEffectLifeTime",impactTimes[i].Sum());
                Verify(before,new[]{g});PrefabUtility.SaveAsPrefabAsset(g,path);audit.Add("PREFAB "+path+" root scale/collision/gameplay fields preserved");
            }
            finally { PrefabUtility.UnloadPrefabContents(g); }
            var def=AssetDatabase.LoadAssetAtPath<ProjectileDefinition>("Assets/02_Scripts/Config/ProjectileDefinition/Projectile_"+name+".asset");
            Set(def,"impactEffectPrefab",impacts[i]);Number(def,"impactEffectLifeTime",impactTimes[i].Sum());EditorUtility.SetDirty(def);
        }
        var curse=new List<Sprite>();var times=new List<float>();
        string[] stages={"Activation","StatusLoop","Tick","Release"};
        float[][] ct={new[]{.045f,.055f,.065f,.070f,.035f},Enumerable.Repeat(.160f,6).ToArray(),new[]{.040f,.055f,.065f,.040f},new[]{.055f,.065f,.070f,.075f,.045f}};
        for(int i=0;i<4;i++){curse.AddRange(Import("39_CurseStatusVFX","VFX_Player_Curse_"+stages[i],i==0||i==3?48:32,Vector2.one*.5f));times.AddRange(ct[i]);}
        var trace=Import("40_PlayerRectTraceStates","VFX_Player_RectTraceStates_Neutral_Idle",32,Vector2.one*.5f).Concat(Import("40_PlayerRectTraceStates","VFX_Player_RectTraceStates_Neutral_Active",32,Vector2.one*.5f)).ToArray();
        foreach(string name in new[]{"Tutorial","Expedition","Boot"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/01_Scenes/"+name+".unity");var roots=scene.GetRootGameObjects();var before=Gameplay(roots);
            foreach(var player in roots.SelectMany(g=>g.GetComponentsInChildren<PlayerVisualStateController>(true)))
            {
                var body=Get<SpriteRenderer>(player,"baseSpriteRenderer");
                if(body.transform.childCount!=0||body.GetComponent<Collider2D>()!=null)throw new Exception("Body must be presentation-only");
                body.transform.localScale=new Vector3(1.25f,1.25f,1);
                var accent=Get<SpriteRenderer>(player,"weaponAccentRenderer");accent.transform.localScale=new Vector3(1.40625f,1.40625f,1);
                var tr=Get<SpriteRenderer>(player,"rectTraceRenderer");Frames(player,"rectTraceFrames",trace);tr.sprite=trace[0];tr.color=new Color(1,1,1,.32f);tr.sortingOrder=body.sortingOrder-2;
                // A 1:1 source pixel effect, independent of the older 0.6 visual-root fitting.
                Vector3 parentScale=body.transform.parent.lossyScale;tr.transform.localScale=new Vector3(1/parentScale.x,1/parentScale.y,1);
                var status=body.transform.parent.Find("ApprovedCurseStatus");
                if(status==null){status=new GameObject("ApprovedCurseStatus").transform;status.SetParent(body.transform.parent,false);}
                status.localScale=tr.transform.localScale;status.localPosition=body.transform.localPosition;
                var sr=status.GetComponent<SpriteRenderer>();if(sr==null)sr=status.gameObject.AddComponent<SpriteRenderer>();sr.sharedMaterial=body.sharedMaterial;sr.sortingOrder=body.sortingOrder-1;sr.sortingLayerID=body.sortingLayerID;sr.sprite=curse[0];sr.enabled=false;
                var vfx=status.GetComponent<PhaseCombatVfx>();if(vfx==null)vfx=status.gameObject.AddComponent<PhaseCombatVfx>();Set(vfx,"visual",sr);Frames(vfx,"frames",curse.ToArray());Durations(vfx,"frameDurations",times.ToArray());Set(player,"curseStatusVfx",vfx);
                var legacy=Get<GameObject>(player,"curseVisualRoot");if(legacy!=null)legacy.SetActive(false);
                foreach(var weapon in player.GetComponents<PlayerWeaponBase>())
                {
                    int i=weapon is ShotgunWeapon?1:weapon is SniperWeapon?2:0;
                    BindMuzzle(weapon,flashes[i]);Number(weapon,"muzzleEffectLifeTime",muzzleTimes[i].Sum());
                }
            }
            foreach(var pool in roots.SelectMany(g=>g.GetComponentsInChildren<PoolManager>(true)))
            {
                var so=new SerializedObject(pool);var a=so.FindProperty("poolDefinitions");
                foreach(var fx in flashes.Concat(impacts))
                {
                    bool found=false;for(int k=0;k<a.arraySize;k++)if(a.GetArrayElementAtIndex(k).FindPropertyRelative("prefab").objectReferenceValue==fx)found=true;
                    if(found)continue;int n=a.arraySize++;var e=a.GetArrayElementAtIndex(n);e.FindPropertyRelative("prefab").objectReferenceValue=fx;e.FindPropertyRelative("initialSize").intValue=8;e.FindPropertyRelative("maxSize").intValue=64;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Verify(before,roots);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);audit.Add("SCENE "+scene.path+" gameplay serialized fields preserved");
        }
        AssetDatabase.SaveAssets();File.WriteAllLines(Log+"authoring.txt",audit);
    }
}
