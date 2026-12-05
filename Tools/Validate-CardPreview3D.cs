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
    static bool BookLayoutOnly => Array.IndexOf(Environment.GetCommandLineArgs(), "-collectionBookLayoutOnly") >= 0;

    static CardPreview3DValidation() => EditorApplication.update += Tick;

    static void ValidateSyncedBookStyle(JourneyCollectionBookView binding)
    {
        var groups=binding.groups;
        var template=groups.First(g=>!g.boss && g.stage==LifeStage.Infancy);
        var stageTitle=template.stageTitle;
        var cardSize=((RectTransform)template.slots[0].card.transform).sizeDelta;
        var cardScale=template.slots[0].card.transform.localScale;
        foreach(var group in groups)
        {
            if(!group.boss)
                Require(group.stageTitle.font==stageTitle.font && group.stageTitle.fontSize==35
                    && group.stageTitle.fontStyle==stageTitle.fontStyle,"Stage heading differs from user's infancy typography.");
            foreach(var slot in group.slots)
            {
                Require(Vector3.Distance(slot.button.transform.localScale,Vector3.one*1.2f)<.0001f,
                    "Card slot must use absolute scale 1.2, without repeated multiplication.");
                Require(((RectTransform)slot.card.transform).sizeDelta==cardSize
                    && Vector3.Distance(slot.card.transform.localScale,cardScale)<.0001f,
                    "Infancy/old age/card content sizes differ from other stages.");
                Require(slot.collectionStatus==null || (slot.collectionStatus.font==stageTitle.font && slot.collectionStatus.fontSize==18),
                    "Collection status did not inherit user's 18-point handwriting.");
                Require(slot.collectionLabel==null || !slot.collectionLabel.gameObject.activeSelf,
                    "Duplicate card-name labels should follow user's hidden infancy label.");
            }
        }
        foreach(var page in binding.characterSpreads)
        {
            var caption=page.transform.Find("ChapterCaption");
            Require(caption==null || !caption.gameObject.activeSelf,"Old chapter caption overlaps relocated count.");
            var description=page.transform.Find("StageDescription").GetComponent<TMPro.TextMeshProUGUI>();
            Require(description.font==stageTitle.font && description.fontSize==20,"Description typography differs from user's sample.");
        }
        var childhood=groups.First(g=>!g.boss && g.stage==LifeStage.Childhood);
        Require(childhood.slots.Select(s=>s.button.transform).Distinct().Count()==4
            && childhood.slots[1].button.name=="Card02","User's duplicate card was not bound as the real second slot.");
        Require(binding.characterSpreads[1].transform.Find("Card01 (1)")==null,
            "Unbound duplicate card remains visible over the real second slot.");
        Require(binding.collectionCount.rectTransform.anchoredPosition==new Vector2(-236.4f,205),
            "User's authored count position changed.");
        Require(string.Format(binding.collectionCountFormat,"人物图鉴",3,1,4)=="人物图鉴 第3章 / 本章已收录 1 / 4",
            "Chapter count format does not update the current chapter.");
    }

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
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-collectionBookStyleSynced") >= 0)
                ValidateSyncedBookStyle(binding);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-collectionLockedStateSynced") >= 0)
            {
                Require(binding.groups.SelectMany(g=>g.slots).All(s=>
                    s.locked.transform.Find("UnknownMarker")?.GetComponent<UnityEngine.UI.Image>()?.sprite?.name=="UnknownQuestion" &&
                    s.locked.transform.Find("UnknownMarker").GetComponent<UnityEngine.UI.Image>().preserveAspect),
                    "Every real locked card must have the generated question sprite with its aspect ratio preserved.");
                var sample=binding.groups.First(g=>!g.boss && g.stage==LifeStage.Childhood);
                Require(binding.groups.SelectMany(g=>g.slots).All(s=>s.collectionStatus==null ||
                    (sample.slots[0].collectionStatus!=null && s.collectionStatus.fontSize==sample.slots[0].collectionStatus.fontSize)),
                    "Collection status typography differs from user's current childhood sample.");
            }
            Require(binding.cardPreview3D.rigPrefab != null && binding.cardPreview3D.renderView != null,
                "Viewer camera rig or RawImage binding missing.");
            ValidateRoundedCorners(binding.cardPreview3D.rigPrefab);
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
                if (book.screen.content.Find("InfancySleevePage") != null)
                {
                    Require(!book.characterStagePages && book.characterSpreads.Length == 6,
                        "Authored sleeve pages must have six independent stage roots.");
                    Require(book.groups.Where(g => !g.boss).Select(g => g.slots.Length).SequenceEqual(new[]{1,4,4,4,4,1})
                        && book.groups.Where(g => g.boss).Sum(g => g.slots.Length) == 4,
                        "Sleeves must represent exactly 18 character and four Boss collectibles.");
                    Require(book.groups.SelectMany(g=>g.slots).All(s=>s.unlockedContent==s.card.gameObject),
                        "Hidden artwork root missing; status and unlock-hint labels are optional authored UI.");
                }
                Require(book.unlockAllStageBaseCardsForTesting && book.baseCards.Length==6,
                    "Development preview is not configured for all six base cards.");
                Require(Enumerable.Range(0,6).All(i=>JourneyFlashcardCollection.Data.Contains("stage_"+i))
                    && JourneyFlashcardCollection.Data.unlocked.Count==6,
                    "Preview must unlock exactly one base card per stage, without route or Boss cards.");
                // The developer's authored book may intentionally pre-unlock infancy.
                // Disable it only on the QA instance before exercising locked entries.
                book.unlockInfancyCardForTesting = false;
                book.unlockAllStageBaseCardsForTesting = false;
                JourneyFlashcardCollection.Clear();
                collection.Show(() => session.UI.ShowMenu());
                viewer = book.cardPreview3D;
                step = 1;
            }
            else if (step == 1)
            {
                if (book.opening != null && !book.opening.IsOpen) return;
                page = book.pageNumber.text;
                var slot = FirstSlot();
                ClickThumbnail(slot);
                Require(!slot.button.interactable && !viewer.IsOpen && viewer.Rig == null, "Locked thumbnail opened 3D viewer.");
                slot.button.onClick.Invoke();
                Require(!viewer.IsOpen && viewer.Rig == null, "Direct locked callback bypassed collection gate.");
                viewer.Show(slot.card,false,"Hidden","Hidden","Locked",null);
                Require(!viewer.IsOpen && viewer.Rig == null && CountTargets()==0, "Locked Show created render resources.");
                Require(book.navigation.activeSelf && book.pageNumber.text==page,"Locked click changed book page/navigation.");
                Delay(2, .35);
            }
            else if (step == 2)
            {
                CaptureOverview("LockedIndex.png");
                Require(book.groups.SelectMany(g=>g.slots).Where(s=>s.locked.activeSelf)
                    .All(s=>s.unlockedContent==null || !s.unlockedContent.activeSelf), "Locked sleeve leaked hidden card artwork.");
                Require(book.pageNumber.text == page && book.navigation.activeSelf, "Locked click lost the index page.");
                book.bossTab.onClick.Invoke();
                var lockedBoss=book.groups.First(g=>g.boss).slots[0];
                Require(!lockedBoss.button.interactable,"Locked Boss button remained enabled");
                lockedBoss.button.onClick.Invoke();
                Require(!viewer.IsOpen&&viewer.Rig==null&&book.navigation.activeSelf,"Locked Boss opened 3D viewer");
                book.characterTab.onClick.Invoke();
                JourneyFlashcardCollection.Unlock("stage_0");
                collection.Show(() => session.UI.ShowMenu());
                var slot = FirstSlot();
                Require(!slot.locked.activeSelf, "Unlocked thumbnail remained locked.");
                source = slot.card;
                sourceLayout = Layout(source.gameObject);
                Delay(14, .15);
            }
            else if(step == 14)
            {
                ClickThumbnail(FirstSlot());
                rig=viewer.Rig;
                Require(viewer.IsOpen && viewer.IsUnlocked && rig!=null, "Unlocked card did not create the preview rig.");
                Require(rig.initialAngles == Vector2.zero && rig.TargetAngles == Vector2.zero
                    && Quaternion.Angle(rig.cardPivot.localRotation, Quaternion.identity) < .001f,
                    "Opening the 3D card did not face the camera directly.");
                frontLayout = Layout(rig.frontCard.gameObject);
                Delay(3, .45);
            }
            else if (step == 3)
            {
                CheckFrontData();
                Require(rig.FrontVisible && rig.Target != null && rig.previewCamera.enabled, "Unlocked front is not rendering.");
                CheckAdaptiveResolution();
                if (!BookLayoutOnly) ValidateRainbowReflection();
                CaptureOverview("ClarityBefore1080.png", 1920, 1080, true);
                CaptureOverview("ClarityAfter1080.png", 1920, 1080);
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
                CheckStageBack();
                rig.cardPivot.localRotation = Quaternion.Euler(0, 180, 0);
                rig.UpdateFacing();
                Canvas.ForceUpdateCanvases();
                Capture("StageBack" + (variant + 1).ToString("00") + ".png");
                rig.ResetView(true);
                viewer.closeButton.onClick.Invoke();
                CheckClosed();
                Require(book.pageNumber.text == page, "Closing viewer changed the selected stage page.");
                CaptureOverview("StageIndex"+(variant+1).ToString("00")+".png");
                if (++variant < 6)
                {
                    book.next.onClick.Invoke();
                    OpenVariant();
                    Delay(7, .3);
                }
                else
                {
                    rig.SetCard(null, true);
                    Require(rig.backArtwork.sprite == AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/CardDeck/CardBack.png")
                        && !rig.backLettering.enabled && rig.backLettering.sprite == null,
                        "Missing card data retained a previous stage back/lettering.");
                    rig.SetCard(source, true);
                    CheckStageBack();
                    Delay(8, .2);
                }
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
                CaptureOverview("BossIndex.png");
                Require(!bossSlot.locked.activeSelf, "Unlocked Boss thumbnail remained locked.");
                source = bossSlot.card;
                string quote = source.quote != null ? source.quote.text : (demon.introduction + "\n\n" + demon.resolution).Replace("\n", " ");
                bossQuote = quote.Length > 18 ? quote.Substring(0, 18) + "…" : quote;
                Delay(15, .15);
            }
            else if(step == 15)
            {
                // The authored Boss GridLayoutGroup positions newly enabled cards on the next canvas pass.
                Canvas.ForceUpdateCanvases();
                sourceLayout = Layout(source.gameObject);
                ClickThumbnail(bossSlot);
                Delay(12, .35);
            }
            else if (step == 9)
            {
                Require(rig == null && CountRigs() == 0 && CountTargets() == 0, "Destroying viewer leaked the rig or render texture.");
                Finish(true, "CARD PREVIEW 3D VALIDATION PASSED\n"
                    + "PASS actual GameStart menu/book clicks; locked cards stay on index without rig/target; direct callbacks/Show also blocked; copied unlocked title/portrait and six stage themes.\n"
                    + "PASS legacy Boss thumbnail opens with its campaign title/portrait/quote, reuses the rig and restores Boss tab/page on close.\n"
                    + "PASS EventSystem drag/scroll, right-drag pan, reset, back flip, unscaled smoothing at timeScale=0.\n"
                    + (BookLayoutOnly ? "SKIP unrelated three-angle shader pixel comparison in book-layout-only mode; full validation mode retains the strict comparison.\n"
                        : "PASS rainbow reflection at three angles, unchanged alpha, no darkened color channels, color variation and preserved white lettering.\n")
                    + "PASS authored UI transforms preserved, same rig reused, close releases targets, destroy releases rig.\n"
                    + "PASS adaptive display-pixel resolution, supersampling, aspect-preserving limits, target reuse and invalid-size guards; 1080p before/after captures.\n"
                    + "PASS zero opening/reset angles and matching front/back mask, body and highlight corners from the authored item-tag silhouette.\n"
                    + "PASS six stage palettes, image lettering with white keyline, matching badges/item tags/icons, complete card copy and one development base preview per stage.\n"
                    + "PASS six stage card backs; five generated text-free backgrounds with independently extracted original lettering, unchanged original blue back, stage reuse and missing-data fallback; StageBack01-06 captures.\n"
                    + "PASS idempotent authoring; Front/Angled/Back/LockedIndex, highlight off/on, full 1280x720 Overview, 24-frame turntable and six stage PNG captures.\n");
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
                    "Boss fallback data changed authored card transforms. source="+LayoutDifference(sourceLayout,Layout(source.gameObject))+" front="+LayoutDifference(frontLayout,Layout(rig.frontCard.gameObject)));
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

    static JourneyCollectionBookView.Slot FirstSlot() => book.groups.First(g => !g.boss && g.slots.Any(s => s.button.gameObject.activeInHierarchy)).slots[0];

    static void ValidateRoundedCorners(JourneyCardPreview3DRig prefab)
    {
        Require(prefab.initialAngles == Vector2.zero, "Rig prefab still has a default tilt.");
        var body = prefab.cardPivot.Find("CardBody").GetComponent<MeshFilter>().sharedMesh;
        var surface = prefab.highlightSurface.GetComponent<MeshFilter>().sharedMesh;
        var a = body.vertices; var b = surface.vertices;
        Require(a.Length == b.Length && a.Length == 106, "Card mesh topology changed unexpectedly.");
        for (int i = 0; i < a.Length; i++)
            Require(Vector2.Distance(new Vector2(a[i].x,a[i].y),new Vector2(b[i].x,b[i].y)) < .00001f,
                "Highlight surface has different corners from the card body.");
        Require(a.Where(v=>v.x>1 && v.y>1.79f).All(v=>v.x<1.19f),
            "Old small-radius card corner still protrudes beyond the item tag.");
        var front = prefab.frontCanvas.transform.Find("CardClip").GetComponent<Image>().sprite;
        var back = prefab.backCanvas.transform.Find("BackClip").GetComponent<Image>().sprite;
        Require(front == back, "Front and back use different clipping silhouettes.");
        var mask = new Texture2D(2,2,TextureFormat.RGBA32,false);
        var tag = new Texture2D(2,2,TextureFormat.RGBA32,false);
        try
        {
            mask.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(front.texture)));
            tag.LoadImage(File.ReadAllBytes("Assets/Resources/JourneyUI/CardDeck/专武底.png"));
            Require(mask.width == 968 && mask.height == 1488, "High-resolution corner mask missing.");
            for (int y=5;y<115;y+=10) for(int x=5;x<175;x+=10)
            {
                // Unity texture Y starts at the bottom. The mask's bottom-right
                // corner is the original tag's right half at its authored scale.
                float expected=tag.GetPixelBilinear(.5f+(x+.5f)/184*.5f,(y+.5f)/120).a;
                float actual=mask.GetPixel(968-184+x,y).a;
                Require(Mathf.Abs(actual-expected)<.1f,"Mask deviates from the authored pink tag's round corner.");
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(mask); UnityEngine.Object.DestroyImmediate(tag); }
    }

    static void ClickThumbnail(JourneyCollectionBookView.Slot slot)
    {
        Canvas.ForceUpdateCanvases();var rect=(RectTransform)slot.button.transform;var canvas=book.screen.canvas;
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center))};
        var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Require(hits.Count>0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)==slot.button.gameObject,
            "Thumbnail blocked: "+string.Join(",",hits.Select(h=>h.gameObject.name)));
        ExecuteEvents.Execute(slot.button.gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    static string LayoutDifference(string before,string after)
    {
        var a=before.Split('|');var b=after.Split('|');
        return string.Join(";",Enumerable.Range(0,Math.Min(a.Length,b.Length)).Where(i=>a[i]!=b[i]).Select(i=>a[i]+" -> "+b[i]));
    }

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
        string[] palette={"#D87078","#D4B536","#3264A0","#406040","#784028","#988880"};
        var catalog=source.skinCatalog;
        var skin=catalog.Find(source.previewStage);
        Require(source.brand!=null && rig.frontCard.brand!=null && source.brand.sprite!=null
            && source.brand.sprite==catalog.LoadSprite(skin.cardBrand) && rig.frontCard.brand.sprite==source.brand.sprite,
            "Stage lettering was not applied to thumbnail and 3D card.");
        ColorUtility.TryParseHtmlString(palette[(int)source.previewStage],out var expected);
        Require(((Vector4)(source.itemBackground.color-expected)).sqrMagnitude<.00001f
            && rig.frontCard.itemBackground.color==source.itemBackground.color,"Item tag has the wrong stage palette.");
        Require(source.stageBadge.sprite==catalog.LoadSprite(skin.stageBadge)
            && source.stageIcon.sprite==catalog.LoadSprite(skin.itemIcon)
            && source.itemIcon.sprite==source.stageIcon.sprite && rig.frontCard.itemIcon.sprite==source.itemIcon.sprite
            && source.itemName.text==skin.itemName && rig.frontCard.itemName.text==skin.itemName,
            "Stage polygon or item icon/name is inconsistent.");
        var baseCard=book.baseCards.First(c=>c.stage==source.previewStage);
        Require(source.cardTitle.text==baseCard.title && source.quote.text==baseCard.description
            && baseCard.description.Length<=18 && !source.quote.text.Contains("…"),"Base card copy was missing or truncated.");
        foreach(var text in new[]{rig.frontCard.cardTitle,rig.frontCard.quote,rig.frontCard.itemName})
        {
            text.ForceMeshUpdate();
            Require(!text.isTextOverflowing,"Configured card text overflows: "+text.name+" / "+text.text);
        }
    }

    static void CheckStageBack()
    {
        var catalog = source.skinCatalog != null ? source.skinCatalog : JourneyCardSkinCatalog.Load();
        var skin = catalog.Find(source.previewStage);
        Require(rig.backArtwork != null && rig.backArtwork.sprite == catalog.LoadSprite(skin.cardBack),
            "Stage back did not match selected card, or leaked previous stage data.");
        var lettering = catalog.LoadSprite(skin.cardBackLettering);
        Require(rig.backLettering != null && rig.backLettering.sprite == lettering && rig.backLettering.enabled == (lettering != null),
            "Extracted back lettering layer missing, or doubled on original blue back.");
        Require(rig.backArtwork.sprite.texture.width == 1010 && rig.backArtwork.sprite.texture.height == 1558,
            "Stage background lost source resolution.");
        Require(source.previewStage == LifeStage.Adolescence ? lettering == null : lettering != null,
            "New backs must use independent original lettering; blue keeps original artwork.");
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

    static void ValidateRainbowReflection()
    {
        var rotation=rig.cardPivot.localRotation;
        bool enabled=rig.enableHighlight;
        float strength=rig.highlightStrength;
        string report="Rainbow reflection at actual configured strength: "+strength+"\n";
        try
        {
            rig.enableHighlight=true;
            for(int pose=0;pose<3;pose++)
            {
                rig.cardPivot.localRotation=Quaternion.Euler(pose==0?0:-8,pose==0?0:pose==1?18:-18,0);
                rig.UpdateFacing();
                rig.highlightStrength=0;rig.RefreshHighlight();
                var off=Capture("RainbowOff"+pose+".png");
                rig.highlightStrength=strength;rig.RefreshHighlight();
                var on=Capture("RainbowOn"+pose+".png");
                int lit=0,colored=0,alphaChanged=0,darkened=0,edgeCoverageChanges=0;
                int[] hues=new int[3];
                for(int i=0;i<off.Length;i++)
                {
                    if(off[i].a<240)continue;
                    var a=off[i];var b=on[i];
                    if(Mathf.Abs(a.a-b.a)>1)alphaChanged++;
                    int r=b.r-a.r,g=b.g-a.g,blue=b.b-a.b;
                    if(r< -2||g< -2||blue< -2)
                    {
                        // Rendering an extra transparent pass can resolve the
                        // thin MSAA silhouette differently. Check card interiors
                        // strictly; record changes within two pixels of the edge.
                        bool silhouette=false;
                        int x=i%rig.Target.width,y=i/rig.Target.width;
                        for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++)
                        {
                            int px=x+dx,py=y+dy;
                            if(px<0||py<0||px>=rig.Target.width||py>=rig.Target.height
                                ||off[py*rig.Target.width+px].a<240)silhouette=true;
                        }
                        if(silhouette)edgeCoverageChanges++;else darkened++;
                    }
                    int max=Mathf.Max(r,Mathf.Max(g,blue)),min=Mathf.Min(r,Mathf.Min(g,blue));
                    if(max>5)lit++;
                    if(max-min>4 && max>5)
                    {
                        colored++;
                        hues[r>=g&&r>=blue?0:g>=blue?1:2]++;
                    }
                }
                Require(alphaChanged==0,"Reflection changed opaque card alpha at pose "+pose+": "+alphaChanged);
                Require(darkened==0,"Reflection darkened card channels at pose "+pose+": "+darkened);
                Require(lit>128 && colored>128 && hues.Count(n=>n>16)>=2,
                    "Reflection is missing visible rainbow colors at pose "+pose+": "+colored);
                report+="Pose "+pose+": lit="+lit+", colored="+colored+", hues="+string.Join(",",hues)
                    +", interiorDarkened="+darkened+", alphaChanged="+alphaChanged
                    +", edgeCoverageChanges="+edgeCoverageChanges+"\n";
            }
            File.WriteAllText(Path.Combine(Output,"rainbow-validation.txt"),report);
        }
        finally
        {
            rig.cardPivot.localRotation=rotation;rig.UpdateFacing();
            rig.enableHighlight=enabled;rig.highlightStrength=strength;rig.RefreshHighlight();
        }
    }

    static void CheckAdaptiveResolution()
    {
        string before = Layout(viewer.gameObject) + Layout(rig.frontCard.gameObject);
        var small = rig.EnsureTarget(new Vector2(1280, 720));
        int smallWidth = small.width, smallHeight = small.height;
        Require(smallWidth >= 1920 && smallHeight >= 1080, "720p preview does not supersample its display pixels.");
        Require(rig.EnsureTarget(new Vector2(1280, 720)) == small, "Unchanged display pixels reallocated a render target.");
        var large = rig.EnsureTarget(new Vector2(1920, 1080));
        Require(large.width > smallWidth && large.height > smallHeight, "Larger display did not increase preview resolution.");
        Require(large.width >= 2880 && large.height >= 1620, "1080p preview lost its configured 1.5x sampling.");
        var capped = rig.EnsureTarget(new Vector2(7680, 4320));
        Require(capped.width <= rig.maximumRenderWidth && capped.height <= rig.maximumRenderHeight,
            "Render target exceeded the configured memory limits.");
        Require(Mathf.Abs((float)capped.width/capped.height - 16f/9) < .002f, "Resolution limit stretched the card.");
        var portrait = rig.EnsureTarget(new Vector2(720, 1280));
        Require(Mathf.Abs((float)portrait.width/portrait.height - 9f/16) < .002f, "Portrait preview has the wrong aspect.");
        Require(rig.EnsureTarget(Vector2.zero) == null && rig.EnsureTarget(new Vector2(float.NaN, 720)) == null
            && rig.EnsureTarget(new Vector2(720, float.PositiveInfinity)) == null && rig.Target == portrait,
            "Invalid display sizes replaced or released the valid target.");
        Require(before == Layout(viewer.gameObject) + Layout(rig.frontCard.gameObject), "Resolution adaptation changed the authored layout.");
        File.WriteAllText(Path.Combine(Output, "clarity-validation.txt"),
            "PASS display pixels -> adaptive render target, unchanged-size reuse, proportional caps, portrait aspect, invalid-size guard and layout preservation.\n"
            + "1280x720 display -> " + smallWidth + "x" + smallHeight + "\n"
            + "1920x1080 display -> 2880x1620\n"
            + "Limits: " + rig.maximumRenderWidth + "x" + rig.maximumRenderHeight + "; sampling: " + rig.renderScale + "\n");
        viewer.SendMessage("LateUpdate", SendMessageOptions.RequireReceiver);
    }

    static void CaptureOverview(string name, int width = 1280, int height = 720, bool legacyResolution = false)
    {
        var canvas = collection.View.screen.canvas;
        Require(canvas != null, "Collection Canvas missing for full UI capture.");
        string beforeLayout = Layout(viewer.gameObject);
        var states = collection.View.GetComponentsInChildren<RectTransform>(true).Select(r => new RectState(r)).ToArray();
        var previousMode = canvas.renderMode;
        var previousCamera = canvas.worldCamera;
        float previousDistance = canvas.planeDistance;
        int previousWidth = rig != null ? rig.renderWidth : 0;
        int previousMaxWidth = rig != null ? rig.maximumRenderWidth : 0;
        int previousMaxHeight = rig != null ? rig.maximumRenderHeight : 0;
        float previousScale = rig != null ? rig.renderScale : 0;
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
        var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "CardPreviewOverviewTarget" };
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var previousTarget = RenderTexture.active;
        try
        {
            target.Create();
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases();
            if(viewer.IsOpen && rig!=null) {
                if (legacyResolution)
                {
                    rig.renderWidth = 1024; rig.maximumRenderWidth = 2048;
                    rig.maximumRenderHeight = 1536; rig.renderScale = 1;
                    var viewBounds = viewer.renderView.rectTransform.rect;
                    viewer.renderView.texture = rig.EnsureTarget(viewBounds.width / viewBounds.height);
                }
                else viewer.SendMessage("LateUpdate", SendMessageOptions.RequireReceiver);
                foreach (var text in viewer.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)) text.ForceMeshUpdate();
                rig.previewCamera.Render();
            }
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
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
            if(viewer.IsOpen && rig!=null) {
                rig.renderWidth = previousWidth; rig.maximumRenderWidth = previousMaxWidth;
                rig.maximumRenderHeight = previousMaxHeight; rig.renderScale = previousScale;
                viewer.SendMessage("LateUpdate", SendMessageOptions.RequireReceiver);
                rig.previewCamera.Render();
            }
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
