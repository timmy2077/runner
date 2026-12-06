using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// Explicit initial authoring only. Re-running preserves every existing prefab.
public static class JourneyCollectionBookBuilder
{
    public const string BookPath = "Assets/Prefabs/UI/CollectionBook.prefab";
    public const string CardPath = "Assets/Prefabs/UI/CollectionFlashcard.prefab";
    const string ArtFolder = "Assets/Resources/JourneyUI/CollectionBook/";
    static readonly Color Ink = new Color(.25f,.17f,.13f);
    static readonly Color Blue = new Color(.20f,.47f,.80f);
    static Font font;
    static JourneyCollectionCardView cardPrefab;

    [MenuItem("浮生六阶/UI/创建并接入书本图鉴")]
    public static void CreateAndConnect()
    {
        if (Application.isPlaying) throw new InvalidOperationException("请退出播放后生成预制体。");
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fronts/MISANS-NORMAL.TTF");
        foreach (string file in System.IO.Directory.GetFiles(ArtFolder,"*.png"))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(file);
            if (importer.userData == "CollectionBook.Initialized") continue;
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048; importer.filterMode = FilterMode.Bilinear;
            if (file.EndsWith("FlashcardFrame.png")) importer.spriteBorder = new Vector4(30,30,30,30);
            importer.userData = "CollectionBook.Initialized";
            importer.SaveAndReimport();
        }
        cardPrefab = AssetDatabase.LoadAssetAtPath<JourneyCollectionCardView>(CardPath);
        if (cardPrefab == null) cardPrefab = CreateCard();
        var screen = AssetDatabase.LoadAssetAtPath<JourneyScreenView>(BookPath);
        if (screen == null) screen = CreateBook();
        var catalog = JourneyUIPrefabs.Load();
        if (catalog == null) throw new InvalidOperationException("JourneyUIPrefabs.asset is missing.");
        var screens = new List<JourneyScreenView>(catalog.screens);
        int index = screens.FindIndex(s => s != null && s.screen == JourneyScreenId.FlashcardCollection);
        if (index >= 0) screens[index] = screen; else screens.Add(screen);
        catalog.screens = screens.ToArray(); EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        Selection.activeObject = screen; Debug.Log("COLLECTION BOOK CREATED AND CONNECTED: existing prefabs preserved.");
    }

    public static void BuildBatch()
    {
        try { AssetDatabase.Refresh(); CreateAndConnect(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    static JourneyCollectionCardView CreateCard()
    {
        var root = Box("CollectionFlashcard",null); root.sizeDelta = new Vector2(212,328);
        try
        {
            var view = root.gameObject.AddComponent<JourneyCollectionCardView>();
            Pic(root,Art("FlashcardFrame"),false).type = Image.Type.Sliced;
            Words(Area("Brand",root,.07f,.02f,.68f,.09f),"浮生六阶",28,Blue,true);
            view.portrait = Pic(Area("Portrait",root,.10f,.145f,.80f,.54f),AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyArt/RouteCharacterPreview.png"));
            view.cardTitle = Words(Area("CardTitle",root,.08f,.735f,.84f,.10f),"少年小智",29,Blue,true);
            view.quote = Words(Area("Quote",root,.12f,.86f,.76f,.085f),"浮生六阶  ·  一路珍藏",13,Blue,false);
            var badge = Area("StageBadge",root,.69f,.035f,.29f,.19f); Pic(badge,Art("StageBadge"));
            view.stage = Words(Area("StageLabel",badge,.11f,.34f,.78f,.32f),"少年期",12,Ink,true);
            return PrefabUtility.SaveAsPrefabAsset(root.gameObject,CardPath).GetComponent<JourneyCollectionCardView>();
        }
        finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
    }

    static JourneyScreenView CreateBook()
    {
        var root = Box("CollectionBook",null);
        try
        {
            var screen = root.gameObject.AddComponent<JourneyScreenView>(); screen.screen = JourneyScreenId.FlashcardCollection;
            screen.canvas = root.gameObject.AddComponent<Canvas>(); screen.canvas.renderMode = RenderMode.ScreenSpaceOverlay; screen.canvas.sortingOrder = 2200;
            var scaler = root.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720); scaler.matchWidthOrHeight = .5f;
            root.gameObject.AddComponent<GraphicRaycaster>();
            var backdrop = root.gameObject.AddComponent<Image>(); backdrop.color = new Color(.055f,.115f,.12f,.98f);
            screen.safeArea = Area("SafeArea",root,0,0,1,1);
            screen.safeArea.offsetMin = new Vector2(12,12); screen.safeArea.offsetMax = new Vector2(-12,-12);
            screen.safeArea.gameObject.AddComponent<JourneySafeArea>();
            screen.content = Area("BookContent",screen.safeArea,0,0,1,1);
            var fit = screen.content.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 1280f/720;
            var view = root.gameObject.AddComponent<JourneyCollectionBookView>(); view.screen = screen;
            var legacy = root.gameObject.AddComponent<JourneyFlashcardView>(); legacy.screen = screen; legacy.book = view;
            var content = screen.content;
            view.characterTab = Tab("CharacterTab",content,45,302,new Color(.82f,.38f,.32f),"人物","PersonIcon",out view.characterTabSelected);
            view.bossTab = Tab("BossTab",content,45,385,new Color(.32f,.52f,.72f),"Boss","BossIcon",out view.bossTabSelected);
            Pic(Region("OpenBook",content,112,40,1110,650),Art("OpenBook"));
            // The tabs extend beyond the cover and remain above it for touch input.
            view.characterTab.transform.SetAsLastSibling(); view.bossTab.transform.SetAsLastSibling();
            screen.title = Words(Region("BookTitle",content,216,78,370,38),"人生图鉴",28,Ink,true); screen.title.alignment = TextAlignmentOptions.MidlineLeft;
            view.collectionCount = Words(Region("CollectionCount",content,742,82,385,31),"人物图鉴   已收录 0 / 14",17,Ink,false);
            var groups = new List<JourneyCollectionBookView.Group>();
            var first = Area("CharactersSpread01",content,0,0,1,1);
            groups.Add(Group("InfancyGroup",first,LifeStage.Infancy,false,191,127,1));
            groups.Add(Group("ChildhoodGroup",first,LifeStage.Childhood,false,191,369,3));
            groups.Add(Group("AdolescenceGroup",first,LifeStage.Adolescence,false,716,127,3));
            groups.Add(Group("YoungAdultGroup",first,LifeStage.YoungAdult,false,716,369,3));
            var second = Area("CharactersSpread02",content,0,0,1,1);
            groups.Add(Group("MiddleAgeGroup",second,LifeStage.MiddleAge,false,191,170,3));
            groups.Add(Group("OldAgeGroup",second,LifeStage.OldAge,false,716,170,1));
            Words(Region("LeftPageNote",second,216,514,370,70),"忙碌的日子里，也留下自己的模样。",20,Ink,false);
            Words(Region("RightPageNote",second,742,514,370,70),"走过的每一程，都值得珍藏。",20,Ink,false);
            view.characterSpreads = new[] { first.gameObject,second.gameObject }; second.gameObject.SetActive(false);
            var bosses = Area("BossSpread01",content,0,0,1,1);
            groups.Add(Group("ChildhoodBossGroup",bosses,LifeStage.Childhood,true,191,127,1));
            groups.Add(Group("AdolescenceBossGroup",bosses,LifeStage.Adolescence,true,191,369,1));
            groups.Add(Group("YoungAdultBossGroup",bosses,LifeStage.YoungAdult,true,716,127,1));
            groups.Add(Group("MiddleAgeBossGroup",bosses,LifeStage.MiddleAge,true,716,369,1));
            view.bossSpreads = new[] { bosses.gameObject }; bosses.gameObject.SetActive(false); view.groups = groups.ToArray();
            view.baseCards = new[] { Base(LifeStage.Infancy,"小小的开始","第一次抬头，第一次向着光爬行。", "Assets/Sprite/角色动画/婴儿动画/预制体/普通形态/婴儿角色.prefab"),
                Base(LifeStage.OldAge,"慢慢走到这里","走过热闹与忙碌，终于可以慢慢看看沿途的风景。","Assets/Sprite/角色动画/老年动画/预制体/普通形态/老年角色.prefab") };
            var nav = Area("PageNavigation",content,0,0,1,1); view.navigation = nav.gameObject;
            view.previous = ImageButton(Region("PreviousPage",nav,216,587,54,54),Art("PageArrow"));
            view.next = ImageButton(Region("NextPage",nav,1136,587,54,54),Art("PageArrow"));
            view.next.GetComponent<Image>().rectTransform.localScale = new Vector3(-1,1,1);
            view.pageNumber = Words(Region("PageNumber",nav,1014,601,110,27),"1 / 2",21,Ink,true);
            Words(Region("PageHint",nav,410,689,490,22),"点击卡片查看详情",14,new Color(.85f,.84f,.77f),false);
            BuildDetail(view,content); legacy.detailContent = view.detail;
            AddAuthoringPreview(view);
            var close = ImageButton(Region("CloseButton",content,1170,7,48,48),Art("CloseButton"));
            var closeText = Words(Area("AccessibleLabel",close.transform,0,0,1,1),"",1,Color.clear,false);
            screen.actions = new[] { new JourneyScreenView.ActionBinding { action = JourneyUIAction.Back,button = close,caption = closeText } };
            return PrefabUtility.SaveAsPrefabAsset(root.gameObject,BookPath).GetComponent<JourneyScreenView>();
        }
        finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
    }

    static void AddAuthoringPreview(JourneyCollectionBookView view)
    {
        foreach (var group in view.groups)
        {
            if (group.boss || (group.stage != LifeStage.Infancy && group.stage != LifeStage.Childhood && group.stage != LifeStage.Adolescence)) continue;
            var slot = group.slots[0]; var card = slot.card;
            if (group.stage == LifeStage.Infancy)
            {
                var data = view.baseCards.First(c => c.stage == group.stage);
                card.cardTitle.text=data.title;card.portrait.sprite=data.portrait;card.quote.text=data.description;
            }
            else
            {
                var route=JourneyRouteSettings.Load().routes.First(r => r.stage == group.stage);
                card.cardTitle.text=route.cardTitle;card.portrait.sprite=route.characterSprite;card.quote.text=route.cardQuote;
            }
            card.stage.text=JourneyFlashcardPanel.BookStageTitle(group.stage);
            card.gameObject.SetActive(true);slot.locked.SetActive(false);
        }
        view.collectionCount.text="人物图鉴  ·  布局预览";
    }

    static JourneyCollectionBookView.BaseCard Base(LifeStage stage,string title,string description,string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var sprite = prefab != null ? prefab.GetComponentsInChildren<SpriteRenderer>(true).Select(s => s.sprite).FirstOrDefault(s => s != null) : null;
        return new JourneyCollectionBookView.BaseCard { stage=stage,title=title,description=description,portrait=sprite };
    }

    static JourneyCollectionBookView.Group Group(string name,Transform parent,LifeStage stage,bool boss,float x,float y,int count)
    {
        var root = Region(name,parent,x,y,420,224);
        var title = Words(Area("StageTitle",root,0,0,1,.15f),JourneyFlashcardPanel.BookStageTitle(stage),24,Ink,true);
        var slots = new JourneyCollectionBookView.Slot[count];
        for (int i=0;i<count;i++)
        {
            float left = count == 1 ? 150 : 22+i*139;
            var rect = Area("CardSlot"+(i+1).ToString("00"),root,left/420,45f/224,106f/420,164f/224);
            var touch = rect.gameObject.AddComponent<Image>(); touch.color = Color.clear;
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = touch; button.navigation = new Navigation { mode=Navigation.Mode.None };
            var card = (JourneyCollectionCardView)PrefabUtility.InstantiatePrefab(cardPrefab,rect);
            Stretch((RectTransform)card.transform); card.gameObject.SetActive(false);
            var locked = Area("LockedCard",rect,0,0,1,1); Pic(locked,Art("LockedCard"));
            var caption = Words(Area("LockedCaption",locked,.04f,.67f,.92f,.15f),"尚未收录",13,new Color(.47f,.44f,.38f),false);
            slots[i] = new JourneyCollectionBookView.Slot { button=button,card=card,locked=locked.gameObject,lockedCaption=caption };
        }
        return new JourneyCollectionBookView.Group { stage=stage,boss=boss,slots=slots };
    }

    static void BuildDetail(JourneyCollectionBookView view,Transform parent)
    {
        var detail = Area("CardDetail",parent,0,0,1,1); view.detail = detail.gameObject;
        Words(Region("DetailEyebrow",detail,230,127,360,31),"珍藏的这一页",20,Ink,false);
        var art = Region("LargeCard",detail,279,170,280,433);
        view.detailCard = (JourneyCollectionCardView)PrefabUtility.InstantiatePrefab(cardPrefab,art); Stretch((RectTransform)view.detailCard.transform);
        view.detailLocked = Area("LockedCard",art,0,0,1,1).gameObject; Pic((RectTransform)view.detailLocked.transform,Art("LockedCard"));
        Words(Area("LockedCaption",view.detailLocked.transform,.1f,.68f,.8f,.1f),"尚未收录",22,Ink,true);
        view.detailTitle = Words(Region("DetailTitle",detail,744,163,365,65),"尚未收录的人物",30,Ink,true);
        view.detailTitle.alignment = TextAlignmentOptions.MidlineLeft;
        var scroll = Region("DescriptionScroll",detail,744,249,360,256);
        view.detailScroll = scroll.gameObject.AddComponent<ScrollRect>(); view.detailScroll.horizontal = false; view.detailScroll.movementType = ScrollRect.MovementType.Clamped;
        var viewport = Area("Viewport",scroll,0,0,1,1); viewport.gameObject.AddComponent<RectMask2D>();
        var target = viewport.gameObject.AddComponent<Image>(); target.color = Color.clear;
        var body = Box("Description",viewport); body.anchorMin = new Vector2(0,1); body.anchorMax = Vector2.one; body.pivot = new Vector2(.5f,1); body.sizeDelta = Vector2.zero;
        view.detailDescription = body.gameObject.AddComponent<Text>(); view.detailDescription.font = JourneyUIFont.Resolve(font); view.detailDescription.fontSize=21; view.detailDescription.color=Ink;
        view.detailDescription.raycastTarget=false; view.detailDescription.alignment=TextAlignmentOptions.TopLeft; view.detailDescription.lineSpacing=30.24f;
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        view.detailScroll.viewport=viewport; view.detailScroll.content=body;
        var back = Region("BackToIndex",detail,816,564,200,45); view.detailBack=back.gameObject.AddComponent<Button>();
        var bg=back.gameObject.AddComponent<Image>(); bg.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"); bg.type=Image.Type.Sliced; bg.color=Blue;
        view.detailBack.targetGraphic=bg; view.detailBack.navigation=new Navigation { mode=Navigation.Mode.None };
        Words(Area("Caption",back,0,0,1,1),"返回图鉴",22,Color.white,true);
        detail.gameObject.SetActive(false);
    }

    static Button Tab(string name,Transform parent,float x,float y,Color color,string title,string icon,out GameObject selected)
    {
        var root=Region(name,parent,x,y,142,72); var image=Pic(root,Art("SideTab"),false); image.color=color;
        image.raycastTarget=true;
        var button=root.gameObject.AddComponent<Button>(); button.targetGraphic=image; button.navigation=new Navigation { mode=Navigation.Mode.None };
        var marker=Area("SelectedHighlight",root,.05f,.07f,.92f,.86f); var markImage=Pic(marker,Art("SideTab")); markImage.color=new Color(1,1,1,.22f); selected=marker.gameObject;
        Pic(Area("Icon",root,.14f,.18f,.31f,.62f),Art(icon));
        Words(Area("Caption",root,.49f,.2f,.40f,.56f),title,23,Color.white,true);
        return button;
    }
    static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder+name+".png");
    static RectTransform Box(string name,Transform parent)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); if(parent!=null)rect.SetParent(parent,false); return rect;
    }
    static void Stretch(RectTransform r) { r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero; }
    static RectTransform Area(string name,Transform parent,float x,float y,float w,float h)
    {
        var r=Box(name,parent); r.anchorMin=new Vector2(x,1-y-h); r.anchorMax=new Vector2(x+w,1-y);r.offsetMin=r.offsetMax=Vector2.zero; return r;
    }
    static RectTransform Region(string name,Transform parent,float x,float y,float w,float h) => Area(name,parent,x/1280,y/720,w/1280,h/720);
    static Image Pic(RectTransform root,Sprite sprite,bool preserve=true)
    {
        var image=root.gameObject.AddComponent<Image>(); image.sprite=sprite;image.preserveAspect=preserve;image.raycastTarget=false; return image;
    }
    static Button ImageButton(RectTransform root,Sprite sprite)
    {
        var image=Pic(root,sprite);image.raycastTarget=true;var button=root.gameObject.AddComponent<Button>();button.targetGraphic=image;button.navigation=new Navigation { mode=Navigation.Mode.None };return button;
    }
    static Text Words(RectTransform root,string value,int size,Color color,bool bold)
    {
        var text=root.gameObject.AddComponent<Text>();text.font = JourneyUIFont.Resolve(font);text.text=value;text.fontSize=size;text.color=color;text.raycastTarget=false;
        text.font = JourneyUIFont.Resolve(font, bold);text.fontStyle=FontStyles.Normal;text.alignment=TextAlignmentOptions.Midline;text.richText=false;
        text.enableAutoSizing=true;text.fontSizeMin=7;text.fontSizeMax=size;
        text.enableWordWrapping=true;text.overflowMode=TextOverflowModes.Truncate;return text;
    }
}
