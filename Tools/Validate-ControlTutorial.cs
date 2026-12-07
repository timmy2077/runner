using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ControlTutorialValidation
{
    const string Key="JourneyControlTutorialQA";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static int step,checks;
    static double began;
    static string failure;
    static string Output=>SessionState.GetString(Key+".Output","");
    static ControlTutorialValidation()
    {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(m,s,t)=> {
            if(SessionState.GetBool(Key,false) && (t==LogType.Error || t==LogType.Exception)) failure=m+"\n"+s;
        };
    }
    public static void Run()
    {
        SessionState.SetString(Key+".Output",Environment.GetEnvironmentVariable("JOURNEY_TUTORIAL_OUTPUT"));
        try
        {
            Check(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name=="AudioIntegrationQA","Isolated QA only");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/GameHUD.prefab");
            var view=prefab.GetComponent<JourneyControlTutorialView>();
            Check(view!=null && view.jumpButton!=null && view.slideButton!=null,"Actual HUD bindings");
            foreach(var node in new[]{view.black,view.up,view.down,view.point,view.descriptionLeft.gameObject,view.descriptionRight.gameObject})
                Check(!node.activeSelf && !node.GetComponent<Graphic>().raycastTarget,"Teaching art defaults hidden, no gesture obstruction");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying) return;
        try
        {
            if(began==0) began=EditorApplication.timeSinceStartup;
            if(EditorApplication.timeSinceStartup-began>=100) throw new Exception("Integration timeout, step "+step);
            if(failure!=null) throw new Exception(failure);
            var session=LifeJourneySession.Instance;
            if(session==null || session.UI==null) return;
            if(step==0)
            {
                session.Events.enabled=false;
                session.Settings.showTouchControls=true;
                new GameObject("QA Audio Listener").AddComponent<AudioListener>();
                Set(session,"Run",new JourneyRunState {stageIndex=2,playerName="教学测试"});
                Set(session,"Profile",session.Settings.stages[2]);
                Set(session,"StageIndex",2);
                Call(session,"SetState",JourneyState.Playing);
                var ground=new GameObject("QA Ground");ground.layer=9;ground.transform.position=new Vector3(0,-.5f,0);
                ground.AddComponent<BoxCollider2D>().size=new Vector2(40,1);
                var go=new GameObject("QA Real Player"); go.transform.position=new Vector3(0,.51f,0);
                var p=go.AddComponent<PlayerController>();p.DebugInvulnerable=true;
                p.GetComponent<Rigidbody2D>().constraints=RigidbodyConstraints2D.FreezeRotation;
                p.groundLayer=1<<9;
                step=1;return;
            }
            var player=PlayerController.Instance;
            if(player==null) return;
            player.moveSpeed=0;player.sprintSpeed=0;
            var tutorial=session.UI.ControlTutorial;
            if(step==1 && player.IsGrounded)
            {
                session.UI.ShowHUD();
                var debug = session.GetComponent<JourneyDebugTools>();
                Check(debug != null && !JourneyControlTutorial.DebugBypassActive,"Normal new game still uses tutorial locks");
                Set(session,"IsTestRun",true);
                Check(JourneyControlTutorial.DebugBypassActive && player.CanJump && player.CanSlide,"Direct stage test is playable by default");
                Check(session.Run.tutorialUnlockMask==0,"Debug bypass does not write unlock progress");
                Set(session,"IsTestRun",false);
                debug.Visible=true;
                var toggle=debug.GetComponentsInChildren<Button>(true).Single(b=>b.name=="ToggleControlTutorialButton" && b.gameObject.activeInHierarchy);
                toggle.onClick.Invoke();
                Check(debug.SkipControlTutorials && JourneyControlTutorial.DebugBypassActive,"Actual F8 skip button enables bypass");
                debug.Visible=false;
                Check(player.CanJump && player.CanSlide && tutorial.jumpButton.interactable && tutorial.slideButton.interactable,"Skip restores action buttons");
                Check(!tutorial.Begin(JourneyTutorialAction.Jump),"Skip prevents future tutorial popups");
                player.RequestJump();player.RequestSlide();player.SetLane(1);
                Check(Field<bool>(player,"touchJump") && Field<float>(player,"slideRequestedAt")>=0 && player.IsChangingLane,"Skip restores keyboard-shared/public input entries");
                player.ClearInput();Set(player,"IsChangingLane",false);
                debug.Visible=true;
                toggle=debug.GetComponentsInChildren<Button>(true).Single(b=>b.name=="ToggleControlTutorialButton" && b.gameObject.activeInHierarchy);
                toggle.onClick.Invoke();debug.Visible=false;
                Check(!debug.SkipControlTutorials && session.Run.tutorialUnlockMask==0 && !player.CanJump && !player.CanSlide,"F8 restore returns to genuine unlock state");
                Check(session.Run.tutorialUnlockMask==0,"New life locked");
                Check(!player.CanJump && !player.CanSlide,"Capabilities gated");
                player.RequestJump();player.RequestSlide();player.SetLane(1);player.ToggleLane();
                Check(!Field<bool>(player,"touchJump") && Field<float>(player,"slideRequestedAt")==-100 && !player.IsChangingLane,"Touch/public/keyboard-shared entry gates");
                Check(!tutorial.black.activeSelf,"No automatic trigger");
                Check(tutorial.Begin(JourneyTutorialAction.SwipeUp),"Begin up lesson");
                debug.SetSkipControlTutorials(true);
                Check(tutorial.CurrentStep==JourneyTutorialAction.None && !tutorial.black.activeSelf && session.Run.tutorialUnlockMask==0,"Skip cancels current lesson without granting progress");
                debug.SetSkipControlTutorials(false);
                Check(tutorial.Begin(JourneyTutorialAction.SwipeUp),"Tutorial can be triggered again after restore");
                Check(tutorial.black.activeSelf && tutorial.up.activeSelf && !tutorial.down.activeSelf
                    && tutorial.descriptionLeft.text=="向上滑" && !tutorial.descriptionRight.gameObject.activeSelf,"Up presentation");
                Check(session.Run.tutorialUnlockMask==0,"Opening does not unlock");
                tutorial.Complete(JourneyTutorialAction.Jump);Check(session.Run.tutorialUnlockMask==0,"Wrong action cannot unlock");
                Capture(session.UI.HUDView,"01-up.png");
                Swipe(session,true);Check(player.IsChangingLane && player.TargetLane==1,"Swipe works through black overlay");
                step=2;return;
            }
            if(step==2 && !player.IsChangingLane && JourneyControlTutorial.IsUnlocked(JourneyTutorialAction.SwipeUp))
            {
                Check(session.Run.tutorialUnlockMask==1 && !JourneyControlTutorial.Allows(JourneyTutorialAction.SwipeDown),"Up/down unlock independently");
                Check(tutorial.Begin(JourneyTutorialAction.SwipeDown),"Begin down lesson");
                Check(tutorial.down.activeSelf && !tutorial.up.activeSelf && tutorial.descriptionLeft.text=="向下滑","Down presentation");
                session.TogglePause();player.SetLane(0);Check(!player.IsChangingLane,"Pause blocks input");
                session.ResumeAfterEvent();session.UI.ShowHUD();
                Check(tutorial.CurrentStep==JourneyTutorialAction.SwipeDown,"Lesson survives pause");
                Capture(session.UI.HUDView,"02-down.png");Swipe(session,false);step=3;return;
            }
            if(step==3 && !player.IsChangingLane && JourneyControlTutorial.IsUnlocked(JourneyTutorialAction.SwipeDown))
            {
                Check(session.Run.tutorialUnlockMask==3,"Lane lessons complete");
                Check(tutorial.Begin(JourneyTutorialAction.Jump),"Begin jump lesson");
                Check(tutorial.jumpButton.gameObject.activeSelf && !tutorial.slideButton.gameObject.activeSelf && tutorial.point.activeSelf
                    && tutorial.descriptionRight.text=="跳跃" && !tutorial.descriptionLeft.gameObject.activeSelf,"Jump presentation");
                player.SetLane(1);Check(!player.IsChangingLane,"Other unlocked action blocked during lesson");
                Capture(session.UI.HUDView,"03-jump.png");tutorial.jumpButton.onClick.Invoke();
                Check(Field<bool>(player,"touchJump") && session.Run.tutorialUnlockMask==3,"Click queues actual jump before unlock");
                step=4;return;
            }
            if(step==4 && JourneyControlTutorial.IsUnlocked(JourneyTutorialAction.Jump) && player.IsGrounded
                && player.GetComponent<Rigidbody2D>().velocity.y<=.1f)
            {
                Check(session.Run.tutorialUnlockMask==7 && !tutorial.black.activeSelf,"Actual jump unlocks and clears overlay");
                Check(tutorial.Begin(JourneyTutorialAction.Slide),"Begin slide lesson");
                Check(!tutorial.jumpButton.gameObject.activeSelf && tutorial.slideButton.gameObject.activeSelf && tutorial.descriptionRight.text=="滑铲","Slide presentation");
                Capture(session.UI.HUDView,"04-slide.png");tutorial.slideButton.onClick.Invoke();
                step=5;return;
            }
            if(step==5 && JourneyControlTutorial.IsUnlocked(JourneyTutorialAction.Slide))
            {
                Check(player.IsSlideActionActive && session.Run.tutorialUnlockMask==15,"Real slide completed lesson");
                Check(tutorial.jumpButton.gameObject.activeSelf && tutorial.slideButton.gameObject.activeSelf
                    && tutorial.jumpButton.interactable && tutorial.slideButton.interactable && !tutorial.black.activeSelf,"Both buttons restored after slide");
                Check(tutorial.Begin(JourneyTutorialAction.Jump),"Replay lesson");tutorial.CancelTutorial();
                Check(session.Run.tutorialUnlockMask==15 && tutorial.CurrentStep==JourneyTutorialAction.None,"Cancel preserves prior unlocks");
                Capture(session.UI.HUDView,"05-completed.png");
                var run=session.Run;
                Set(session,"Run",new JourneyRunState { stageIndex=2 });tutorial.RefreshPresentation();
                Check(!player.CanJump && !player.CanSlide && !JourneyControlTutorial.Allows(JourneyTutorialAction.SwipeUp),"New life resets locks");
                Set(session,"Run",run);tutorial.RefreshPresentation();
                Check(player.CanJump && player.CanSlide,"Same-life progress is independent of HUD reopening");
                bool ability=session.Profile.canSlide;session.Profile.canSlide=false;
                Check(!player.CanSlide,"Tutorial does not override stage capability");session.Profile.canSlide=ability;
                Finish(true,"CONTROL TUTORIAL PASS: "+checks+" assertions; actual HUD, PlayerController physics, JourneyUI Button listeners and MobileControls gestures.\nF8 actual skip/restore button, direct-test default, unchanged unlock mask, current lesson cancellation and future lesson suppression.\nFour manual lessons, separate unlocks, wrong input rejection, pause/resume, real jump/slide completion, both buttons restored, cancellation, new-life reset, stage ability restrictions, 5 screenshots.\nAndroid device not exercised.\n");
            }
        }
        catch(Exception e){Finish(false,"step="+step+"\n"+e);}
    }
    static void Swipe(LifeJourneySession session,bool up)
    {
        var controls=session.UI.HUDView.touchControls.GetComponent<JourneyMobileControls>();
        // Swipe on empty left-screen space, not on authored HUD buttons at this aspect ratio.
        Canvas.ForceUpdateCanvases();
        var candidates = new[] { .55f, .65f, .45f, .35f }
            .Select(y=>new Vector2(Screen.width*.2f,Screen.height*y));
        var start=candidates.First(position=>!(bool)controls.GetType().GetMethod("IsOverUI",Private).Invoke(controls,new object[]{position}));
        Call(controls,"BeginGesture",12,start);
        Call(controls,"MoveGesture",12,start+Vector2.up*(up?1:-1)*Mathf.Max(100,Screen.height*.15f));
        if (!PlayerController.Instance.IsChangingLane)
        {
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position=start },hits);
            var p=PlayerController.Instance;
            throw new Exception("Swipe diagnostic: state="+session.State+", dialog="+session.UI.IsShowingDialog+", timeScale="+Time.timeScale+", controls="+controls.isActiveAndEnabled+", bypass="+JourneyControlTutorial.DebugBypassActive+", lesson="+session.UI.ControlTutorial.CurrentStep+", lane="+p.LaneIndex+", target="+p.TargetLane+", slide="+p.IsSlideActionActive+", hits="+string.Join(",",hits.Select(h=>h.gameObject.name+" ("+h.module+")")));
        }
    }
    static void Capture(JourneyScreenView view,string file)
    {
        var camera=Camera.main;
        if(camera==null){camera=new GameObject("QA Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.transform.position=new Vector3(0,0,-10);}
        var canvas=view.canvas;var mode=canvas.renderMode;var world=canvas.worldCamera;float distance=canvas.planeDistance;
        var rt=RenderTexture.GetTemporary(1600,900,24);var prior=camera.targetTexture;var active=RenderTexture.active;
        var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try {
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Output,file),tex.EncodeToPNG());
        }
        finally {camera.targetTexture=prior;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);
            canvas.renderMode=mode;canvas.worldCamera=world;canvas.planeDistance=distance;}
    }
    static void Set(object o,string name,object value)=>o.GetType().GetProperty(name).GetSetMethod(true).Invoke(o,new[]{value});
    static void Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,Private).Invoke(o,args);
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,Private).GetValue(o);
    static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
    static void Finish(bool ok,string message)
    {
        SessionState.SetBool(Key,false);Time.timeScale=1;
        File.WriteAllText(Path.Combine(Output,"validation.txt"),message);
        if(ok)Debug.Log(message);else Debug.LogError(message);
        EditorApplication.Exit(ok?0:1);
    }
}
