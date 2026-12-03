using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit, isolated authoring operation. Not imported into the main Assets folder.
public static class NamingPanelRestyle
{
    public static void Run()
    {
        try {
            if(!Application.isBatchMode)throw new Exception("Run only in the isolated QA project.");
            var root=PrefabUtility.LoadPrefabContents(JourneyBirthSequenceTools.NamingPath);
            try {
                var view=root.GetComponent<JourneyNamingView>();var input=view.nameInput;var button=view.confirmButton;
                JourneyBirthSequenceTools.ApplyNamingStyle(root.GetComponent<JourneyScreenView>());
                Require(view.nameInput==input&&view.confirmButton==button,"Existing interaction references changed");
                PrefabUtility.SaveAsPrefabAsset(root,JourneyBirthSequenceTools.NamingPath);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var args=Environment.GetCommandLineArgs();var output=args[Array.IndexOf(args,"-birthOutput")+1];Directory.CreateDirectory(output);
            foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(960,720),new Vector2Int(1600,720),new Vector2Int(717,328)})
                foreach(bool filled in new[]{false,true})Render(size,filled,output);
            BirthSequenceValidation.Run();
        }catch(Exception e){Debug.LogError(e);EditorApplication.Exit(1);}
    }
    static void Render(Vector2Int size,bool filled,string output)
    {
        var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(JourneyBirthSequenceTools.NamingPath));
        var view=root.GetComponent<JourneyNamingView>();
        if(filled){view.nameInput.SetTextWithoutNotify("一二三四五六");view.characterCount.text="6 / 6";view.validation.text="这个名字，将陪你走过这一生。";view.confirmButton.interactable=true;}
        Require(view.nameInput.textViewport!=null&&view.confirmButton.targetGraphic!=null,"Missing input or button binding");
        var camera=new GameObject("NamingPreviewCamera").AddComponent<Camera>();camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color32(30,33,41,255);
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
        var screen=root.GetComponent<JourneyScreenView>();screen.safeArea.GetComponent<JourneySafeArea>().enabled=false;
        var target=new RenderTexture(size.x,size.y,24);camera.targetTexture=target;Canvas.ForceUpdateCanvases();
        var previous=RenderTexture.active;var texture=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
        try {
            foreach(var text in root.GetComponentsInChildren<TextMeshProUGUI>()){text.ForceMeshUpdate();Require(!text.isTextOverflowing,"Text clipped: "+text.name);}
            foreach(var name in new[]{"PanelBackground","NameBadge","TitleBar","NameInput","ConfirmNameButton"}) {
                var rect=(RectTransform)screen.content.Find(name);var corners=new Vector3[4];rect.GetWorldCorners(corners);
                foreach(var corner in corners){var point=camera.WorldToViewportPoint(corner);Require(point.x>=0&&point.x<=1&&point.y>=0&&point.y<=1,"Outside viewport: "+name);}
            }
            camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,size.x,size.y),0,0);texture.Apply();
            File.WriteAllBytes(Path.Combine(output,"naming-style-"+size.x+(filled?"-filled":"-empty")+".png"),texture.EncodeToPNG());
        }finally{RenderTexture.active=previous;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(camera.gameObject);}
    }
    static void Require(bool ok,string reason){if(!ok)throw new Exception(reason);}
}
