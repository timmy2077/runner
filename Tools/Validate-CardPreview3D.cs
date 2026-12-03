using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Run only in the isolated QA copy; this intentionally changes its session collection.
[InitializeOnLoad]
public static class CardPreview3DValidation
{
    const string ActiveKey = "CardPreview3DValidation.Active";
    const string OutputKey = "CardPreview3DValidation.Output";
    const string BookPath = "Assets/Prefabs/UI/CollectionBook.prefab";
    const string ViewerPath = "Assets/Prefabs/UI/CardPreview3D.prefab";
    const string RigPath = "Assets/Prefabs/UI/CardPreview3DRig.prefab";
    static int step, variant, assertions;
    static double began, readyAt;
    static float previousTimeScale;
    static string output, sourceLayout, frontLayout, page;
    static JourneyFlashcardPanel collection;
    static JourneyCollectionBookView book;
    static JourneyCardPreview3DView viewer;
    static JourneyCardPreview3DRig rig;
    static JourneyCollectionCardView source;
    static Quaternion beforeDrag;
    static Color32[] highlightOff;
    static float originalHighlightStrength;
    static bool originalHighlightEnabled;
    static JourneyCollectionBookView.Slot bossSlot;
    static string bossTitle, bossQuote;
    static Sprite bossPortrait;
    static Color bossTint;

    static CardPreview3DValidation() => EditorApplication.update += Tick;

