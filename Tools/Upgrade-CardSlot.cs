using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Explicit one-time migration in the isolated QA project, never an automatic rebuild.
public static class CardSlotUpgrade
{
    const string CardPath = "Assets/Prefabs/UI/CardSlot.prefab";
    const string CatalogPath = "Assets/Resources/JourneyCardSkinCatalog.asset";
    const string Art = "Assets/Resources/JourneyUI/CardDeck/";
    const string ResourceArt = "JourneyUI/CardDeck/";
    static readonly Color Ink = new Color32(53, 37, 28, 255);
    static TMP_FontAsset font;
    static string Output => Path.GetFullPath("../../../outputs/card-slot-upgrade");

    public static void Run()
    {
        try
        {
            Directory.CreateDirectory(Output);
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/JourneyUI/Fonts/MiSansRegularSDF.asset");
            Require(font != null, "MiSansRegularSDF missing.");
            var catalog = CreateCatalog();
            Upgrade(catalog);
            AssetDatabase.SaveAssets();
            Validate(catalog);
            Render(catalog);
            // UI rendering may populate the dynamic SDF font. Save only in QA, not back to the user's font.
            Debug.Log("CARD SLOT UPGRADE PASSED");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    static JourneyCardSkinCatalog CreateCatalog()
    {
        var existing = AssetDatabase.LoadAssetAtPath<JourneyCardSkinCatalog>(CatalogPath);
        if (existing != null) return existing;
        var c = ScriptableObject.CreateInstance<JourneyCardSkinCatalog>();
        string[] titles = { "幼年期", "童年期", "少年期", "青年期", "中年期", "老年期" };
        string[] backgrounds = { "奶瓶底", "风车底", "足球底", "笔记本电脑底", "公文包底", "拐杖底" };
        string[] badges = { "PinkRadialBadge", "ChildRadialBadge", "Mask group", "YouthRadialBadge", "MiddleAgeRadialBadge", "ElderRadialBadge" };
        string[] icons = { "奶瓶", "风车", "足球", "电脑", "公文包", "拐杖" };
        string[] colors = { "#DE4F79", "#EEBB28", "#3881DC", "#457755", "#855137", "#8C8076" };
        c.skins = new JourneyCardSkinCatalog.Skin[6];
        for (int i = 0; i < 6; i++)
        {
            ColorUtility.TryParseHtmlString(colors[i], out var color);
            c.skins[i] = new JourneyCardSkinCatalog.Skin { stage = (LifeStage)i, displayName = titles[i],
                cardBackground = ResourceArt + backgrounds[i], stageBadge = ResourceArt + badges[i],
                itemIcon = ResourceArt + icons[i], itemName = icons[i] == "电脑" ? "笔记本" : icons[i], itemBackground = color };
        }
        AssetDatabase.CreateAsset(c, CatalogPath);
        return c;
    }

    static void Upgrade(JourneyCardSkinCatalog catalog)
    {
        var root = PrefabUtility.LoadPrefabContents(CardPath);
        try
        {
            var view = root.GetComponent<JourneyCollectionCardView>();
            if (view != null && view.cardBackground != null) return; // Preserve every later Inspector edit.
            var artwork = root.transform.Find("card") as RectTransform;
            Require(artwork != null, "Existing card artwork node missing; stop rather than rebuild the prefab.");
            artwork.name = "CardArtwork";
            artwork.anchorMin = Vector2.zero; artwork.anchorMax = Vector2.one;
            artwork.offsetMin = artwork.offsetMax = Vector2.zero;
            artwork.gameObject.layer = 5; root.layer = 5;
            view = view != null ? view : root.AddComponent<JourneyCollectionCardView>();
            view.skinCatalog = catalog; view.previewStage = LifeStage.Adolescence;
            view.cardBackground = artwork.GetComponent<Image>();
            view.cardBackground.raycastTarget = false;
            view.cardBackground.preserveAspect = false;
            Words("Brand", artwork, .075f, .018f, .53f, .052f, "浮生六阶", 6.6f, new Color32(216, 60, 100, 255));
            var panel = Pic("PortraitFrame", artwork, .075f, .085f, .85f, .62f, Sprite("人像底"));
            panel.color = new Color32(248, 228, 201, 255);
            view.portrait = Pic("Portrait", artwork, .13f, .14f, .68f, .54f,
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyArt/RouteCharacterPreview.png"));
            view.portrait.preserveAspect = true;
            view.cardTitle = Words("CardTitle", artwork, .075f, .731f, .85f, .075f, "少年小智", 12, Ink);
            view.quote = Words("Quote", artwork, .09f, .824f, .82f, .065f, "这是一首简单的歌，没有什么独特。", 5.2f, Ink);
            view.quote.alignment = TextAlignmentOptions.TopLeft;
            view.quote.enableWordWrapping = true;
            view.quote.overflowMode = TextOverflowModes.Ellipsis;
            var badge = Pic("StageBadge", artwork, .675f, .02f, .29f, .197f, null);
            badge.preserveAspect = true; view.stageBadge = badge;
            view.stageIcon = Pic("StageIcon", badge.transform, .17f, .09f, .66f, .62f, null);
            view.stageIcon.preserveAspect = true;
            view.stage = Words("StageLabel", badge.transform, .055f, .58f, .89f, .24f, "少年期", 6.2f, Color.white);
            Words("ItemCaption", artwork, .47f, .939f, .14f, .035f, "专武", 5.1f, Ink);
            view.itemBackground = Pic("ItemBackground", artwork, .62f, .922f, .38f, .078f, Sprite("专武底"));
            view.itemIcon = Pic("ItemIcon", view.itemBackground.transform, .07f, .04f, .30f, .90f, null);
            view.itemIcon.preserveAspect = true;
            view.itemName = Words("ItemName", view.itemBackground.transform, .39f, .14f, .53f, .66f, "足球", 6.4f, Color.white);
            view.ApplyStage(LifeStage.Adolescence);
            PrefabUtility.SaveAsPrefabAsset(root, CardPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static RectTransform Region(string name, Transform parent, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = 5; rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x, 1-y-height); rect.anchorMax = new Vector2(x+width, 1-y);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    static Image Pic(string name, Transform parent, float x, float y, float w, float h, Sprite sprite)
    {
        var image = Region(name,parent,x,y,w,h).gameObject.AddComponent<Image>();
        image.sprite = sprite; image.raycastTarget = false; return image;
    }

    static TextMeshProUGUI Words(string name, Transform parent, float x, float y, float w, float h, string value, float size, Color color)
    {
        var text = Region(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font; text.fontSharedMaterial = font.material;
        text.fontStyle = FontStyles.Normal; text.fontWeight = FontWeight.Regular;
        text.text = value; text.fontSize = size; text.color = color; text.raycastTarget = false;
        text.enableAutoSizing = true; text.fontSizeMin = 1; text.fontSizeMax = 200;
        text.enableWordWrapping = false; text.alignment = TextAlignmentOptions.Center;
        text.margin = Vector4.zero; text.overflowMode = TextOverflowModes.Ellipsis;
        return text;
    }

    static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

    static void Validate(JourneyCardSkinCatalog catalog)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CardPath);
        var card = prefab.GetComponent<JourneyCollectionCardView>();
        Require(card != null && card.cardBackground != null && card.stageBadge != null && card.itemIcon != null, "Card skin bindings missing.");
        Require(prefab.GetComponent<Button>() != null, "Card button lost.");
        Require(prefab.GetComponentsInChildren<UnityEngine.UI.Text>(true).Length == 0, "Legacy UI text remains.");
        Require(prefab.GetComponentsInChildren<TextMeshProUGUI>(true).All(t => t.font == font && t.fontStyle == FontStyles.Normal), "Wrong card font or simulated bold.");
        string before = File.ReadAllText(CardPath);
        Upgrade(catalog);
        Require(File.ReadAllText(CardPath) == before, "Repeated migration overwrote the authored card.");
        var instance = UnityEngine.Object.Instantiate(prefab);
        try
        {
            string layout = Layout(instance);
            var view = instance.GetComponent<JourneyCollectionCardView>();
            view.cardTitle.text = "保留的卡名"; view.quote.text = "保留的描述";
            var foreground = view.portrait.sprite;
            foreach (var skin in catalog.skins)
            {
                view.ApplyStage(skin.stage);
                Require(view.cardBackground.sprite != null && view.stageBadge.sprite != null && view.itemIcon.sprite != null, "Missing skin: " + skin.stage);
                Require(view.stage.text == skin.displayName && view.itemName.text == skin.itemName, "Wrong skin data.");
                Require(view.cardTitle.text == "保留的卡名" && view.quote.text == "保留的描述" && view.portrait.sprite == foreground, "Theme replaced content.");
                Require(Layout(instance) == layout, "Theme rewrote layout.");
            }
            Require(catalog.Find((LifeStage)99) == null, "Invalid stage silently mapped.");
        }
        finally { UnityEngine.Object.DestroyImmediate(instance); }
        File.WriteAllText(Path.Combine(Output,"validation.txt"), "PASS Unity compile; six Resources skins; MiSansRegularSDF on all card text; button retained; theme switching preserves title/portrait/quote and RectTransforms; repeated migration preserves prefab.\n");
    }

    static string Layout(GameObject root) => string.Join("|", root.GetComponentsInChildren<RectTransform>(true).Select(r => r.anchorMin+"/"+r.anchorMax+"/"+r.anchoredPosition+"/"+r.sizeDelta+"/"+r.localScale));

    static void Render(JourneyCardSkinCatalog catalog)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("PreviewCamera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color32(45, 49, 54, 255);
        var target = new RenderTexture(518, 800, 24); target.Create(); camera.targetTexture = target;
        var canvas = new GameObject("PreviewCanvas", typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
        var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(121,186);
        var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CardPath),canvas.transform,false);
        var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f); rect.anchoredPosition = Vector2.zero;
        var card = go.GetComponent<JourneyCollectionCardView>();
        string[] names = {"Infancy","Childhood","Adolescence","Youth","MiddleAge","OldAge"};
        string[] portraits = {"婴儿动画/预制体/婴儿角色", "童年动画/预制体/童年角色", "", "青年动画/预制体/青年角色", "中年动画/预制体/中年角色", "老年动画/预制体/老年角色"};
        var originalPortrait = card.portrait.sprite;
        for (int i=0;i<6;i++)
        {
            var character = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sprite/"+portraits[i]+".prefab");
            card.portrait.sprite = character != null ? character.GetComponentsInChildren<SpriteRenderer>(true).Select(s=>s.sprite).FirstOrDefault(s=>s!=null) : originalPortrait;
            card.cardTitle.text = catalog.skins[i].displayName + "人物";
            card.quote.text = "每一段人生，都有值得珍藏的故事。";
            card.ApplyStage((LifeStage)i);
            Canvas.ForceUpdateCanvases(); foreach (var text in go.GetComponentsInChildren<TextMeshProUGUI>()) text.ForceMeshUpdate();
            camera.Render(); var old = RenderTexture.active; RenderTexture.active = target;
            var tex = new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,target.width,target.height),0,0); tex.Apply();
            File.WriteAllBytes(Path.Combine(Output,names[i]+".png"),tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex); RenderTexture.active = old;
        }
        // Verify that existing book instances inherit the upgrade without rewriting that prefab.
        var book = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/CollectionBook.prefab"));
        int count = book.GetComponentsInChildren<JourneyCollectionCardView>(true).Length;
        string guid = AssetDatabase.AssetPathToGUID(CardPath);
        int expected = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText("Assets/Prefabs/UI/CollectionBook.prefab"), "m_SourcePrefab:.*" + guid).Count;
        Require(expected > 0 && count == expected, "Existing book CardSlot instances did not inherit the upgrade: " + count + "/" + expected);
        File.AppendAllText(Path.Combine(Output,"validation.txt"), "PASS six rendered card previews; existing CollectionBook inherits " + count + " upgraded CardSlot instances, book asset untouched.\nCARD SLOT UPGRADE PASSED\n");
    }

    static void Require(bool value,string message) { if(!value) throw new InvalidOperationException(message); }
}
