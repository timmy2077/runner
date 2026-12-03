using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit isolated migration plus visual checks; not part of the main project's Assets.
public static class FirstIntroductionFullBleed
{
    public static void Run()
    {
        try
        {
            if (!Application.isBatchMode) throw new Exception("Use the isolated QA project.");
            var args = Environment.GetCommandLineArgs();
            string output = args[Array.IndexOf(args, "-openingOutput") + 1];
            Directory.CreateDirectory(output);
            JourneyFirstIntroductionTools.UseFullBleedArtwork();
            byte[] before = File.ReadAllBytes(JourneyFirstIntroductionTools.PrefabPath);
            JourneyFirstIntroductionTools.UseFullBleedArtwork();
            Require(before.SequenceEqual(File.ReadAllBytes(JourneyFirstIntroductionTools.PrefabPath)), "Migration overwrote authored content on second call.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var size in new[] { new Vector2Int(765,354), new Vector2Int(1280,720), new Vector2Int(960,720), new Vector2Int(1760,720) })
                Render(size, output);
            Debug.Log("FULL BLEED VALIDATION PASSED: four aspect ratios, timeline start/middle/end, full screen artwork, preserved 16:9 artwork geometry, bottom ground alignment, visible controls and ending, repeat-safe migration.");
            FirstIntroductionValidation.Run();
        }
        catch (Exception e) { Debug.LogError(e); EditorApplication.Exit(1); }
    }

    static void Render(Vector2Int size, string output)
    {
        var root = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(JourneyFirstIntroductionTools.PrefabPath));
        var view = root.GetComponent<JourneyFirstIntroductionView>();
        var canvas = root.GetComponent<Canvas>();
        var camera = new GameObject("FullBleedPreviewCamera").AddComponent<Camera>();
        camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.magenta;
        var target = new RenderTexture(size.x,size.y,24); camera.targetTexture = target;
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
        var previous = RenderTexture.active; var image = new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
        try
        {
            Canvas.ForceUpdateCanvases();
            var frame = view.horizontalScroll.viewport;
            var panorama = (RectTransform)frame.Find("PanoramaFrame");
            Require(Mathf.Abs(panorama.rect.width/panorama.rect.height-16f/9)<.001f,"Artwork stretched.");
            Require(panorama.rect.width>=frame.rect.width-.1f && panorama.rect.height>=frame.rect.height-.1f,"Panorama does not cover viewport.");
            var panoramaCorners = new Vector3[4]; panorama.GetWorldCorners(panoramaCorners);
            Require(Mathf.Abs(camera.WorldToScreenPoint(panoramaCorners[0]).y)<.1f,"Ground no longer bottom aligned.");
            foreach(float time in new[]{0f,4f,9f,12f,15f})
            {
                view.Sample(time); Canvas.ForceUpdateCanvases();
                var art = (RectTransform)view.scrollTrack.Find("LifeScrollArtwork");
                // Validate artwork bounds, not the flat input blocker which previously hid the gap.
                var corners = new Vector3[4];art.GetWorldCorners(corners);
                var low = camera.WorldToViewportPoint(corners[0]);var high = camera.WorldToViewportPoint(corners[2]);
                Require(low.x<=.0001f && low.y<=.0001f && high.x>=.9999f && high.y>=.9999f,"Exposed backdrop at "+size+" / "+time);
                foreach(var control in new[]{view.nextButton,view.skipButton,view.enterButton})
                    if(control.gameObject.activeInHierarchy && (control==view.enterButton?view.CanEnter:!view.CanEnter))
                        Inside((RectTransform)control.transform,camera,"Control clipped: "+control.name);
                foreach(var text in view.endCard.GetComponentsInChildren<TextMeshProUGUI>())
                    if(view.CanEnter){text.ForceMeshUpdate();Require(!text.isTextOverflowing,"Ending text overflow");Inside(text.rectTransform,camera,"Ending text clipped");}
                if(time==4 || time==15)
                {
                    camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);image.Apply();
                    File.WriteAllBytes(Path.Combine(output,"full-bleed-"+size.x+(time==4?"-story":"-ending")+".png"),image.EncodeToPNG());
                }
            }
        }
        finally { RenderTexture.active=previous;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(camera.gameObject); }
    }
    static void Inside(RectTransform rect,Camera camera,string reason)
    {
        var corners=new Vector3[4];rect.GetWorldCorners(corners);
        foreach(var corner in corners){var p=camera.WorldToViewportPoint(corner);Require(p.x>=-.0001f && p.x<=1.0001f && p.y>=-.0001f && p.y<=1.0001f,reason);}
    }
    static void Require(bool ok,string reason){if(!ok)throw new Exception(reason);}
}
