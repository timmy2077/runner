using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Actual six-stage startup, with paused screenshots; no source assets are modified.
[InitializeOnLoad]
public static class RouteStageThemeValidation
{
    const string Key="RouteStageThemeValidation.Active";
    static int stage,step;
    static double began;
    static string failure;
    static string Output=>SessionState.GetString(Key+".Output","");
    static RouteStageThemeValidation()
    {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Key,false)&&(t==LogType.Error||t==LogType.Exception))failure=m+"\n"+s;};
    }
    public static void Run()
    {
        try
        {
            if(!Application.isBatchMode)throw new Exception("Use isolated QA only.");
            var args=Environment.GetCommandLineArgs();
            SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-routeThemeOutput")+1]);Directory.CreateDirectory(Output);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/GameHUD.prefab");
            var hud=prefab.GetComponent<JourneyLevelHUDView>();
            Require(hud.routeThemes.Length==6 && hud.stagePortraits.Length==6,"Expected six themes/figures.");
            Require(hud.routeBackground!=null&&hud.routeScenery!=null&&hud.routePortrait!=null,"Route data binding missing.");
            Require(hud.routeEnd.Find("FinishFlag")?.GetComponent<Image>()?.sprite!=null,"Endpoint flag missing.");
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(began==0)began=EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup-began<180,"Six-stage route QA timed out.");
            Require(failure==null,failure);
            var session=LifeJourneySession.Instance;if(session==null)return;
            if(step==0 && session.State==JourneyState.Menu){Require(session.DebugEnterStage(0),"Stage entry failed.");step=1;}
            else if(step==1 && session.IsPlaying && session.StageIndex==stage)
            {
                session.TogglePause();session.UI.ShowHUD();
                var screen=session.UI.HUDView;var hud=screen.GetComponent<JourneyLevelHUDView>();hud.Refresh(session);
                var theme=hud.routeThemes[stage];
                Require(hud.routeBackground.color==theme.background&&hud.routeScenery.color==theme.scenery,"Wrong stage colors.");
                Require(theme.scenery.grayscale>theme.background.grayscale+.08f,"Background layers lack light/dark separation.");
                Require(hud.routePortrait.sprite==hud.stagePortraits[stage],"Wrong stage figure.");
                Require(hud.routePortrait.color==new Color32(255,242,209,255),"Figure is not uniform cream.");
                Require(hud.routePortrait.preserveAspect,"Figure would stretch.");
                var flag=(RectTransform)hud.routeEnd.Find("FinishFlag");var flagPose=flag.localPosition;
                var markerPose=hud.routeMarker.localPosition;
                var progress=typeof(LifeJourneySession).GetProperty("Progress");
                foreach(float p in new[]{0f,.37f,1f,0f})
                {
                    progress.SetValue(session,p);hud.Refresh(session);
                    var target=hud.routeMarker.parent.InverseTransformPoint(Vector3.Lerp(hud.routeStart.position,hud.routeEnd.position,p));
                    Require(Mathf.Abs(hud.routeMarker.localPosition.x-target.x)<.01f,"Progress endpoint mapping wrong.");
                    Require(Mathf.Abs(hud.routeMarker.localPosition.y-markerPose.y)<.01f&&Mathf.Abs(hud.routeMarker.localPosition.z-markerPose.z)<.01f,"Authored marker height/depth changed.");
                    Require(flag.localPosition==flagPose,"Flag moved with progress.");
                    Require(hud.remainingProgress.text=="剩余进度 "+Mathf.CeilToInt((1-p)*100)+"%","Remaining progress wrong.");
                }
                hud.routeBackground.color=Color.magenta;hud.Refresh(session);
                Require(hud.routeBackground.color==Color.magenta,"Same-stage refresh overwrote Inspector color.");
                hud.routeBackground.color=theme.background;
                progress.SetValue(session,.37f);hud.Refresh(session);
                Render(screen,1280,720,"stage-"+stage);
                if(stage==1){Render(screen,1760,720,"stage-1-wide");Render(screen,703,377,"stage-1-small");}
                if(stage<5){stage++;Require(session.DebugEnterStage(stage),"Next stage entry failed.");}
                else Finish(true,"ROUTE STAGE THEMES PASSED: actual six-stage startup; six dark/light palettes; matching cream silhouettes; endpoint flag; 0/37/100/reset progress and remaining text; authored marker Y/Z retained; same-stage Inspector colors retained; six normal previews plus wide/small canvases.");
            }
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void Render(JourneyScreenView source,int width,int height,string name)
    {
        var root=UnityEngine.Object.Instantiate(source);root.gameObject.SetActive(true);
        foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
        var camera=new GameObject("RouteThemePreview").AddComponent<Camera>();camera.orthographic=true;camera.cullingMask=1<<31;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(244,233,205,255);
        root.canvas.renderMode=RenderMode.ScreenSpaceCamera;root.canvas.worldCamera=camera;root.canvas.planeDistance=1;
        var rt=new RenderTexture(width,height,24);camera.targetTexture=rt;
        var safe=root.safeArea.GetComponent<JourneySafeArea>();if(safe!=null){safe.enabled=false;safe.Apply(new Rect(0,0,width,height),new Vector2Int(width,height));}
        var previous=RenderTexture.active;var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        try
        {
            Canvas.ForceUpdateCanvases();
            var hud=root.GetComponent<JourneyLevelHUDView>();hud.Refresh(LifeJourneySession.Instance);
            Canvas.ForceUpdateCanvases();
            var expected=hud.routeMarker.parent.InverseTransformPoint(Vector3.Lerp(hud.routeStart.position,hud.routeEnd.position,LifeJourneySession.Instance.Progress));
            Require(Mathf.Abs(hud.routeMarker.localPosition.x-expected.x)<.01f,"Scaled preview marker does not match progress.");
            camera.Render();RenderTexture.active=rt;
            image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;camera.targetTexture=null;rt.Release();
            UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camera.gameObject);UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
    }
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    static void Finish(bool success,string message)
    {
        SessionState.SetBool(Key,false);if(!string.IsNullOrEmpty(Output))File.WriteAllText(Path.Combine(Output,"validation.txt"),message);
        Debug.Log(message);EditorApplication.Exit(success?0:1);
    }
}
