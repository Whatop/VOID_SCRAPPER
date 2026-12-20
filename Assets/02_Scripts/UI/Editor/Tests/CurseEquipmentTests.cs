using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Object=UnityEngine.Object;
public sealed class CurseEquipmentTests
{
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    static T Get<T>(object o,string n)=>(T)o.GetType().GetField(n,F).GetValue(o);
    static object Call(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
    static Rect Bounds(RectTransform r){var c=new Vector3[4];r.GetWorldCorners(c);return new Rect(c[0],c[2]-c[0]);}
    [TestCase("Tutorial")][TestCase("Expedition")]
    public void ProductionFragmentsAreSparsePixelSquaresWithDisabledOutlineAndStableCount(string sceneName)
    {
        var scene=AuthoredRuntimeFixture.Open(sceneName);
        try{
            var v=AuthoredRuntimeFixture.Single<PlayerVisualStateController>(scene);
            var ps=Get<ParticleSystem>(v,"curseStatusParticles");var legacy=Get<PhaseCombatVfx>(v,"curseStatusVfx");
            Assert.That(legacy.gameObject.activeSelf,Is.False);Assert.That(legacy.IsVisible,Is.False);
            Assert.That(ps.main.maxParticles,Is.EqualTo(5));Assert.That(ps.emission.enabled,Is.False);Assert.That(ps.noise.enabled,Is.False);
            var samples=new ParticleSystem.Particle[5];int id=ps.GetInstanceID();int objects=v.GetComponentsInChildren<Transform>(true).Length;
            Call(v,"SetCurseStatusPresentation",true);var body=Get<SpriteRenderer>(v,"baseSpriteRenderer");var playerPosition=v.transform.position;
            var sizes=new System.Collections.Generic.HashSet<float>();var positions=new System.Collections.Generic.HashSet<Vector3>();
            for(int i=0;i<200;i++){
                Call(v,"AdvanceCurseStatus",.025f);Assert.That(ps.GetParticles(samples),Is.EqualTo(5));
                foreach(var p in samples){
                    Assert.That(p.position.x*32,Is.EqualTo(Mathf.Round(p.position.x*32)).Within(.001));Assert.That(p.position.y*32,Is.EqualTo(Mathf.Round(p.position.y*32)).Within(.001));
                    Assert.That(p.startSize*32,Is.EqualTo(Mathf.Round(p.startSize*32)).Within(.001));Assert.That(p.startSize*32,Is.InRange(1,3));
                    Assert.That(body.bounds.Contains(p.position),Is.False,"Fragments leave the silhouette clear");
                }
                sizes.Add(samples[0].startSize);positions.Add(samples[0].position);
            }
            Assert.That(sizes.Count,Is.GreaterThan(1),"Scale pulses");Assert.That(positions.Count,Is.GreaterThan(1),"Controlled hover");
            Assert.That(v.transform.position,Is.EqualTo(playerPosition));
            for(int i=0;i<12;i++){Call(v,"SetCurseStatusPresentation",false);Call(v,"AdvanceCurseStatus",.32f);Assert.That(ps.particleCount,Is.Zero);Call(v,"SetCurseStatusPresentation",true);}
            Assert.That(ps.GetInstanceID(),Is.EqualTo(id));Assert.That(v.GetComponentsInChildren<Transform>(true).Length,Is.EqualTo(objects));
            Call(v,"OnDisable");Assert.That(ps.particleCount,Is.Zero);Assert.That(legacy.IsVisible,Is.False);
        }finally{AuthoredRuntimeFixture.Close(scene);}
    }
    [Test]public void CursePlaybackMatchesBoundaryTopGrowAndFadeEnvelopeWithoutPeriodicStatusEvents()
    {
        var scene=AuthoredRuntimeFixture.Open("Expedition");var reference=new GameObject("Boundary_Top reference");
        try {
            var v=AuthoredRuntimeFixture.Single<PlayerVisualStateController>(scene);var ps=Get<ParticleSystem>(v,"curseStatusParticles");
            var boundary=reference.AddComponent<ParticleSystem>();
            MapBoundaryParticleVisual2D.ConfigureEdgeParticleSystem(boundary,Vector2.one,Vector2.up,1,5,5,
                new Vector2(.75f,1.3f),new Vector2(.18f,.55f),.12f,.11f,.55f,Color.white,null,"Default",0,
                ParticleSystemSimulationSpace.World,false,true,5);
            var referenceSize=boundary.sizeOverLifetime.size.curve;var referenceAlpha=boundary.colorOverLifetime.color.gradient;
            Call(v,"SetCurseStatusPresentation",true);Call(v,"AdvanceCurseStatus",.4f);
            var particles=new ParticleSystem.Particle[5];
            foreach(float age in new[]{0f,.1f,.18f,.25f,.5f,.72f,.9f,.99f}) {
                v.GetType().GetField("curseHoverElapsed",F).SetValue(v,age*1.6f);Call(v,"SampleCurseStatus");ps.GetParticles(particles);
                Assert.That((float)particles[0].startColor.a/255,Is.EqualTo(referenceAlpha.Evaluate(age).a*.78f).Within(.006),"Boundary_Top opacity envelope");
                Assert.That(particles[0].startSize*32,Is.EqualTo(Mathf.Max(1,Mathf.Round(referenceSize.Evaluate(age)*3))),"Boundary_Top scale envelope");
                Assert.That(v.CurseStage,Is.EqualTo(PlayerVisualStateController.CursePresentationStage.Loop),"Visual age never creates status tick or expiry");
            }
            v.GetType().GetField("curseHoverElapsed",F).SetValue(v,1.6f);Call(v,"SampleCurseStatus");ps.GetParticles(particles);
            Assert.That(particles[0].startColor.a,Is.Zero,"Slot renews only while invisible");
            Assert.That(particles.Skip(1).Any(p=>p.startColor.a>80),Is.True,"Other fragments remain visible during renewal");
        }finally{Object.DestroyImmediate(reference);AuthoredRuntimeFixture.Close(scene);}
    }
    [TestCase("activeIconImage","activeNameText")]
    [TestCase("activeChargeText","activeStateText")]
    [TestCase("activeStateText","activeFieldDropButton")]
    [TestCase("selectedPassiveIconImage","selectedPassiveNameText")]
    [TestCase("selectedPassiveIconImage","selectedPassiveRarityText")]
    [TestCase("selectedPassiveLevelText","selectedPassiveRarityText")]
    [TestCase("equipmentDetailScrollRect","passiveFieldDropButton")]
    [TestCase("activeEffectsScrollRect","activeFieldDropButton")]
    public void SavedProductionPanelReservesNonOverlappingRegions(string first,string second)
    {
        var root=PrefabUtility.LoadPrefabContents(InventoryPolishAuthoring.PrefabPath);
        try{var p=root.GetComponentInChildren<PlayerBuildStatusPanelUI>(true);var a=(RectTransform)Get<Component>(p,first).transform;var b=(RectTransform)Get<Component>(p,second).transform;
            Canvas.ForceUpdateCanvases();Assert.That(Bounds(a).Overlaps(Bounds(b)),Is.False,first+" / "+second);
            Assert.That(a.localScale,Is.EqualTo(Vector3.one));Assert.That(b.localScale,Is.EqualTo(Vector3.one));
        }finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    [Test]public void ScrollableContentAndFrameBindingsAreAuthoredInBothOwners()
    {
        var scene=AuthoredRuntimeFixture.Open("Expedition");var root=PrefabUtility.LoadPrefabContents(InventoryPolishAuthoring.PrefabPath);
        try{
            foreach(var p in new[]{AuthoredRuntimeFixture.Single<PlayerBuildStatusPanelUI>(scene),root.GetComponentInChildren<PlayerBuildStatusPanelUI>(true)}){
                var description=Get<TMP_Text>(p,"activeDescriptionText");var scroll=Get<ScrollRect>(p,"activeEffectsScrollRect");
                Assert.That(description,Is.Not.Null);Assert.That(description.transform.parent,Is.EqualTo(scroll.content));
                Assert.That(scroll.content.GetComponent<VerticalLayoutGroup>().childControlHeight,Is.True);
                foreach(string name in new[]{"CurrentActivePanel","SelectedEquipmentDetailPanel"}){
                    var frame=Get<GameObject>(p,"equipmentContentRoot").transform.Find(name+"/EquipmentPanelFrame").GetComponent<Image>();
                    Assert.That(frame.type,Is.EqualTo(Image.Type.Sliced));Assert.That(frame.sprite.border,Is.EqualTo(Vector4.one*12));Assert.That(frame.pixelsPerUnitMultiplier,Is.EqualTo(3.125f));Assert.That(frame.raycastTarget,Is.False);
                }
            }
        }finally{PrefabUtility.UnloadPrefabContents(root);AuthoredRuntimeFixture.Close(scene);}
    }
    [Test]public void StorageCardsSeparateIconKindLevelAndKeepSelectionCallbacksExactlyOnce()
    {
        var root=PrefabUtility.LoadPrefabContents("Assets/03_Prefabs/TestSlotButton.prefab");
        try{var slot=root.GetComponent<BuildStatusSlotButtonUI>();Call(slot,"Awake");int calls=0;
            slot.Bind(null,"Lv.10 MAX",Color.white,true,()=>calls++);slot.SetKindLabel("Equipment");
            var frame=Get<Image>(slot,"stateFrameImage");var icon=Get<Image>(slot,"iconImage");
            foreach(var field in new[]{"kindText","amountText"})Assert.That(Bounds(icon.rectTransform).Overlaps(Bounds(Get<TMP_Text>(slot,field).rectTransform)),Is.False);
            for(int i=0;i<20;i++){slot.SetSelected(i%2==0);Assert.That(frame.sprite,Is.EqualTo(Get<Sprite>(slot,i%2==0?"selectedFrame":"idleFrame")));slot.Button.onClick.Invoke();}
            Assert.That(calls,Is.EqualTo(20));Assert.That(frame.type,Is.EqualTo(Image.Type.Sliced));
            slot.SetEquipped(true);slot.SetSelected(true);Assert.That(Get<Image>(slot,"equippedMarkerImage").enabled,Is.True);
            slot.SetLocked(true);Assert.That(frame.sprite,Is.EqualTo(Get<Sprite>(slot,"selectedFrame")));Assert.That(Get<Image>(slot,"lockedMarkerImage").enabled,Is.True);
        }finally{PrefabUtility.UnloadPrefabContents(root);}
    }
}
