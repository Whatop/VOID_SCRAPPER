using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DG.Tweening;
using NUnit.Framework;
using PixelCrushers.DialogueSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class RegionPresentationTests
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    readonly List<GameObject> objects=new List<GameObject>();
    RunManager oldRun; PermanentProgress oldProgress;
    bool manualTweenScope, wasTweenInitialized;
    static readonly FieldInfo TweenInitialized=typeof(DOTween).GetField("initialized",BindingFlags.Static|BindingFlags.NonPublic);
    static FieldInfo Field(object o,string n) {for(Type t=o.GetType();t!=null;t=t.BaseType){var f=t.GetField(n,Flags);if(f!=null)return f;}throw new Exception(n);}
    static object Get(object o,string n)=>Field(o,n).GetValue(o);
    static void Set(object o,string n,object v)=>Field(o,n).SetValue(o,v);
    static object Call(object o,string n,params object[] a) {for(Type t=o.GetType();t!=null;t=t.BaseType){var m=t.GetMethod(n,Flags);if(m!=null)return m.Invoke(o,a);}throw new Exception(n);}
    GameObject New(string name) {var g=new GameObject(name);g.SetActive(false);objects.Add(g);return g;}
    [SetUp]public void Setup(){oldRun=RunManager.Instance;oldProgress=PermanentProgress.Instance;}
    [TearDown]public void Cleanup()
    {
        foreach(var g in objects)if(g!=null)
        {
            var modal=g.GetComponent<RegionModalFixture>();if(modal!=null)Call(modal,"SetVisible",false);
            Object.DestroyImmediate(g);
        }
        objects.Clear();
        if(manualTweenScope)TweenInitialized.SetValue(null,wasTweenInitialized);
        manualTweenScope=false;
        typeof(RunManager).GetProperty("Instance").SetValue(null,oldRun);
        typeof(PermanentProgress).GetProperty("Instance").SetValue(null,oldProgress);
    }
    [TestCase(true,ExpeditionDepth.Normal,0)]
    [TestCase(false,ExpeditionDepth.Normal,1)]
    [TestCase(false,ExpeditionDepth.DeepZone1,2)]
    [TestCase(false,ExpeditionDepth.DeepZone2,3)]
    [TestCase(false,ExpeditionDepth.FinalNetwork,4)]
    public void RegionIdentityUsesRuntimeDepth(bool tutorial,ExpeditionDepth depth,int expected)
        =>Assert.That(SpaceBackgroundGenerator2D.RegionPlateIndex(tutorial,depth),Is.EqualTo(expected));

    [TestCase("BG_Tutorial","31_RegionBackground")][TestCase("BG_RegionA","31_RegionBackground")]
    [TestCase("BG_RegionB","31_RegionBackground")][TestCase("BG_RegionC","31_RegionBackground")][TestCase("BG_Final","31_RegionBackground")]
    [TestCase("UI_RegionTransition_Base","32_RegionTransitionModal")][TestCase("UI_RegionTransition_SafeReturn","32_RegionTransitionModal")]
    [TestCase("UI_RegionTransition_NextRegion","32_RegionTransitionModal")][TestCase("UI_RegionTransition_SharedBackdrop","32_RegionTransitionModal")]
    [TestCase("UI_EquipmentSlot_64_Idle","33_EquipmentSlotUI")][TestCase("UI_EquipmentSlot_64_Selected","33_EquipmentSlotUI")]
    [TestCase("UI_EquipmentSlot_64_Equipped","33_EquipmentSlotUI")][TestCase("UI_EquipmentSlot_64_Locked","33_EquipmentSlotUI")]
    [TestCase("UI_EquipmentSlot_64_EquippedMarker","33_EquipmentSlotUI")]
    [TestCase("VFX_Player_RectTrace_Neutral","34_PlayerRectTrace")]
    public void ProductionImportsAreExactApprovedGameplayPixels(string name,string folder)
    {
        string p=RegionPresentationAuthoring.Art+name+".png";
        CollectionAssert.AreEqual(File.ReadAllBytes("ArtTools/Aseprite/Output/"+folder+"/"+name+".png"),File.ReadAllBytes(p));
        var ti=(TextureImporter)AssetImporter.GetAtPath(p);
        Assert.That(ti.filterMode,Is.EqualTo(FilterMode.Point));Assert.That(ti.textureCompression,Is.EqualTo(TextureImporterCompression.Uncompressed));
        Assert.That(ti.mipmapEnabled,Is.False);Assert.That(ti.spritePixelsPerUnit,Is.EqualTo(32));Assert.That(ti.wrapMode,Is.EqualTo(TextureWrapMode.Clamp));
        Assert.That(p,Does.Not.Contain("Preview").And.Not.Contain("Contact"));
    }
    [TestCase("Tutorial")][TestCase("Expedition")]
    public void SavedPresentationBindingsHaveNoMissingRequiredReferences(string sceneName)
    {
        var scene=AuthoredRuntimeFixture.Open(sceneName);
        try
        {
            var background=AuthoredRuntimeFixture.Single<SpaceBackgroundGenerator2D>(scene);
            Assert.That(Get(background,"regionPlate"),Is.Not.Null);
            CollectionAssert.AreEqual(new[]{"BG_Tutorial","BG_RegionA","BG_RegionB","BG_RegionC","BG_Final"},
                ((Sprite[])Get(background,"regionPlates")).Select(x=>x.name));
            var player=AuthoredRuntimeFixture.Single<PlayerVisualStateController>(scene);
            Assert.That(Get(player,"rectTraceRenderer"),Is.Not.Null);
            Assert.That(((Sprite[])Get(player,"rectTraceFrames")).Count(x=>x!=null),Is.EqualTo(8));
            foreach(var modal in AuthoredRuntimeFixture.Find<ExpeditionTravelConfirmationUI>(scene))
                foreach(string field in new[]{"panelRoot","canvasGroup","titleText","bodyText","yesButton","noButton","modalDimmer"})
                    Assert.That(Get(modal,field),Is.Not.Null,modal.name+"/"+field);
            var prompt=AuthoredRuntimeFixture.Single<InteractionPromptUI>(scene);
            Assert.That(Get(prompt,"lootEntranceGroup"),Is.Not.Null);
            if(sceneName=="Expedition")
            {
                var operation=AuthoredRuntimeFixture.Single<ExpeditionOperationController>(scene);
                Assert.That(Get(operation,"enableRunBriefing"),Is.EqualTo(true));
                Assert.That(Get(operation,"operationDialogue"),Is.Not.Null);Assert.That(Get(operation,"runOperationLabel"),Is.Not.Null);
            }
        }
        finally{AuthoredRuntimeFixture.Close(scene);}
    }
    [TestCase("Idle",false,false,false)][TestCase("Selected",true,false,false)]
    [TestCase("Idle",false,true,false)][TestCase("Idle",false,false,true)]
    [TestCase("Selected",true,true,false)][TestCase("Selected",true,false,true)]
    [TestCase("Idle",false,true,true)][TestCase("Selected",true,true,true)]
    public void SlotStateUsesFlagsAndPreservesIconAndObjects(string expected,bool selected,bool equipped,bool locked)
    {
        var g=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/TestSlotButton.prefab"));objects.Add(g);
        var slot=g.GetComponent<BuildStatusSlotButtonUI>(); var icon=(Image)Get(slot,"iconImage");var sprite=icon.sprite;
        int count=g.GetComponentsInChildren<Transform>(true).Length;
        for(int i=0;i<10;i++){slot.SetOwned(true);slot.SetEquipped(equipped);slot.SetLocked(locked);slot.SetSelected(selected);}
        Assert.That(((Image)Get(slot,"stateFrameImage")).sprite.name,Does.EndWith("_"+expected));
        Assert.That(((Image)Get(slot,"equippedMarkerImage")).enabled,Is.EqualTo(equipped&&!locked));
        Assert.That(((Image)Get(slot,"lockedMarkerImage")).enabled,Is.EqualTo(locked));
        Assert.That(icon.sprite,Is.SameAs(sprite));Assert.That(g.GetComponentsInChildren<Transform>(true).Length,Is.EqualTo(count));
    }
    RegionModalFixture Modal()
    {
        // The installed DOTween gates Kill on initialized; public Init is a no-op in Edit Mode.
        // Reuse the scoped setup from TutorialGuidanceUIAuthoringTests, restoring it in teardown.
        wasTweenInitialized=(bool)TweenInitialized.GetValue(null);TweenInitialized.SetValue(null,true);manualTweenScope=true;
        var g=New("Modal fixture");var m=g.AddComponent<RegionModalFixture>();var panel=New("Panel");panel.transform.SetParent(g.transform);
        var group=panel.AddComponent<CanvasGroup>();Set(m,"panelRoot",panel);Set(m,"canvasGroup",group);
        var dim=New("Existing dimmer").AddComponent<Image>();Set(m,"modalDimmer",dim);Set(m,"isOpen",true);
        return m;
    }
    [Test]public void ModalEntranceGatesDirectConfirmationAndEndsAtOne()
    {
        var m=Modal();Call(m,"SetVisible",true);var group=(CanvasGroup)Get(m,"canvasGroup");
        Assert.That(group.alpha,Is.Zero);Assert.That(group.transform.localScale.x,Is.EqualTo(.9f));
        Call(m,"HandleConfirmClicked");Assert.That(m.Count,Is.Zero);
        ((Sequence)Get(m,"entranceTween")).Complete(true);
        Assert.That(group.alpha,Is.EqualTo(1));Assert.That(group.transform.localScale,Is.EqualTo(Vector3.one));
        Call(m,"HandleConfirmClicked");Call(m,"HandleConfirmClicked");Assert.That(m.Count,Is.EqualTo(1));
    }
    [Test]public void ReopeningReplacesTweenAndBackdropCleans()
    {
        var m=Modal();Call(m,"SetVisible",true);var old=(Sequence)Get(m,"entranceTween");old.SetRecyclable(false);Call(m,"SetVisible",true);
        Assert.That(old.IsActive(),Is.False);
        Assert.That(DOTween.TweensByTarget(m,false).Count,Is.EqualTo(1));((Sequence)Get(m,"entranceTween")).Complete(true);
        var dim=(Image)Get(m,"modalDimmer");Assert.That(dim.color.a,Is.EqualTo(.48f).Within(.001));
        Call(m,"SetVisible",false);Assert.That(dim.enabled,Is.False);Assert.That(dim.color.a,Is.Zero);
        Assert.That(Get(m,"entranceTween"),Is.Null);Assert.That(((CanvasGroup)Get(m,"canvasGroup")).blocksRaycasts,Is.False);
    }
    [Test]public void ModalDisableCancelsEntranceAndRestoresScale()
    {
        var m=Modal();Call(m,"SetVisible",true);Call(m,"OnDisable");
        Assert.That(Get(m,"entranceTween"),Is.Null);Assert.That(((GameObject)Get(m,"panelRoot")).transform.localScale,Is.EqualTo(Vector3.one));
    }
    RunContext Run()
    {
        var manager=New("Run").AddComponent<RunManager>();typeof(RunManager).GetProperty("Instance").SetValue(null,manager);
        var run=new RunContext(WeaponTreeType.MachineGun,ExpeditionDepth.Normal);Set(manager,"currentRun",run);return run;
    }
    ExpeditionOperationController Operation(RunContext run)
    {
        var op=New("Operation").AddComponent<ExpeditionOperationController>();Set(op,"enableRunBriefing",true);
        Set(op,"resolvedHudDuration",0f);Set(op,"state",ExpeditionOperationState.Search);Set(op,"operationType",ExpeditionOperationType.HighValueSalvage);
        run.EstablishRecoveryOperation();return op;
    }
    [Test]public void NewRunEstablishesExactlyOneOperationAndBriefing()
    {
        var run=Run();Assert.That(run.EstablishRecoveryOperation(),Is.True);Assert.That(run.EstablishRecoveryOperation(),Is.False);
        Assert.That(run.MarkRecoveryOperationBriefed(),Is.True);Assert.That(run.MarkRecoveryOperationBriefed(),Is.False);
    }
    [TestCase(ExpeditionDepth.DeepZone1)][TestCase(ExpeditionDepth.DeepZone2)][TestCase(ExpeditionDepth.FinalNetwork)]
    public void RegionChangePreservesRunOperationAndDoesNotReplayBriefing(ExpeditionDepth next)
    {
        var run=Run();run.EstablishRecoveryOperation();run.MarkRecoveryOperationBriefed();run.CompleteRecoveryOperation();run.PrepareNextRegion(next,run.SeaRegionType);
        Assert.That(run.RecoveryOperationCompleted&&run.RecoveryOperationAssigned&&run.RecoveryOperationBriefed,Is.True);
        Assert.That(run.MarkRecoveryOperationBriefed(),Is.False);
    }
    [Test]public void CompletionAwardsExistingAlloyOnceAcrossDuplicateEventsAndRegionRefresh()
    {
        var run=Run();var op=Operation(run);int count=0;op.OperationCompleted+=_=>count++;
        int before=run.Wallet.GetAmount(CurrencyType.StabilizedAlloy);Call(op,"CompleteOperation");Call(op,"CompleteOperation");
        Assert.That(run.Wallet.GetAmount(CurrencyType.StabilizedAlloy),Is.EqualTo(before+1));Assert.That(count,Is.EqualTo(1));
        var next=Operation(run);Call(next,"CompleteOperation");Assert.That(run.Wallet.GetAmount(CurrencyType.StabilizedAlloy),Is.EqualTo(before+1));
    }
    [TestCase(RunEndReason.Death)][TestCase(RunEndReason.EmergencyReturn)][TestCase(RunEndReason.SafeReturn)]
    public void EndedIncompleteRunCannotAward(RunEndReason reason)
    {
        var run=Run();var op=Operation(run);run.End();Call(op,"CompleteOperation");
        Assert.That(run.RecoveryOperationCompleted,Is.False);Assert.That(run.Wallet.GetAmount(CurrencyType.StabilizedAlloy),Is.Zero);
    }
    [Test]public void EndingRunRejectsCompletionBeforeRunEnded()
    {
        var run=Run();var op=Operation(run);Set(RunManager.Instance,"runEndingActive",true);Call(op,"CompleteOperation");
        Assert.That(run.RecoveryOperationCompleted,Is.False);Assert.That(run.Wallet.GetAmount(CurrencyType.StabilizedAlloy),Is.Zero);
    }
    [Test]public void RegionCInvestigationCompletesPendingRunWithoutCreatingAlloyReward()
    {
        var run=Run();run.PrepareNextRegion(ExpeditionDepth.DeepZone2,run.SeaRegionType);var op=Operation(run);
        Call(op,"CompleteRegion3BossInvestigation");
        Assert.That(run.RecoveryOperationCompleted,Is.True);Assert.That(run.Wallet.GetAmount(CurrencyType.StabilizedAlloy),Is.Zero);
    }
    [TestCase(ExpeditionOperationState.Inactive)][TestCase(ExpeditionOperationState.Failed)][TestCase(ExpeditionOperationState.Cancelled)]
    public void UnavailableFieldTargetUsesExistingCoreSignalCompletionOnce(ExpeditionOperationState state)
    {
        var run=Run();var op=Operation(run);Set(op,"state",state);
        Call(op,"HandleFallbackObjective",1);Call(op,"HandleFallbackObjective",2);
        Assert.That(run.RecoveryOperationCompleted,Is.True);Assert.That(run.Wallet.GetAmount(CurrencyType.StabilizedAlloy),Is.EqualTo(1));
    }
    [Test]public void NewRunResetsPriorOperationWithoutResettingItAtNextRegion()
    {
        var run=Run();run.EstablishRecoveryOperation();run.MarkRecoveryOperationBriefed();run.CompleteRecoveryOperation();
        run.Begin(WeaponTreeType.MachineGun,ExpeditionDepth.Normal);Assert.That(run.RecoveryOperationAssigned||run.RecoveryOperationBriefed||run.RecoveryOperationCompleted,Is.False);
    }
    [Test]public void DialogueUsesExistingOperatorAndLocalizationNoGameplayActions()
    {
        var db=AssetDatabase.LoadAssetAtPath<DialogueDatabase>(RescueContactDialogueInstaller.DialogueDatabaseAssetPath);
        var graph=db.GetConversation(ExpeditionOperationController.BriefingConversation);
        Assert.That(graph,Is.Not.Null);Assert.That(graph.ConversantID,Is.EqualTo(db.GetActor(Phase2CStoryDialogueIds.OperatorActorName).id));
        var catalog=AssetDatabase.LoadAssetAtPath<LocalizationCatalog>(LocalizationContentImporter.DefaultCatalogAssetPath);
        foreach(var node in graph.dialogueEntries)
        {
            Assert.That(string.IsNullOrEmpty(node.userScript),Is.True);
            string key=PixelCrushers.DialogueSystem.Field.LookupValue(node.fields,"TextKey");if(string.IsNullOrEmpty(key))continue;
            Assert.That(catalog.TryGetEntry(key,out var entry),Is.True);Assert.That(entry.English,Is.Not.Empty);Assert.That(node.DialogueText,Is.EqualTo(entry.Korean));
        }
    }
    [TestCase(6)][TestCase(10)]
    public void PlayerAccentRestartCleanupChangesOnlySpritePresentation(int start)
    {
        var g=New("Player");var collider=g.AddComponent<BoxCollider2D>();var v=g.AddComponent<PlayerVisualStateController>();
        var child=New("Trace");child.transform.SetParent(g.transform);var renderer=child.AddComponent<SpriteRenderer>();
        Set(v,"rectTraceRenderer",renderer);Set(v,"rectTraceFrames",AssetDatabase.LoadAllAssetsAtPath(RegionPresentationAuthoring.Art+"VFX_Player_RectTrace_Neutral.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray());
        Vector3 pos=g.transform.position,scale=g.transform.localScale;Vector2 size=collider.size;
        Call(v,"BeginRectTrace");Assert.That(v.RectTraceFrame,Is.Zero);Call(v,"PlayRectTrace",start);Assert.That(v.RectTraceFrame,Is.EqualTo(start));
        Set(v,"rectTraceElapsed",.3f);Call(v,"Update");Assert.That(v.RectTraceFrame,Is.Zero);
        Call(v,"PlayRectTrace",start);Call(v,"PlayRectTrace",start);Assert.That((float)Get(v,"rectTraceElapsed"),Is.Zero);
        Call(v,"HandlePlayerDied");Assert.That(renderer.enabled,Is.False);
        Assert.That(g.transform.position,Is.EqualTo(pos));Assert.That(g.transform.localScale,Is.EqualTo(scale));Assert.That(collider.size,Is.EqualTo(size));
    }
}

public sealed class RegionModalFixture:ExpeditionTravelConfirmationUI
{
    public int Count;
    protected override bool ConfirmSelection(){Count++;return false;}
    protected override void ClearSelection(){}
}
