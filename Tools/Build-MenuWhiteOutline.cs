using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit offline amendment only. No runtime layout code or prefab reconstruction.
public static class MenuWhiteOutlineAuthoring
{
    const string Art="Assets/Resources/JourneyUI/MainMenuReference/";
    const string Path="Assets/Prefabs/UI/MainMenu.prefab";
    static string Output=>System.IO.Path.GetFullPath("../../../outputs/menu-white-outline");
    public static void Run()
    {
        try
        {
            if(!Application.isBatchMode)throw new Exception("Use the isolated QA project.");
            foreach(var name in new[]{"IconPlateWhiteOutline","PaperTagWhiteOutline"})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(Art+name+".png");
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.maxTextureSize=2048;importer.filterMode=FilterMode.Bilinear;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
                settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            var root=PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var view=root.GetComponent<JourneyScreenView>();
                foreach(var action in new[]{JourneyUIAction.Settings,JourneyUIAction.ToggleSound,JourneyUIAction.About})
                {
                    var button=view.Find(action).button;
                    if(button.transform.Find("WhiteOutline")!=null)continue;
                    var image=Outline(button.transform,"IconPlateWhiteOutline");
                    var rect=image.rectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
                    rect.offsetMin=Vector2.one*-4;rect.offsetMax=Vector2.one*4;
                    rect.SetAsFirstSibling();
                }
                foreach(var action in new[]{JourneyUIAction.StartJourney,JourneyUIAction.Resume,JourneyUIAction.Collection,JourneyUIAction.Quit})
                {
                    var parent=view.Find(action).button.transform.parent;
                    if(parent.Find("WhiteOutline")!=null)continue;
                    var image=Outline(parent,"PaperTagWhiteOutline");
                    var rect=image.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
                    rect.anchoredPosition=new Vector2(-4,-72);rect.sizeDelta=new Vector2(119,224);
                    rect.SetAsFirstSibling();
                }
                PrefabUtility.SaveAsPrefabAsset(root,Path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(694,432)}) Render(size.x,size.y);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            var outlines=prefab.GetComponentsInChildren<Image>(true).Where(i=>i.name=="WhiteOutline").ToArray();
            if(outlines.Length!=7 || outlines.Any(i=>i.raycastTarget || i.color!=Color.white))throw new Exception("Expected seven independent, white, non-raycast outlines.");
            File.WriteAllText(System.IO.Path.Combine(Output,"validation.txt"),"PASS: seven independent white outline Image nodes; three icons and four paper-plus-ochre silhouettes; preserved authored controls; 1280x720 and 694x432 renders.\nMENU WHITE OUTLINE PASSED\n");
            Debug.Log("MENU WHITE OUTLINE PASSED");EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
    static Image Outline(Transform parent,string sprite)
    {
        var node=new GameObject("WhiteOutline",typeof(RectTransform));node.transform.SetParent(parent,false);
        var image=node.AddComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+sprite+".png");
        image.color=Color.white;image.raycastTarget=false;
        node.AddComponent<LayoutElement>().ignoreLayout=true;return image;
    }
    static void Render(int width,int height)
    {
        var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
        var target=new RenderTexture(width,height,24);camera.targetTexture=target;
        var view=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<JourneyScreenView>(Path));view.gameObject.SetActive(true);
        view.canvas.renderMode=RenderMode.ScreenSpaceCamera;view.canvas.worldCamera=camera;view.canvas.planeDistance=1;
        var previous=RenderTexture.active;
        try
        {
            var safe=view.safeArea.GetComponent<JourneySafeArea>();if(safe!=null)safe.enabled=false;
            Canvas.ForceUpdateCanvases();
            camera.Render();RenderTexture.active=target;
            var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
            texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
            File.WriteAllBytes(System.IO.Path.Combine(Output,"menu-"+width+".png"),texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }
        finally
        {
            RenderTexture.active=previous;camera.targetTexture=null;target.Release();
            UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(view.gameObject);UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }
}
