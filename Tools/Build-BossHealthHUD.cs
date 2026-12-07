using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Explicit one-time addition in an isolated project. Never runs on import or in the real editor.
[InitializeOnLoad]
public static class BossHealthHUDValidation
{
    const string Key="BossHealthHUDQA", Prefab="Assets/Prefabs/UI/GameHUD.prefab";
    static string Output=>SessionState.GetString(Key+".Output","");
    static int step,stage=1;
    static double began;
    static string failure;
    static readonly Vector2Int[] Sizes={new Vector2Int(1600,900),new Vector2Int(2340,1080),new Vector2Int(2400,1080)};
    static BossHealthHUDValidation()
    {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Key,false)&&(t==LogType.Exception||t==LogType.Error))failure=m+"\n"+s;};
    }
    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode&&Directory.GetParent(Application.dataPath).Name=="StageMapCleanupQA","Use isolated QA project only.");
            var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-bossHUDOutput")+1]);
            Build();
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void Build()
    {
        var root=PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var hud=root.GetComponent<JourneyLevelHUDView>();var screen=root.GetComponent<JourneyScreenView>();
            Require(hud.bossCard==null&&screen.content.Find("BossCard")==null,"BossCard already exists; preserve user edits.");
            var card=UnityEngine.Object.Instantiate(hud.playerPortrait.transform.parent.gameObject,screen.content);
            card.name="BossCard";
            // Reflect RectTransforms individually, keeping normal positive scales for editable text.
            Mirror((RectTransform)card.transform);
            var rect=(RectTransform)card.transform;
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one;
            rect.anchoredPosition=new Vector2(-20,-132);
            rect.localScale=Vector3.one;
            hud.bossCard=card;
            hud.bossName=card.transform.Find("NameTag/Name").GetComponent<TextMeshProUGUI>();
            hud.bossName.text="黑影怪";hud.bossName.fontStyle=FontStyles.Normal;
            hud.bossName.characterSpacing=0;hud.bossName.enableAutoSizing=true;hud.bossName.fontSizeMin=18;hud.bossName.fontSizeMax=30;
            hud.bossPortrait=card.transform.Find("Portrait").GetComponent<Image>();
            hud.bossPortrait.sprite=hud.bossPortraits[1];hud.bossPortrait.rectTransform.localScale=new Vector3(-1,1,1);
            // Flip around the portrait's center so its reflected bounds stay in the same place.
            var portraitRect=hud.bossPortrait.rectTransform;
            portraitRect.anchoredPosition+=new Vector2((.5f-portraitRect.pivot.x)*portraitRect.sizeDelta.x,0);
            portraitRect.pivot=new Vector2(.5f,portraitRect.pivot.y);
            var track=card.transform.Find("ProgressTrack");
            hud.bossProgress=track.Find("ProgressFill").GetComponent<Image>();
            hud.bossProgress.fillOrigin=1;hud.bossProgress.fillAmount=1;
            hud.bossStatus=card.transform.Find("Status").GetComponent<TextMeshProUGUI>();
            hud.bossStatus.name="HealthText";hud.bossStatus.transform.SetParent(track,false);
            var healthRect=hud.bossStatus.rectTransform;
            healthRect.anchorMin=Vector2.zero;healthRect.anchorMax=Vector2.one;healthRect.pivot=new Vector2(.5f,.5f);
            healthRect.offsetMin=new Vector2(3,0);healthRect.offsetMax=new Vector2(-3,0);healthRect.localRotation=Quaternion.identity;
            hud.bossStatus.text="12/12";hud.bossStatus.fontStyle=FontStyles.Normal;
            hud.bossStatus.alignment=TextAlignmentOptions.Center;hud.bossStatus.enableAutoSizing=true;
            hud.bossStatus.fontSizeMin=15;hud.bossStatus.fontSizeMax=20;
            // Bosses have no shield resource; don't invent a duplicated health/armour value.
            var resource=card.transform.Find("ResourceBadge");if(resource!=null)UnityEngine.Object.DestroyImmediate(resource.gameObject);
            foreach(var graphic in card.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
            PrefabUtility.SaveAsPrefabAsset(root,Prefab);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab).GetComponent<JourneyLevelHUDView>();
        Require(saved.bossCard!=null&&saved.bossPortrait!=null&&saved.bossProgress!=null&&saved.bossStatus!=null&&saved.bossName!=null,"Saved bindings missing.");
        Require(saved.bossName.transform.localScale.x>0&&saved.bossStatus.transform.localScale.x>0,"Text was mirrored.");
    }
    static void Mirror(RectTransform rect)
    {
        var min=rect.anchorMin;var max=rect.anchorMax;var pivot=rect.pivot;var position=rect.anchoredPosition;
        rect.anchorMin=new Vector2(1-max.x,min.y);rect.anchorMax=new Vector2(1-min.x,max.y);
        rect.pivot=new Vector2(1-pivot.x,pivot.y);rect.anchoredPosition=new Vector2(-position.x,position.y);
        var rotation=rect.localEulerAngles;rect.localEulerAngles=new Vector3(rotation.x,-rotation.y,-rotation.z);
        var layout=rect.GetComponent<HorizontalLayoutGroup>();
        if(layout!=null)
        {
            int left=layout.padding.left;layout.padding.left=layout.padding.right;layout.padding.right=left;
            int align=(int)layout.childAlignment;layout.childAlignment=(TextAnchor)(align/3*3+2-align%3);
        }
        foreach(RectTransform child in rect)Mirror(child);
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(began==0)began=EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup-began<180,"Timeout step "+step);Require(failure==null,failure);
            Time.captureFramerate=60;Time.timeScale=3;
            var session=LifeJourneySession.Instance;var player=PlayerController.Instance;if(session==null)return;
            if(step==0){Require(session.DebugEnterStage(stage),"Cannot enter childhood.");step=1;return;}
            var hud=session.UI.HUDView!=null?session.UI.HUDView.GetComponent<JourneyLevelHUDView>():null;
            if(step==1&&session.State==JourneyState.Introduction&&player!=null&&session.Course!=null)
            {
                session.Events.ClearRuntime();session.Events.enabled=false;player.DebugInvulnerable=true;
                session.UI.CurrentView.GetComponent<JourneyStageIntroductionView>()?.Cancel();session.BeginStage();player.SetTouchStop(true);
                hud.Refresh(session);Require(!hud.bossCard.activeSelf,"Boss frame visible before spawn.");
                Require(session.Course.SeekProgress(session.Course.ProgressInSegment(session.Course.SegmentCount,.26f)),"Cannot enter boss arena.");
                player.SetTouchStop(true);step=2;return;
            }
            if(step==2&&session.Boss!=null&&session.Boss.CanTakeHit)
            {
                player.SetTouchStop(true);hud.Refresh(session);
                Require(hud.bossCard.activeSelf,"Actual boss health frame hidden.");
                Require(hud.bossStatus.text==session.Boss.Health+"/"+session.Boss.MaxHealth&&hud.bossProgress.fillAmount==1,"Full Boss health not bound.");
                Require(hud.bossPortrait.sprite==session.Boss.Actor.CurrentForm.sprite,"Current form portrait missing.");
                foreach(var size in Sizes)Capture(session,size,"stage-"+stage+"-boss-full-"+size.x+"x"+size.y);
                int before=session.Boss.Health;session.Boss.TakeHit(1);hud.Refresh(session);
                Require(session.Boss.Health==before-1&&hud.bossStatus.text==(before-1)+"/"+session.Boss.MaxHealth,"Damage did not update number.");
                Require(Mathf.Abs(hud.bossProgress.fillAmount-(float)(before-1)/session.Boss.MaxHealth)<.001f,"Damage did not update fill.");
                Capture(session,Sizes[0],"stage-"+stage+"-boss-damaged");
                var rect=(RectTransform)hud.bossCard.transform;var position=rect.anchoredPosition;
                rect.anchoredPosition+=new Vector2(-13,-7);hud.Refresh(session);
                Require(rect.anchoredPosition==position+new Vector2(-13,-7),"Refresh overwrote authored position.");rect.anchoredPosition=position;
                session.TogglePause();int paused=session.Boss.Health;session.Boss.TakeHit(1);hud.Refresh(session);
                Require(session.Boss.Health==paused,"Paused damage accepted.");session.ResumeAfterEvent();
                session.Boss.TakeHit(int.MaxValue);hud.Refresh(session);
                Require(hud.bossStatus.text=="0/"+session.Boss.MaxHealth&&hud.bossProgress.fillAmount==0,"Defeat did not show empty health.");
                if(stage==1){stage=2;Require(session.DebugEnterStage(stage),"Cannot enter adolescence.");step=1;return;}
                // On stage two the first defeat transforms into another form.
                step=3;return;
            }
            if(step==3&&session.Boss!=null&&session.Boss.Actor.FormIndex==1)
            {
                hud.Refresh(session);Require(hud.bossStatus.text==session.Boss.Health+"/"+session.Boss.MaxHealth&&hud.bossProgress.fillAmount==1,"New form health not refreshed.");
                Require(hud.bossPortrait.sprite==session.Boss.Actor.CurrentForm.sprite,"Second form portrait did not change.");
                Capture(session,Sizes[0],"boss-second-form");Require(session.DebugEnterStage(0),"Cannot enter no-Boss stage.");step=4;return;
            }
            if(step==4&&session.StageIndex==0&&hud!=null&&session.State==JourneyState.Introduction)
            {
                hud.Refresh(session);Require(!hud.bossCard.activeSelf,"No-Boss stage retained previous frame.");
                Finish(true,"BOSS HEALTH HUD PASSED: saved editable mirrored card; current form portrait; full/damaged/empty/next-form HP; pre-spawn and no-Boss hiding; pause; Inspector position preserved; three aspect ratios and safe-area layout.\n");
            }
        }
        catch(Exception e){Finish(false,"Step="+step+" stage="+stage+"\n"+e);}
    }
    static void Capture(LifeJourneySession session,Vector2Int size,string name)
    {
        var screen=session.UI.HUDView;var camera=Camera.main;var oldAspect=camera.aspect;camera.aspect=(float)size.x/size.y;
        var canvas=screen.canvas;var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;var oldDistance=canvas.planeDistance;
        var safe=screen.safeArea.GetComponent<JourneySafeArea>();bool enabled=safe.enabled;safe.enabled=false;
        var safeMin=screen.safeArea.anchorMin;var safeMax=screen.safeArea.anchorMax;
        // Simulate a landscape phone with side insets in the widest case.
        safe.Apply(size.x==2400?new Rect(60,0,size.x-120,size.y):new Rect(0,0,size.x,size.y),new Vector2(size.x,size.y));
        var target=RenderTexture.GetTemporary(size.x,size.y,24);var previous=camera.targetTexture;var active=RenderTexture.active;
        var image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
        try
        {
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            camera.targetTexture=target;Canvas.ForceUpdateCanvases();
            var hud=screen.GetComponent<JourneyLevelHUDView>();var card=(RectTransform)hud.bossCard.transform;
            var corners=new Vector3[4];card.GetWorldCorners(corners);
            foreach(var corner in corners){var point=camera.WorldToViewportPoint(corner);Require(point.x>=0&&point.x<=1&&point.y>=0&&point.y<=1,"Boss frame outside viewport.");}
            Require(hud.bossPortrait.transform.position.x>hud.bossProgress.transform.position.x,"Portrait should be right of health bar.");
            foreach(var text in card.GetComponentsInChildren<TextMeshProUGUI>()){text.ForceMeshUpdate();Require(!text.isTextOverflowing,"Text overflow: "+text.name);Require(text.transform.lossyScale.x>0,"Mirrored text.");}
            camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture=previous;camera.aspect=oldAspect;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);
            canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;canvas.planeDistance=oldDistance;
            screen.safeArea.anchorMin=safeMin;screen.safeArea.anchorMax=safeMax;safe.enabled=enabled;
        }
    }
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    static void Finish(bool ok,string message)
    {
        SessionState.SetBool(Key,false);Time.timeScale=1;File.WriteAllText(Path.Combine(Output,"validation.txt"),message);
        if(ok)Debug.Log(message);else Debug.LogError(message);EditorApplication.Exit(ok?0:1);
    }
}
