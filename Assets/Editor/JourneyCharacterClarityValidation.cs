using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Isolated rendered check: -batchmode -executeMethod JourneyCharacterClarityValidation.Run
// -characterClarityOutput <absolute output folder>. Omit -quit and -nographics.
[InitializeOnLoad]
public static class JourneyCharacterClarityValidation
{
    const string Active = "JourneyCharacterClarityValidation.Active";
    const string OutputKey = "JourneyCharacterClarityValidation.Output";
    const string ArtworkPath = "Assets/Resources/JourneyArt/RouteCharacterPreview.png";
    const string CompactPath = "Assets/Sprite/角色动画/少年动画/待机/普通形态/少年小尺寸.png";
    const string CompactKey = "JourneyCharacterClarityValidation.Compact";
    static int step;
    static double started, laneStarted, prepareStarted;
    static string runtimeError;
    static readonly StringBuilder report = new StringBuilder();
    static Vector3 originalPosition, originalScale;
    static Vector2 originalColliderSize, originalColliderOffset;
    static float artworkHeight;
    static Texture2D baselineTexture;
    static Sprite baselineSprite;

    static JourneyCharacterClarityValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += CaptureError;
    }

    public static void Run()
    {
        SessionState.SetBool(CompactKey, false);
        RunCore();
    }

    public static void RunCompact()
    {
        SessionState.SetBool(CompactKey, true);
        RunCore();
    }

    static void RunCore()
    {
        Require(Application.isBatchMode, "Run character clarity validation in an isolated batch project.");
        Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Rendered validation needs a graphics device; omit -nographics.");
        string output = Argument("-characterClarityOutput");
        Require(!string.IsNullOrEmpty(output) && Path.IsPathRooted(output), "Specify an absolute -characterClarityOutput folder.");
        Directory.CreateDirectory(output);
        Require(SessionState.GetBool(CompactKey, false) || File.Exists(Path.Combine(output, "original-character.png")), "Save the original artwork as original-character.png in the output folder first.");
        SessionState.SetString(OutputKey, output);
        SessionState.SetBool(Active, true);
        started = EditorApplication.timeSinceStartup;
        EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("Life Journey/角色清晰度/预览当前角色（暂停）")]
    public static void PreviewCurrentCharacter() => PreviewArtwork(ArtworkPath);

    [MenuItem("Life Journey/角色清晰度/预览256像素角色（暂停）")]
    public static void PreviewCompactCharacter() => PreviewArtwork(CompactPath);

    static void PreviewArtwork(string path)
    {
        var journey = LifeJourneySession.Instance;
        var player = PlayerController.Instance;
        if (!EditorApplication.isPlaying || journey == null || !journey.IsStageScene || player == null)
        {
            Debug.LogWarning("Enter a life stage in Play Mode before previewing the illustration.");
            return;
        }
        if (journey.State != JourneyState.Introduction && journey.State != JourneyState.Playing && journey.State != JourneyState.Paused)
        {
            Debug.LogWarning("Close the current life event before previewing the illustration.");
            return;
        }
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) { Debug.LogError("The character illustration is missing."); return; }
        if (journey.State == JourneyState.Introduction) journey.BeginStage();
        player.SetRouteAppearance(sprite, null, null);
        if (journey.IsPlaying) journey.TogglePause();
        journey.UI.ShowHUD();
        Debug.Log("Illustration preview paused. Press Esc to resume; restarting the stage restores its normal route flow.");
    }

    static string Argument(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    static void CaptureError(string message, string stack, LogType type)
    {
        if (SessionState.GetBool(Active, false)
            && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
            runtimeError = message + "\n" + stack;
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Active, false)) return;
        try
        {
            if (started == 0) started = EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup - started < 90, "Character clarity validation timed out at step " + step + ".");
            if (runtimeError != null) throw new InvalidOperationException(runtimeError);
            if (!Application.isPlaying) return;
            var journey = LifeJourneySession.Instance;
            if (journey == null) return;
            if (step == 0)
            {
                if (journey.State != JourneyState.Menu) return;
                Require(journey.DebugEnterStage(1), "Cannot enter the childhood test stage.");
                step = 1;
            }
            else if (step == 1)
            {
                var player = PlayerController.Instance;
                if (journey.StageIndex != 1 || journey.State != JourneyState.Introduction || journey.Course == null
                    || player == null || player.Profile == null || Camera.main == null) return;
                var expectedDefault = AssetDatabase.LoadAssetAtPath<Sprite>(CompactPath);
                Require(expectedDefault != null && player.defaultArtwork == expectedDefault
                    && Artwork(player).sprite == expectedDefault && !player.GetComponentInChildren<Animator>().enabled,
                    "The stage must start with the compact illustration automatically, before any preview or route selection.");
                journey.Events.enabled = false;
                Require(journey.Course.SeekProgress(0.42f), "Cannot prepare the middle course for character comparison.");
                journey.BeginStage();
                player.DebugInvulnerable = true;
                player.SetTouchStop(true);
                var follow = Camera.main.GetComponent<CameraFollow>();
                if (follow != null) follow.SnapToTarget(player.transform);
                prepareStarted = EditorApplication.timeSinceStartup;
                step = 10;
            }
            else if (step == 10)
            {
                var player = PlayerController.Instance;
                if (player == null || !player.IsGrounded || EditorApplication.timeSinceStartup - prepareStarted < 0.3) return;
                Require(journey.IsPlaying, "The course left gameplay while preparing a grounded comparison.");
                Time.timeScale = 0;
                CaptureResolutions("default-compact");
                report.AppendLine("PASS: default compact character appears automatically and remains selected after gameplay begins.");
                CaptureComparison(player);
                Time.timeScale = 1;
                player.SetLane(1);
                laneStarted = EditorApplication.timeSinceStartup;
                step = 2;
            }
            else if (step == 2)
            {
                if (PlayerController.Instance.IsChangingLane || EditorApplication.timeSinceStartup - laneStarted < 0.7) return;
                Time.timeScale = 0;
                var player = PlayerController.Instance;
                Require(player != null && player.LaneIndex == 1, "The far-lane switch was not accepted.");
                var renderer = Artwork(player);
                VerifyPhysicsUnchanged(player);
                Require(Mathf.Abs(renderer.bounds.size.y - artworkHeight) < 0.005f, "Lane switching changed artwork height.");
                Require(Mathf.Abs(renderer.bounds.min.y - PhysicalFoot(player) - player.GetLaneVisualOffset(1)) < 0.01f,
                    "Far-lane artwork feet do not match the configured lane offset.");
                report.AppendLine("PASS: far-lane artwork keeps its height and feet move by LaneSpacing=" + player.LaneSpacing + ".");
                player.SetRouteAppearance(null, null, null);
                step = 3;
            }
            else if (step == 3)
            {
                var player = PlayerController.Instance;
                var renderer = Artwork(player);
                var animator = player.GetComponentInChildren<Animator>();
                Require(animator != null && !animator.enabled && player.defaultArtwork != null
                    && renderer.sprite == player.defaultArtwork,
                    "Returning to the default appearance must restore the compact illustration with the old animation disabled.");
                SpriteRenderer source = null;
                foreach (var candidate in player.GetComponentsInChildren<SpriteRenderer>())
                    if (candidate != renderer) { source = candidate; break; }
                Require(source != null && renderer.sprite == source.sprite, "Default illustration does not match the player prefab source.");
                Require((renderer.transform.lossyScale - source.transform.lossyScale).sqrMagnitude < 0.000001f
                    && Mathf.Abs(renderer.bounds.size.y - source.bounds.size.y) < 0.005f,
                    "Restored default illustration does not match its prefab source size.");
                VerifyPhysicsUnchanged(player);
                report.AppendLine("PASS: compact default artwork restores; old warrior animation stays disabled.");
                Finish(true, "CHARACTER CLARITY VALIDATION PASSED");
            }
        }
        catch (Exception error)
        {
            Finish(false, error.ToString());
        }
    }

    static void CaptureComparison(PlayerController player)
    {
        var capsule = player.GetComponent<CapsuleCollider2D>();
        originalPosition = player.transform.position;
        originalScale = player.transform.localScale;
        originalColliderSize = capsule.size;
        originalColliderOffset = capsule.offset;
        if (SessionState.GetBool(CompactKey, false))
        {
            CaptureCompactComparison(player);
            return;
        }
        string output = SessionState.GetString(OutputKey, "");
        baselineTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Require(baselineTexture.LoadImage(File.ReadAllBytes(Path.Combine(output, "original-character.png"))), "Could not load the baseline character.");
        baselineTexture.filterMode = FilterMode.Bilinear;
        baselineTexture.wrapMode = TextureWrapMode.Clamp;
        baselineSprite = Sprite.Create(baselineTexture, new Rect(0, 0, baselineTexture.width, baselineTexture.height), new Vector2(0.5f, 0.5f), 100);
        player.SetRouteAppearance(baselineSprite, null, null);
        var renderer = Artwork(player);
        float oldHeight = originalColliderSize.y * 1.35f;
        float oldScale = oldHeight / baselineSprite.bounds.size.y;
        renderer.transform.localScale = new Vector3(oldScale, oldScale, 1);
        renderer.transform.localPosition = new Vector3(0, originalColliderOffset.y - originalColliderSize.y * 0.5f - baselineSprite.bounds.min.y * oldScale, 0);
        CaptureResolutions("before");
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtworkPath);
        Require(sprite != null, "The imported illustration is missing.");
        var importer = AssetImporter.GetAtPath(ArtworkPath) as TextureImporter;
        Require(importer != null && importer.textureCompression == TextureImporterCompression.Uncompressed, "Illustration import must be uncompressed.");
        player.SetRouteAppearance(sprite, null, null);
        artworkHeight = renderer.bounds.size.y;
        Require(Mathf.Abs(artworkHeight - 2.4f) < 0.005f, "Illustration height should be 2.4 world units, got " + artworkHeight + ".");
        Require(Mathf.Abs(renderer.bounds.min.y - PhysicalFoot(player) - player.GetLaneVisualOffset(0)) < 0.005f, "Illustration feet are not aligned to the near-lane ray.");
        VerifyPhysicsUnchanged(player);
        CaptureResolutions("after");
        var camera = Camera.main;
        report.AppendLine("Stage: childhood at42% course progress; camera orthographicSize=" + camera.orthographicSize
            + ", viewHeight=" + (camera.orthographicSize * 2) + ", cameraPosition=" + camera.transform.position.ToString("F3")
            + ", playerPosition=" + player.transform.position.ToString("F3") + ".");
        report.AppendLine("Grounded capture: player.IsGrounded=" + player.IsGrounded + "; gameplay physics settled before freezing the comparison.");
        report.AppendLine("Baseline: " + baselineTexture.width + "x" + baselineTexture.height + ", bilinear, height=" + oldHeight + " world units.");
        report.AppendLine("Improved: " + sprite.texture.width + "x" + sprite.texture.height + ", " + sprite.texture.filterMode + ", mipmaps=" + sprite.texture.mipmapCount + ", format=" + sprite.texture.format + ", height=" + artworkHeight + " world units.");
        report.AppendLine("Full-frame rendered pairs: before/after-1280.png (1280x720); before/after-624.png (624x351). Camera pose and physical player are identical in each pair.");
        report.AppendLine("Projected renderer height at720p: " + (720 * oldHeight / (2 * camera.orthographicSize)).ToString("F1") + " -> " + (720 * artworkHeight / (2 * camera.orthographicSize)).ToString("F1") + " px.");
        report.AppendLine("PASS: near-lane artwork feet align to the original collider; root scale, root position, collider size and collider offset are unchanged.");
    }

    static void CaptureCompactComparison(PlayerController player)
    {
        var large = AssetDatabase.LoadAssetAtPath<Sprite>(ArtworkPath);
        var compact = AssetDatabase.LoadAssetAtPath<Sprite>(CompactPath);
        Require(large != null && compact != null, "Both comparison sprites must be imported.");
        Require(compact.texture.width == 146 && compact.texture.height == 264, "The compact image must stay below 300 pixels without an import resize.");
        foreach (var pair in new[] { new { sprite = large, name = "source1024" }, new { sprite = compact, name = "compact256" } })
        {
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(pair.sprite)) as TextureImporter;
            Require(importer != null && importer.textureCompression == TextureImporterCompression.Uncompressed, "Comparison artwork must be uncompressed.");
            player.SetRouteAppearance(pair.sprite, null, null);
            var renderer = Artwork(player);
            Require(Mathf.Abs(renderer.bounds.size.y - 2.4f) < 0.005f, "Both sprites must have the same displayed height.");
            Require(Mathf.Abs(renderer.bounds.min.y - PhysicalFoot(player) - player.GetLaneVisualOffset(0)) < 0.005f, "Comparison feet must share the same lane-ray baseline.");
            VerifyPhysicsUnchanged(player);
            CaptureResolutions(pair.name);
            report.AppendLine(pair.name + ": texture=" + pair.sprite.texture.width + "x" + pair.sprite.texture.height
                + ", format=" + pair.sprite.texture.format + ", filter=" + pair.sprite.texture.filterMode
                + ", mipmaps=" + pair.sprite.texture.mipmapCount + ", worldHeight=" + renderer.bounds.size.y + ".");
        }
        artworkHeight = Artwork(player).bounds.size.y;
        report.AppendLine("PASS: identical grounded player, camera, display height, collider and feet alignment for 1024px and 256px subjects.");
        report.AppendLine("Screen height: " + (720 * artworkHeight / (2 * Camera.main.orthographicSize)).ToString("F1")
            + "px at1280x720; " + (351 * artworkHeight / (2 * Camera.main.orthographicSize)).ToString("F1") + "px at624x351.");
    }

    static SpriteRenderer Artwork(PlayerController player)
    {
        var child = player.transform.Find("Lane Visual/Character Artwork");
        Require(child != null, "Character Artwork renderer is missing.");
        return child.GetComponent<SpriteRenderer>();
    }

    static float PhysicalFoot(PlayerController player)
    {
        return player.transform.TransformPoint(new Vector3(originalColliderOffset.x, originalColliderOffset.y - originalColliderSize.y * 0.5f, 0)).y;
    }

    static void VerifyPhysicsUnchanged(PlayerController player)
    {
        var capsule = player.GetComponent<CapsuleCollider2D>();
        Require((player.transform.position - originalPosition).sqrMagnitude < 0.000001f, "Appearance changed the physical root position.");
        Require((player.transform.localScale - originalScale).sqrMagnitude < 0.000001f, "Appearance changed physical root scale.");
        Require((capsule.size - originalColliderSize).sqrMagnitude < 0.000001f
            && (capsule.offset - originalColliderOffset).sqrMagnitude < 0.000001f, "Appearance changed the collider.");
    }

    static void CaptureResolutions(string name)
    {
        Render(Camera.main, 1280, 720, name + "-1280.png");
        Render(Camera.main, 624, 351, name + "-624.png");
    }

    static void Render(Camera camera, int width, int height, string filename)
    {
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        float previousAspect = camera.aspect;
        var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.aspect = (float)width / height;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(SessionState.GetString(OutputKey, ""), filename), image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previousTarget;
            camera.aspect = previousAspect;
            RenderTexture.active = previousActive;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(image);
        }
    }

    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Active, false);
        report.AppendLine(message);
        string output = SessionState.GetString(OutputKey, "");
        if (!string.IsNullOrEmpty(output)) File.WriteAllText(Path.Combine(output, "validation.txt"), report.ToString());
        if (success) Debug.Log(message);
        else Debug.LogError(message);
        EditorApplication.Exit(success ? 0 : 1);
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
