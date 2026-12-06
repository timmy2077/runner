using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// RunPlaytest requires an isolated project, -batchmode and -boyJumpOutput <absolute folder>.
[InitializeOnLoad]
public static class BoyJumpValidation
{
    const string Key = "BoyJumpValidation.Active";
    const string OutputKey = "BoyJumpValidation.Output";
    static readonly HashSet<string> seen = new HashSet<string>();
    static int step;
    static double started, pauseAt;
    static float began, startingY, lastVelocity;
    static Vector2 size, offset;
    static Sprite pausedSprite;
    static string error;
    static PlayerController player;
    static Animator animator;
    static SpriteRenderer artwork;

    static BoyJumpValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (message, stack, type) =>
        {
            if (SessionState.GetBool(Key, false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                error = message + "\n" + stack;
        };
    }

    [MenuItem("浮生六阶/角色/验证少年跳跃资源")]
    public static void CheckAssets()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Sprite/角色动画/少年动画/动画控制器/普通形态/Resources/JourneyArt/BoyLocomotion.controller");
        Require(prefab != null && controller != null && prefab.GetComponent<PlayerController>().defaultArtworkAnimator == controller, "Missing player/controller binding.");
        Require(Array.Exists(controller.parameters, p => p.name == "JumpPhase" && p.type == AnimatorControllerParameterType.Int), "Missing JumpPhase parameter.");
        var expected = new[] { "JumpStart", "JumpRise", "JumpApex", "JumpFall", "JumpLand" };
        foreach (string state in expected)
            Require(Array.Exists(controller.layers[0].stateMachine.states, child => child.state.name == state && child.state.motion != null), "Missing jump state: " + state);
        var bound = new HashSet<Sprite>();
        foreach (string clipName in new[] { "跳跃起跳", "跳跃上升", "跳跃最高点", "跳跃下落", "跳跃落地" })
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Sprite/角色动画/少年动画/动画片段/普通形态/" + clipName + ".anim");
            Require(clip != null && !clip.isLooping, "Missing clip or unexpected looping: " + clipName);
            var curve = AnimationUtility.GetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
            Require(curve != null && curve.Length > 0, "Missing sprite curve: " + clipName);
            foreach (var keyframe in curve) { Require(keyframe.value is Sprite, "Unresolved sprite key."); bound.Add((Sprite)keyframe.value); }
        }
        Require(bound.Count == 8, "All eight jump poses must be bound.");
        for (int i = 1; i <= 8; i++)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/角色动画/少年动画/跳跃/普通形态/BoyJump_" + i.ToString("00") + ".png");
            Require(sprite != null && bound.Contains(sprite), "Unbound sprite " + i);
            Require(sprite.rect.size == new Vector2(512, 512) && Mathf.Abs(sprite.pixelsPerUnit - 150) < .001f, "Inconsistent jump sprite scale.");
            Require((sprite.pivot - new Vector2(256, 32)).sqrMagnitude < .001f, "Inconsistent foot pivot.");
        }
        Debug.Log("BOY JUMP ASSETS PASSED: player binding, 5 phase states/clips, 8 sprites, uniform scale and foot pivot.");
    }

    public static void RunPlaytest()
    {
        Require(Application.isBatchMode, "Use an isolated Unity batch project.");
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-boyJumpOutput");
        Require(index >= 0 && index + 1 < args.Length && Path.IsPathRooted(args[index + 1]), "Missing absolute -boyJumpOutput.");
        Directory.CreateDirectory(args[index + 1]);
        SessionState.SetString(OutputKey, args[index + 1]);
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
            Require(EditorApplication.timeSinceStartup - started < 180, "Jump validation timeout at step " + step);
            if (error != null) throw new Exception(error);
            if (!Application.isPlaying) return;
            var journey = LifeJourneySession.Instance;
            if (journey == null) return;
            if (step == 0)
            {
                if (journey.State != JourneyState.Menu) return;
                Require(journey.DebugEnterStage(2), "Cannot enter adolescent stage.");
                step = 1;
                return;
            }
            player = PlayerController.Instance;
            if (player == null || player.Profile == null || journey.StageIndex != 2) return;
            animator = player.GetComponentInChildren<Animator>();
            artwork = player.transform.Find("Lane Visual/Character Artwork").GetComponent<SpriteRenderer>();
            var body = player.GetComponent<Rigidbody2D>();
            if (step == 1)
            {
                if (journey.State != JourneyState.Introduction || journey.Course == null) return;
                var capsule = player.GetComponent<CapsuleCollider2D>(); size = capsule.size; offset = capsule.offset;
                Require(artwork.sprite == player.defaultArtwork, "Introduction must retain original idle artwork.");
                journey.Events.enabled = false;
                journey.BeginStage();
                player.DebugInvulnerable = true;
                player.SetTouchStop(true);
                Time.captureDeltaTime = 1f / 120;
                began = Time.time;
                step = 2;
                return;
            }
            CheckPhysics();
            RecordPose();
            if (step == 2)
            {
                if (!player.IsGrounded || Time.time - began < .3f) return;
                Require(animator.GetInteger("JumpPhase") == 0, "Freshly grounded character stuck in jump.");
                startingY = player.transform.position.y;
                player.RequestJump(); began = Time.time; step = 3;
            }
            else if (step == 3)
            {
                // The request is consumed on the next Update + FixedUpdate, rather
                // than at the editor tick that submits it.
                if (Time.time - began < .16f) return;
                Require(body.velocity.y > 0 && animator.GetInteger("JumpPhase") == 2, "Ascent does not follow velocity: v=" + body.velocity.y + " phase=" + animator.GetInteger("JumpPhase"));
                pausedSprite = artwork.sprite; lastVelocity = body.velocity.y;
                journey.TogglePause(); pauseAt = EditorApplication.timeSinceStartup; step = 4;
            }
            else if (step == 4)
            {
                if (EditorApplication.timeSinceStartup - pauseAt < .25) return;
                Require(artwork.sprite == pausedSprite && Mathf.Abs(body.velocity.y - lastVelocity) < .001f, "Pause advanced jump pose or physics.");
                journey.TogglePause(); step = 5;
            }
            else if (step == 5)
            {
                // TogglePause resumes after the game's normal countdown.
                if (journey.State != JourneyState.Playing) return;
                // Pause intentionally clears held touch input; press Stop again.
                player.SetTouchStop(true);
                if (animator.GetInteger("JumpPhase") != 5) return;
                Require(Mathf.Abs(player.transform.position.y - startingY) < .12f, "Landing changed physical floor height.");
                began = Time.time; step = 6;
            }
            else if (step == 6)
            {
                if (Time.time - began < .3f) return;
                Require(animator.GetInteger("JumpPhase") == 0 && animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "Landing did not recover to idle.");
                Require(seen.Count == 8, "Did not observe all 8 jump frames: " + string.Join(",", seen));
                // A second, ordinary jump will be interrupted with an in-air double jump.
                player.SetDebugAllSkills(true); player.RequestJump(); began = Time.time; step = 7;
            }
            else if (step == 7)
            {
                if (Time.time - began < .15f) return;
                Require(body.velocity.y > 0, "Second jump did not launch.");
                lastVelocity = body.velocity.y;
                player.RequestJump(); began = Time.time; step = 8;
            }
            else if (step == 8)
            {
                if (Time.time - began < .025f) return;
                Require(body.velocity.y > lastVelocity && animator.GetInteger("JumpPhase") == 1, "Double jump did not restart takeoff.");
                player.SetLane(1); step = 9;
            }
            else if (step == 9)
            {
                if (animator.GetInteger("JumpPhase") != 5) return;
                Require(player.LaneIndex == 1, "Lane switch interrupted jump state.");
                // A new jump during landing must not wait for the recovery clip.
                player.RequestJump(); began = Time.time; step = 10;
            }
            else if (step == 10)
            {
                if (Time.time - began < .025f) return;
                Require(body.velocity.y > 0 && animator.GetInteger("JumpPhase") == 1, "Landing cannot be interrupted by a fresh jump.");
                step = 11;
            }
            else if (step == 11)
            {
                if (!player.IsGrounded || animator.GetInteger("JumpPhase") != 0) return;
                player.SetTouchStop(false); began = Time.time; step = 12;
            }
            else if (step == 12)
            {
                if (Time.time - began < .2f) return;
                Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Run"), "Movement did not return to existing run animation.");
                // Other route art must not be overwritten with the boy's jump poses.
                var other = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyArt/RouteCharacterPreview.png");
                player.SetRouteAppearance(other, null, null);
                Require(!animator.enabled && artwork.sprite == other, "Route-specific artwork was overwritten.");
                player.SetRouteAppearance(player.defaultArtwork, null, null);
                Require(animator.enabled, "Cannot restore default locomotion.");
                journey.RestartCurrentStage(); step = 13;
            }
            else if (step == 13)
            {
                if (journey.State != JourneyState.Playing || !player.IsGrounded) return;
                Require(animator.GetInteger("JumpPhase") == 0, "Restart retained airborne state.");
                Finish(true, "BOY JUMP PLAYTEST PASSED: 8 rendered poses, physical ascent/apex/descent/landing, pause/resume, double jump, lane switch, interrupted landing, idle/run, route isolation and stage restart.");
            }
        }
        catch (Exception ex) { Finish(false, ex.ToString()); }
    }

    static void RecordPose()
    {
        Sprite sprite = artwork.sprite;
        if (sprite == null || !sprite.name.StartsWith("BoyJump_", StringComparison.Ordinal)) return;
        // Every frame uses the standing reference scale, including the tucked apex.
        float expectedScale = player.routeArtworkHeight / player.defaultArtwork.bounds.size.y;
        Require(Mathf.Abs(artwork.transform.localScale.y - expectedScale) < .001f, "Pose was stretched to standing height.");
        Require(Mathf.Abs(artwork.transform.localPosition.y - (offset.y - size.y * .5f)) < .001f, "Jump foot pivot moved away from the collider.");
        if (!seen.Add(sprite.name)) return;
        Capture(sprite.name);
    }

    static void CheckPhysics()
    {
        var capsule = player.GetComponent<CapsuleCollider2D>();
        Require(capsule.size == size && capsule.offset == offset, "Jump art changed physical collision geometry.");
    }

    static void Capture(string name)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var cameraObject = new GameObject("Jump QA camera");
        var camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = 3;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.28f, .38f, .42f);
        camera.transform.position = artwork.bounds.center + Vector3.back * 10;
        var rt = new RenderTexture(512, 512, 24);
        var previous = RenderTexture.active;
        var texture = new Texture2D(512, 512, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
            texture.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); texture.Apply();
            File.WriteAllBytes(Path.Combine(SessionState.GetString(OutputKey, ""), name + ".png"), texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous; camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(texture); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }
    }

    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false);
        Time.captureDeltaTime = 0;
        File.WriteAllText(Path.Combine(SessionState.GetString(OutputKey, ""), "validation.txt"), message);
        if (success) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(success ? 0 : 1);
    }
}