    public static void Run()
    {
        try
        {
            output = Argument("-cardPreviewOutput") ?? Path.GetFullPath("../../../outputs/card-preview-3d");
            Directory.CreateDirectory(output);
            SessionState.SetString(OutputKey, output);
            JourneyCardPreview3DTools.CreateMissingAndBind();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cardPreviewLightbox") >= 0)
                JourneyCardPreview3DTools.RestyleLightbox();
            string[] paths = { BookPath, ViewerPath, RigPath };
            string[] hashes = paths.Select(Hash).ToArray();
            JourneyCardPreview3DTools.CreateMissingAndBind();
            Require(paths.Select(Hash).SequenceEqual(hashes), "Repeated creation overwrote authored book/viewer/rig assets.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BookPath);
            var binding = prefab.GetComponent<JourneyCollectionBookView>();
            Require(binding != null && binding.cardPreview3D != null, "Actual collection prefab has no 3D viewer binding.");
            Require(binding.cardPreview3D.rigPrefab != null && binding.cardPreview3D.renderView != null,
                "Viewer camera rig or RawImage binding missing.");
            File.WriteAllText(Path.Combine(output, "authoring-validation.txt"),
                "PASS: actual book binding; viewer and rig assets; repeated authoring preserves all three prefab hashes.\n");
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            SessionState.SetBool(ActiveKey, true);
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }

    static void Tick()
    {
        if (!SessionState.GetBool(ActiveKey, false) || !Application.isPlaying) return;
        try
        {
            if (began == 0) { began = EditorApplication.timeSinceStartup; previousTimeScale = Time.timeScale; }
            Require(EditorApplication.timeSinceStartup - began < 120, "Runtime timeout at step " + step + ".");
            var session = LifeJourneySession.Instance;
            if (session == null || EditorApplication.timeSinceStartup < readyAt) return;
            if (step == 0)
            {
                if (session.State != JourneyState.Menu) return;
                JourneyFlashcardCollection.Clear();
                var open = session.UI.CurrentView.Find(JourneyUIAction.Collection);
                Require(open != null && open.button != null, "Main-menu collection button missing.");
                open.button.onClick.Invoke();
                collection = UnityEngine.Object.FindObjectOfType<JourneyFlashcardPanel>();
                Require(collection != null && collection.View != null, "Actual collection did not open.");
                book = collection.View.book;
                Require(book != null && book.HasBindings && book.cardPreview3D != null, "Book 3D bindings incomplete.");
                viewer = book.cardPreview3D;
                step = 1;
            }
            else if (step == 1)
            {
                if (book.opening != null && !book.opening.IsOpen) return;
                page = book.pageNumber.text;
                var slot = FirstSlot();
                slot.button.onClick.Invoke();
                Require(viewer.IsOpen && !viewer.IsUnlocked, "Locked thumbnail did not open locked 3D viewer.");
                rig = viewer.Rig;
                Require(rig != null && !rig.frontCard.gameObject.activeSelf && !rig.FrontVisible,
                    "Locked card leaked its front artwork.");
                Require(viewer.title.text.Contains("尚未收录"), "Locked viewer leaked the card title.");
                Delay(2, .35);
            }
            else if (step == 2)
            {
                Capture("Locked.png");
                viewer.closeButton.onClick.Invoke();
                CheckClosed();
                Require(book.pageNumber.text == page && book.navigation.activeSelf, "Closing locked viewer lost the index page.");
                JourneyFlashcardCollection.Unlock("stage_0");
                collection.Show(() => session.UI.ShowMenu());
                var slot = FirstSlot();
                Require(!slot.locked.activeSelf, "Unlocked thumbnail remained locked.");
                source = slot.card;
                sourceLayout = Layout(source.gameObject);
                slot.button.onClick.Invoke();
                Require(viewer.IsOpen && viewer.IsUnlocked && viewer.Rig == rig, "Unlocked card did not reuse the preview rig.");
                frontLayout = Layout(rig.frontCard.gameObject);
                Delay(3, .45);
            }
            else if (step == 3)
            {
                CheckFrontData();
                Require(rig.FrontVisible && rig.Target != null && rig.previewCamera.enabled, "Unlocked front is not rendering.");
                Capture("Front.png");
                CaptureOverview("Overview.png");
                CaptureTurntable();
                beforeDrag = rig.cardPivot.localRotation;
                Time.timeScale = 0;
                Vector2 beforeAngles = rig.TargetAngles;
                Drag(new Vector2(.10f, -.045f), PointerEventData.InputButton.Left);
                Require(Vector2.Distance(beforeAngles, rig.TargetAngles) > 1, "Left drag did not rotate the card.");
                var data = new PointerEventData(EventSystem.current) { scrollDelta = Vector2.up };
                ExecuteEvents.Execute(viewer.renderView.gameObject, data, ExecuteEvents.scrollHandler);
                Require(rig.TargetZoom > 1, "Scroll did not zoom the card.");
                Drag(new Vector2(.025f, .02f), PointerEventData.InputButton.Right);
                Require(rig.TargetPan.sqrMagnitude > .0001f, "Right drag did not move the card.");
                Delay(4, .5);
            }
            else if (step == 4)
            {
                Require(Time.timeScale == 0 && Quaternion.Angle(beforeDrag, rig.cardPivot.localRotation) > 1,
                    "Smoothed 3D interaction stopped while gameplay was paused.");
                Require(Mathf.Abs(rig.TargetAngles.x) <= rig.pitchLimit + .01f, "Pitch exceeded its configured limit.");
                Require(rig.TargetZoom >= rig.zoomMin && rig.TargetZoom <= rig.zoomMax, "Zoom exceeded configured limits.");
                Require(Layout(source.gameObject) == sourceLayout && Layout(rig.frontCard.gameObject) == frontLayout,
                    "Interaction rewrote authored card UI transforms.");
                Capture("Angled.png");
                viewer.resetButton.onClick.Invoke();
                Require(Vector2.Distance(rig.TargetAngles, rig.initialAngles) < .001f && rig.TargetPan == Vector2.zero
                    && Mathf.Approximately(rig.TargetZoom, 1), "Reset button did not reset rotation/pan/zoom targets.");
                Delay(5, .5);
            }
            else if (step == 5)
            {
                Require(Quaternion.Angle(rig.cardPivot.localRotation, Quaternion.Euler(rig.initialAngles.x, rig.initialAngles.y, 0)) < 1,
                    "Reset did not reach the authored initial pose.");
                float yaw = rig.TargetAngles.y;
                viewer.flipButton.onClick.Invoke();
                Require(Mathf.Abs(rig.TargetAngles.y - yaw - 180) < .01f, "Flip button did not rotate half a turn.");
                Delay(6, .5);
            }
            else if (step == 6)
            {
                Require(!rig.FrontVisible && rig.backCanvas.gameObject.activeSelf, "Flip did not display the authored card back.");
                Capture("Back.png");
                Require(rig.highlightSurface != null && rig.highlightSurface.sharedMaterial != null,
                    "Card highlight surface or material binding missing.");
                var shader = rig.highlightSurface.sharedMaterial.shader;
                Require(shader != null && shader.isSupported && shader.name == "LifeJourney/Card Surface Highlight",
                    "Card surface highlight shader is missing or unsupported.");
                Require(rig.highlightSurface.sharedMaterial.HasProperty("_Strength"), "Highlight shader has no strength property.");
                originalHighlightStrength = rig.highlightStrength;
                originalHighlightEnabled = rig.enableHighlight;
                rig.enableHighlight = true;
                rig.highlightStrength = 0;
                rig.RefreshHighlight();
                Delay(10, .2);
            }
            else if (step == 7)
            {
                Require(viewer.IsOpen && viewer.IsUnlocked && viewer.Rig == rig && rig.FrontVisible,
                    "Stage " + variant + " did not reuse the unlocked front.");
                Require(source.previewStage == (LifeStage)variant && rig.frontCard.previewStage == (LifeStage)variant,
                    "Stage " + variant + " used the wrong theme.");
                CheckFrontData();
                Require(Layout(source.gameObject) == sourceLayout && Layout(rig.frontCard.gameObject) == frontLayout,
                    "Stage theme data changed authored card transforms.");
                Capture("Stage" + (variant + 1).ToString("00") + ".png");
                viewer.closeButton.onClick.Invoke();
                CheckClosed();
                Require(book.pageNumber.text == page, "Closing viewer changed the selected stage page.");
                if (++variant < 6)
                {
                    book.next.onClick.Invoke();
                    OpenVariant();
                    Delay(7, .3);
                }
                else Delay(8, .2);
            }
            else if (step == 8)
            {
                Require(CountRigs() == 1, "Repeated card opens leaked preview rigs.");
                Require(CountTargets() == 0, "Closing viewer leaked a preview render target.");
                var group = book.groups.First(g => g.boss);
                var profile = session.Settings.stages[(int)group.stage];
                var demon = session.Settings.demonSettings.Find(profile.demon);
                Require(demon != null, "First Boss collection entry has no campaign definition.");
                bossTitle = demon.title; bossPortrait = demon.sprite; bossTint = demon.tint;
                JourneyFlashcardCollection.Unlock("boss_" + (int)group.stage);
                book.bossTab.onClick.Invoke();
                page = book.pageNumber.text;
                bossSlot = group.slots[0];
                Require(!bossSlot.locked.activeSelf, "Unlocked Boss thumbnail remained locked.");
                source = bossSlot.card;
                sourceLayout = Layout(source.gameObject);
                string quote = source.quote != null ? source.quote.text : (demon.introduction + "\n\n" + demon.resolution).Replace("\n", " ");
                bossQuote = quote.Length > 18 ? quote.Substring(0, 18) + "…" : quote;
                bossSlot.button.onClick.Invoke();
                Delay(12, .35);
            }
            else if (step == 9)
            {
                Require(rig == null && CountRigs() == 0 && CountTargets() == 0, "Destroying viewer leaked the rig or render texture.");
                Finish(true, "CARD PREVIEW 3D VALIDATION PASSED\n"
                    + "PASS actual GameStart menu/book clicks; locked front hidden; copied unlocked title/portrait and six stage themes.\n"
                    + "PASS legacy Boss thumbnail opens with its campaign title/portrait/quote, reuses the rig and restores Boss tab/page on close.\n"
                    + "PASS EventSystem drag/scroll, right-drag pan, reset, back flip, unscaled smoothing at timeScale=0.\n"
                    + "PASS supported highlight shader, visible off/on pixel comparison and preserved white lettering.\n"
                    + "PASS authored UI transforms preserved, same rig reused, close releases targets, destroy releases rig.\n"
                    + "PASS idempotent authoring; Front/Angled/Back/Locked, highlight off/on, full 1280x720 Overview, 24-frame turntable and six stage PNG captures.\n");
            }
            else if (step == 10)
            {
                highlightOff = Capture("HighlightOff.png");
                rig.highlightStrength = .6f;
                rig.RefreshHighlight();
                Delay(11, .2);
            }
            else if (step == 11)
            {
                var highlightOn = Capture("HighlightOn.png");
                Require(highlightOn.Length == highlightOff.Length, "Highlight comparison target changed size.");
                int visiblyBrighter = 0, whitePixels = 0, whitePreserved = 0;
                long brightnessDelta = 0;
                for (int i = 0; i < highlightOff.Length; i++)
                {
                    var off = highlightOff[i]; var on = highlightOn[i];
                    if (off.a < 240 || on.a < 240) continue;
                    int delta = on.r + on.g + on.b - off.r - off.g - off.b;
                    if (delta > 9) { visiblyBrighter++; brightnessDelta += delta; }
                    if (off.r >= 245 && off.g >= 245 && off.b >= 245)
                    {
                        whitePixels++;
                        // The requested faint spectral coating can tint white slightly;
                        // even this exaggerated .6 test must retain bright lettering.
                        if (on.r >= off.r - 32 && on.g >= off.g - 32 && on.b >= off.b - 32) whitePreserved++;
                    }
                }
                Require(visiblyBrighter > 64 && brightnessDelta > 1024,
                    "Enabled highlight did not visibly brighten the rendered card: " + visiblyBrighter + " pixels.");
                Require(whitePixels > 128 && whitePreserved >= whitePixels * .995f,
                    "Highlight damaged white title pixels: " + whitePreserved + "/" + whitePixels + ".");
                File.WriteAllText(Path.Combine(Output, "highlight-validation.txt"),
                    "PASS supported card highlight shader; actual off/on render comparison.\n"
                    + "Visibly brighter opaque pixels: " + visiblyBrighter + "\n"
                    + "Summed RGB increase in those pixels: " + brightnessDelta + "\n"
                    + "White pixels preserved: " + whitePreserved + "/" + whitePixels + "\n");
                rig.highlightStrength = originalHighlightStrength;
                rig.enableHighlight = originalHighlightEnabled;
                rig.RefreshHighlight();
                viewer.closeButton.onClick.Invoke();
                CheckClosed();
                for (int i = 0; i < 6; i++) JourneyFlashcardCollection.Unlock("stage_" + i);
                collection.Show(() => session.UI.ShowMenu());
                variant = 0;
                OpenVariant();
                Delay(7, .3);
            }
            else if (step == 12)
            {
                Require(viewer.IsOpen && viewer.IsUnlocked && viewer.Rig == rig && rig.FrontVisible,
                    "Boss click did not reuse the unlocked preview rig.");
                Require(rig.frontCard.cardTitle != null && rig.frontCard.cardTitle.text == bossTitle,
                    "Legacy Boss preview retained a previous character title.");
                Require(rig.frontCard.portrait.sprite == bossPortrait && rig.frontCard.portrait.color == bossTint,
                    "Boss preview did not use the selected campaign portrait/tint.");
                Require(rig.frontCard.quote == null || rig.frontCard.quote.text == bossQuote,
                    "Legacy Boss preview retained a previous character quote.");
                Require(Layout(source.gameObject) == sourceLayout && Layout(rig.frontCard.gameObject) == frontLayout,
                    "Boss fallback data changed authored card transforms.");
                Capture("Boss.png");
                viewer.closeButton.onClick.Invoke();
                CheckClosed();
                Require(book.pageNumber.text == page && book.navigation.activeSelf && book.bossTabSelected.activeSelf
                    && book.bossIcon.sprite == book.bossSelectedSprite,
                    "Closing Boss preview lost its Boss tab or index page.");
                Delay(13, .2);
            }
            else if (step == 13)
            {
                Require(CountRigs() == 1 && CountTargets() == 0, "Boss close leaked a rig or render target.");
                bossSlot.button.onClick.Invoke();
                Require(viewer.IsOpen && viewer.Rig == rig, "Reopening Boss viewer allocated a second rig.");
                viewer.closeButton.onClick.Invoke();
                UnityEngine.Object.Destroy(viewer.gameObject);
                Delay(9, .25);
            }
        }
        catch (Exception e) { Finish(false, "Step " + step + ": " + e); }
    }

    static JourneyCollectionBookView.Slot FirstSlot() => book.groups.First(g => !g.boss).slots[0];

    static void OpenVariant()
    {
        page = book.pageNumber.text;
        var slot = FirstSlot();
        source = slot.card;
        sourceLayout = Layout(source.gameObject);
        slot.button.onClick.Invoke();
    }

    static void CheckFrontData()
    {
        Require(viewer.IsUnlocked && rig.frontCard.cardTitle.text == source.cardTitle.text, "Preview title differs from thumbnail.");
        Require(rig.frontCard.portrait.sprite == source.portrait.sprite, "Preview portrait differs from thumbnail.");
        Require(rig.frontCard.cardBackground.sprite == source.cardBackground.sprite, "Preview skin differs from thumbnail.");
        Require((source.stage == null || rig.frontCard.stage != null && rig.frontCard.stage.text == source.stage.text)
            && (source.quote == null || rig.frontCard.quote != null && rig.frontCard.quote.text == source.quote.text),
            "Preview stage or quote differs from thumbnail.");
    }

    static void CheckClosed()
    {
        Require(!viewer.IsOpen && !rig.gameObject.activeSelf, "Close did not hide the preview rig.");
        Require(rig.Target == null && !rig.previewCamera.enabled && viewer.renderView.texture == null,
            "Close did not release its rendering resources.");
    }

    static void Drag(Vector2 normalizedDelta, PointerEventData.InputButton button)
    {
        Require(EventSystem.current != null, "EventSystem missing.");
        var rect = viewer.renderView.rectTransform;
        var canvas = rect.GetComponentInParent<Canvas>();
        var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 localDelta = Vector2.Scale(normalizedDelta, rect.rect.size);
        Vector2 before = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(Vector3.zero));
        Vector2 after = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(localDelta));
        var data = new PointerEventData(EventSystem.current) { button = button, position = after, delta = after - before };
        ExecuteEvents.Execute(viewer.renderView.gameObject, data, ExecuteEvents.beginDragHandler);
        ExecuteEvents.Execute(viewer.renderView.gameObject, data, ExecuteEvents.dragHandler);
        ExecuteEvents.Execute(viewer.renderView.gameObject, data, ExecuteEvents.endDragHandler);
    }

