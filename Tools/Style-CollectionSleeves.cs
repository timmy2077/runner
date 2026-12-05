using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Explicit one-time authored revision, executed only inside the isolated QA project.
public static class CollectionSleeveAuthoring
{
    const string BookPath = "Assets/Prefabs/UI/CollectionBook.prefab";
    static TMP_FontAsset font, headingFont;
    static Color ink = new Color32(102, 75, 49, 255), quiet = new Color32(157, 127, 86, 255);
    static string[] names = {"Infancy", "Childhood", "Adolescence", "YoungAdult", "MiddleAge", "OldAge"};
    static string[] chapters = {"初生 · 向光而行", "童年 · 好奇的世界", "少年 · 追风的日子", "青年 · 写自己的路", "中年 · 肩上的温柔", "老年 · 慢慢看风景"};
    static string[] notes = {"每一个小小的开始，都值得被珍藏。", "把好奇留在心里，把成长收进这一页。", "那些奔跑与选择，组成了少年的模样。", "路有许多方向，每一次选择都是自己的答案。", "在忙碌与牵挂之间，也留下自己的模样。", "走过的每一程，都是这一生独有的风景。"};
    public static void Run()
    {
        try
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use isolated authoring script.");
            var root = PrefabUtility.LoadPrefabContents(BookPath);
            try
            {
                var book = root.GetComponent<JourneyCollectionBookView>();
                var content = book.screen.content;
                if (content.Find("InfancySleevePage") != null) throw new InvalidOperationException("Sleeve pages already exist; preserve subsequent manual edits.");
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/JourneyUI/Fonts/MiSansRegularSDF.asset");
                headingFont = book.groups.First(g => !g.boss).stageTitle.font;
                foreach (var old in book.characterSpreads.Concat(book.bossSpreads)) old.SetActive(false);
                book.characterSpreads[0].name = "LegacyCharacterPages";
                book.bossSpreads[0].name = "LegacyBossPages";
                var groups = new List<JourneyCollectionBookView.Group>();
                var pages = new List<GameObject>();
                var routes = JourneyRouteSettings.Load();
                var campaign = LifeJourneySettings.Load();
                for (int stage = 0; stage < 6; stage++)
                {
                    var page = Rect(names[stage]+"SleevePage", content, new Vector2(-7.5f,6.5f), new Vector2(883,501));
                    page.SetSiblingIndex(book.characterSpreads[0].transform.GetSiblingIndex());
                    pages.Add(page.gameObject);
                    var title = Words("StageTitle", page, new Vector2(-225,211), new Vector2(365,35), JourneyFlashcardPanel.BookStageTitle((LifeStage)stage), 25, ink, true);
                    Words("ChapterCaption", page, new Vector2(-225,175), new Vector2(365,26), "人生图鉴  /  第 "+(stage+1).ToString("00")+" 章", 12, quiet);
                    var data = book.baseCards.First(c => (int)c.stage == stage);
                    bool single = stage == 0 || stage == 5;
                    var slots = new List<JourneyCollectionBookView.Slot>();
                    slots.Add(Slot("Card01", page, (LifeStage)stage, single ? new Vector2(-225,-16) : new Vector2(-327,-18), single ? 190 : 142, data));
                    var stageRoutes = routes.routes.Where(r => (int)r.stage == stage).ToArray();
                    for (int i = 0; i < stageRoutes.Length; i++)
                    {
                        float[] positions = {-133,133,327};
                        slots.Add(Slot("Card"+(i+2).ToString("00"), page, (LifeStage)stage, new Vector2(positions[i],-18), 142, null));
                    }
                    if (single)
                    {
                        Words("ChapterNumber", page, new Vector2(225,140), new Vector2(330,86), (stage+1).ToString("00"), 62, new Color32(214,188,143,255));
                        Words("ChapterTitle", page, new Vector2(225,65), new Vector2(340,50), chapters[stage], 25, ink, true);
                        Words("StageDescription", page, new Vector2(225,-15), new Vector2(330,102), campaign.stages[stage].introduction, 17, ink);
                        var divider = Pic("PageDivider", page, new Vector2(225,-100), new Vector2(156,1), null); divider.color = new Color32(214,188,143,255);
                        Words("PageNote", page, new Vector2(225,-145), new Vector2(325,60), notes[stage], 15, quiet);
                    }
                    else
                    {
                        Words("PageHeading", page, new Vector2(225,211), new Vector2(360,35), "成长的可能", 25, ink, true);
                        Words("StageDescription", page, new Vector2(225,169), new Vector2(360,44), notes[stage], 13, quiet);
                    }
                    groups.Add(new JourneyCollectionBookView.Group {stage=(LifeStage)stage, stageTitle=title, slots=slots.ToArray()});
                    page.gameObject.SetActive(stage == 0);
                }
                var bossPage = Rect("BossSleevePage", content, new Vector2(-7.5f,6.5f), new Vector2(883,501));
                bossPage.SetSiblingIndex(book.characterSpreads[0].transform.GetSiblingIndex());
                Words("BossHeading", bossPage, new Vector2(-225,211), new Vector2(365,35), "心魔图鉴", 25, ink, true);
                Words("BossCaption", bossPage, new Vector2(225,211), new Vector2(365,35), "挑战与和解", 25, ink, true);
                Words("BossNote", bossPage, new Vector2(-225,175), new Vector2(365,26), "跨过难关，珍藏与自己的和解。", 12, quiet);
                Words("BossRightNote", bossPage, new Vector2(225,175), new Vector2(365,26), "每一场胜利，都让你更了解自己。", 12, quiet);
                for (int stage = 1; stage <= 4; stage++)
                {
                    float[] positions = {-327,-133,133,327};
                    var slot = Slot("BossCard"+stage.ToString("00"), bossPage, (LifeStage)stage, new Vector2(positions[stage-1],-18), 142, null, true);
                    var label = Words("BossStage"+stage, bossPage, new Vector2(positions[stage-1],-223), new Vector2(180,22), JourneyFlashcardPanel.BookStageTitle((LifeStage)stage), 12, quiet);
                    groups.Add(new JourneyCollectionBookView.Group {stage=(LifeStage)stage,boss=true,slots=new[]{slot}});
                }
                bossPage.gameObject.SetActive(false);
                book.characterStagePages = false;
                book.characterSpreads = pages.ToArray();
                book.bossSpreads = new[]{bossPage.gameObject};
                book.groups = groups.ToArray();
                book.collectionCount = Words("CollectionCount", book.navigation.transform, new Vector2(0,-233), new Vector2(380,25), "人物图鉴   本页已收录 1 / 1", 13, quiet);
                PrefabUtility.SaveAsPrefabAsset(root, BookPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("COLLECTION SLEEVE AUTHORING PASSED");
            EditorApplication.Exit(0);
        }
        catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
    static JourneyCollectionBookView.Slot Slot(string name, Transform parent, LifeStage stage, Vector2 position, float width, JourneyCollectionBookView.BaseCard data, bool boss=false)
    {
        float height=width*186/121;
        var root = Rect(name,parent,position,new Vector2(width+32,height+76));
        var sleeve=Pic("Sleeve",root,new Vector2(0,22),new Vector2(width+24,height+28),Art("CardSleeve"));
        sleeve.type=Image.Type.Sliced;sleeve.pixelsPerUnitMultiplier=1.5f;sleeve.raycastTarget=true;
        var button=root.gameObject.AddComponent<Button>();button.targetGraphic=sleeve;button.transition=Selectable.Transition.None;
        button.navigation=new Navigation{mode=Navigation.Mode.None};
        var cardRoot=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/CardSlot.prefab"),root);
        cardRoot.name="CardContent";
        var rect=cardRoot.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(0,22);rect.sizeDelta=new Vector2(121,186);rect.localScale=Vector3.one*(width/121);
        var card=cardRoot.GetComponent<JourneyCollectionCardView>();card.ApplyStage(stage);
        foreach(var graphic in cardRoot.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
        foreach(var nested in cardRoot.GetComponentsInChildren<Button>(true))nested.enabled=false;
        if(data!=null){card.cardTitle.text=data.title;card.quote.text=data.description;card.portrait.sprite=data.portrait;}
        var locked=Rect("LockedState",root,new Vector2(0,22),new Vector2(width,height));
        string[] silhouette={"Infancy","Childhood","Adolescence","Youth","MiddleAge","OldAge"};
        var ghost=Pic("UnknownPortrait",locked,new Vector2(0,25),new Vector2(width*.48f,height*.4f),boss ? Art("BossIconUnselected") : AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/LoadingReference/"+silhouette[(int)stage]+"Silhouette.png"));
        ghost.color=new Color32(188,162,119,180);ghost.preserveAspect=true;
        var caption=Words("LockedCaption",locked,new Vector2(0,-height*.17f),new Vector2(width,28),"尚未收录",14,quiet);
        var hint=Words("UnlockHint",locked,new Vector2(0,-height*.34f),new Vector2(width-8,height*.22f),"走进这一时期，收录自己的模样。",10,quiet);
        var top=Pic("TopLeftCorner",root,new Vector2(-width*.5f+3,22+height*.5f-3),new Vector2(23,23),Art("SleeveCorner"));
        top.rectTransform.pivot=new Vector2(.2f,.8f);
        var bottom=Pic("BottomRightCorner",root,new Vector2(width*.5f-3,22-height*.5f+3),new Vector2(23,23),Art("SleeveCorner"));
        bottom.rectTransform.localRotation=Quaternion.Euler(0,0,180);bottom.rectTransform.pivot=new Vector2(.2f,.8f);
        float labelY=22-height*.5f-32;
        var label=Words("CollectionLabel",root,new Vector2(0,labelY),new Vector2(width+30,25),"01 · "+(data!=null?data.title:"待收录"),14,ink);
        var status=Words("CollectionStatus",root,new Vector2(0,labelY-23),new Vector2(width+30,22),data!=null?"已收录 · 点击翻看":"尚未收录",10,quiet);
        cardRoot.SetActive(data!=null);locked.gameObject.SetActive(data==null);
        return new JourneyCollectionBookView.Slot{button=button,card=card,unlockedContent=cardRoot,locked=locked.gameObject,lockedCaption=caption,lockedHint=hint,collectionLabel=label,collectionStatus=status};
    }
    static Sprite Art(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/CollectionBook/"+name+".png");
    static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=position;r.sizeDelta=size;return r;
    }
    static Image Pic(string name,Transform parent,Vector2 position,Vector2 size,Sprite sprite)
    {var image=Rect(name,parent,position,size).gameObject.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=false;return image;}
    static TextMeshProUGUI Words(string name,Transform parent,Vector2 position,Vector2 size,string text,float sizeValue,Color color,bool heading=false)
    {
        var tmp=Rect(name,parent,position,size).gameObject.AddComponent<TextMeshProUGUI>();tmp.font=heading?headingFont:font;tmp.text=text;tmp.fontSize=sizeValue;tmp.fontStyle=FontStyles.Normal;tmp.color=color;tmp.alignment=TextAlignmentOptions.Center;tmp.raycastTarget=false;tmp.enableWordWrapping=true;tmp.overflowMode=TextOverflowModes.Overflow;return tmp;
    }
}
