using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class RouteMarkerValidation
{
    const string Key="RouteMarkerValidation.Active",Prefab="Assets/Prefabs/UI/GameHUD.prefab";
    static int step;static double began;static string failure;
    static string Output=>SessionState.GetString(Key+".Output","");
    static RouteMarkerValidation(){EditorApplication.update+=Tick;Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Key,false)&&(t==LogType.Error||t==LogType.Exception))failure=m+"\n"+s;};}
    public static void Run()
    {
        try {
            if(!Application.isBatchMode)throw new Exception("Run in isolated QA project");
            var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-markerOutput")+1]);Directory.CreateDirectory(Output);
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try {
            if(began==0)began=EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup-began<90,"Timed out");Require(failure==null,failure);
            var session=LifeJourneySession.Instance;if(session==null)return;
            if(step==0 && session.State==JourneyState.Menu){Require(session.DebugEnterStage(1),"Could not enter stage");step=1;}
            else if(step==1 && session.IsPlaying) {
                session.TogglePause();
                var hud=session.UI.HUDView.GetComponent<JourneyLevelHUDView>();
                var authored=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab).GetComponent<JourneyLevelHUDView>();
                float authoredY=authored.routeMarker.anchoredPosition.y;
                Require(Mathf.Abs(hud.routeMarker.anchoredPosition.y-authoredY)<.01f,"Starting the game changed the Inspector marker height");
                var progress=typeof(LifeJourneySession).GetProperty("Progress");
                foreach(float p in new[]{0f,.37f,1f,0f}) {
                    progress.SetValue(session,p);hud.Refresh(session);
                    Require(Mathf.Abs(hud.routeMarker.anchoredPosition.y-authoredY)<.01f,"Progress changed authored Y");
                    var point=hud.routeMarker.parent.InverseTransformPoint(Vector3.Lerp(hud.routeStart.position,hud.routeEnd.position,p));
                    Require(Mathf.Abs(hud.routeMarker.localPosition.x-point.x)<.01f,"Horizontal endpoint mapping incorrect");
                }
                // A new Inspector height and canvas scale remain effective through subsequent data refreshes.
                var original=hud.routeMarker.anchoredPosition3D;
                hud.routeMarker.anchoredPosition3D=original+new Vector3(0,-7,2);
                hud.Refresh(session);Require(Mathf.Abs(hud.routeMarker.anchoredPosition3D.y-original.y+7)<.01f && Mathf.Abs(hud.routeMarker.anchoredPosition3D.z-original.z-2)<.01f,"Refresh overwrote edited height/depth");
                hud.routeMarker.anchoredPosition3D=original;
                foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1760,720),new Vector2Int(703,377)})Render(session.UI.HUDView,size);
                Finish(true,"ROUTE MARKER VALIDATION PASSED: actual stage startup preserves Inspector Y; 0/37/100 percent and reset move horizontally; edited height/depth survive Refresh; three aspect previews; no prefab edits.");
            }
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Render(JourneyScreenView source,Vector2Int size)
    {
        var root=UnityEngine.Object.Instantiate(source);root.gameObject.SetActive(true);
        foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
        var hud=root.GetComponent<JourneyLevelHUDView>();float y=hud.routeMarker.anchoredPosition.y;
        var camera=new GameObject("RouteMarkerPreview").AddComponent<Camera>();camera.orthographic=true;camera.cullingMask=1<<31;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(140,204,226,255);
        root.canvas.renderMode=RenderMode.ScreenSpaceCamera;root.canvas.worldCamera=camera;root.canvas.planeDistance=1;
        var target=new RenderTexture(size.x,size.y,24);camera.targetTexture=target;
        var safe=root.safeArea.GetComponent<JourneySafeArea>();if(safe!=null){safe.enabled=false;safe.Apply(new Rect(0,0,size.x,size.y),size);}
        var previous=RenderTexture.active;var texture=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
        try {
            Canvas.ForceUpdateCanvases();hud.Refresh(LifeJourneySession.Instance);Canvas.ForceUpdateCanvases();
            Require(Mathf.Abs(hud.routeMarker.anchoredPosition.y-y)<.01f,"Canvas scaling changed authored marker height");
            camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,size.x,size.y),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(Output,"marker-"+size.x+".png"),texture.EncodeToPNG());
        }finally {RenderTexture.active=previous;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(camera.gameObject);UnityEngine.Object.DestroyImmediate(root.gameObject);}
    }
    static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    static void Finish(bool success,string message){SessionState.SetBool(Key,false);File.WriteAllText(Path.Combine(Output,"validation.txt"),message);Debug.Log(message);EditorApplication.Exit(success?0:1);}
}
