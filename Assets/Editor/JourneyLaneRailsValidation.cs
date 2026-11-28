using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Run in the isolated QA project with graphics and -executeMethod JourneyLaneRailsValidation.Run.
[InitializeOnLoad]
public static class JourneyLaneRailsValidation
{
    const string Key = "JourneyLaneRailsValidation.Active";
    static int step;
    static double started, changed;
    static PlayerController player;
    static JourneyLaneRails rails;
    static Vector3 near, far, physicalRoot;
    static Vector2 colliderSize, colliderOffset;
    static float jumpStarted;
    static string error;
    static JourneyLaneHazard testHazard;
    static Vector3 obstacleArtPosition;
    static JourneyDemonAttack testAttack;
    static JourneyProjectile testProjectile;
    static string Folder => SessionState.GetString(Key + ".Output", "");

    static JourneyLaneRailsValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (message, stack, type) =>
        {
            if (SessionState.GetBool(Key, false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                error = message + "\n" + stack;
        };
    }

    public static void Run()
    {
        Require(Application.isBatchMode, "Use an isolated batch project.");
        var arguments = Environment.GetCommandLineArgs();
        int outputIndex = Array.IndexOf(arguments, "-characterClarityOutput");
        Require(outputIndex >= 0 && outputIndex + 1 < arguments.Length && Path.IsPathRooted(arguments[outputIndex + 1]),
            "Specify an absolute -characterClarityOutput folder.");
        SessionState.SetString(Key + ".Output", arguments[outputIndex + 1]);
        foreach (var name in new[] { "Start", "Start 2", "Start 3", "Start 4", "Start 5", "Start 6" })
        {
            EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
            var configured = UnityEngine.Object.FindObjectOfType<JourneyLaneRails>();
            Require(configured != null && configured.IsConfigured && configured.nearRay.parent == configured.transform
                && configured.farRay.parent == configured.transform, "Missing authored lane rays: " + name);
        }
        Directory.CreateDirectory(Folder);
        SessionState.SetBool(Key, true);
        EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying) return;
        try
        {
            if (started == 0) started = EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup - started < 90, "Lane-ray validation timed out at step " + step);
            if (error != null) throw new Exception(error);
            var session = LifeJourneySession.Instance;
            if (session == null) return;
            if (step == 0)
            {
                if (session.State != JourneyState.Menu) return;
                Require(session.DebugEnterStage(2), "Cannot enter boy stage.");
                step = 1;
            }
            else if (step == 1)
            {
                player = PlayerController.Instance;
                if (session.State != JourneyState.Introduction || player == null || player.Profile == null || session.Course == null) return;
                rails = player.LaneRays;
                Require(rails != null, "Player did not bind the scene lane rays.");
                near = rails.nearRay.position;
                far = rails.farRay.position;
                session.Events.enabled = false;
                // Use the verified spawn floor; authored mid-course chunks can legitimately contain gaps.
                session.BeginStage();
                player.DebugInvulnerable = true;
                player.SetTouchStop(true);
                changed = EditorApplication.timeSinceStartup;
                step = 2;
            }
            else if (step == 2)
            {
                if (!player.IsGrounded || EditorApplication.timeSinceStartup - changed < 0.5) return;
                Time.timeScale = 0;
                physicalRoot = player.transform.position;
                var capsule = player.GetComponent<CapsuleCollider2D>();
                colliderSize = capsule.size;
                colliderOffset = capsule.offset;
                CheckFeet(0);
                Capture("01-original");
                var obstacle = new GameObject("Ray alignment test obstacle", typeof(BoxCollider2D), typeof(SpriteRenderer));
                obstacle.transform.position = physicalRoot;
                obstacle.GetComponent<BoxCollider2D>().size = new Vector2(0.3f, 0.5f);
                testHazard = obstacle.AddComponent<JourneyLaneHazard>();
                testHazard.Configure(0, player.LaneSpacing, false);
                obstacleArtPosition = obstacle.transform.position;
                var definition = session.Settings.demonSettings.Find(session.Profile.demon);
                testAttack = new GameObject("Ray alignment test attack").AddComponent<JourneyDemonAttack>();
                testAttack.Initialize(session, definition, new JourneyDemonStrike { lane = 1, x = physicalRoot.x + 5, width = 1, height = 1 }, 100, 10);
                testProjectile = new GameObject("Ray alignment test projectile").AddComponent<JourneyProjectile>();
                testProjectile.transform.position = physicalRoot + Vector3.right * 7;
                testProjectile.Initialize(session, testAttack, definition.projectileSprite, 1, 1, 0.5f);
                rails.nearRay.position += Vector3.up * 0.65f;
                rails.farRay.position -= Vector3.up * 0.35f;
                changed = EditorApplication.timeSinceStartup;
                step = 3;
            }
            else if (step == 3)
            {
                if (EditorApplication.timeSinceStartup - changed < 0.6) return;
                CheckFeet(0); CheckPhysics(); CheckVisuals();
                Require(Mathf.Abs(rails.farRay.position.y - far.y + 0.35f) < 0.001f, "Near and far rays are coupled.");
                Capture("02-near-raised");
                Time.timeScale = 1;
                player.SetLane(1);
                Require(player.TargetLane == 1 && player.LaneIndex == 0, "Missing far-lane anticipation.");
                changed = EditorApplication.timeSinceStartup;
                step = 4;
            }
            else if (step == 4)
            {
                if (player.IsChangingLane || EditorApplication.timeSinceStartup - changed < 0.7) return;
                Time.timeScale = 0;
                CheckFeet(1); CheckPhysics(); CheckVisuals();
                Capture("03-far-lowered");
                rails.nearRay.position -= Vector3.up * 0.2f;
                changed = EditorApplication.timeSinceStartup;
                step = 5;
            }
            else if (step == 5)
            {
                if (EditorApplication.timeSinceStartup - changed < 0.4) return;
                CheckFeet(1); CheckPhysics(); CheckVisuals();
                Time.timeScale = 1;
                player.RequestJump();
                jumpStarted = Time.time;
                step = 6;
            }
            else if (step == 6)
            {
                if (Time.time - jumpStarted < 0.18f) return;
                Require(player.transform.position.y > physicalRoot.y + 0.2f, "Jump physics no longer lift the character.");
                Require(Artwork().bounds.min.y > rails.Height(1) + 0.2f, "Visual feet are pinned to a ray during a jump.");
                Require((rails.farRay.position - (far - Vector3.up * 0.35f)).sqrMagnitude < 0.000001f, "Scene ray moved with the jumping player.");
                Capture("04-jump-above-ray");
                step = 7;
            }
            else if (step == 7)
            {
                if (!player.IsGrounded || Time.time - jumpStarted < 0.7f) return;
                if (player.GetComponentInChildren<Animator>().GetInteger("JumpPhase") != 0) return;
                Time.timeScale = 0;
                physicalRoot = player.transform.position;
                CheckFeet(1); CheckPhysics(); CheckVisuals();
                rails.nearRay.position = near;
                rails.farRay.position = far;
                Time.timeScale = 1;
                player.SetLane(0);
                changed = EditorApplication.timeSinceStartup;
                step = 8;
            }
            else if (step == 8)
            {
                if (player.IsChangingLane || EditorApplication.timeSinceStartup - changed < 0.7) return;
                Time.timeScale = 0;
                CheckFeet(0); CheckPhysics(); CheckVisuals();
                player.DebugInvulnerable = false;
                var capsule = player.GetComponent<CapsuleCollider2D>();
                testHazard.Configure(1, player.LaneSpacing, false);
                testHazard.Touch(capsule);
                Require(session.IsPlaying, "An obstacle on the other lane damaged the player.");
                testHazard.Configure(0, player.LaneSpacing, false);
                Physics2D.SyncTransforms();
                testHazard.Touch(capsule);
                Require(session.State == JourneyState.Dying, "Same-lane overlap no longer damages the player.");
                Finish(true, "LANE RAYS VALIDATION PASSED: six authored scenes; independent near/far movement; feet alignment; unchanged colliders; fixed authored obstacle artwork, shadow warning and projectile alignment; lane switching; real jump and landing; lane-specific damage.");
            }
        }
        catch (Exception exception) { Finish(false, exception.ToString()); }
    }

    static SpriteRenderer Artwork() => player.transform.Find("Lane Visual/Character Artwork").GetComponent<SpriteRenderer>();
    static void CheckFeet(int lane)
    {
        var capsule = player.GetComponent<CapsuleCollider2D>();
        float foot = player.transform.TransformPoint(capsule.offset + Vector2.down * capsule.size.y * 0.5f).y;
        float expected = foot + player.GetLaneVisualOffset(lane);
        Require(Mathf.Abs(Artwork().bounds.min.y - expected) < 0.012f, "Feet do not track lane " + lane + ": actual=" + Artwork().bounds.min.y + " expected=" + expected);
    }
    static void CheckPhysics()
    {
        var capsule = player.GetComponent<CapsuleCollider2D>();
        Require((player.transform.position - physicalRoot).sqrMagnitude < 0.00001f && (capsule.size - colliderSize).sqrMagnitude < 0.000001f
            && (capsule.offset - colliderOffset).sqrMagnitude < 0.000001f, "Moving the ray altered physics.");
    }
    static void CheckVisuals()
    {
        var source = testHazard.GetComponent<SpriteRenderer>();
        Require(source.enabled && (source.transform.position - obstacleArtPosition).sqrMagnitude < 0.000001f
            && testHazard.transform.Find("Lane hazard art") == null, "Ordinary obstacle artwork moved with the ray.");
        var marker = testAttack.transform.Find("Warning footprint - lane 1");
        Require(Mathf.Abs(marker.localPosition.y - player.GetLaneVisualOffset(1) - 0.08f) < 0.001f, "Boss warning did not follow the moved ray.");
        var water = testProjectile.transform.Find("Water art");
        Require(Mathf.Abs(water.localPosition.y - player.GetLaneVisualOffset(1)) < 0.001f, "Projectile did not follow the moved ray.");
    }
    static void Capture(string name)
    {
        var camera = Camera.main;
        var oldTarget = camera.targetTexture;
        var oldActive = RenderTexture.active;
        var target = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
            target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image);
        }
    }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false);
        File.WriteAllText(Path.Combine(Folder, "validation.txt"), message);
        if (success) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(success ? 0 : 1);
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
