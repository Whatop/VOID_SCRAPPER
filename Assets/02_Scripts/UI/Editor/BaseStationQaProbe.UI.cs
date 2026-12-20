using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static partial class BaseStationQaProbe
{
    static IEnumerable<float> ScrollDetail(ScrollRect scroll)
    {
        Require(scroll.verticalScrollbar.gameObject.activeInHierarchy,"long detail has visible scrollbar");
        var corners=new Vector3[4];scroll.verticalScrollbar.GetComponent<RectTransform>().GetWorldCorners(corners);
        Set("clickingUi",true);Set("desiredFire",false);
        var handleCorners=new Vector3[4];scroll.verticalScrollbar.handleRect.GetWorldCorners(handleCorners);
        Set("desiredAim",RectTransformUtility.WorldToScreenPoint(null,(handleCorners[0]+handleCorners[2])*.5f));yield return .15f;
        Set("desiredFire",true);yield return .15f;
        Set("desiredAim",new Vector2((corners[0].x+corners[2].x)*.5f,corners[0].y+1));yield return .5f;
        Set("desiredFire",false);yield return .2f;Set("clickingUi",false);
        Note("Scroll input complete; verify native dimensions from end-of-frame recorder, not Editor-update Screen dimensions.");
        Observed(scroll.verticalNormalizedPosition<.05f,"pointer drag reaches final description/effect lines");
    }
    static IEnumerable<float> UiShop()
    {
        label="ui-shop-selection-scroll-purchase";var shop=Object.FindFirstObjectByType<ShopStructure>();
        foreach(var d in Settle(shop.PortalArrivalPoint.position))yield return d;Call("BeginRecording",label);
        Note("UI FIXTURE: seeded access, precombat relocation and state-aware pointer/F input; no natural campaign claim.");
        foreach(var d in Steps("PressInteract"))yield return d;
        var ui=Object.FindFirstObjectByType<ShopTradeUI>(FindObjectsInactive.Include);
        var maintenance=(ShopMaintenanceBayUI)Get(ui,"maintenanceBayUI");
        var scroll=(ScrollRect)Get(ui,"detailScrollRect");
        var offered=shop.StockController.RollReinforcementChoices().First();int cost=shop.StockController.GetReinforcementCost(offered);
        var original=Player.GetComponent<PlayerReinforcementController>().EquippedDefinition;
        foreach(var d in Steps("ClickUi",((Button[])Get(ui,"reinforcementButtons"))[0]))yield return d;
        Capture("shop-insufficient-selected");yield return .3f;
        Observed(Player.GetComponent<PlayerReinforcementController>().EquippedDefinition==original,"selection preserves current active equipment");
        foreach(var d in ScrollDetail(scroll))yield return d;Capture("shop-description-end");yield return .3f;
        foreach(var d in Steps("ClickUi",(Button)Get(ui,"repairButton")))yield return d;
        foreach(var d in Steps("ClickUi",((Button[])Get(ui,"reinforcementButtons"))[0]))yield return d;
        Observed(scroll.verticalNormalizedPosition>.99f,"changing selection resets detail scroll to top");
        ShopRunBridge.AddCredits(cost);yield return .3f;Note("TRANSACTION FIXTURE grants offered price="+cost+" for "+offered.EquipmentId+"; unchanged production price/transaction");
        foreach(var d in Steps("ClickUi",((Button[])Get(ui,"reinforcementButtons"))[0]))yield return d;
        ShopRunBridge.TryGetCredits(out int before);
        foreach(var d in Steps("ClickUi",(Button)Get(ui,"buyButton")))yield return d;
        ShopRunBridge.TryGetCredits(out int after);
        Observed(before-after==cost&&Player.GetComponent<PlayerReinforcementController>().EquippedDefinition==offered&&shop.StockController.WasReinforcementPurchased(offered),"real purchase deducts exact price, equips item, and marks sold-out stock");
        Observed(shop.ActiveMaintenanceBay.GetAt(0)==original,"previous equipment retained in maintenance storage");
        Capture("shop-purchased");yield return .5f;
        foreach(var d in Steps("ClickUi",(Button)Get(ui,"repairButton")))yield return d;
        Capture("shop-selected-repair-current-equipment");yield return .3f;
        foreach(var d in Steps("ClickUi",(Button)Get(ui,"maintenanceTabButton")))yield return d;
        Capture("maintenance-current");yield return .3f;
        foreach(var d in Steps("ClickUi",((Button[])Get(maintenance,"storageSlotButtons"))[0]))yield return d;
        Capture("maintenance-selected-stored");yield return .3f;
        foreach(var d in ScrollDetail((ScrollRect)Get(maintenance,"detailScrollRect")))yield return d;
        Capture("maintenance-effect-end");yield return .3f;
        foreach(var d in Steps("ClickUi",(Button)Get(maintenance,"exitButton")))yield return d;
        foreach(var d in Steps("ClickUi",(Button)Get(ui,"exitButton")))yield return d;
        Observed(!GameplayPauseManager.IsPaused,"close releases service pause");
        foreach(var d in Steps("PressInteract"))yield return d;
        Capture("shop-reopened");yield return .3f;
        Observed(ui.IsOpen&&Player.GetComponent<PlayerReinforcementController>().EquippedDefinition==offered,"reopen preserves purchased equipment and stock");
        Note("CONTENT FIXTURE: present longest real trait descriptions from each supported catalog language without changing user language or granting equipment.");
        var traits=AssetDatabase.FindAssets("t:TraitDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<TraitDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
        var catalog=VoidScrapperLocalizationService.Instance.Catalog;
        foreach(string language in LocalizationLanguageCodes.All)
        {
            var candidates=traits.Select(t=>new{definition=t,key=new SerializedObject(t).FindProperty("descriptionKey").stringValue})
                .Where(t=>!string.IsNullOrEmpty(t.key)&&catalog.TryGetEntry(t.key,out _)).ToArray();
            var longest=candidates.OrderByDescending(t=>{catalog.TryGetText(t.key,language,out string s,out _);return s.Length;}).First();
            var option=Invoke(ui,"BuildTraitOption",longest.definition);
            catalog.TryGetText(longest.key,language,out string body,out bool fallback);
            string nameKey=new SerializedObject(longest.definition).FindProperty("displayNameKey").stringValue;
            catalog.TryGetText(nameKey,language,out string title,out _);
            option.GetType().GetField("Title").SetValue(option,title);option.GetType().GetField("DescriptionText").SetValue(option,body);
            Invoke(ui,"SelectOption",option,null);yield return .3f;
            Note("CATALOG "+language+" "+longest.key+" fallback="+fallback+" chars="+body.Length);
            Capture("shop-long-"+language);yield return .2f;
            if(scroll.verticalScrollbar.gameObject.activeInHierarchy){foreach(var d in ScrollDetail(scroll))yield return d;Capture("shop-long-"+language+"-end");yield return .2f;}
        }
        foreach(var d in Steps("ClickUi",(Button)Get(ui,"repairButton")))yield return d;
        ShopStructure.SetGlobalHostile();yield return .4f;
        Observed(!ui.IsOpen&&!GameplayPauseManager.IsPaused,"availability loss closes live session and releases pause");
        Capture("shop-availability-lost");yield return .5f;Call("EndRecording");
        foreach(var d in Settle(At(shop,0,-9)))yield return d;
        label="ui-ordinary-pickup-fixture";Call("BeginRecording",label);
        Note("PICKUP FIXTURE: spawn existing production active pickup near relocated player; no pickup, item grant or economy claim.");
        var pickup=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03_Prefabs/Object/ReinforcementPickup.prefab"),Player.transform.position+Vector3.up*.8f,Quaternion.identity);
        pickup.GetComponent<ReinforcementPickup>().Initialize(original,-1,0);
        yield return 1;Capture("ordinary-active-pickup");yield return 1;Object.Destroy(pickup);
        yield return .4f;Capture("ordinary-pickup-cleared");yield return .3f;Call("EndRecording");
    }
    static IEnumerable<float> UiSecurity()
    {
        var owner=PreviewBase(false);label="ui-security";
        foreach(var d in Settle(At(owner,0,-7)))yield return d;Call("BeginRecording",label);
        Capture("security-approach");yield return .2f;
        foreach(var d in Navigate(At(owner,0,-4.4f),6))yield return d;
        var node=owner.GetComponentInChildren<FieldBaseSecurityNode>();Capture("security-online");yield return .2f;
        Keys(UnityEngine.InputSystem.Key.F);yield return .45f;Capture("security-hold");
        double limit=EditorApplication.timeSinceStartup+5;
        while(!node.IsDisabled&&!Player.IsDead&&EditorApplication.timeSinceStartup<limit)yield return .05f;
        StopInput();Observed(node.IsDisabled,"normal F hold shuts down security; no hold timing change");
        Capture(Player.IsDead?"security-death":"security-finished");yield return .4f;
        if(!Player.IsDead)
        {
            foreach(var d in Navigate(At(owner,0,-7),3))yield return d;yield return 3;
            var hud=Object.FindFirstObjectByType<ExpeditionHUD>();
            Observed(!((GameObject)Get(hud,"operationRoot")).activeSelf,"transient briefing expires after normal movement");
            Note("WARNING AFTER EXPIRY text="+((TMP_Text)Get(Object.FindFirstObjectByType<WarningMessageUI>(),"messageText")).text);
            Capture("security-transients-expired");yield return .3f;
        }
        Call("EndRecording");
        if(Player.IsDead)foreach(var d in BlockoutDeathResult())yield return d;
    }
    static string UiPath(Transform t)=>t.parent!=null?UiPath(t.parent)+"/"+t.name:t.name;
    static void DumpUiBounds(string name)
    {
        var lines=new List<string>();
        foreach(var rect in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
        {
            string p=UiPath(rect); if(!p.Contains("Canvas_ExpeditionHUD")&&!p.Contains("Interaction"))continue;
            var canvas=rect.GetComponentInParent<Canvas>();if(canvas==null)continue;
            var corners=new Vector3[4];rect.GetWorldCorners(corners);
            var a=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,corners[0]);
            var b=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,corners[2]);
            var t=rect.GetComponent<TMP_Text>();
            lines.Add(p+" bounds="+a+".."+b+" anchors="+rect.anchorMin+","+rect.anchorMax+" pos="+rect.anchoredPosition+" size="+rect.sizeDelta+
                (t!=null?" font="+t.fontSize+" preferred="+t.preferredWidth+","+t.preferredHeight+" overflow="+t.isTextOverflowing+" text="+t.text.Replace('\n','|'):""));
        }
        File.WriteAllLines(Dir+"Rendered/"+name+"-bounds.txt",lines);
    }
    public static void RunUiBaseline()
    {
        InspectUiAuthoring();RunBlockout();
    }
    public static void InspectUiAuthoring()
    {
        ApprovedVisualIntegration.Guard();var lines=new List<string>();
        foreach(string path in new[]{"Assets/01_Scenes/Expedition.unity",BaseStationBlockout.ScenePath})
        {
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try
            {
                lines.Add("SCENE "+path);
                foreach(var root in scene.GetRootGameObjects())foreach(var owner in root.GetComponentsInChildren<MonoBehaviour>(true).Where(c=>c is ExpeditionHUD||c is ExpeditionOperationController||c is InteractionPromptUI||c is WarningMessageUI||c is ShopTradeUI||c is ShopMaintenanceBayUI))
                {
                    lines.Add("OWNER "+owner.GetType().Name+" "+UiPath(owner.transform));
                    var property=new SerializedObject(owner).GetIterator();
                    while(property.NextVisible(true))if(property.propertyType==SerializedPropertyType.ObjectReference&&property.objectReferenceValue is Component c)
                        lines.Add("  "+property.propertyPath+" -> "+UiPath(c.transform));
                }
                foreach(var root in scene.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    string p=UiPath(t.transform);if(!p.Contains("Shop")&&!p.Contains("HUD")&&!p.Contains("Interaction"))continue;
                    var rect=t.rectTransform;
                    lines.Add("TEXT "+p+" font="+t.fontSize+" auto="+t.enableAutoSizing+" min="+t.fontSizeMin+" max="+t.fontSizeMax+" wrap="+t.textWrappingMode+" overflow="+t.overflowMode+" anchors="+rect.anchorMin+","+rect.anchorMax+" pos="+rect.anchoredPosition+" size="+rect.sizeDelta+" pivot="+rect.pivot+" scale="+rect.lossyScale+" text="+t.text.Replace('\n','|')+" components="+string.Join(",",t.GetComponents<Component>().Select(c=>c.GetType().Name)));
                }
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        File.WriteAllLines("Logs/BaseStationUI/authoring-before.txt",lines);
    }
}
