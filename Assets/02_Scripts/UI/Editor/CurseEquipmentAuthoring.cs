using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class CurseEquipmentAuthoring
{
    public const string Log="Logs/CurseEquipmentPresentation/";
    public static T Get<T>(UnityEngine.Object o,string n) where T:UnityEngine.Object => PlayerReadabilityAuthoring.Get<T>(o,n);
    public static void Inspect()
    {
        var lines=new List<string>();
        var g=PrefabUtility.LoadPrefabContents(InventoryPolishAuthoring.PrefabPath);
        try { foreach(var r in g.GetComponentsInChildren<RectTransform>(true)) {
            var image=r.GetComponent<Image>();var text=r.GetComponent<TMP_Text>();
            lines.Add(PathOf(r)+" active="+r.gameObject.activeSelf+" pos="+r.anchoredPosition+" size="+r.rect.size+" anchors="+r.anchorMin+"/"+r.anchorMax+" scale="+r.localScale+(image!=null?" IMAGE "+AssetDatabase.GetAssetPath(image.sprite)+" type="+image.type+" ppu="+image.pixelsPerUnitMultiplier:"")+(text!=null?" TEXT="+text.text+" font="+text.fontSize+" auto="+text.enableAutoSizing:"")); }
            var panel=g.GetComponentInChildren<PlayerBuildStatusPanelUI>(true);var it=new SerializedObject(panel).GetIterator();
            while(it.NextVisible(true))if(it.propertyType==SerializedPropertyType.ObjectReference&&it.objectReferenceValue is Component c)lines.Add("REF "+it.propertyPath+"="+PathOf(c.transform));
        } finally{PrefabUtility.UnloadPrefabContents(g);}
        File.WriteAllLines(Log+"hierarchy-before.txt",lines);
    }
    static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;

    const string Art="Assets/Art/ApprovedIntegration/RegionPresentation/UI_EquipmentSlot_64_";
    static void Rect(Transform t,float x,float y,float w,float h)
    { var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one; }
    static void Text(TMP_Text t,float size,TextAlignmentOptions alignment=TextAlignmentOptions.MidlineLeft)
    { t.fontSize=size;t.enableAutoSizing=false;t.alignment=alignment;t.margin=Vector4.zero;t.textWrappingMode=TextWrappingModes.Normal;t.raycastTarget=false; }
    static Sprite Frame(string state)=>AssetDatabase.LoadAssetAtPath<Sprite>(Art+state+".png");
    static void FrameImage(Image i,string state,bool sliced=true)
    { i.sprite=Frame(state);i.type=sliced?Image.Type.Sliced:Image.Type.Simple;i.pixelsPerUnitMultiplier=3.125f;i.preserveAspect=!sliced;i.color=Color.white;i.raycastTarget=false;i.enabled=true; }
    static void PanelFrame(Transform panel,string state)
    {
        var t=panel.Find("EquipmentPanelFrame");if(t==null){t=new GameObject("EquipmentPanelFrame",typeof(RectTransform),typeof(Image)).transform;t.SetParent(panel,false);}
        t.SetAsFirstSibling();var r=(RectTransform)t;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
        FrameImage(t.GetComponent<Image>(),state);
        var old=panel.GetComponent<Outline>();if(old!=null)old.enabled=false;
    }
    static void Slot(BuildStatusSlotButtonUI s)
    {
        Rect(s.transform,0,0,44,44);
        FrameImage(Get<Image>(s,"stateFrameImage"),"Idle");
        Rect(Get<Image>(s,"iconImage").transform,0,8,18,18);
        var kind=Get<TMP_Text>(s,"kindText");Rect(kind.transform,0,-7,36,9);Text(kind,6.5f,TextAlignmentOptions.Center);
        var amount=Get<TMP_Text>(s,"amountText");Rect(amount.transform,0,-16,40,9);Text(amount,6.5f,TextAlignmentOptions.Center);
        Rect(Get<Image>(s,"rarityFrameImage").transform,0,-21,12,1);
        // Retain the existing selection owner; only its authored frame/layout changes.
    }
    static void Panel(PlayerBuildStatusPanelUI p)
    {
        var equipment=Get<GameObject>(p,"equipmentContentRoot").transform;
        var a=equipment.Find("CurrentActivePanel");var d=equipment.Find("SelectedEquipmentDetailPanel");var st=equipment.Find("EquipmentStoragePanel");
        Rect(a,-107,48,202,100);Rect(st,-107,-54,202,88);
        PanelFrame(a,"Idle");PanelFrame(d,"Selected");
        Rect(Get<TMP_Text>(p,"activeHeadingText").transform,-30,39,126,11);
        Rect(a.Find("Tier"),66,39,58,11);
        Rect(Get<TMP_Text>(p,"activeCooldownText").transform,0,0,54,10);
        Rect(a.Find("CurItem"),-78,15,32,32);Rect(a.Find("CurItem/Line"),0,0,32,32);
        FrameImage(a.Find("CurItem/Line").GetComponent<Image>(),"Equipped",false);
        Rect(Get<Image>(p,"activeIconImage").transform,0,-1,18,18);
        Rect(Get<TMP_Text>(p,"activeNameText").transform,19,17,144,26);Text(Get<TMP_Text>(p,"activeNameText"),9);
        var effects=Get<ScrollRect>(p,"activeEffectsScrollRect");Rect(effects.transform,0,-16,186,28);
        var description=Get<TMP_Text>(p,"activeDescriptionText");if(description==null)description=a.Find("Text (TMP) (1)").GetComponent<TMP_Text>();description.transform.SetParent(effects.content,false);description.transform.SetAsFirstSibling();description.gameObject.SetActive(true);
        PlayerReadabilityAuthoring.Set(p,"activeDescriptionText",description);Text(description,7.5f,TextAlignmentOptions.TopLeft);
        var le=description.GetComponent<LayoutElement>();if(le==null)le=description.gameObject.AddComponent<LayoutElement>();le.minHeight=-1;le.preferredHeight=-1;le.flexibleHeight=0;
        var vl=effects.content.GetComponent<VerticalLayoutGroup>();vl.spacing=4;vl.padding=new RectOffset(2,2,1,2);vl.childControlWidth=vl.childControlHeight=true;vl.childForceExpandHeight=false;
        effects.content.sizeDelta=new Vector2(186,0);
        Text(Get<TMP_Text>(p,"activeEffectText"),8,TextAlignmentOptions.TopLeft);
        Rect(Get<TMP_Text>(p,"activeChargeText").transform,-59,-40,70,12);
        Rect(Get<TMP_Text>(p,"activeStateText").transform,11,-40,62,12);
        Rect(Get<Button>(p,"activeFieldDropButton").transform,72,-40,42,14);
        Rect(Get<Button>(p,"activeFieldDropButton").GetComponentInChildren<TMP_Text>(true).transform,0,0,38,12);
        Rect(Get<TMP_Text>(p,"storageHeadingText").transform,-30,33,132,12);
        Rect(Get<TMP_Text>(p,"passiveCountText").transform,71,33,49,12);
        Rect(Get<ScrollRect>(p,"passiveScrollRect").transform,-3,-8,188,60);
        // Dedicated left text column and right icon, then a separate metadata row.
        Rect(d.Find("CurItem"),78,76,32,32);Rect(d.Find("CurItem/Line"),0,0,32,32);
        FrameImage(d.Find("CurItem/Line").GetComponent<Image>(),"Selected");
        Rect(Get<Image>(p,"selectedPassiveIconImage").transform,0,0,18,18);
        Rect(Get<TMP_Text>(p,"selectedPassiveNameText").transform,-27,76,136,28);Text(Get<TMP_Text>(p,"selectedPassiveNameText"),10);
        Rect(d.Find("Line/Tier"),-63,51,64,12);
        Rect(Get<TMP_Text>(p,"selectedPassiveRarityText").transform,0,0,60,10);
        Rect(Get<TMP_Text>(p,"selectedPassiveLevelText").transform,29,51,120,12);
        var ds=Get<ScrollRect>(p,"equipmentDetailScrollRect");Rect(ds.transform,0,-15,184,106);ds.content.sizeDelta=new Vector2(184,0);
        var dl=ds.content.GetComponent<VerticalLayoutGroup>();dl.spacing=7;dl.padding=new RectOffset(2,2,3,5);
        Get<TMP_Text>(p,"selectedPassiveEffectText").lineSpacing=3;
        Rect(Get<Button>(p,"passiveFieldDropButton").transform,21,-85,138,16);
    }
    public static void Author()
    {
        ApprovedVisualIntegration.Guard();
        foreach(var state in new[]{"Idle","Selected","Locked"}) {
            var ti=(TextureImporter)AssetImporter.GetAtPath(Art+state+".png");
            ti.spriteBorder=Vector4.one*12;ti.SaveAndReimport();
        }
        var slot=PrefabUtility.LoadPrefabContents("Assets/03_Prefabs/TestSlotButton.prefab");
        try{Slot(slot.GetComponent<BuildStatusSlotButtonUI>());PrefabUtility.SaveAsPrefabAsset(slot,"Assets/03_Prefabs/TestSlotButton.prefab");}finally{PrefabUtility.UnloadPrefabContents(slot);}
        var prefab=PrefabUtility.LoadPrefabContents(InventoryPolishAuthoring.PrefabPath);
        try{Panel(prefab.GetComponentInChildren<PlayerBuildStatusPanelUI>(true));PrefabUtility.SaveAsPrefabAsset(prefab,InventoryPolishAuthoring.PrefabPath);}finally{PrefabUtility.UnloadPrefabContents(prefab);}
        foreach(var name in new[]{"Tutorial","Expedition"}) {
            var scene=EditorSceneManager.OpenScene("Assets/01_Scenes/"+name+".unity");var roots=scene.GetRootGameObjects();
            foreach(var player in roots.SelectMany(g=>g.GetComponentsInChildren<PlayerVisualStateController>(true))) {
                var body=Get<SpriteRenderer>(player,"baseSpriteRenderer");var old=Get<PhaseCombatVfx>(player,"curseStatusVfx");
                if(old!=null){old.Clear();old.gameObject.SetActive(false);}
                var root=body.transform.parent.Find("CurseSquareFragments");
                if(root==null){root=new GameObject("CurseSquareFragments").transform;root.SetParent(body.transform.parent,false);}
                root.localPosition=Vector3.zero;root.localRotation=Quaternion.identity;root.localScale=Vector3.one;
                var ps=root.GetComponent<ParticleSystem>();if(ps==null)ps=root.gameObject.AddComponent<ParticleSystem>();
                MapBoundaryParticleVisual2D.ConfigureEdgeParticleSystem(ps,Vector2.one,Vector2.zero,0,5,5,new Vector2(3600,3600),new Vector2(.0625f,.0625f),0,0,.5f,Color.white,body.sharedMaterial,body.sortingLayerName,body.sortingOrder-1,ParticleSystemSimulationSpace.World,false,false,5);
                var main=ps.main;main.scalingMode=ParticleSystemScalingMode.Shape;main.maxParticles=5;
                var shape=ps.shape;shape.enabled=false;var pr=ps.GetComponent<ParticleSystemRenderer>();pr.alignment=ParticleSystemRenderSpace.View;pr.minParticleSize=0;pr.maxParticleSize=1;
                ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                PlayerReadabilityAuthoring.Set(player,"curseStatusParticles",ps);
            }
            if(name=="Expedition")foreach(var p in roots.SelectMany(g=>g.GetComponentsInChildren<PlayerBuildStatusPanelUI>(true)))Panel(p);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();File.WriteAllText(Log+"authoring.txt","Saved two scenes, shared inventory/slot prefabs; three equipment border metadata. Old Curse renderer inactive, five world-space square particles authored. No gameplay values authored.");
    }

}