    static Color32[] Capture(string name)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var text in rig.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)) text.ForceMeshUpdate();
        Require(rig.Target != null && rig.Target.IsCreated(), "Render target is missing at capture " + name);
        rig.previewCamera.Render();
        var previous = RenderTexture.active;
        var image = new Texture2D(rig.Target.width, rig.Target.height, TextureFormat.RGBA32, false);
        try
        {
            RenderTexture.active = rig.Target;
            image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
            image.Apply();
            var pixels = image.GetPixels32();
            Require(pixels.Any(p => p.a > 32), "Preview capture is entirely transparent: " + name);
            File.WriteAllBytes(Path.Combine(Output, name), image.EncodeToPNG());
            return pixels;
        }
        finally { RenderTexture.active = previous; UnityEngine.Object.Destroy(image); }
    }

    static void CaptureOverview(string name)
    {
        var canvas = collection.View.screen.canvas;
        Require(canvas != null, "Collection Canvas missing for full UI capture.");
        string beforeLayout = Layout(viewer.gameObject);
        var states = collection.View.GetComponentsInChildren<RectTransform>(true).Select(r => new RectState(r)).ToArray();
        var previousMode = canvas.renderMode;
        var previousCamera = canvas.worldCamera;
        float previousDistance = canvas.planeDistance;
        var camera = new GameObject("CardPreviewOverviewCamera").AddComponent<Camera>();
        camera.enabled = false;
        camera.transform.position = new Vector3(10000, 10000, -10);
        camera.orthographic = true;
        camera.orthographicSize = 360;
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 100;
        camera.cullingMask = ~(1 << 30);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(24, 30, 34, 255);
        var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { name = "CardPreviewOverviewTarget" };
        var image = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
        var previousTarget = RenderTexture.active;
        try
        {
            target.Create();
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases();
            var viewBounds = viewer.renderView.rectTransform.rect;
            viewer.renderView.texture = rig.EnsureTarget(viewBounds.width / viewBounds.height);
            foreach (var text in viewer.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)) text.ForceMeshUpdate();
            rig.previewCamera.Render();
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Output, name), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previousTarget;
            canvas.renderMode = previousMode;
            canvas.worldCamera = previousCamera;
            canvas.planeDistance = previousDistance;
            Canvas.ForceUpdateCanvases();
            foreach (var state in states) state.Restore();
            camera.targetTexture = null;
            target.Release();
            UnityEngine.Object.Destroy(image);
            UnityEngine.Object.Destroy(target);
            UnityEngine.Object.Destroy(camera.gameObject);
            Canvas.ForceUpdateCanvases();
            var restoredBounds = viewer.renderView.rectTransform.rect;
            viewer.renderView.texture = rig.EnsureTarget(restoredBounds.width / restoredBounds.height);
            rig.previewCamera.Render();
        }
        Require(Layout(viewer.gameObject) == beforeLayout, "Full UI capture did not restore authored viewer layout.");
    }

    static void CaptureTurntable()
    {
        Directory.CreateDirectory(Path.Combine(Output, "Turntable"));
        var rotation = rig.cardPivot.localRotation;
        try
        {
            for (int i = 0; i < 24; i++)
            {
                rig.cardPivot.localRotation = Quaternion.Euler(-5, -12 + i * 15, 0);
                rig.UpdateFacing();
                Capture(Path.Combine("Turntable", "Frame" + i.ToString("00") + ".png"));
            }
        }
        finally
        {
            rig.cardPivot.localRotation = rotation;
            rig.UpdateFacing();
            rig.previewCamera.Render();
        }
        Require(Quaternion.Angle(rotation, rig.cardPivot.localRotation) < .001f && rig.FrontVisible,
            "Turntable capture did not restore the front pose.");
    }

    sealed class RectState
    {
        readonly RectTransform rect;
        readonly Vector2 anchorMin, anchorMax, sizeDelta, pivot;
        readonly Vector3 anchoredPosition, scale;
        readonly Quaternion rotation;
        public RectState(RectTransform value)
        {
            rect = value; anchorMin = rect.anchorMin; anchorMax = rect.anchorMax;
            sizeDelta = rect.sizeDelta; pivot = rect.pivot; anchoredPosition = rect.anchoredPosition3D;
            scale = rect.localScale; rotation = rect.localRotation;
        }
        public void Restore()
        {
            if (rect == null) return;
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.sizeDelta = sizeDelta; rect.pivot = pivot;
            rect.anchoredPosition3D = anchoredPosition; rect.localScale = scale; rect.localRotation = rotation;
        }
    }

    static string Layout(GameObject root) => string.Join("|", root.GetComponentsInChildren<RectTransform>(true)
        .Where(r => r.GetComponent<TMPro.TMP_SubMeshUI>() == null)
        .Select(r => r.name + ":" + r.anchorMin + r.anchorMax + r.anchoredPosition + r.sizeDelta + r.localScale));
    static int CountRigs() => UnityEngine.Object.FindObjectsOfType<JourneyCardPreview3DRig>(true).Length;
    static int CountTargets() => Resources.FindObjectsOfTypeAll<RenderTexture>().Count(t => t.name == "CardPreview3DRenderTexture");
    static void Delay(int next, double seconds) { step = next; readyAt = EditorApplication.timeSinceStartup + seconds; }
    static string Hash(string path)
    {
        Require(File.Exists(path), "Missing authored asset " + path);
        using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }
    static string Argument(string key)
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, key);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
    static string Output => output ?? (output = SessionState.GetString(OutputKey, Path.GetFullPath("../../../outputs/card-preview-3d")));
    static void Require(bool condition, string message) { assertions++; if (!condition) throw new InvalidOperationException(message); }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(ActiveKey, false);
        Time.timeScale = previousTimeScale > 0 ? previousTimeScale : 1;
        Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output, "validation.txt"), message + "\nAssertions: " + assertions + "\n");
        if (success) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(success ? 0 : 1);
    }
}
