using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class BossHealthCornersValidation
{
    static string output;
    static Camera camera;
    static RenderTexture target;
    static Canvas canvas;
    static int checks;
    static void Require(bool ok, string message) { if (!ok) throw new Exception(message); checks++; }
    public static void Run()
    {
        output = Environment.GetEnvironmentVariable("JOURNEY_HEALTH_CORNERS_OUTPUT");
        try
        {
            Require(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name == "AudioIntegrationQA", "Isolated validation only");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            camera = new GameObject("CornerPreviewCamera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            target = new RenderTexture(1600, 400, 24); target.Create(); camera.targetTexture = target;
            canvas = new GameObject("CornerPreviewCanvas", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
            CheckVariant("Main", "Assets/Prefabs/UI/GameHUD.prefab");
            CheckVariant("QA", "Assets/CornerValidation/QAHUD.prefab");
            File.WriteAllText(Path.Combine(output, "validation.txt"), "PASS: " + checks + " checks. Both authored HUD variants; exact track-inner mask, matching Simple/Sliced and PPU; full red/orange/yellow contour, partial and zero health, untouched fill RectTransform and drain direction. Rendered full and partial previews.\n");
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(output, "validation.txt"), e.ToString());
            Debug.LogError(e); EditorApplication.Exit(1);
        }
    }
    static void CheckVariant(string name, string path)
    {
        var root = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        var hud = root.GetComponentInChildren<JourneyLevelHUDView>(true);
        Require(hud != null, name + " actual HUD component, root=" + root.name + ", components="
            + string.Join(",", root.GetComponents<Component>().Select(c => c != null ? c.GetType().Name : "MISSING"))
            + ", descendants=" + root.GetComponentsInChildren<Transform>(true).Length);
        var fill = hud.bossProgress;
        var clip = fill.transform.parent.GetComponent<Mask>();
        Require(clip != null && !clip.showMaskGraphic, name + " uses invisible standard UI Mask");
        var maskImage = clip.GetComponent<Image>();
        var track = clip.transform.parent.GetComponent<Image>();
        Require(maskImage.sprite.name == "BossHealthInnerMask" && maskImage.type == track.type
            && maskImage.pixelsPerUnitMultiplier == track.pixelsPerUnitMultiplier, name + " exact authored frame mapping");
        Require(fill.type == Image.Type.Filled && fill.fillMethod == Image.FillMethod.Horizontal, name + " horizontal health retained");
        var original = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CornerValidation/" + name + "Before.prefab").GetComponent<JourneyLevelHUDView>();
        var oldFill = original.bossProgress;
        Require(fill.rectTransform.anchoredPosition == oldFill.rectTransform.anchoredPosition
            && fill.rectTransform.sizeDelta == oldFill.rectTransform.sizeDelta && fill.fillOrigin == oldFill.fillOrigin,
            name + " user inset and drain direction unchanged");
        Require(hud.playerProgress.sprite == original.playerProgress.sprite && hud.playerProgress.color == original.playerProgress.color,
            name + " player artwork unchanged");
        var rect = track.rectTransform;
        rect.SetParent(canvas.transform, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero; rect.localScale = Vector3.one * 6;
        track.gameObject.SetActive(true);
        foreach (var text in rect.GetComponentsInChildren<TextMeshProUGUI>(true)) text.gameObject.SetActive(false);
        UnityEngine.Object.DestroyImmediate(root);
        fill.fillAmount = 1;
        var bar = track.GetComponent<JourneyHealthBarView>();
        if (bar != null) bar.SetHealth(100, 100);
        Save(Render(), name + "-full.png");
        // Render the same authored inner silhouette as the geometric reference.
        track.enabled = false; fill.enabled = false; clip.showMaskGraphic = true;
        var expected = Render();
        clip.showMaskGraphic = false; fill.enabled = true;
        var sprites = bar != null ? new[] { bar.redSprite, bar.orangeSprite, bar.yellowSprite } : new[] { fill.sprite };
        foreach (var sprite in sprites)
        {
            fill.sprite = sprite; fill.fillAmount = 1;
            var pixels = Render();
            int colored = 0, missing = 0, outside = 0;
            for (int y = 2; y < target.height - 2; y++) for (int x = 2; x < target.width - 2; x++)
            {
                int i = y * target.width + x;
                bool visible = pixels[i].maxColorComponent > .05f;
                if (visible) colored++;
                if (expected[i].r > .99f && !visible) missing++;
                if (visible && expected[i].r < .001f)
                {
                    bool near = false;
                    for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++)
                        near |= expected[(y + dy) * target.width + x + dx].r > .001f;
                    if (!near) outside++;
                }
            }
            Require(colored > 50000 && missing == 0 && outside == 0,
                name + " full " + sprite.name + " fills inner contour: colored=" + colored + ", gaps=" + missing + ", outside=" + outside);
        }
        track.enabled = true;
        if (bar != null) bar.SetHealth(50, 100); else fill.fillAmount = .5f;
        Save(Render(), name + "-half.png");
        if (bar != null) bar.SetHealth(20, 100); else fill.fillAmount = .2f;
        Save(Render(), name + "-low.png");
        track.enabled = false;
        if (bar != null) bar.SetHealth(0, 100); else fill.fillAmount = 0;
        Require(Render().All(c => c.maxColorComponent < .001f), name + " empty health has no colored residue");
        UnityEngine.Object.DestroyImmediate(track.gameObject);
        UnityEngine.Object.DestroyImmediate(expectedTexture); expectedTexture = null;
    }
    static Texture2D expectedTexture;
    static Color[] Render()
    {
        Canvas.ForceUpdateCanvases(); camera.Render();
        var previous = RenderTexture.active; RenderTexture.active = target;
        if (expectedTexture == null) expectedTexture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        expectedTexture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); expectedTexture.Apply();
        RenderTexture.active = previous;
        return expectedTexture.GetPixels();
    }
    static void Save(Color[] pixels, string filename)
    {
        File.WriteAllBytes(Path.Combine(output, filename), expectedTexture.EncodeToPNG());
    }
}
