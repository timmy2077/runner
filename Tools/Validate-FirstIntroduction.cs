using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Copied into the isolated QA project only.
[InitializeOnLoad]
public static class FirstIntroductionValidation
{
    const string ActiveKey="FirstIntroductionValidation.Active", OutputKey="FirstIntroductionValidation.Output";
    static string output;
    static int step, assertions, playerId;
    static double started, waitUntil;
    static JourneyFirstIntroductionView view;
    static float arrowPhase;
    static FirstIntroductionValidation()=>EditorApplication.update+=Tick;
    public static void Run()
    {
        try
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-openingOutput");
            output=index>=0?args[index+1]:Path.GetFullPath("../../../outputs/first-journey-scroll");
            Directory.CreateDirectory(Output);SessionState.SetString(OutputKey,Output);
            string oldStage=Hash("Assets/Prefabs/UI/StageIntroduction.prefab");
            JourneyFirstIntroductionTools.CreateMissingAndBind();
            if(args.Contains("-upgradeOpeningToHorizontal"))JourneyFirstIntroductionTools.UpgradeToHorizontalBrowsing();
            if(args.Contains("-restoreOpeningAnimation"))JourneyFirstIntroductionTools.RestoreOriginalAnimation();
            if(args.Contains("-goldenNavigation"))JourneyFirstIntroductionTools.RestyleGoldenNavigation();
            if(args.Contains("-threeSlowArrows"))JourneyFirstIntroductionTools.UseThreeSlowArrows();
            string prefab=Hash(JourneyFirstIntroductionTools.PrefabPath), catalog=Hash("Assets/Resources/JourneyUIPrefabs.asset");
            JourneyFirstIntroductionTools.CreateMissingAndBind();JourneyFirstIntroductionTools.UpgradeToHorizontalBrowsing();
            JourneyFirstIntroductionTools.RestoreOriginalAnimation();
            JourneyFirstIntroductionTools.RestyleGoldenNavigation();
            JourneyFirstIntroductionTools.UseThreeSlowArrows();
            Require(prefab==Hash(JourneyFirstIntroductionTools.PrefabPath) && catalog==Hash("Assets/Resources/JourneyUIPrefabs.asset"),"Repeated creation/migration changed authored assets.");
            Require(oldStage==Hash("Assets/Prefabs/UI/StageIntroduction.prefab"),"Existing stage introduction overwritten.");
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(JourneyFirstIntroductionTools.PrefabPath);
            Require(asset.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true).All(t=>t.font!=null && t.font.name=="MiSansRegularSDF"),"Editable MiSans SDF text missing.");
            Require(asset.GetComponent<JourneyFirstIntroductionView>().horizontalScroll!=null,"Actual prefab has no standard ScrollRect.");
            var opening=asset.GetComponent<JourneyFirstIntroductionView>();
            Require(opening.previousButton==null && opening.horizontalScroll.horizontalScrollbar==null && opening.playbackButton==null,"Obsolete navigation bindings remain.");
            Require(opening.playbackControls.transform.Find("PreviousButton")==null && opening.playbackControls.transform.Find("BrowseScrollbar")==null && opening.playbackControls.transform.Find("BrowseHint")==null,"Obsolete navigation nodes remain.");
            Require(opening.nextButton.GetComponent<Image>().color.a==0 && opening.nextButton.GetComponentsInChildren<Image>().Length==4,"Chevron button has a visible background or incorrect arrow count.");
            var arrowClip=opening.nextButton.GetComponent<Animator>().runtimeAnimatorController.animationClips[0];
            Require(Mathf.Abs(arrowClip.length-1)<.001f && AnimationUtility.GetCurveBindings(arrowClip).Length==3,"Arrow animation must have three curves and a one-second cycle.");
            Require(opening.nextButton.GetComponent<Animator>().updateMode==AnimatorUpdateMode.UnscaledTime,"Arrow animation would stop while game paused.");
            TestAppendPage();
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");SessionState.SetBool(ActiveKey,true);EditorApplication.EnterPlaymode();
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void TestAppendPage()
    {
        string path=JourneyFirstIntroductionTools.PrefabPath;byte[] before=File.ReadAllBytes(path);
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<JourneyFirstIntroductionView>();
        var track=asset.scrollTrack;float oldSpan=track.anchorMax.x-track.anchorMin.x;
        float oldDuration=asset.duration,oldEnding=asset.endCardAt;
        float[] times={4,9,12};var oldPan=times.Select(t=>asset.scrollProgress.Evaluate(t)*(oldSpan-1)).ToArray();
        int oldReveals=asset.reveals.Length;
        string[] oldText=asset.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true).Select(t=>t.text).ToArray();
        float oldArtRight=(track.Find("LifeScrollArtwork") as RectTransform).anchorMax.x*oldSpan;
        try
        {
            JourneyFirstIntroductionTools.AppendStoryPage();
            asset=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<JourneyFirstIntroductionView>();track=asset.scrollTrack;
            float newSpan=track.anchorMax.x-track.anchorMin.x;
            Require(Mathf.Abs(newSpan-oldSpan-1)<.001f && track.Find("StoryPage01")!=null,"Append did not add one viewport before ending.");
            Require(Mathf.Abs((track.Find("LifeScrollArtwork") as RectTransform).anchorMax.x*newSpan-oldArtRight)<.001f,"Append stretched artwork.");
            Require(Mathf.Abs(asset.duration-oldDuration-5)<.001f && Mathf.Abs(asset.endCardAt-oldEnding-5)<.001f,"Append did not extend animation by five seconds.");
            Require(asset.reveals.Length==oldReveals+1,"New page has no animated reveal.");
            for(int i=0;i<times.Length;i++)Require(Mathf.Abs(asset.scrollProgress.Evaluate(times[i])*(newSpan-1)-oldPan[i])<.001f,"Append changed original pan.");
            var text=asset.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true).Select(t=>t.text).ToArray();
            Require(oldText.All(text.Contains),"Append lost existing copy.");
        }
        finally{File.WriteAllBytes(path,before);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(ActiveKey,false)||!Application.isPlaying)return;
        try
        {
            if(started==0)started=EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup-started<180,"Runtime timeout at step "+step);
            var s=LifeJourneySession.Instance;if(s==null || EditorApplication.timeSinceStartup<waitUntil)return;
            if(step==0 && s.State==JourneyState.Menu)
            {s.UI.CurrentView.Find(JourneyUIAction.StartJourney).button.onClick.Invoke();s.NewJourney();step=1;}
            else if(step==1 && s.UI.IsOpeningIntroduction && s.Course!=null)
            {
                Require(s.StageIndex==0 && !s.IsTestRun && Time.timeScale==0,"Normal infancy / paused state wrong.");
                view=s.UI.CurrentView.GetComponent<JourneyFirstIntroductionView>();
                Require(view.BrowseProgress<.001f && !view.enterButton.interactable,"Opening did not reset left.");
                Require(view.horizontalScroll.horizontal && !view.horizontalScroll.vertical && view.horizontalScroll.movementType==ScrollRect.MovementType.Clamped,"Scroll settings wrong.");
                waitUntil=EditorApplication.timeSinceStartup+.8;step=2;
            }
            else if(step==2)
            {
                Require(view.Elapsed>.5f && view.IsAutoPlaying && s.Course.TravelledDistance<.01f,"Original animation did not play while the course was paused.");
                view.ContinueJourney();Require(s.State==JourneyState.Introduction,"Entry allowed before ending.");
                view.Sample(0);Require(view.whiteVeil.alpha>.999f && !view.CanEnter,"Original white opening missing.");
                view.Sample(4);Require(view.reveals[0].group.alpha>.99f && view.reveals[1].group.alpha<.01f,"First narration timing wrong.");
                float pan=view.scrollTrack.localPosition.x;
                view.Sample(9);Require(view.reveals[0].group.alpha<.01f && view.reveals[1].group.alpha>.99f && view.scrollTrack.localPosition.x<pan,"Second narration or pan missing.");
                view.ResumePlayback();var click=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
                view.OnPointerDown(click);view.OnPointerClick(click);Require(!view.IsAutoPlaying,"Background click did not pause.");
                view.OnPointerDown(click);view.OnPointerClick(click);Require(view.IsAutoPlaying,"Background click did not resume.");
                view.SetBrowseProgress(.2f);float before=view.BrowseProgress;
                Drag(-.35f,-1);Require(view.BrowseProgress>before+.1f,"Mouse drag failed at timeScale=0.");
                before=view.BrowseProgress;Drag(.20f,0);Require(view.BrowseProgress<before-.05f,"Touch-pointer reverse drag failed.");
                before=view.BrowseProgress;var wheel=new PointerEventData(EventSystem.current){scrollDelta=Vector2.left};
                ExecuteEvents.Execute(view.horizontalScroll.gameObject,wheel,ExecuteEvents.scrollHandler);
                view.horizontalScroll.SendMessage("LateUpdate");
                Require(Mathf.Abs(view.BrowseProgress-before)>.001f,"Native wheel input failed.");
                Require(view.playbackControls.alpha>.99f,"Gold navigation hidden while browsing.");
                view.SetBrowseProgress(0);view.nextButton.onClick.Invoke();Require(view.BrowseProgress>.1f,"Next arrow failed.");
                view.Previous();Require(view.BrowseProgress<.001f,"Reverse keyboard seek failed.");
                view.SetBrowseProgress(-10);Require(view.BrowseProgress<.001f,"Left boundary failed.");
                view.SetBrowseProgress(10);Require(view.BrowseProgress>.999f && !view.nextButton.interactable,"Right boundary failed.");
                Require(view.endCard.transform.parent==view.horizontalScroll.viewport && view.enterButton.transform.parent==view.horizontalScroll.viewport,"Original ending overlay hierarchy wrong.");
                CaptureSequence();view.SetBrowseProgress(1);
                view.PausePlayback();Require(view.playbackControls.alpha<.01f,"Arrow controls cover final title.");
                Require(view.CanEnter && view.enterButton.interactable,"Ending entry unavailable.");view.enterButton.onClick.Invoke();
                Require(s.UI.CurrentView.screen==JourneyScreenId.NamingPanel,"Entry did not open naming.");step=20;
            }
            else if(step==20 && CompleteBirth(s))
            {
                Require(s.IsPlaying && Time.timeScale==1 && s.UI.CurrentView.screen==JourneyScreenId.GameHUD,"Entry button failed.");
                view.Skip();playerId=PlayerController.Instance.GetInstanceID();s.RestartCurrentStage();step=3;
            }
            else if(step==3 && s.IsPlaying && PlayerController.Instance.GetInstanceID()!=playerId)
            {Require(!s.UI.IsOpeningIntroduction,"Restart repeated opening.");s.ReturnToMenu();step=4;}
            else if(step==4 && s.State==JourneyState.Menu)
            {s.NewJourney();step=5;}
            else if(step==5 && (s.State==JourneyState.Introduction || s.IsPlaying) && s.Course!=null)
            {
                Require(!s.UI.IsOpeningIntroduction,"Rebirth repeated opening.");
                if(s.UI.IsBirthSequence) { if(!CompleteBirth(s))return; }
                if(s.State==JourneyState.Introduction && s.UI.CurrentView.screen==JourneyScreenId.StageIntroduction && s.UI.HasStageIntroductionStartButton)s.UI.CurrentView.Find(JourneyUIAction.RestartStage).button.onClick.Invoke();
                if(!s.IsPlaying)return;Require(s.DebugEnterStage(2),"Debug stage failed.");step=6;
            }
            else if(step==6 && (s.State==JourneyState.Introduction || s.IsPlaying) && s.StageIndex==2 && s.Course!=null)
            {Require(s.IsTestRun && !s.UI.IsOpeningIntroduction,"Debug jump opened story.");s.DebugPreviewFirstIntroduction();step=7;}
            else if(step==7 && s.UI.IsOpeningIntroduction && s.StageIndex==0 && s.Course!=null)
            {
                view=s.UI.CurrentView.GetComponent<JourneyFirstIntroductionView>();Require(view.BrowseProgress<.001f,"Replay kept old position.");
                Require(view.skipButton==null && view.GetComponentsInChildren<Transform>(true).All(t=>t.name!="SkipButton"),"Removed skip button returned.");
                view.SetBrowseProgress(1);Require(s.UI.CurrentView.screen==JourneyScreenId.NamingPanel && !s.IsTestRun,"Original end cue did not open naming.");step=70;
            }
            else if(step==70 && CompleteBirth(s))
            {
                int callbacks=0;s.UI.ShowFirstIntroduction(()=>callbacks++);view.SetBrowseProgress(1);
                view.horizontalScroll.velocity=Vector2.left*500;s.UI.ShowMenu();view.ContinueJourney();view.Skip();
                Require(callbacks==0 && view.horizontalScroll.velocity==Vector2.zero,"Hidden view retained callback or inertia.");
                s.UI.ShowFirstIntroduction(()=>callbacks++);Require(view.BrowseProgress<.001f,"Reopen failed to reset.");
                view.Skip();view.Skip();Require(callbacks==1,"Completion fired more than once.");
                Time.timeScale=0;view.Play(null);arrowPhase=view.nextButton.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime;
                waitUntil=EditorApplication.timeSinceStartup+.12;step=8;
            }
            else if(step==8)
            {
                var animator=view.nextButton.GetComponent<Animator>();
                Require(animator.GetCurrentAnimatorStateInfo(0).normalizedTime>arrowPhase+.1f,"Arrow Animator did not advance at timeScale=0.");
                view.Skip();
                Finish(true,"FIRST INTRODUCTION VALIDATION PASSED: gold rounded chevrons with looped unscaled animation; no left arrow, progress bar, playback button or hint; forward click, reverse drag, wheel and bounds; original autoplay/fades/pan/title; pause/resume; entry/skip; rebirth/restart/debug/replay; repeat-safe styling and append. Captured actual Unity opening and arrow animation frames.");
            }
        }
        catch(Exception e){Finish(false,"step="+step+" "+e);}
    }
    static bool CompleteBirth(LifeJourneySession session)
    {
        if(session.UI.CurrentView.screen==JourneyScreenId.NamingPanel) {
            var naming=session.UI.CurrentView.GetComponent<JourneyNamingView>();naming.nameInput.text="开场测试";naming.Confirm();
        }
        if(session.UI.CurrentView.screen==JourneyScreenId.WelcomeLetterPanel) {
            var letter=session.UI.CurrentView.GetComponent<JourneyWelcomeLetterView>();if(letter.IsWaitingForSeal)letter.OpenEnvelope();if(!letter.IsReady)return false;letter.ContinueJourney();
        }
        return session.IsPlaying;
    }
    static void Drag(float fraction,int pointerId)
    {
        var frame=view.horizontalScroll.viewport;var canvas=view.GetComponent<Canvas>();var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        Vector2 start=RectTransformUtility.WorldToScreenPoint(camera,frame.TransformPoint(frame.rect.center));
        Vector2 end=RectTransformUtility.WorldToScreenPoint(camera,frame.TransformPoint(frame.rect.center+Vector2.right*frame.rect.width*fraction));
        var data=new PointerEventData(EventSystem.current){pointerId=pointerId,button=PointerEventData.InputButton.Left,position=start,pressPosition=start};
        var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Require(hits.Count>0 && ExecuteEvents.GetEventHandler<IBeginDragHandler>(hits[0].gameObject)==view.horizontalScroll.gameObject,"Story surface has no drag receiver.");
        data.pointerPressRaycast=hits[0];
        ExecuteEvents.Execute(view.horizontalScroll.gameObject,data,ExecuteEvents.initializePotentialDrag);
        ExecuteEvents.Execute(view.horizontalScroll.gameObject,data,ExecuteEvents.beginDragHandler);
        data.position=end;data.delta=end-start;
        ExecuteEvents.Execute(view.horizontalScroll.gameObject,data,ExecuteEvents.dragHandler);
        ExecuteEvents.Execute(view.horizontalScroll.gameObject,data,ExecuteEvents.endDragHandler);
        view.horizontalScroll.SendMessage("LateUpdate");
    }
    static void CaptureSequence()
    {
        string frames=Path.Combine(Output,"Frames");Directory.CreateDirectory(frames);
        var canvas=view.GetComponent<Canvas>();var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;float distance=canvas.planeDistance;
        var camera=new GameObject("OpeningCaptureCamera").AddComponent<Camera>();camera.enabled=false;
        camera.transform.position=new Vector3(10000,10000,-10);camera.orthographic=true;camera.orthographicSize=360;
        camera.nearClipPlane=.1f;camera.farClipPlane=100;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.white;
        var target=new RenderTexture(1280,720,24);var image=new Texture2D(1280,720,TextureFormat.RGB24,false);var previous=RenderTexture.active;
        try
        {
            target.Create();camera.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            Canvas.ForceUpdateCanvases();view.horizontalScroll.Rebuild(CanvasUpdate.PostLayout);
            for(int i=0;i<=60;i++)
            {
                view.Sample(i*.25f);view.horizontalScroll.Rebuild(CanvasUpdate.PostLayout);
                var animator=view.nextButton.GetComponent<Animator>();animator.Play("AdvanceArrows",0,i*.25f);animator.Update(0);
                foreach(var text in view.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))text.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
                File.WriteAllBytes(Path.Combine(frames,"Frame"+i.ToString("00")+".png"),image.EncodeToPNG());
                if(i==0)File.WriteAllBytes(Path.Combine(Output,"Opening.png"),image.EncodeToPNG());
                if(i==24)File.WriteAllBytes(Path.Combine(Output,"Middle.png"),image.EncodeToPNG());
                if(i==60)File.WriteAllBytes(Path.Combine(Output,"EndTitle.png"),image.EncodeToPNG());
            }
            string arrowFrames=Path.Combine(Output,"ArrowFrames");Directory.CreateDirectory(arrowFrames);
            view.Sample(4);view.horizontalScroll.Rebuild(CanvasUpdate.PostLayout);
            for(int i=0;i<=60;i++)
            {
                var animator=view.nextButton.GetComponent<Animator>();animator.Play("AdvanceArrows",0,i/30f);animator.Update(0);
                foreach(var text in view.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))text.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
                File.WriteAllBytes(Path.Combine(arrowFrames,"Frame"+i.ToString("00")+".png"),image.EncodeToPNG());
            }
        }
        finally
        {
            RenderTexture.active=previous;canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=distance;
            camera.targetTexture=null;target.Release();UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(target);UnityEngine.Object.Destroy(camera.gameObject);Canvas.ForceUpdateCanvases();
        }
    }
    static string Hash(string path){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));}
    static string Output=>output??(output=SessionState.GetString(OutputKey,Path.GetFullPath("../../../outputs/first-journey-scroll")));
    static void Require(bool condition,string message){assertions++;if(!condition)throw new InvalidOperationException(message);}
    static void Finish(bool success,string message)
    {
        SessionState.SetBool(ActiveKey,false);Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"validation.txt"),message+"\nAssertions: "+assertions+"\n");
        if(success)Debug.Log(message);else Debug.LogError(message);EditorApplication.Exit(success?0:1);
    }
}

