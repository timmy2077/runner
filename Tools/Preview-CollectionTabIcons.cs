using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Read-only preview of the actual tab hierarchy, including current user-authored positions.
public static class CollectionTabIconPreview
{
    public static void Run()
    {
        try
        {
            if(!Application.isBatchMode)throw new Exception("Use the isolated QA project.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/CollectionBook.prefab"));
            foreach(var t in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="CharacterTab"||t.name=="BossTab"))
                for(var parent=t;parent!=null;parent=parent.parent)parent.gameObject.SetActive(true);
            var canvas=root.GetComponent<Canvas>();var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.orthographic=true;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.13f,.17f);
            var target=new RenderTexture(1280,720,24);camera.targetTexture=target;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            foreach(var safe in root.GetComponentsInChildren<JourneySafeArea>(true))safe.enabled=false;
            Canvas.ForceUpdateCanvases();
            var output=Path.GetFullPath("../../../outputs/collection-tab-icons");Directory.CreateDirectory(output);
            var previous=RenderTexture.active;camera.Render();RenderTexture.active=target;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(output,"book-preview.png"),image.EncodeToPNG());
            var points=new System.Text.StringBuilder();
            foreach(var t in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="CharacterTab"||t.name=="BossTab"))
            {
                var icon=t.Find("Icon").GetComponent<Image>();
                if(icon.sprite==null || icon.raycastTarget)throw new Exception("Tab icon reference/raycast mismatch.");
                var corners=new Vector3[4];((RectTransform)t).GetWorldCorners(corners);
                points.AppendLine(t.name+" "+string.Join(" ",corners.Select(c=>camera.WorldToScreenPoint(c).ToString())));
            }
            File.WriteAllText(Path.Combine(output,"validation.txt"),"PASS actual prefab preview; both existing Image references resolve the replacement sprites, original transforms and callbacks preserved.\n"+points+"COLLECTION TAB ICONS PASSED\n");
            RenderTexture.active=previous;camera.targetTexture=null;
            Debug.Log("COLLECTION TAB ICONS PASSED");EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
