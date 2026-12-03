using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// First creation or explicit isolated migration only. Existing authored HUDs remain untouched.
public static class JourneyLevelHUDTools
{
    const string Art="Assets/Resources/JourneyUI/LevelHUD/";
    static readonly Color Ink=new Color32(104,70,45,255),Gold=new Color32(185,133,75,255);

    [MenuItem("浮生六阶/关卡UI/打开关卡预制体")]
    public static void Open()=>AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/GameHUD.prefab"));

    public static void AuthorMissing(JourneyScreenView screen)
    {
        if(screen.GetComponent<JourneyLevelHUDView>()!=null)return;
        var hud=screen.gameObject.AddComponent<JourneyLevelHUDView>();
        var legacy=Rect("LegacyControls",screen.safeArea,Vector2.zero,Vector2.zero);
        var oldChildren=new List<Transform>();foreach(Transform child in screen.safeArea)if(child!=legacy)oldChildren.Add(child);
        foreach(var child in oldChildren)child.SetParent(legacy,false);
        if(screen.fearShade!=null && !screen.fearShade.transform.IsChildOf(legacy))screen.fearShade.transform.SetParent(legacy,false);
        legacy.gameObject.SetActive(false);
        screen.safeArea.offsetMin=new Vector2(16,16);screen.safeArea.offsetMax=new Vector2(-16,-16);
        var scale=screen.GetComponent<CanvasScaler>();scale.referenceResolution=new Vector2(1280,720);scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var art=Rect("LevelHUDArtwork",screen.safeArea,Vector2.zero,Vector2.zero);Stretch(art);screen.content=art;
        var route=Rect("LevelRoute",art,new Vector2(0,-6),new Vector2(760,142));
        route.anchorMin=route.anchorMax=route.pivot=new Vector2(.5f,1);route.anchoredPosition=new Vector2(0,-6);
        Picture("RoutePlate",route,0,0,760,90,"RoutePlate");
        Picture("Skyline",route,8,3,744,55,"Skyline");
        var line=Flat("RouteLine",route,36,57,688,4,new Color32(242,181,92,255));
        hud.routeNodes=new Image[15];
        for(int i=0;i<hud.routeNodes.Length;i++) {
            float x=36+i*688f/(hud.routeNodes.Length-1);
            var node=Picture("Node"+(i+1).ToString("00"),route,x-7,52,14,14,"Node");
            node.color=i<6?hud.reachedColor:hud.pendingColor;hud.routeNodes[i]=node;
            Flat("Center",node.transform,5,5,4,4,Gold);
        }
        hud.routeStart=Rect("RouteStart",route,new Vector2(36,-4),Vector2.zero);
        hud.routeEnd=Rect("RouteEnd",route,new Vector2(724,-4),Vector2.zero);
        hud.routeMarker=Rect("PlayerMarker",route,new Vector2(282,-4),new Vector2(46,54));hud.routeMarker.pivot=new Vector2(.5f,1);
        hud.routePortrait=Picture("Portrait",hud.routeMarker,0,0,46,54,null);hud.routePortrait.preserveAspect=true;
        var tag=Picture("RemainingProgressTag",route,258,92,244,42,"RemainingTag");
        hud.remainingProgress=Words("RemainingProgress",tag.transform,6,0,232,42,"剩余进度 64%",21,Gold,true);
        var settings=Picture("SettingsButton",art,0,0,104,102,"SettingsGears");
        settings.rectTransform.anchorMin=settings.rectTransform.anchorMax=settings.rectTransform.pivot=Vector2.one;
        settings.rectTransform.anchoredPosition=new Vector2(-8,-4);settings.raycastTarget=true;
        var button=settings.gameObject.AddComponent<Button>();button.targetGraphic=settings;
        var colors=button.colors;colors.highlightedColor=new Color(1,.97f,.88f);colors.pressedColor=new Color(.85f,.78f,.65f);button.colors=colors;
        var bindings=new List<JourneyScreenView.ActionBinding>(screen.actions);
        bindings.Add(new JourneyScreenView.ActionBinding{action=JourneyUIAction.Settings,button=button});screen.actions=bindings.ToArray();
        var cards=Rect("CharacterCards",art,new Vector2(12,4),new Vector2(556,180));
        cards.anchorMin=cards.anchorMax=cards.pivot=Vector2.zero;cards.anchoredPosition=new Vector2(12,4);
        Card(cards,"PlayerCard",0,"角色",out hud.playerPortrait,out hud.playerName,out hud.playerStatus,out hud.playerProgress);
        Card(cards,"BossCard",284,"BOSS",out hud.bossPortrait,out hud.bossName,out hud.bossStatus,out hud.bossProgress);
        string[] names={"Infancy","Childhood","Adolescence","Youth","MiddleAge","OldAge"};
        for(int i=0;i<names.Length;i++)hud.stagePortraits[i]=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/MainMenuReference/"+names[i]+".png");
        hud.fallbackBoss=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyArt/BossGhost.png");
        hud.playerPortrait.sprite=hud.routePortrait.sprite=hud.stagePortraits[1];hud.bossPortrait.sprite=hud.fallbackBoss;
        hud.playerName.text="童年期";hud.playerStatus.text="童年期 · 36%";hud.playerProgress.fillAmount=.36f;
        hud.bossName.text="黑影怪";hud.bossStatus.text="尚未登场";hud.bossProgress.fillAmount=0;
        RestyleReferenceCards(screen);
    }

