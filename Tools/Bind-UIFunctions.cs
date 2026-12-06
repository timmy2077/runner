using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Explicit one-time binding repair, run only in an isolated project. Never runs on import/open.
public static class UIFunctionAuthoring
{
    static readonly Color Gold = new Color(185f/255,133f/255,75f/255);
    static readonly string[] Portraits = {"Infancy","Childhood","Adolescence","Youth","MiddleAge","OldAge"};
    static readonly string[] StageItems = {"奶瓶","风车","足球","电脑","公文包","拐杖"};
    public static readonly string[] Prefabs = {"LoadingPanel","PausePanel","StageTransition","SettingsPanel","EventChoicePanel","CollectionBook","MainMenu"};
    public static void Run()
    {
        try {
            if (!Application.isBatchMode || !Application.dataPath.Contains("JourneyValidation")) throw new Exception("Use an isolated QA project.");
            foreach(var name in Prefabs) {
                string path="Assets/Prefabs/UI/"+name+".prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                try {
                    if(name=="LoadingPanel") Loading(root);
                    else if(name=="PausePanel" || name=="StageTransition") Timeline(root,name=="StageTransition");
                    else if(name=="SettingsPanel") Settings(root);
                    else if(name=="EventChoicePanel") Event(root);
                    else if(name=="CollectionBook") Book(root);
                    else root.GetComponent<JourneyScreenView>().Find(JourneyUIAction.Resume).button.interactable=false;
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                } finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            var catalog=JourneyUIPrefabs.Load();
            catalog.screens=Enum.GetValues(typeof(JourneyScreenId)).Cast<JourneyScreenId>().Select(id=>
                AssetDatabase.LoadAssetAtPath<JourneyScreenView>("Assets/Prefabs/UI/"+(id==JourneyScreenId.FlashcardCollection?"CollectionBook":id.ToString())+".prefab")).ToArray();
            if(catalog.screens.Any(v=>v==null))throw new Exception("Catalog screen missing");
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets(); Debug.Log("UI FUNCTION BINDINGS PASSED"); EditorApplication.Exit(0);
        } catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
    static T Add<T>(GameObject root) where T:Component => root.GetComponent<T>() ?? root.AddComponent<T>();
    static Transform Find(Transform root,string name) => root.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
    static T Get<T>(Transform root,string name) where T:Component => Find(root,name).GetComponent<T>();
    static Sprite Portrait(int i) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/MainMenuReference/"+Portraits[i]+".png");
    static JourneyScreenView.ActionBinding Action(Transform root,string button,JourneyUIAction action) {
        var b=Get<Button>(root,button); return new JourneyScreenView.ActionBinding{action=action,button=b,caption=b.GetComponentInChildren<TextMeshProUGUI>(true)};
    }
    static void Loading(GameObject root)
    {
        var view=Add<JourneyLoadingView>(root);
        view.characters=Portraits.Select(n=>Get<Image>(root.transform,n+"Silhouette")).ToArray();
        view.stepSeconds=.2f; view.displaySeconds=2; view.idleColor=Color.white; view.activeColor=Gold; view.ApplyElapsed(0);
        root.GetComponent<JourneyScreenView>().progressFill.fillAmount=0;
    }
    static void Timeline(GameObject root,bool transition)
    {
        var art=Find(root.transform,"PauseArtwork"); var screen=root.GetComponent<JourneyScreenView>();
        var view=Add<JourneyStageProgressView>(root);
        view.stageLabel=transition ? Get<TextMeshProUGUI>(art,"Title") : Get<TextMeshProUGUI>(art,"StageLabel");
        // The stage-clear title has a wrapper named Title.
        if(transition) view.stageLabel=art.Find("Title/Text").GetComponent<TextMeshProUGUI>();
        view.percentage=Get<TextMeshProUGUI>(art,"StageNum");
        view.currentStage=art.Find("StageTimeline/Stage01/StageLabel").GetComponent<TextMeshProUGUI>();
        view.nextStage=art.Find("StageTimeline/Stage02/StageLabel").GetComponent<TextMeshProUGUI>();
        view.progressFill=Get<Image>(art,"TrackHighlight"); view.progressFill.type=Image.Type.Filled;
        view.progressFill.fillMethod=Image.FillMethod.Horizontal; view.progressFill.fillOrigin=0;
        view.player=Get<Image>(art,"Player");view.stagePortraits=Enumerable.Range(0,6).Select(Portrait).ToArray();
        view.currentStageIcon=(art.Find("StageTimeline/Stage01/StageItemIcon") ?? art.Find("StageTimeline/Stage01/Football")).GetComponent<Image>();
        view.nextStageIcon=(art.Find("StageTimeline/Stage02/StageItemIcon") ?? art.Find("StageTimeline/Stage02/Football")).GetComponent<Image>();
        view.stageItems=StageItems.Select(n=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/CardDeck/"+n+".png")).ToArray();
        screen.actions=new[]{Action(art,"ExitButton",JourneyUIAction.ReturnToMenu),Action(art,"ResumeButton",transition ? JourneyUIAction.NextStage : JourneyUIAction.Resume)};
        if(transition) {screen.title=view.stageLabel;screen.safeArea=art.parent as RectTransform;screen.content=art as RectTransform;}
    }
    static void Event(GameObject root)
    {
        var view=root.GetComponent<JourneyEventPanelView>(); var cards=Find(root.transform,"Cards");
        view.prompt=Get<TextMeshProUGUI>(root.transform,"EventPrompt");view.choices=new JourneyEventPanelView.Choice[3];
        for(int i=0;i<3;i++) {
            var card=cards.GetChild(i); var outline=Add<Outline>(card.gameObject);
            outline.effectColor=Gold;outline.effectDistance=new Vector2(4,-4);outline.enabled=false;
            view.choices[i]=new JourneyEventPanelView.Choice{button=card.GetComponent<Button>(), title=Get<TextMeshProUGUI>(card,"CardTitle"),artwork=Get<Image>(card,"Artwork"),effect=Get<TextMeshProUGUI>(card,"DescriptionText"),selectedOutline=outline};
        }
        view.confirm=root.GetComponentsInChildren<Button>(true).First(b=>b.name=="ConfirmButton" && b.gameObject.activeSelf);
        view.confirmCaption=view.confirm.GetComponentInChildren<TextMeshProUGUI>(true);
    }
    static void Settings(GameObject root)
    {
        var art=Find(root.transform,"SettingsArtwork"); var view=Add<JourneySettingsView>(root);
        view.musicVolume=art.Find("MusicVolumeRow/Slider").GetComponent<Slider>();
        view.effectsVolume=art.Find("EffectsVolumeRow/Slider").GetComponent<Slider>();
        view.chinese=Get<Button>(art,"ChineseButton");view.english=Get<Button>(art,"EnglishButton");
        view.contact=Get<Button>(art,"ContactButton");view.manual=Get<Button>(art,"ManualButton");
        view.clearSave=Get<Button>(art,"ClearSaveButton");view.manualSave=Get<Button>(art,"ManualSaveButton");view.exitGame=Get<Button>(art,"ExitGameButton");
        if(view.infoPanel==null) {
            var panel=Panel("SettingsInfoPanel",root.GetComponent<JourneyScreenView>().safeArea,900,510);
            view.infoPanel=panel.gameObject;view.infoTitle=Text("InfoTitle",panel,new Vector2(0,195),new Vector2(760,60),30);
            view.infoScroll=Scroll(panel,new Vector2(0,5),new Vector2(760,300),out view.infoText);
            view.closeInfo=Button("CloseInfoButton",panel,new Vector2(0,-195),"返回");view.infoPanel.SetActive(false);
        }
    }
    static void Book(GameObject root)
    {
        var book=root.GetComponent<JourneyCollectionBookView>();var content=Find(root.transform,"BookContent");
        book.characterTab=Get<Button>(content,"CharacterTab");book.bossTab=Get<Button>(content,"BossTab");
        book.characterTabSelected=book.characterTab.transform.Find("SelectedHighlight").gameObject;
        book.bossTabSelected=book.bossTab.transform.Find("SelectedHighlight").gameObject;
        book.characterIcon=book.characterTab.transform.Find("Icon").GetComponent<Image>();book.bossIcon=book.bossTab.transform.Find("Icon").GetComponent<Image>();
        Func<string,Sprite> icon=n=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/CollectionBook/"+n+".png");
        book.characterSelectedSprite=icon("PersonIconSelected");book.characterUnselectedSprite=icon("PersonIconUnselected");
        book.bossSelectedSprite=icon("BossIconSelected");book.bossUnselectedSprite=icon("BossIconUnselected");
        var player=Find(content,"PlayerSpread");var boss=Find(content,"BossSpread");
        book.characterSpreads=new[]{player.gameObject};book.bossSpreads=new[]{boss.gameObject};book.characterStagePages=true;
        var groups=new List<JourneyCollectionBookView.Group>();
        foreach(var spread in new[]{player,boss}) {
            for(int i=0;i<spread.childCount;i++) {
                var group=spread.GetChild(i);var slots=new List<JourneyCollectionBookView.Slot>();
                foreach(var button in group.GetComponentsInChildren<Button>(true)) {
                    var card=button.GetComponent<JourneyCollectionCardView>();
                    bool character=spread==player;
                    var art=character ? button.transform.Find("CardArtwork") : button.transform.Find("card");
                    if(card==null) {card=button.gameObject.AddComponent<JourneyCollectionCardView>();card.applySkinOnEnable=false;card.portrait=art.GetComponent<Image>();}
                    var locked=button.transform.Find("LockedState");
                    if(locked==null) {var label=Text("LockedState",button.transform,Vector2.zero,new Vector2(140,100),23);label.text="尚未收录";locked=label.transform;}
                    slots.Add(new JourneyCollectionBookView.Slot{button=button,card=card,unlockedContent=art.gameObject,locked=locked.gameObject,lockedCaption=locked.GetComponent<TextMeshProUGUI>()});
                }
                groups.Add(new JourneyCollectionBookView.Group{stage=spread==player?LifeStage.Infancy:(LifeStage)(i+1),boss=spread==boss,stageTitle=Get<TextMeshProUGUI>(group,"StageTitle"),slots=slots.ToArray()});
            }
        }
        book.groups=groups.ToArray();
        var bases=(book.baseCards??new JourneyCollectionBookView.BaseCard[0]).ToList();
        var campaign=LifeJourneySettings.Load();
        for(int i=0;i<6;i++)if(!bases.Any(b=>(int)b.stage==i))bases.Add(new JourneyCollectionBookView.BaseCard{stage=(LifeStage)i,title=campaign.stages[i].title+"的自己",description=campaign.stages[i].introduction,portrait=Portrait(i)});
        book.baseCards=bases.ToArray();
        if(book.detail==null) {
            var panel=Panel("CardDetailPanel",book.screen.safeArea,1060,590);book.detail=panel.gameObject;
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/CardSlot.prefab");
            var card=(GameObject)PrefabUtility.InstantiatePrefab(prefab,panel);card.name="DetailCard";
            var rect=card.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(-290,15);rect.sizeDelta=new Vector2(300,430);
            book.detailCard=card.GetComponent<JourneyCollectionCardView>();card.GetComponent<Button>().interactable=false;
            var locked=Text("LockedDetail",panel,new Vector2(-290,15),new Vector2(300,430),30);locked.text="尚未收录";book.detailLocked=locked.gameObject;
            book.detailTitle=Text("DetailTitle",panel,new Vector2(155,230),new Vector2(570,60),30);
            book.detailScroll=Scroll(panel,new Vector2(155,5),new Vector2(570,350),out book.detailDescription);
            book.detailBack=Button("BackToIndexButton",panel,new Vector2(155,-230),"返回图鉴");book.detail.SetActive(false);
        }
        if(!book.HasBindings)throw new Exception("Book bindings incomplete");
    }
    static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;return r;
    }
    static RectTransform Panel(string name,Transform parent,float width,float height)
    {
        var r=Rect(name,parent,Vector2.zero,new Vector2(width,height));var image=r.gameObject.AddComponent<Image>();image.color=new Color(1,.95f,.84f);return r;
    }
    static TextMeshProUGUI Text(string name,Transform parent,Vector2 pos,Vector2 size,float fontSize)
    {
        var text=Rect(name,parent,pos,size).gameObject.AddComponent<TextMeshProUGUI>();
        text.font=Resources.Load<TMP_FontAsset>("JourneyUI/Fonts/MiSansRegularSDF");text.fontSize=fontSize;text.color=new Color(.3f,.2f,.13f);text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;return text;
    }
    static Button Button(string name,Transform parent,Vector2 pos,string caption)
    {
        var r=Rect(name,parent,pos,new Vector2(220,58));r.gameObject.AddComponent<Image>().color=Gold;var button=r.gameObject.AddComponent<Button>();
        var label=Text("Caption",r,Vector2.zero,r.sizeDelta,25);label.text=caption;label.color=Color.white;return button;
    }
    static ScrollRect Scroll(Transform parent,Vector2 pos,Vector2 size,out TextMeshProUGUI text)
    {
        var r=Rect("InfoScroll",parent,pos,size);var scroll=r.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;
        var viewport=Rect("Viewport",r,Vector2.zero,size);viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=new Color(1,1,1,.01f);
        text=Text("TextContent",viewport,Vector2.zero,size,25);var content=text.rectTransform;content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;content.sizeDelta=new Vector2(0,size.y);text.alignment=TextAlignmentOptions.TopLeft;text.raycastTarget=true;
        var fitter=text.gameObject.AddComponent<ContentSizeFitter>();fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.viewport=viewport;scroll.content=content;return scroll;
    }
}
