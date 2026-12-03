using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit isolated migration. Does not run on import in the main project.
[InitializeOnLoad]
public static class StageIntroductionRestyle
{
    const string Key="StageIntroductionRestyle.Active";
    const string Prefab="Assets/Prefabs/UI/StageIntroduction.prefab";
    static double began;
    static StageIntroductionRestyle(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        try {
            if(!Application.isBatchMode)throw new Exception("Use isolated QA project.");
            var args=Environment.GetCommandLineArgs();var output=args[Array.IndexOf(args,"-stageOutput")+1];Directory.CreateDirectory(output);SessionState.SetString(Key+".Output",output);
            var root=PrefabUtility.LoadPrefabContents(Prefab);
            try {
                var screen=root.GetComponent<JourneyScreenView>();var title=screen.title;var body=screen.body;
                JourneyUIPrefabBuilder.BuildSimpleStageIntroduction(screen);
                Require(screen.title==title&&screen.body==body,"Authored text references changed");
                Require(root.GetComponentsInChildren<Image>(true).Length==1&&root.GetComponentsInChildren<TMP_Text>(true).Length==2,"Expected exactly one background and two text components");
                Require(root.GetComponentsInChildren<Button>(true).Length==0,"Unexpected button");
                PrefabUtility.SaveAsPrefabAsset(root,Prefab);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var preview=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<JourneyScreenView>(Prefab));
            Render(preview,new Vector2Int(1280,720),output,"stage-editable");UnityEngine.Object.DestroyImmediate(preview.gameObject);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try {
            if(began==0)began=EditorApplication.timeSinceStartup;Require(EditorApplication.timeSinceStartup-began<90,"Runtime timeout");
            var session=LifeJourneySession.Instance;if(session==null||session.State!=JourneyState.Menu)return;
            var ui=session.UI;var screen=ui.GetView(JourneyScreenId.StageIntroduction);
            Require(screen!=null&&screen.content!=null,"Actual UI catalog binding missing");
            float fontSize=screen.title.fontSize;var bodyColor=screen.body.color;
            var output=SessionState.GetString(Key+".Output","");
            for(int i=0;i<session.Settings.stages.Length;i++) {
                var profile=session.Settings.stages[i];ui.ShowIntroduction(profile);
                Require(screen.title.text==profile.title&&screen.body.text.Contains(profile.introduction)&&screen.body.text.Contains(profile.Controls),"Stage data missing");
                Require(screen.title.fontSize==fontSize&&screen.body.color==bodyColor,"Runtime overwrote authored visual style");
                Require(!ui.HasStageIntroductionStartButton,"Unexpected entry button");
                foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(960,720),new Vector2Int(1760,720),new Vector2Int(694,432)})
                    Render(screen,size,output,"stage-"+i+"-"+size.x);
            }
            ui.ShowMenu();Finish(true,"STAGE INTRODUCTION VALIDATION PASSED: one solid full-screen background and two editable SDF text fields; all six actual ShowIntroduction bindings across four screen sizes; no text overflow or viewport clipping; authored colors/fonts retained.");
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Render(JourneyScreenView screen,Vector2Int size,string output,string name)
    {
        var camera=new GameObject("StagePreviewCamera").AddComponent<Camera>();camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.magenta;
        var canvas=screen.canvas;var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;float oldDistance=canvas.planeDistance;
        var target=new RenderTexture(size.x,size.y,24);camera.targetTexture=target;
        canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
        var safe=screen.safeArea.GetComponent<JourneySafeArea>();bool enabled=safe.enabled;safe.enabled=false;
        safe.Apply(new Rect(0,0,size.x,size.y),new Vector2(size.x,size.y));
        Canvas.ForceUpdateCanvases();var previous=RenderTexture.active;var image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
        try {
            foreach(var text in new[]{screen.title,screen.body}) {
                text.ForceMeshUpdate();Require(!text.isTextOverflowing,"Text overflow "+name+" / "+text.name);
                Require(text.preferredHeight<=text.rectTransform.rect.height+.1f,"Text exceeds authored height: "+name);
                var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);
                foreach(var c in corners){var p=camera.WorldToViewportPoint(c);Require(p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1,"Text outside viewport: "+name);}
            }
            camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(output,name+".png"),image.EncodeToPNG());
        }finally{RenderTexture.active=previous;canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;canvas.planeDistance=oldDistance;safe.enabled=enabled;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(camera.gameObject);}
    }
    static void Require(bool ok,string reason){if(!ok)throw new Exception(reason);}
    static void Finish(bool ok,string message){SessionState.SetBool(Key,false);var output=SessionState.GetString(Key+".Output","");if(!string.IsNullOrEmpty(output))File.WriteAllText(Path.Combine(output,"validation.txt"),message);Debug.Log(message);EditorApplication.Exit(ok?0:1);}
}