    // Explicit visual migration; no import/runtime hooks. Call only for the requested card revision.
    public static void RestyleReferenceCards(JourneyScreenView screen)
    {
        var hud=screen.GetComponent<JourneyLevelHUDView>();var cards=screen.content.Find("CharacterCards") as RectTransform;
        cards.sizeDelta=new Vector2(556,150);
        ReferenceCard(cards.Find("PlayerCard"),out hud.playerLevel,out hud.playerResource);
        ReferenceCard(cards.Find("BossCard"),out hud.bossLevel,out hud.bossResource);
        string[] names={"Infancy","Childhood","Adolescence","Youth","MiddleAge","OldAge"};
        for(int i=0;i<names.Length;i++)hud.playerCardPortraits[i]=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"Head"+names[i]+".png");
        hud.playerPortrait.sprite=hud.playerCardPortraits[1];
        hud.playerStatus.text="1/1";hud.playerProgress.fillAmount=1;hud.playerLevel.text="lv.2";hud.playerResource.text="0";
        hud.bossLevel.text="lv.1";hud.bossResource.text="—";
        RoundCardCorners(screen);
        UseShieldResourceIcons(screen);
    }
    // Explicit corner-only revision: preserve all authored sizes, colors and positions.
    public static void RoundCardCorners(JourneyScreenView screen)
    {
        var cards=screen.content.Find("CharacterCards");
        foreach(string name in new[]{"PlayerCard","BossCard"}) {
            var plate=cards.Find(name+"/CardPlate").GetComponent<Image>();
            var inner=plate.transform.Find("Inner").GetComponent<Image>();
            plate.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"RoundedCardOuter.png");
            inner.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"RoundedCardInner.png");
            plate.type=inner.type=Image.Type.Sliced;
            var tag=cards.Find(name+"/NameTag").GetComponent<Image>();
            tag.sprite=inner.sprite;tag.type=Image.Type.Sliced;tag.color=new Color32(228,193,140,255);
            tag.rectTransform.localEulerAngles=Vector3.zero;
        }
    }
    public static void UseShieldResourceIcons(JourneyScreenView screen)
    {
        var cards=screen.content.Find("CharacterCards");
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"ReferenceShield.png");
        foreach(string name in new[]{"PlayerCard","BossCard"})
            cards.Find(name+"/ResourceBadge/Icon").GetComponent<Image>().sprite=sprite;
    }
    static void ReferenceCard(Transform card,out TextMeshProUGUI level,out TextMeshProUGUI resource)
    {
        const float s=266f/247;
        ((RectTransform)card).sizeDelta=new Vector2(266,137*s);
        // Editable rounded rectangle with a separate white border; the head overlaps its upper-left corner.
        var plate=card.Find("CardPlate").GetComponent<Image>();
        Place(plate.rectTransform,24,40,213,93);plate.sprite=null;plate.type=Image.Type.Simple;plate.color=Color.white;
        var inner=plate.transform.Find("Inner");if(inner==null)inner=Flat("Inner",plate.transform,0,0,1,1,new Color32(255,241,207,255)).transform;
        Place((RectTransform)inner,3,3,207,87);
        var checker=card.Find("CheckerPatch");if(checker!=null)checker.gameObject.SetActive(false);
        Place((RectTransform)card.Find("Portrait"),0,-3,125,108);
        var oldBadge=card.Find("RoleBadge");if(oldBadge!=null)UnityEngine.Object.DestroyImmediate(oldBadge.gameObject);
        var badge=card.Find("LevelBadge");if(badge==null)badge=Picture("LevelBadge",card,0,0,1,1,"ReferenceLevelBadge").transform;
        ReferenceImage(badge,165,10,58,54,"ReferenceLevelBadge");
        var levelNode=badge.Find("Level");if(levelNode==null)levelNode=Words("Level",badge,0,0,1,1,"lv.1",19,Ink,true).transform;
        level=levelNode.GetComponent<TextMeshProUGUI>();Place(level.rectTransform,4,22,50,28);level.font=JourneyUIFont.Bold;level.fontSize=20*s;
        var tier=badge.Find("TierLabel");if(tier==null)tier=Words("TierLabel",badge,20*s,2*s,32*s,18*s,"STAGE",8,Gold,true).transform;
        badge.gameObject.SetActive(false);
        ReferenceImage(card.Find("NameTag"),115,45,107,39,"ReferenceNameTag");card.Find("NameTag").localEulerAngles=Vector3.zero;
        var title=card.Find("NameTag/Name").GetComponent<TextMeshProUGUI>();Place(title.rectTransform,2,3,103,33);
        title.fontSizeMax=26*s;title.fontSizeMin=14*s;title.fontSize=26*s;title.font=JourneyUIFont.Bold;title.enableAutoSizing=true;
        title.rectTransform.localEulerAngles=new Vector3(0,0,5);
        var status=card.Find("Status").GetComponent<TextMeshProUGUI>();Place(status.rectTransform,172,78,57,18);
        status.font=JourneyUIFont.Bold;status.fontSize=12*s;status.enableAutoSizing=false;status.alignment=TextAlignmentOptions.MidlineRight;
        ReferenceImage(card.Find("ProgressTrack"),105,94,125,34,"ReferenceMeterTrack");
        ReferenceImage(card.Find("ProgressTrack/ProgressFill"),0,0,125,34,"ReferenceMeterFill");
        var fill=card.Find("ProgressTrack/ProgressFill").GetComponent<Image>();fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;
        var valueBadge=card.Find("ResourceBadge");if(valueBadge==null)valueBadge=Picture("ResourceBadge",card,0,0,1,1,"ReferenceResourceBadge").transform;
        ReferenceImage(valueBadge,40,103,67,30,"ReferenceResourceBadge");
        var icon=valueBadge.Find("Icon");if(icon==null)icon=Picture("Icon",valueBadge,0,0,1,1,"ReferenceShield").transform;
        ReferenceImage(icon,2,1,20,26,"ReferenceShield");
        var value=valueBadge.Find("Value");if(value==null)value=Words("Value",valueBadge,0,0,1,1,"0",21,new Color32(255,241,207,255),true).transform;
        resource=value.GetComponent<TextMeshProUGUI>();Place(resource.rectTransform,22,0,43,30);resource.fontSize=21*s;
    }
    static void Place(RectTransform rect,float x,float y,float width,float height)
    {
        const float s=266f/247;
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x*s,-y*s);rect.sizeDelta=new Vector2(width*s,height*s);rect.localScale=Vector3.one;
    }
    static void ReferenceImage(Transform target,float x,float y,float width,float height,string sprite)
    {
        Place((RectTransform)target,x,y,width,height);target.GetComponent<Image>().sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+sprite+".png");
    }
    static void Card(Transform parent,string name,float x,string role,out Image portrait,out TextMeshProUGUI title,out TextMeshProUGUI status,out Image meter)
    {
        var card=Rect(name,parent,new Vector2(x,0),new Vector2(266,180));
        Picture("CardPlate",card,0,50,266,130,"CardPlate");
        portrait=Picture("Portrait",card,0,0,136,170,null);portrait.preserveAspect=true;
        var badge=Picture("RoleBadge",card,164,53,80,27,"RoleBadge");Words("Role",badge.transform,0,0,80,27,role,16,Color.white,true);
        var label=Picture("NameTag",card,126,85,138,38,"NameTag");
        label.rectTransform.localEulerAngles=new Vector3(0,0,3);
        title=Words("Name",label.transform,3,1,132,36,"",23,Ink,true);title.enableAutoSizing=true;title.fontSizeMin=18;title.fontSizeMax=23;
        status=Words("Status",card,132,127,122,25,"",16,Ink,false);
        var track=Picture("ProgressTrack",card,134,155,110,16,"MeterTrack");
        meter=Picture("ProgressFill",track.transform,0,0,110,16,"MeterFill");meter.type=Image.Type.Filled;meter.fillMethod=Image.FillMethod.Horizontal;meter.fillOrigin=0;
    }
    static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.gameObject.layer=5;rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=position;rect.sizeDelta=size;return rect;
    }
    static void Stretch(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    static Image Picture(string name,Transform parent,float x,float y,float w,float h,string sprite)
    {
        var image=Rect(name,parent,new Vector2(x,-y),new Vector2(w,h)).gameObject.AddComponent<Image>();
        if(sprite!=null){image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+sprite+".png");if(image.sprite==null)throw new InvalidOperationException("Missing HUD sprite: "+sprite);}
        image.raycastTarget=false;return image;
    }
    static Image Flat(string name,Transform parent,float x,float y,float w,float h,Color color)
    {var image=Picture(name,parent,x,y,w,h,null);image.color=color;return image;}
    static TextMeshProUGUI Words(string name,Transform parent,float x,float y,float w,float h,string value,int fontSize,Color color,bool bold)
    {
        var label=Rect(name,parent,new Vector2(x,-y),new Vector2(w,h)).gameObject.AddComponent<TextMeshProUGUI>();
        label.font=bold?JourneyUIFont.Bold:JourneyUIFont.Regular;label.fontStyle=FontStyles.Normal;label.text=value;label.fontSize=fontSize;
        label.color=color;label.alignment=TextAlignmentOptions.Midline;label.enableWordWrapping=false;label.extraPadding=true;label.raycastTarget=false;return label;
    }
}
