using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class PlayerReadabilityTests
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static object Get(object o, string n) { for(var t=o.GetType();t!=null;t=t.BaseType) { var f=t.GetField(n,Flags);if(f!=null)return f.GetValue(o); } throw new Exception(n); }
    static object Call(object o, string n, params object[] args) => o.GetType().GetMethod(n, Flags).Invoke(o, args);
    const string Art = PlayerReadabilityAuthoring.Art, Vfx = PlayerReadabilityAuthoring.Vfx;

    [TestCase(typeof(MachineGunWeapon),"MachineGun")] [TestCase(typeof(ShotgunWeapon),"Shotgun")] [TestCase(typeof(SniperWeapon),"Sniper")]
    public void AuthoringRetainsEachMuzzleArtForwardConvention(Type type,string name)
    {
        var scene=AuthoredRuntimeFixture.Open("Settlement");
        try
        {
            var weapon=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<PlayerWeaponBase>(true)).Single(w=>w.GetType()==type);
            var legacy=AssetDatabase.LoadAssetAtPath<GameObject>(CombatReadabilityAuthoring.Vfx+name+"Muzzle.prefab");
            var compact=AssetDatabase.LoadAssetAtPath<GameObject>(Vfx+name+"Muzzle.prefab");
            var lifetime=Get(weapon,"muzzleEffectLifeTime");
            CombatReadabilityAuthoring.BindMuzzle(weapon,legacy);
            Assert.That(Get(weapon,"muzzleEffectPrefab"),Is.SameAs(legacy));
            Assert.That(Get(weapon,"muzzleEffectRotationOffset"),Is.EqualTo(0f));
            PlayerReadabilityAuthoring.BindMuzzle(weapon,compact);
            Assert.That(Get(weapon,"muzzleEffectRotationOffset"),Is.EqualTo(-90f));
            CombatReadabilityAuthoring.BindMuzzle(weapon,legacy);
            PlayerReadabilityAuthoring.BindMuzzle(weapon,compact);
            CombatReadabilityAuthoring.BindMuzzle(weapon,legacy);
            Assert.That(Get(weapon,"muzzleEffectPrefab"),Is.SameAs(compact));
            Assert.That(Get(weapon,"muzzleEffectRotationOffset"),Is.EqualTo(-90f));
            Assert.That(Get(weapon,"muzzleEffectLifeTime"),Is.EqualTo(lifetime));
        }
        finally {AuthoredRuntimeFixture.Close(scene);}
    }

    [TestCase("Tutorial",typeof(MachineGunWeapon))] [TestCase("Tutorial",typeof(ShotgunWeapon))] [TestCase("Tutorial",typeof(SniperWeapon))]
    [TestCase("Expedition",typeof(MachineGunWeapon))] [TestCase("Expedition",typeof(ShotgunWeapon))] [TestCase("Expedition",typeof(SniperWeapon))]
    [TestCase("Settlement",typeof(MachineGunWeapon))] [TestCase("Settlement",typeof(ShotgunWeapon))] [TestCase("Settlement",typeof(SniperWeapon))]
    public void AuthoredMuzzleForwardMatchesShotInEightDirections(string name,Type type)
    {
        var scene=AuthoredRuntimeFixture.Open(name);
        try
        {
            var weapon=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<PlayerWeaponBase>(true)).Single(w=>w.GetType()==type);
            var prefab=(GameObject)Get(weapon,"muzzleEffectPrefab");
            bool compact=name!="Settlement";
            Assert.That(AssetDatabase.GetAssetPath(prefab),Does.StartWith(compact?Vfx:CombatReadabilityAuthoring.Vfx));
            var renderer=prefab.GetComponent<SpriteRenderer>();
            Assert.That(renderer.flipX||renderer.flipY,Is.False);
            Assert.That(prefab.transform.localRotation,Is.EqualTo(Quaternion.identity));
            Assert.That(prefab.GetComponentsInChildren<Transform>(true).Length,Is.EqualTo(1));
            var rotation=typeof(PlayerWeaponBase).GetMethod("GetMuzzleEffectRotation",Flags);
            for(int degrees=0;degrees<360;degrees+=45)
            {
                Vector2 shot=new Vector2(Mathf.Cos(degrees*Mathf.Deg2Rad),Mathf.Sin(degrees*Mathf.Deg2Rad));
                var result=(Quaternion)rotation.Invoke(weapon,new object[]{weapon.transform,shot});
                Vector2 forward=result*(compact?Vector3.up:Vector3.right);
                Assert.That(Vector2.Angle(forward,shot),Is.LessThan(.05f),name+" "+type.Name+" direction="+degrees);
            }
        }
        finally {AuthoredRuntimeFixture.Close(scene);}
    }

    [TestCase("Shot_Player_MachineGun_Flying",16,2,"38_PlayerProjectiles")]
    [TestCase("Shot_Player_Shotgun_Flying",16,2,"38_PlayerProjectiles")]
    [TestCase("Shot_Player_Sniper_Flying",16,2,"38_PlayerProjectiles")]
    [TestCase("VFX_Player_CompactMuzzle_MachineGun",16,3,"38_PlayerProjectiles")]
    [TestCase("VFX_Player_CompactMuzzle_Shotgun",16,3,"38_PlayerProjectiles")]
    [TestCase("VFX_Player_CompactMuzzle_Sniper",16,3,"38_PlayerProjectiles")]
    [TestCase("VFX_Player_ShotImpact_Light",32,4,"38_PlayerProjectiles")]
    [TestCase("VFX_Player_ShotImpact_Heavy",32,4,"38_PlayerProjectiles")]
    [TestCase("VFX_Player_ShotImpact_Precision",32,4,"38_PlayerProjectiles")]
    [TestCase("VFX_Player_Curse_Activation",48,5,"39_CurseStatusVFX")]
    [TestCase("VFX_Player_Curse_StatusLoop",32,6,"39_CurseStatusVFX")]
    [TestCase("VFX_Player_Curse_Tick",32,4,"39_CurseStatusVFX")]
    [TestCase("VFX_Player_Curse_Release",48,5,"39_CurseStatusVFX")]
    [TestCase("VFX_Player_RectTraceStates_Neutral_Idle",32,4,"40_PlayerRectTraceStates")]
    [TestCase("VFX_Player_RectTraceStates_Neutral_Active",32,4,"40_PlayerRectTraceStates")]
    public void ExactApprovedPixelsAndNativeImport(string name, int cell, int count, string source)
    {
        string path=Art+name+".png";
        CollectionAssert.AreEqual(File.ReadAllBytes("ArtTools/Aseprite/Output/"+source+"/"+name+".png"),File.ReadAllBytes(path));
        var ti=(TextureImporter)AssetImporter.GetAtPath(path);
        Assert.That(ti.filterMode,Is.EqualTo(FilterMode.Point)); Assert.That(ti.mipmapEnabled,Is.False);
        Assert.That(ti.textureCompression,Is.EqualTo(TextureImporterCompression.Uncompressed));
        Assert.That(ti.spritePixelsPerUnit,Is.EqualTo(32));Assert.That(ti.wrapMode,Is.EqualTo(TextureWrapMode.Clamp));
        var settings=new TextureImporterSettings();ti.ReadTextureSettings(settings);Assert.That(settings.spriteMeshType,Is.EqualTo(SpriteMeshType.FullRect));
        var frames=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();Assert.That(frames.Length,Is.EqualTo(count));
        foreach(var frame in frames)
        { Assert.That(frame.rect.size,Is.EqualTo(Vector2.one*cell));Assert.That(frame.pivot,Is.EqualTo(new Vector2(cell*.5f,name.Contains("Muzzle")?3:cell*.5f))); }
    }
    [TestCase("MachineGun",1f,14f,.2f)] [TestCase("Shotgun",1.8f,12f,1f)] [TestCase("Sniper",4f,22f,.2f)]
    public void PlayerOnlyProjectileBindingRetainsCollisionAndStats(string name,float damage,float speed,float scale)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Bullet/PF_Bullet_Player_"+name+".prefab");
        var def=AssetDatabase.LoadAssetAtPath<ProjectileDefinition>("Assets/02_Scripts/Config/ProjectileDefinition/Projectile_"+name+".asset");
        Assert.That(def.Damage,Is.EqualTo(damage));Assert.That(def.Speed,Is.EqualTo(speed));
        Assert.That(prefab.transform.localScale.x,Is.EqualTo(scale));Assert.That(prefab.GetComponent<Collider2D>(),Is.Not.Null);
        var renderer=prefab.GetComponentInChildren<SpriteRenderer>(true);
        Assert.That(renderer.transform,Is.Not.SameAs(prefab.transform));Assert.That(renderer.transform.lossyScale.x,Is.EqualTo(1).Within(.0001));
        Assert.That(renderer.color,Is.EqualTo(Color.white));Assert.That(AssetDatabase.GetAssetPath(renderer.sprite),Is.EqualTo(Art+"Shot_Player_"+name+"_Flying.png"));
        Assert.That(Get(prefab.GetComponent<Bullet>(),"projectileVisualRoot"),Is.SameAs(renderer.transform));
        Assert.That(AssetDatabase.GetAssetPath(def.ImpactEffectPrefab),Is.EqualTo(Vfx+name+"Impact.prefab"));
        var animator=renderer.GetComponent<Animator>();var clip=animator.runtimeAnimatorController.animationClips.Single();
        Assert.That(AnimationUtility.GetAnimationClipSettings(clip).loopTime,Is.True);
        Assert.That(AnimationUtility.GetCurveBindings(clip),Is.Empty,"No gameplay/transform animation");
        Assert.That(AnimationUtility.GetObjectReferenceCurveBindings(clip).Single().propertyName,Is.EqualTo("m_Sprite"));
        if(name=="Sniper")Assert.That(prefab.transform.Find("SniperStreak").gameObject.activeSelf,Is.False);
    }
    [TestCase("MachineGun",.10f)] [TestCase("Shotgun",.12f)] [TestCase("Sniper",.12f)]
    public void NewMuzzleUsesExistingPoolAndResetsWithoutDuplicateEffect(string name,float duration)
    {
        var prior=PoolManager.Instance;var root=new GameObject("Pool");root.SetActive(false);var pool=root.AddComponent<PoolManager>();
        typeof(PoolManager).GetProperty("Instance").SetValue(null,pool);
        var owner=new GameObject("Owner");GameObject effect=null;
        try
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Vfx+name+"Muzzle.prefab");
            effect=pool.Get(prefab,Vector3.zero,Quaternion.identity);var flash=effect.GetComponent<PooledMuzzleFlash>();Call(flash,"Awake");
            flash.Play(owner.transform,owner);Assert.That(flash.Lifetime,Is.EqualTo(duration).Within(.00001));
            var shotRotation=Quaternion.Euler(0,0,-45);effect.transform.rotation=shotRotation;
            owner.transform.rotation=Quaternion.Euler(0,0,135);owner.transform.position=Vector3.one;
            var renderer=effect.GetComponent<SpriteRenderer>();var first=renderer.sprite;flash.Advance(duration*.6f);Assert.That(renderer.sprite,Is.Not.SameAs(first));
            Assert.That(effect.transform.rotation,Is.EqualTo(shotRotation),"Follow translation without rotating an existing shot");
            Assert.That(effect.transform.position,Is.EqualTo(owner.transform.position));
            flash.Advance(duration);Assert.That(effect.activeSelf,Is.False);
            Assert.That(pool.Get(prefab,Vector3.zero,Quaternion.identity),Is.SameAs(effect));flash.Play(owner.transform,owner);
            Assert.That(renderer.sprite,Is.SameAs(first));Assert.That(renderer.color.a,Is.EqualTo(1));
            owner.SetActive(false);flash.Advance(.001f);Assert.That(effect.activeSelf,Is.False);
        }
        finally {if(effect!=null)Object.DestroyImmediate(effect);Object.DestroyImmediate(owner);Object.DestroyImmediate(root);typeof(PoolManager).GetProperty("Instance").SetValue(null,prior);}
    }
    [Test] public void BootPoolPrewarmsAllSixNewFeedbackPrefabs()
    {
        var scene=AuthoredRuntimeFixture.Open("Boot");
        try
        {
            var pool=AuthoredRuntimeFixture.Single<PoolManager>(scene);
            var definitions=(PoolManager.PoolDefinition[])Get(pool,"poolDefinitions");
            foreach(string family in new[]{"MachineGun","Shotgun","Sniper"})foreach(string effect in new[]{"Muzzle","Impact"})
            {
                var entry=definitions.Single(d=>AssetDatabase.GetAssetPath(d.prefab)==Vfx+family+effect+".prefab");
                Assert.That(entry.initialSize,Is.EqualTo(8));Assert.That(entry.maxSize,Is.EqualTo(64));
            }
        }
        finally{AuthoredRuntimeFixture.Close(scene);}
    }
    [TestCase("Tutorial")] [TestCase("Expedition")]
    public void ProductionPlayerUsesOneStatusOwnerAndBodyOnlyScale(string name)
    {
        var scene=AuthoredRuntimeFixture.Open(name);
        try
        {
            var v=AuthoredRuntimeFixture.Single<PlayerVisualStateController>(scene);
            var body=(SpriteRenderer)Get(v,"baseSpriteRenderer");
            Assert.That(body.transform.localScale,Is.EqualTo(new Vector3(1.25f,1.25f,1)));Assert.That(body.transform.parent.localScale.x,Is.EqualTo(name=="Tutorial"?1f:.6f));
            Assert.That(body.transform.childCount,Is.Zero);Assert.That(body.GetComponent<Collider2D>(),Is.Null);
            Assert.That(body.transform.localScale.x,Is.EqualTo(1.25f));
            var status=(ParticleSystem)Get(v,"curseStatusParticles");Assert.That(status,Is.Not.Null);Assert.That(status.main.maxParticles,Is.EqualTo(5));
            Assert.That(((PhaseCombatVfx)Get(v,"curseStatusVfx")).gameObject.activeSelf,Is.False);Assert.That(((GameObject)Get(v,"curseVisualRoot")).activeSelf,Is.False);
            Assert.That(((Sprite[])Get(v,"rectTraceFrames")).Length,Is.EqualTo(8));
            foreach(var weapon in v.GetComponents<PlayerWeaponBase>())
                Assert.That(AssetDatabase.GetAssetPath(Get(weapon,"muzzleEffectPrefab") as Object),Does.StartWith(Vfx));
        }
        finally {AuthoredRuntimeFixture.Close(scene);}
    }
    [Test] public void RealCurseEventsDriveActivationLevelPulseReleaseAndPriorityWithoutStacking()
    {
        var scene=AuthoredRuntimeFixture.Open("Expedition");var prior=PermanentProgress.Instance;
        var root=new GameObject("Progress fixture");root.SetActive(false);var progress=root.AddComponent<PermanentProgress>();
        typeof(PermanentProgress).GetProperty("Instance").SetValue(null,progress);
        var v=AuthoredRuntimeFixture.Single<PlayerVisualStateController>(scene);
        try
        {
            var saved=progress.CreateSaveData();v.RefreshVisualState();Call(v,"BeginRectTrace");
            var status=(ParticleSystem)Get(v,"curseStatusParticles");int id=status.GetInstanceID();
            Assert.That(progress.TryAcquirePersistentStoryTrait((TraitDefinition)Get(v,"curseTraitDefinition")),Is.True);
            Assert.That(v.CurseStage,Is.EqualTo(PlayerVisualStateController.CursePresentationStage.Activation));
            v.PlayCurseAcquiredGlitch();Call(v,"AdvanceCurseStatus",.1f);v.RefreshVisualState();
            Assert.That((float)Get(v,"curseStatusElapsed"),Is.EqualTo(.1f));
            Call(v,"AdvanceCurseStatus",.3f);Assert.That(v.CurseStage,Is.EqualTo(PlayerVisualStateController.CursePresentationStage.Loop));
            Assert.That(((SpriteRenderer)Get(v,"rectTraceRenderer")).enabled,Is.False);Call(v,"PlayRectTrace",6);Assert.That((int)Get(v,"rectTraceStart"),Is.Zero);
            var boss=(CampaignBossId)Enum.Parse(typeof(CampaignBossId),"SectorAdministrator");progress.RegisterCampaignBossDefeat(boss);
            Assert.That(v.CurseStage,Is.EqualTo(PlayerVisualStateController.CursePresentationStage.Tick));
            Call(v,"AdvanceCurseStatus",2f);Assert.That(v.CurseStage,Is.EqualTo(PlayerVisualStateController.CursePresentationStage.Loop));
            progress.LoadFromSave(saved);Assert.That(v.CurseStage,Is.EqualTo(PlayerVisualStateController.CursePresentationStage.Release));
            Call(v,"AdvanceCurseStatus",.32f);Assert.That(v.CurseStage,Is.EqualTo(PlayerVisualStateController.CursePresentationStage.Hidden));Assert.That(status.particleCount,Is.Zero);
            Assert.That(status.GetInstanceID(),Is.EqualTo(id));
        }
        finally {Call(v,"OnDisable");Object.DestroyImmediate(root);typeof(PermanentProgress).GetProperty("Instance").SetValue(null,prior);AuthoredRuntimeFixture.Close(scene);}
    }
    [TestCase("HandlePlayerDied")] [TestCase("OnDisable")] [TestCase("OnRectTraceRunEnded")]
    public void InterruptionClearsStatusAndTraceImmediately(string method)
    {
        var scene=AuthoredRuntimeFixture.Open("Expedition");var v=AuthoredRuntimeFixture.Single<PlayerVisualStateController>(scene);
        try
        {
            Call(v,"BeginRectTrace");Call(v,"SetCurseStatusPresentation",true);
            var status=(ParticleSystem)Get(v,"curseStatusParticles");Assert.That(status.particleCount,Is.EqualTo(5));
            Call(v,method,method=="OnRectTraceRunEnded"?new object[]{null}:Array.Empty<object>());
            Assert.That(status.particleCount,Is.Zero);Assert.That(((SpriteRenderer)Get(v,"rectTraceRenderer")).enabled,Is.False);
            Assert.That(v.CurseStage,Is.EqualTo(PlayerVisualStateController.CursePresentationStage.Hidden));
            if(method!="OnDisable"){Call(v,"SetCurseStatusPresentation",true);Assert.That(status.particleCount,Is.Zero);}
        }
        finally{AuthoredRuntimeFixture.Close(scene);}
    }
}
