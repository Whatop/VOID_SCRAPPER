using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PixelCrushers.DialogueSystem;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Explicit saved-state authoring; never runs on import or during gameplay.
public static class RegionPresentationAuthoring
{
    public const string Art = "Assets/Art/ApprovedIntegration/RegionPresentation/";
    public const string Log = "Logs/RegionPresentation/";
    static readonly List<string> audit = new List<string>();
    static Sprite[] backgrounds, traces;
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    static void Backup(string path)
    {
        string destination = Log + "before/" + path;
        if (!File.Exists(path) || File.Exists(destination)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(destination)); File.Copy(path, destination);
    }
    public static void Inspect()
    {
        ApprovedVisualIntegration.Guard(); Directory.CreateDirectory(Log);
        foreach (string name in new[] { "Tutorial", "Expedition", "Settlement" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/01_Scenes/" + name + ".unity");
            foreach (var root in scene.GetRootGameObjects())
            foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (c == null || !(c is SpaceBackgroundGenerator2D || c is PlayerVisualStateController || c is ExpeditionTravelConfirmationUI ||
                    c is InteractionPromptUI || c is ReinforcementSlotUI || c is BuildStatusSlotButtonUI || c is ExpeditionOperationController)) continue;
                audit.Add(name + " " + c.GetType().Name + " " + PathOf(c.transform));
                var so = new SerializedObject(c); var it = so.GetIterator();
                while (it.NextVisible(true))
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue != null)
                    {
                        var component = it.objectReferenceValue as Component;
                        var go = it.objectReferenceValue as GameObject;
                        audit.Add("  " + it.propertyPath + " = " + (component != null ? PathOf(component.transform) : go != null ? PathOf(go.transform) : AssetDatabase.GetAssetPath(it.objectReferenceValue)));
                    }
            }
        }
        File.WriteAllLines(Log + "inspection.txt", audit);
    }
    public static void Author()
    {
        ApprovedVisualIntegration.Guard(); Directory.CreateDirectory(Log); Directory.CreateDirectory(Art);
        backgrounds = new[] { "Tutorial", "RegionA", "RegionB", "RegionC", "Final" }
            .Select(n => Import("31_RegionBackground", "BG_" + n)[0]).ToArray();
        foreach (string n in new[] { "Base", "SafeReturn", "NextRegion", "SharedBackdrop" })
            sprites[n] = Import("32_RegionTransitionModal", "UI_RegionTransition_" + n)[0];
        foreach (string n in new[] { "Idle", "Selected", "Equipped", "Locked", "EquippedMarker" })
            sprites[n] = Import("33_EquipmentSlotUI", "UI_EquipmentSlot_64_" + n)[0];
        traces = Import("34_PlayerRectTrace", "VFX_Player_RectTrace_Neutral", 32);
        foreach (string path in new[] { "Assets/03_Prefabs/TestSlotButton.prefab", "Assets/03_Prefabs/UI/PF_ExpeditionMapInventoryMenu.prefab" })
        {
            Backup(path); var root = PrefabUtility.LoadPrefabContents(path);
            try { foreach (var slot in root.GetComponentsInChildren<BuildStatusSlotButtonUI>(true)) AuthorSlot(slot);
                foreach (var panel in root.GetComponentsInChildren<PlayerBuildStatusPanelUI>(true)) AuthorInventoryGrid(panel);
                PrefabUtility.SaveAsPrefabAsset(root, path); audit.Add(path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        foreach (string name in new[] { "Tutorial", "Expedition" })
        {
            string path = "Assets/01_Scenes/" + name + ".unity"; Backup(path);
            var scene = EditorSceneManager.OpenScene(path);
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var background in root.GetComponentsInChildren<SpaceBackgroundGenerator2D>(true)) AuthorBackground(background, name == "Tutorial");
                foreach (var modal in root.GetComponentsInChildren<ExpeditionTravelConfirmationUI>(true)) AuthorModal(modal);
                foreach (var prompt in root.GetComponentsInChildren<InteractionPromptUI>(true))
                {
                    var detail = Get<GameObject>(prompt, "lootDetailRoot");
                    if (detail != null)
                    {
                        var group = Component<CanvasGroup>(detail);
                        Set(prompt, "lootEntranceGroup", group);
                        var image = detail.GetComponent<Image>();
                        if (image != null) { image.sprite = sprites["SharedBackdrop"]; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 100f / 32f; image.color = Color.white; }
                    }
                }
                foreach (var player in root.GetComponentsInChildren<PlayerVisualStateController>(true)) AuthorPlayer(player);
                foreach (var slot in root.GetComponentsInChildren<BuildStatusSlotButtonUI>(true)) AuthorSlot(slot);
                foreach (var panel in root.GetComponentsInChildren<PlayerBuildStatusPanelUI>(true)) AuthorInventoryGrid(panel);
                foreach (var slot in root.GetComponentsInChildren<ReinforcementSlotUI>(true))
                {
                    var icon = Get<Image>(slot, "iconImage"); if (icon == null) continue;
                    var frame = ImageChild(icon.transform.parent, "EquipmentStateFrame");
                    Stretch(frame.rectTransform); frame.transform.SetAsFirstSibling(); frame.sprite = sprites["Idle"]; frame.color = Color.white;
                    Set(slot, "stateFrameImage", frame); Set(slot, "idleFrame", sprites["Idle"]); Set(slot, "equippedFrame", sprites["Equipped"]);
                }
                if (name == "Expedition")
                    foreach (var op in root.GetComponentsInChildren<ExpeditionOperationController>(true)) AuthorOperation(op);
            }
            EditorSceneManager.SaveScene(scene); audit.Add(path);
        }
        InstallDialogue(); AssetDatabase.SaveAssets(); File.WriteAllLines(Log + "authored-paths.txt", audit);
        Debug.Log("Region presentation authoring completed.");
    }
    static Sprite[] Import(string folder, string name, int frame = 0)
    {
        string source = "ArtTools/Aseprite/Output/" + folder + "/" + name + ".png";
        if (!File.Exists(source)) throw new FileNotFoundException("Required approved art is missing", source);
        string path = Art + name + ".png";
        if (File.Exists(path) && !File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(source))) throw new Exception("Existing production art differs: " + path);
        if (!File.Exists(path)) File.Copy(source, path);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = frame > 0 ? SpriteImportMode.Multiple : SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 32; ti.filterMode = FilterMode.Point; ti.wrapMode = TextureWrapMode.Clamp;
        ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None;
        ti.alphaIsTransparency = true; ti.maxTextureSize = 2048;
        var settings = new TextureImporterSettings(); ti.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center; settings.spritePivot = Vector2.one * .5f;
        if (name.EndsWith("SharedBackdrop")) settings.spriteBorder = Vector4.one * 24;
        ti.SetTextureSettings(settings);
        if (frame > 0)
        {
            ti.GetSourceTextureWidthAndHeight(out int width, out int height);
            var factory = new SpriteDataProviderFactories(); factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(ti); provider.InitSpriteEditorDataProvider();
            var prior = provider.GetSpriteRects(); var rects = new SpriteRect[width / frame];
            for (int i = 0; i < rects.Length; i++)
            {
                string key = name + "_" + i.ToString("D2"); var old = prior.FirstOrDefault(r => r.name == key);
                rects[i] = new SpriteRect { name = key, rect = new Rect(i * frame, 0, frame, height), alignment = SpriteAlignment.Center,
                    pivot = Vector2.one * .5f, spriteID = old != null ? old.spriteID : GUID.Generate() };
            }
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
        }
        ti.SaveAndReimport(); audit.Add(source + " -> " + path);
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).ToArray();
    }
    static void AuthorBackground(SpaceBackgroundGenerator2D owner, bool tutorial)
    {
        if (owner.UsesRegionParallax) return; // Preserve the newer, explicitly authored tiled background.
        var visual = Child(owner.transform, "RegionPlateVisual");
        var container = Child(visual, "AuthoredRegionPlate");
        var renderer = Component<SpriteRenderer>(container.gameObject);
        renderer.sprite = backgrounds[tutorial ? 0 : 1]; renderer.color = Color.white;
        renderer.sortingLayerName = "Background"; renderer.sortingOrder = -120;
        // The plate needs its own render child so camera follow never moves the owner's gameplay root.
        container.SetParent(visual, false);
        Set(owner, "regionPlate", renderer); Array(owner, "regionPlates", backgrounds);
        SetBool(owner, "tutorialRegionPresentation", tutorial); SetBool(owner, "moveWithFollowTarget", true);
        SetBool(owner, "syncBeforeCameraRender", true); SetBool(owner, "generateOnStart", false);
        var legacy = Get<Transform>(owner, "authoredNormalBackgroundRoot"); if (legacy != null && legacy != visual) legacy.gameObject.SetActive(false);
    }
    static void AuthorModal(ExpeditionTravelConfirmationUI owner)
    {
        var panel = Get<GameObject>(owner, "panelRoot"); if (panel == null) throw new Exception("Unbound modal " + owner.name);
        var rect = (RectTransform)panel.transform; Center(rect, Vector2.zero, new Vector2(304, 168));
        var image = Component<Image>(panel);
        image.sprite = sprites[owner is ReturnChoiceUI ? "SafeReturn" : "NextRegion"]; image.type = Image.Type.Simple; image.color = Color.white;
        Layout(Get<TextMeshProUGUI>(owner, "titleText"), new Vector2(38, 40), new Vector2(200,22), 12);
        Layout(Get<TextMeshProUGUI>(owner, "bodyText"), new Vector2(4,-20), new Vector2(256,32), 9);
        var yes = Get<Button>(owner, "yesButton"); var no = Get<Button>(owner, "noButton");
        Center((RectTransform)yes.transform, new Vector2(74,-60), new Vector2(112,24));
        Center((RectTransform)no.transform, new Vector2(-72,-60), new Vector2(112,24));
        foreach (var button in new[] { yes, no })
        {
            if (button.targetGraphic is Image bg) bg.color = Color.clear;
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) { Stretch(label.rectTransform); label.color = new Color(.82f,.94f,.96f); label.fontSize = 10; label.enableAutoSizing = true; label.fontSizeMin = 8; label.fontSizeMax = 10; }
        }
        // Reuse the one existing scoped dimmer. No additional full-screen image.
        var dimmer = Get<Image>(owner,"modalDimmer"); if (dimmer != null) dimmer.color = new Color(0,0,0,.48f);
    }
    static void AuthorSlot(BuildStatusSlotButtonUI slot)
    {
        var frame = ImageChild(slot.transform, "EquipmentStateFrame"); Stretch(frame.rectTransform); frame.transform.SetAsFirstSibling();
        frame.sprite = sprites["Idle"]; Set(slot, "stateFrameImage", frame);
        foreach (string state in new[] { "Idle", "Selected", "Equipped", "Locked" }) Set(slot, char.ToLowerInvariant(state[0]) + state.Substring(1) + "Frame", sprites[state]);
        var marker = ImageChild(slot.transform, "EquipmentEquippedMarker"); marker.sprite = sprites["EquippedMarker"]; marker.enabled = false;
        marker.rectTransform.anchorMin = new Vector2(.375f,.8125f); marker.rectTransform.anchorMax = new Vector2(.625f,1f);
        marker.rectTransform.offsetMin = marker.rectTransform.offsetMax = Vector2.zero; Set(slot, "equippedMarkerImage", marker);
        var icon = Get<Image>(slot, "iconImage");
        if (icon != null) { icon.rectTransform.anchorMin = Vector2.one * .25f; icon.rectTransform.anchorMax = Vector2.one * .75f;
            icon.rectTransform.offsetMin = icon.rectTransform.offsetMax = Vector2.zero; icon.preserveAspect = true; }
        var button = Get<Button>(slot,"button"); if (button != null) { button.transition = Selectable.Transition.None; }
        // Keep rarity feedback as a small underline; its old full-size rounded sprite obscured the authored frame.
        var rarity = Get<Image>(slot,"rarityFrameImage");
        if (rarity != null) { rarity.sprite = null; rarity.type = Image.Type.Simple; Center(rarity.rectTransform,new Vector2(0,-19),new Vector2(12,1)); }
    }
    static void AuthorInventoryGrid(PlayerBuildStatusPanelUI panel)
    {
        var grid=Get<GridLayoutGroup>(panel,"passiveGridLayoutGroup");
        if(grid!=null)grid.cellSize=new Vector2(44,44);
    }
    static void AuthorPlayer(PlayerVisualStateController player)
    {
        var source = Get<SpriteRenderer>(player, "baseSpriteRenderer"); if (source == null) throw new Exception("Player sprite reference missing");
        var trace = Child(source.transform.parent, "RectangularTrace");
        trace.localPosition = source.transform.localPosition;
        // Match the original 16-pixel body; a 32-pixel trace stays clear of its central square.
        trace.localScale = source.transform.localScale * (source.sprite.bounds.size.x / .5f);
        var renderer = Component<SpriteRenderer>(trace.gameObject);
        renderer.sprite = traces[0]; renderer.sharedMaterial = source.sharedMaterial;
        renderer.sortingLayerID = source.sortingLayerID; renderer.sortingOrder = source.sortingOrder + 1;
        Set(player,"rectTraceRenderer",renderer); Array(player,"rectTraceFrames",traces);
    }
    static void AuthorOperation(ExpeditionOperationController op)
    {
        SetBool(op,"enableRunBriefing",true);
        var entry = Component<DialogueStoryEntryPoint>(op.gameObject);
        Set(op,"operationDialogue",entry);
        var hud = Get<ExpeditionHUD>(op,"expeditionHUD");
        if (hud == null) hud = Object.FindFirstObjectByType<ExpeditionHUD>();
        if (hud == null) throw new Exception("No objective HUD");
        // One compact line under existing objective presentation, not a separate panel.
        var label = Child(hud.transform, "RunOperationSummary", true).GetComponent<TextMeshProUGUI>();
        if (label == null) label = hud.transform.Find("RunOperationSummary").gameObject.AddComponent<TextMeshProUGUI>();
        var fontSource = hud.GetComponentInChildren<TextMeshProUGUI>(true); label.font = fontSource.font;
        label.raycastTarget = false; label.fontSize = 7; label.enableAutoSizing = true; label.fontSizeMin = 6; label.fontSizeMax = 7;
        label.color = new Color(.65f,.79f,.8f); label.textWrappingMode = TextWrappingModes.NoWrap;
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f,1f);
        label.rectTransform.pivot = new Vector2(.5f,1f); label.rectTransform.anchoredPosition = new Vector2(0,-26);
        label.rectTransform.sizeDelta = new Vector2(226,12); label.alignment = TextAlignmentOptions.Center; label.text = "";
        Set(op,"runOperationLabel",label);
    }
    static void InstallDialogue()
    {
        Backup(LocalizationContentImporter.DefaultCatalogAssetPath);
        if (!LocalizationContentImporter.Import(LocalizationContentImporter.DefaultSourceAssetPath,LocalizationContentImporter.DefaultCatalogAssetPath,true)) throw new Exception("Localization import failed");
        string path=RescueContactDialogueInstaller.DialogueDatabaseAssetPath; Backup(path);
        var db=AssetDatabase.LoadAssetAtPath<DialogueDatabase>(path);
        var catalog=AssetDatabase.LoadAssetAtPath<LocalizationCatalog>(LocalizationContentImporter.DefaultCatalogAssetPath);
        var actor=db.GetActor(Phase2CStoryDialogueIds.OperatorActorName); if(actor==null) throw new Exception("Operator actor missing");
        var template=Template.FromDefault(); var graph=db.GetConversation(ExpeditionOperationController.BriefingConversation);
        if(graph==null) { graph=template.CreateConversation(db.conversations.Max(c=>c.id)+1,ExpeditionOperationController.BriefingConversation); db.AddConversation(graph); }
        graph.ActorID=db.GetConversation(Phase2CStoryDialogueIds.FirstSettlementConversation).ActorID; graph.ConversantID=actor.id;
        Field.SetValue(graph.fields,"Pause Gameplay",true);
        graph.dialogueEntries=new List<DialogueEntry>();
        for(int i=0;i<4;i++)
        {
            var e=new DialogueEntry {id=i,conversationID=graph.id,isRoot=i==0,falseConditionAction="Block",conditionPriority=ConditionPriority.Normal,fields=new List<Field>()};
            Field.SetValue(e.fields,"Actor",actor.id.ToString(),FieldType.Actor); Field.SetValue(e.fields,"Conversant",graph.ActorID.ToString(),FieldType.Actor);
            Field.SetValue(e.fields,"Title",i==0?"START":i==3?"END":""); Field.SetValue(e.fields,"Sequence",i==0||i==3?"None()":"");
            if(i==1||i==2) { string key=i==1?"operation.recovery.briefing":"operation.recovery.reward";
                if(!catalog.TryGetEntry(key,out var t))throw new Exception(key);
                Field.SetValue(e.fields,"TextKey",key);Field.SetValue(e.fields,"Dialogue Text",t.Korean);Field.SetValue(e.fields,"en",t.English,FieldType.Localization); }
            if(i<3)e.outgoingLinks.Add(new Link(graph.id,i,graph.id,i+1){priority=ConditionPriority.Normal});
            graph.dialogueEntries.Add(e);
        }
        EditorUtility.SetDirty(db); AssetDatabase.SaveAssets(); audit.Add(path); audit.Add(LocalizationContentImporter.DefaultCatalogAssetPath);
    }
    static T Get<T>(Object obj,string field) where T:Object => new SerializedObject(obj).FindProperty(field)?.objectReferenceValue as T;
    static void Set(Object obj,string field,Object value) {var so=new SerializedObject(obj);var p=so.FindProperty(field);if(p==null)throw new Exception(field);p.objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    static void SetBool(Object obj,string field,bool value) {var so=new SerializedObject(obj);so.FindProperty(field).boolValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    static void Array(Object obj,string field,Sprite[] value) {var so=new SerializedObject(obj);var p=so.FindProperty(field);p.arraySize=value.Length;for(int i=0;i<value.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=value[i];so.ApplyModifiedPropertiesWithoutUndo();}
    static Transform Child(Transform parent,string name,bool rect=false) {var t=parent.Find(name);if(t==null){t=(rect?new GameObject(name,typeof(RectTransform)):new GameObject(name)).transform;t.SetParent(parent,false);}return t;}
    static T Component<T>(GameObject go) where T:Component {var c=go.GetComponent<T>();if(c==null)c=go.AddComponent<T>();return c;}
    static Image ImageChild(Transform parent,string name) {var t=Child(parent,name,true);var image=Component<Image>(t.gameObject);image.raycastTarget=false;return image;}
    static void Stretch(RectTransform r) {r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
    static void Center(RectTransform r,Vector2 pos,Vector2 size) {r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=pos;r.sizeDelta=size;}
    static void Layout(TextMeshProUGUI label,Vector2 pos,Vector2 size,float font) {if(label==null)return;Center(label.rectTransform,pos,size);label.fontSize=font;label.enableAutoSizing=true;label.fontSizeMin=font-2;label.fontSizeMax=font;label.textWrappingMode=TextWrappingModes.Normal;label.raycastTarget=false;}
    static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
}
