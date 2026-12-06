using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Run in an isolated batch project; never changes the user's open scene.
[InitializeOnLoad]
public static class BoyActionsValidation
{
    const string Key = "BoyActionsValidation";
    static int step;
    static double started, pausedAt;
    static float began, frozenProgress, foot;
    static Vector2 size, offset;
    static Vector3 frozenPosition;
    static Sprite frozenSprite;
    static PlayerController player;
    static Animator animator;
    static SpriteRenderer art;
    static JourneyLaneHazard hazard;
    static GameObject roof;
    static string error;
    static readonly HashSet<string> seen = new HashSet<string>();
    static string Output => SessionState.GetString(Key + ".Output", "");

    static BoyActionsValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (message, stack, type) => {
            if (SessionState.GetBool(Key, false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                error = message + "\n" + stack;
        };
    }

    [MenuItem("浮生六阶/角色/验证少年换道与滑铲资源")]
    public static void CheckAssets()
    {
        BoyJumpValidation.CheckAssets();
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Sprite/角色动画/少年动画/动画控制器/普通形态/Resources/JourneyArt/BoyLocomotion.controller");
        foreach (string state in new[] { "LaneNear", "LaneFar", "Slide" })
            Require(Array.Exists(controller.layers[0].stateMachine.states, s => s.state.name == state && s.state.timeParameterActive && s.state.timeParameter == "ActionProgress"), "Missing sampled action state " + state);
        foreach (string name in new[] { "BoyLaneNear", "BoyLaneFar", "BoySlide" })
        {
            string folder = name == "BoyLaneNear" ? "切近道" : name == "BoyLaneFar" ? "切远道" : "滑铲";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Sprite/角色动画/少年动画/动画片段/普通形态/" + folder + ".anim");
            Require(clip != null && !clip.isLooping, "Missing non-looping action clip " + name);
            var curve = AnimationUtility.GetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
            var bound = new HashSet<Sprite>();
            foreach (var key in curve) { Require(key.value is Sprite, "Unresolved frame"); bound.Add((Sprite)key.value); }
            Require(bound.Count == 12, "Action must contain all 12 supplied poses.");
            for (int i = 1; i <= 12; i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/角色动画/少年动画/" + folder + "/普通形态/" + name + "_" + i.ToString("00") + ".png");
                Require(sprite != null && bound.Contains(sprite), "Unbound frame " + name + i);
                Require(sprite.rect.size == new Vector2(512, 512) && Mathf.Abs(sprite.pixelsPerUnit - 150) < .001f && sprite.pivot == new Vector2(256, 32), "Inconsistent action scale/pivot.");
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Require(importer.alphaIsTransparency && importer.textureCompression == TextureImporterCompression.Uncompressed, "Sprite lost alpha or clarity.");
            }
        }
        Debug.Log("BOY ACTION ASSETS PASSED: 36 frames, three clips/states and existing jump resources.");
    }

    public static void Run()
    {
        Require(Application.isBatchMode, "Use an isolated batch project.");
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-characterClarityOutput");
        Require(index >= 0 && index + 1 < args.Length && Path.IsPathRooted(args[index + 1]), "Missing output folder.");
        SessionState.SetString(Key + ".Output", args[index + 1]);
        Directory.CreateDirectory(Output);
        CheckAssets();
        SessionState.SetBool(Key, true);
        EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false)) return;
        try
        {
            if (started == 0) started = EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup - started < 180, "Actions timeout at step " + step);
            if (error != null) throw new Exception(error);
            if (!Application.isPlaying) return;
            var journey = LifeJourneySession.Instance;
            if (journey == null) return;
            if (step == 0)
            {
                if (journey.State != JourneyState.Menu) return;
                Require(journey.DebugEnterStage(2), "Cannot enter boy stage."); step = 1; return;
            }
            player = PlayerController.Instance;
            if (player == null || player.Profile == null || journey.StageIndex != 2) return;
            animator = player.GetComponentInChildren<Animator>();
            art = player.transform.Find("Lane Visual/Character Artwork").GetComponent<SpriteRenderer>();
            var capsule = player.GetComponent<CapsuleCollider2D>();
            var body = player.GetComponent<Rigidbody2D>();
            if (step == 1)
            {
                if (journey.State != JourneyState.Introduction || journey.Course == null) return;
                size = capsule.size; offset = capsule.offset;
                journey.Events.enabled = false;
                journey.BeginStage(); player.DebugInvulnerable = true; player.SetTouchStop(true);
                Time.captureDeltaTime = 1f / 120;
                began = Time.time; step = 2; return;
            }
            Record();
            if (step == 2)
            {
                if (!player.IsGrounded || Time.time - began < .3f) return;
                foot = capsule.bounds.min.y;
                var obstacle = new GameObject("Action lane collision probe", typeof(BoxCollider2D));
                obstacle.layer = 8; obstacle.transform.position = player.transform.position + Vector3.right * 50;
                hazard = obstacle.AddComponent<JourneyLaneHazard>(); hazard.killOnTouch = false;
                hazard.laneSelection = JourneyObstacleLane.Near; hazard.Configure(0, player.LaneSpacing, false);
                player.SetLane(1);
                Require(player.LaneIndex == 0 && player.IsChangingLane, "Lane committed without anticipation.");
                began = Time.time; step = 3;
            }
            else if (step == 3)
            {
                float elapsed = Time.time - began;
                if (elapsed < .22f)
                {
                    Require(player.LaneIndex == 0, "Collision lane changed before midpoint.");
                    Require(!Physics2D.GetIgnoreCollision(capsule, hazard.GetComponent<Collider2D>()), "Old-lane platform was ignored before midpoint.");
                    return;
                }
                float y = art.transform.parent.localPosition.y;
                float from = player.GetLaneVisualOffset(0), to = player.GetLaneVisualOffset(1);
                Require(y > Mathf.Min(from, to) + .01f && y < Mathf.Max(from, to) - .01f, "No intermediate lane position.");
                frozenProgress = animator.GetFloat("ActionProgress"); frozenPosition = art.transform.parent.localPosition; frozenSprite = art.sprite;
                journey.TogglePause(); pausedAt = EditorApplication.timeSinceStartup; step = 4;
            }
            else if (step == 4)
            {
                if (EditorApplication.timeSinceStartup - pausedAt < .2) return;
                Require(art.sprite == frozenSprite && art.transform.parent.localPosition == frozenPosition && animator.GetFloat("ActionProgress") == frozenProgress, "Pause advanced lane action.");
                journey.TogglePause(); step = 5;
            }
            else if (step == 5)
            {
                if (!journey.IsPlaying) return;
                player.SetTouchStop(true);
                if (player.IsChangingLane) return;
                Require(player.LaneIndex == 1 && Physics2D.GetIgnoreCollision(capsule, hazard.GetComponent<Collider2D>()), "Collision lane did not commit at midpoint.");
                Require(Count("BoyLaneFar_") == 12, "Not all far-lane poses rendered: " + Count("BoyLaneFar_"));
                Require(capsule.size == size && capsule.offset == offset, "Lane changed collider shape.");
                player.SetLane(0); began = Time.time; step = 6;
            }
            else if (step == 6)
            {
                if (player.IsChangingLane) return;
                Require(player.LaneIndex == 0 && Count("BoyLaneNear_") == 12, "Near-lane animation did not finish.");
                // Repeated requests queue one last target, without restarting the active clip.
                player.SetLane(1); player.SetLane(0); began = Time.time; step = 7;
            }
            else if (step == 7)
            {
                if (Time.time - began < player.laneChangeSeconds * 2 + .1f) return;
                Require(!player.IsChangingLane && player.LaneIndex == 0, "Queued reverse did not finish.");
                player.SetTouchSlide(true); player.SetTouchSlide(false); began = Time.time; step = 8;
            }
            else if (step == 8)
            {
                float elapsed = Time.time - began;
                if (elapsed > .2f && elapsed < .4f)
                {
                    Require(player.IsSlideActionActive && player.IsSliding && capsule.size.y == size.y * .5f, "Tap did not produce a full low slide.");
                    Require(Mathf.Abs(capsule.bounds.min.y - foot) < .03f, "Slide moved the physical feet.");
                }
                if (elapsed < player.slideDuration + .1f) return;
                Require(!player.IsSlideActionActive && !player.IsSliding && capsule.size == size && capsule.offset == offset, "Slide did not recover.");
                Require(Count("BoySlide_") == 12, "Not all slide frames rendered: " + Count("BoySlide_"));
                player.SetTouchSlide(true); began = Time.time; step = 9;
            }
            else if (step == 9)
            {
                if (Time.time - began < player.slideDuration * 2 + .1f) return;
                Require(!player.IsSlideActionActive, "Holding the button repeated slides.");
                player.SetTouchSlide(false); player.RequestSlide(); began = Time.time; step = 10;
            }
            else if (step == 10)
            {
                if (Time.time - began < .23f) return;
                Require(player.IsSliding, "No slide to interrupt.");
                player.RequestJump(); began = Time.time; step = 11;
            }
            else if (step == 11)
            {
                if (Time.time - began < .07f) return;
                Require(body.velocity.y > 0 && !player.IsSlideActionActive && !player.IsSliding && capsule.size == size, "Jump did not cancel slide safely.");
                step = 12;
            }
            else if (step == 12)
            {
                if (!player.IsGrounded || animator.GetInteger("JumpPhase") != 0) return;
                player.RequestSlide(); began = Time.time; step = 13;
            }
            else if (step == 13)
            {
                if (Time.time - began < .3f) return;
                Require(player.IsSliding, "Slide not active before ceiling test.");
                roof = new GameObject("Slide recovery roof", typeof(BoxCollider2D)); roof.layer = 9;
                roof.transform.position = new Vector3(body.position.x, capsule.bounds.min.y + size.y * .85f, 0);
                roof.GetComponent<BoxCollider2D>().size = new Vector2(3, .1f);
                Physics2D.SyncTransforms(); began = Time.time; step = 14;
            }
            else if (step == 14)
            {
                if (Time.time - began < 1) return;
                Require(player.IsSlideActionActive && player.IsSliding && capsule.size.y == size.y * .5f, "Character stood into a low ceiling.");
                player.RequestJump(); began = Time.time; step = 15;
            }
            else if (step == 15)
            {
                if (Time.time - began < .18f) return;
                Require(player.IsSliding && Mathf.Abs(body.velocity.y) < .2f, "Jump expanded capsule into ceiling.");
                UnityEngine.Object.DestroyImmediate(roof); began = Time.time; step = 16;
            }
            else if (step == 16)
            {
                if (Time.time - began < .5f) return;
                Require(!player.IsSliding && !player.IsSlideActionActive && capsule.size == size, "Cannot recover after removing roof.");
                player.Profile.canSlide = false; player.RequestSlide(); began = Time.time; step = 17;
            }
            else if (step == 17)
            {
                if (Time.time - began < .1f) return;
                Require(!player.IsSlideActionActive, "Slide ignored stage capability.");
                player.Profile.canSlide = true;
                var other = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyArt/RouteCharacterPreview.png");
                player.SetRouteAppearance(other, null, null); player.RequestSlide(); player.SetLane(1);
                began = Time.time; step = 18;
            }
            else if (step == 18)
            {
                Require(!animator.enabled && art.sprite.name == "RouteCharacterPreview", "Action overwrote route-specific art.");
                if (Time.time - began < 1.5f) return;
                player.SetRouteAppearance(player.defaultArtwork, null, null);
                journey.RestartCurrentStage(); step = 19;
            }
            else if (step == 19)
            {
                if (!journey.IsPlaying || !player.IsGrounded) return;
                Require(!player.IsChangingLane && !player.IsSliding && !player.IsSlideActionActive && player.LaneIndex == 0, "Restart retained action state.");
                Finish(true, "BOY ACTIONS VALIDATION PASSED: 36 rendered poses; timed lane anticipation/movement/recovery; midpoint platform filtering; pause/resume; queued reverse; tap/hold slide; fixed feet and half-height capsule; jump interruption; ceiling hold/recovery; capabilities; route isolation; restart.");
            }
        }
        catch (Exception ex) { Finish(false, ex.ToString()); }
    }

    static int Count(string prefix) { int n = 0; foreach (var name in seen) if (name.StartsWith(prefix, StringComparison.Ordinal)) n++; return n; }

    static void Record()
    {
        if (art.sprite == null) return;
        string name = art.sprite.name;
        if (!name.StartsWith("BoyLane", StringComparison.Ordinal) && !name.StartsWith("BoySlide_", StringComparison.Ordinal)) return;
        float scale = player.routeArtworkHeight / player.defaultArtwork.bounds.size.y;
        Require(Mathf.Abs(art.transform.localScale.y - scale) < .001f && Mathf.Abs(art.transform.localPosition.y - (offset.y - size.y * .5f)) < .001f, "Crouched pose was stretched or foot pivot moved.");
        if (seen.Add(name)) Capture(name);
    }

    static void Capture(string name)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var go = new GameObject("Action QA camera");
        var camera = go.AddComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = 3;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.28f, .38f, .42f);
        camera.transform.position = art.bounds.center + Vector3.back * 10;
        var rt = new RenderTexture(512, 512, 24); var previous = RenderTexture.active;
        var texture = new Texture2D(512, 512, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
            texture.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); texture.Apply();
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous; camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(texture); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
        }
    }

    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false); Time.captureDeltaTime = 0;
        File.WriteAllText(Path.Combine(Output, "validation.txt"), message);
        if (success) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(success ? 0 : 1);
    }
}
