using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class JourneyStageAnimationValidation
{
    const string Key = "JourneyStageAnimationValidation";
    static readonly string[] Roles = { "婴儿", "童年", "青年", "中年", "老年" };
    static readonly int[] Stages = { 0, 1, 3, 4, 5 };
    static readonly float[] Heights = { 1.50f, 2.40f, 3.60f, 3.53f, 3.15f };
    static readonly int[] MoveCounts = { 18, 9, 13, 15, 11 };
    static readonly int[] MoveFps = { 18, 12, 16, 12, 10 };
    static readonly bool[] Jump = { false, true, true, true, false };
    static readonly bool[] Slide = { false, true, true, false, false };
    static readonly HashSet<string> Seen = new HashSet<string>();
    static int role, step;
    static double started, pausedAt;
    static float began, initialX;
    static Vector2 standingSize;
    static Vector3 frozenPosition;
    static Sprite frozenSprite;
    static bool airborne;
    static string error;
    static PlayerController player;
    static Animator animator;
    static SpriteRenderer artwork;
    static string Role => Roles[role];
    static string Move => role == 0 ? "爬行" : role == 4 ? "行走" : "跑步";
    static string Base => "Assets/Sprite/" + Role + "动画/";
    static string Output => SessionState.GetString(Key + ".Output", "");

    static JourneyStageAnimationValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (message, stack, type) => {
            if (SessionState.GetBool(Key, false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)) error = message + "\n" + stack;
        };
    }

    [MenuItem("浮生六阶/角色/验证五阶段专属动画")]
    public static void CheckAssets()
    {
        var boy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        Require(boy != null && Mathf.Abs(boy.GetComponent<PlayerController>().routeArtworkHeight - 3.15f) < .001f, "Boy height must be 3.15.");
        Require(Mathf.Abs(boy.GetComponentInChildren<SpriteRenderer>(true).transform.localScale.y - 3.15f / 2.64f) < .001f, "Wrong boy prefab visual scale.");
        EditorSceneManager.OpenScene("Assets/Scenes/Start 3.unity");
        var sceneBoy = UnityEngine.Object.FindObjectOfType<PlayerController>(true);
        Require(sceneBoy != null && Mathf.Abs(sceneBoy.routeArtworkHeight - 3.15f) < .001f, "Boy scene overrides the approved height.");
        for (int r = 0; r < Roles.Length; r++)
        {
            string name = Roles[r], path = "Assets/Sprite/" + name + "动画/";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path + "预制体/" + name + "角色.prefab");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path + "动画控制器/" + name + "动作.controller");
            Require(prefab != null && controller != null, "Missing prefab/controller: " + name);
            var p = prefab.GetComponent<PlayerController>();
            Require(p != null && p.defaultArtworkAnimator == controller && p.defaultArtwork != null && Mathf.Abs(p.artworkReferenceHeight - 2.64f) < .001f, "Wrong dedicated rig binding: " + name);
            Require(Mathf.Abs(p.routeArtworkHeight - Heights[r]) < .001f, "Wrong approved display height: " + name);
            Require(Mathf.Abs(prefab.GetComponentInChildren<SpriteRenderer>(true).transform.localScale.y - Heights[r] / 2.64f) < .001f, "Wrong prefab visual scale: " + name);
            Require(prefab.GetComponentsInChildren<Animator>(true).Length == 1 && prefab.GetComponentsInChildren<Animator>(true)[0].runtimeAnimatorController == controller, "Wrong source Animator: " + name);
            Require(prefab.GetComponent<Rigidbody2D>() != null && prefab.GetComponent<CapsuleCollider2D>() != null, "Missing player physics: " + name);
            var states = controller.layers[0].stateMachine.states;
            Require(Array.Exists(states, s => s.state.name == "JumpStart") == Jump[r], "Jump availability mismatch: " + name);
            Require(Array.Exists(states, s => s.state.name == "Slide") == Slide[r], "Slide availability mismatch: " + name);
            int expectedClips = 4 + (Jump[r] ? 5 : 0) + (Slide[r] ? 1 : 0);
            Require(controller.animationClips.Length == expectedClips, "Wrong clip count: " + name);
            var frames = new HashSet<Sprite>();
            foreach (var clip in controller.animationClips)
            {
                Require(AssetDatabase.GetAssetPath(clip).StartsWith(path + "动画片段/", StringComparison.Ordinal), "Foreign clip in stage controller: " + name);
                var curve = AnimationUtility.GetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
                Require(curve != null && curve.Length > 0, "Empty sprite clip.");
                foreach (var key in curve)
                {
                    var sprite = key.value as Sprite;
                    Require(sprite != null && AssetDatabase.GetAssetPath(sprite).StartsWith(path, StringComparison.Ordinal), "Foreign or unresolved sprite: " + name);
                    Require(sprite.rect.size == new Vector2(512, 512) && sprite.pivot == new Vector2(256, 32) && Mathf.Abs(sprite.pixelsPerUnit - 150) < .001f, "Inconsistent dimensions/foot pivot.");
                    frames.Add(sprite);
                }
            }
            Require(frames.Count == 1 + MoveCounts[r] + 24 + (Jump[r] ? 8 : 0) + (Slide[r] ? 12 : 0), "Missing animation frames: " + name);
            string scene = Stages[r] == 0 ? "Start" : "Start " + (Stages[r] + 1);
            EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
            var scenePlayers = UnityEngine.Object.FindObjectsOfType<PlayerController>(true);
            Require(scenePlayers.Length == 1, "Scene must have exactly one player: " + scene);
            var source = PrefabUtility.GetCorrespondingObjectFromSource(scenePlayers[0].gameObject);
            Require(AssetDatabase.GetAssetPath(source) == path + "预制体/" + name + "角色.prefab", "Scene does not use its dedicated prefab: " + scene);
            Require(scenePlayers[0].defaultArtwork == p.defaultArtwork && scenePlayers[0].defaultArtworkAnimator == controller, "Scene override hides dedicated appearance: " + scene);
            Require(Mathf.Abs(scenePlayers[0].routeArtworkHeight - Heights[r]) < .001f, "Scene overrides approved display height: " + name);
        }
        Debug.Log("STAGE ANIMATION ASSETS PASSED: five scene-prefab bindings, 239 sprites, 37 clips, available actions, fixed scale and foot pivots.");
    }

    public static void Run()
    {
        Require(Application.isBatchMode, "Use an isolated Unity batch project.");
        var args = Environment.GetCommandLineArgs(); int output = Array.IndexOf(args, "-characterClarityOutput");
        Require(output >= 0 && output + 1 < args.Length, "Missing output directory.");
        SessionState.SetString(Key + ".Output", args[output + 1]); Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output, "cases.txt"), "");
        CheckAssets(); SessionState.SetBool(Key, true);
        EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity"); EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false)) return;
        try
        {
            if (started == 0) started = EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup - started < 240, "Stage animation timeout: " + Role + " step " + step);
            if (error != null) throw new Exception(error);
            if (!Application.isPlaying) return;
            var journey = LifeJourneySession.Instance; if (journey == null) return;
            if (step == 0)
            {
                if (journey.State != JourneyState.Menu && journey.State != JourneyState.Playing) return;
                Require(journey.DebugEnterStage(Stages[role]), "Cannot enter " + Role); step = 1; return;
            }
            player = PlayerController.Instance;
            if (player == null || player.Profile == null || journey.StageIndex != Stages[role]) return;
            animator = player.GetComponentInChildren<Animator>();
            artwork = player.transform.Find("Lane Visual/Character Artwork").GetComponent<SpriteRenderer>();
            var capsule = player.GetComponent<CapsuleCollider2D>(); var body = player.GetComponent<Rigidbody2D>();
            if (step == 1)
            {
                if (journey.State != JourneyState.Introduction || journey.Course == null) return;
                Require(artwork.sprite == player.defaultArtwork && artwork.sprite.name == Role + "_待机", "Wrong stage introduction appearance.");
                Require(animator.HasState(0, Animator.StringToHash("Base Layer.JumpStart")) == Jump[role], "Unexpected runtime jump state.");
                Require(animator.HasState(0, Animator.StringToHash("Base Layer.Slide")) == Slide[role], "Unexpected runtime slide state.");
                standingSize = capsule.size;
                // Keep real scene/prefab/physics/inputs, and isolate pose checks from authored gaps and enemies.
                foreach (var box in journey.Course.GetComponentsInChildren<Collider2D>()) box.enabled = false;
                var floor = new GameObject("Animation QA shared floor", typeof(BoxCollider2D)); floor.layer = 9;
                floor.GetComponent<BoxCollider2D>().size = new Vector2(100, 1);
                floor.transform.position = new Vector3(body.position.x, journey.Course.GroundTop - .5f, 0);
                body.position = new Vector2(body.position.x, journey.Course.GroundTop - capsule.offset.y + capsule.size.y * .5f + .005f);
                body.velocity = Vector2.zero; Physics2D.SyncTransforms();
                journey.Events.enabled = false; journey.BeginStage(); player.DebugInvulnerable = true; player.SetTouchStop(true);
                Time.captureDeltaTime = 1f / 120; began = Time.time; step = 2; return;
            }
            Record();
            if (step == 2)
            {
                if (!player.IsGrounded || Time.time - began < .3f) return;
                CheckLayout(); Capture("待机"); player.SetTouchStop(false); initialX = body.position.x; began = Time.time; step = 3;
            }
            else if (step == 3)
            {
                if (Time.time - began < (float)MoveCounts[role] / MoveFps[role] + .2f) return;
                Require(body.position.x > initialX + .1f && animator.GetCurrentAnimatorStateInfo(0).IsName("Run"), "Locomotion/crawling did not run: " + Role);
                Require(Count(Move) == MoveCounts[role], "Missing move frames: " + Role + " observed " + Count(Move));
                CheckLayout(); Capture(Move); player.SetTouchStop(true); began = Time.time; step = 4;
            }
            else if (step == 4)
            {
                if (Time.time - began < .15f) return;
                Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "Stop did not return to idle.");
                player.SetLane(1); Require(player.LaneIndex == 0 && player.IsChangingLane, "Lane change has no anticipation."); began = Time.time; step = 5;
            }
            else if (step == 5)
            {
                if (Time.time - began < .22f) { Require(player.LaneIndex == 0, "Lane committed early."); return; }
                if (role == 0)
                {
                    frozenSprite = artwork.sprite; frozenPosition = artwork.transform.parent.localPosition;
                    journey.TogglePause(); pausedAt = EditorApplication.timeSinceStartup; step = 6; return;
                }
                step = 7;
            }
            else if (step == 6)
            {
                if (EditorApplication.timeSinceStartup - pausedAt < .2) return;
                Require(artwork.sprite == frozenSprite && artwork.transform.parent.localPosition == frozenPosition, "Pause advanced a stage action.");
                journey.TogglePause(); step = 7;
            }
            else if (step == 7)
            {
                if (!journey.IsPlaying) return; player.SetTouchStop(true);
                if (player.IsChangingLane) return;
                Require(player.LaneIndex == 1 && Count("切远道") == 12, "Far lane action incomplete: " + Role);
                CheckLayout(); player.SetLane(0); began = Time.time; step = 8;
            }
            else if (step == 8)
            {
                if (player.IsChangingLane) return;
                Require(player.LaneIndex == 0 && Count("切近道") == 12, "Near lane action incomplete: " + Role);
                if (Jump[role]) { player.RequestJump(); airborne = false; began = Time.time; step = 9; }
                else { began = Time.time; step = 10; }
            }
            else if (step == 9)
            {
                if (!player.IsGrounded && body.velocity.y > 0) airborne = true;
                if (!airborne || !player.IsGrounded || animator.GetInteger("JumpPhase") != 0 || Time.time - began < .3f) return;
                Require(Count("跳跃") == 8, "Jump did not render all eight poses: " + Role + " observed " + Count("跳跃"));
                Require(capsule.size == standingSize, "Jump changed the standing capsule."); began = Time.time; step = 10;
            }
            else if (step == 10)
            {
                if (Time.time - began < .1f) return;
                if (Slide[role]) { player.SetTouchSlide(true); player.SetTouchSlide(false); began = Time.time; step = 11; }
                else step = 12;
            }
            else if (step == 11)
            {
                float elapsed = Time.time - began;
                if (elapsed > .2f && elapsed < .4f) Require(player.IsSliding && capsule.size.y == standingSize.y * .5f, "Slide has no low capsule.");
                if (elapsed < player.slideDuration + .1f) return;
                Require(!player.IsSliding && !player.IsSlideActionActive && capsule.size == standingSize && Count("滑铲") == 12, "Slide did not complete/recover."); step = 12;
            }
            else if (step == 12)
            {
                var other = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyArt/RouteCharacterPreview.png");
                player.SetRouteAppearance(other, null, null); Require(!animator.enabled && artwork.sprite == other, "Route appearance was overwritten.");
                player.SetRouteAppearance(null, null, null); Require(animator.enabled && artwork.sprite == player.defaultArtwork, "Cannot restore dedicated appearance.");
                File.AppendAllText(Path.Combine(Output, "cases.txt"), Role + ": PASS movement=" + MoveCounts[role] + ", lanes=24, jump=" + Jump[role] + ", slide=" + Slide[role] + ", layout/route isolation\n");
                journey.RestartCurrentStage(); step = 13;
            }
            else if (step == 13)
            {
                if (!journey.IsPlaying) return;
                Require(player.defaultArtwork.name == Role + "_待机" && !player.IsChangingLane && !player.IsSlideActionActive && player.LaneIndex == 0, "Restart retained wrong appearance/action.");
                if (++role >= Roles.Length)
                {
                    Finish(true, "STAGE ANIMATIONS VALIDATION PASSED: five dedicated scene-prefab rigs; 239 sprites/37 clips; all move and lane frames; crawling; 24 jump poses; 24 slide poses; fixed proportions and foot anchors; pause; unsupported states absent; route isolation and restart."); return;
                }
                step = 0;
            }
        }
        catch (Exception ex) { Finish(false, ex.ToString()); }
    }

    static int Count(string action)
    {
        int count = 0; foreach (var name in Seen) if (name.StartsWith(Role + "_" + action + "_", StringComparison.Ordinal)) count++; return count;
    }
    static void CheckLayout()
    {
        Require(Mathf.Abs(artwork.transform.localScale.y - player.routeArtworkHeight / 2.64f) < .001f, "Pose was stretched instead of using reference scale.");
        var capsule = player.GetComponent<CapsuleCollider2D>();
        float foot = player.transform.TransformPoint(capsule.offset - Vector2.up * capsule.size.y * .5f).y + player.LaneOffsetY;
        float pivot = artwork.transform.TransformPoint(Vector3.zero).y;
        Require(Mathf.Abs(foot - pivot) < .025f, "Foot anchor drifted: " + Role + " foot=" + foot + " pivot=" + pivot);
    }
    static void Record()
    {
        var sprite = artwork.sprite; if (sprite == null) return;
        Require(!sprite.name.StartsWith("Boy", StringComparison.Ordinal), "A stage displayed boy artwork.");
        if (!sprite.name.StartsWith(Role + "_", StringComparison.Ordinal)) return;
        Require(Mathf.Abs(artwork.transform.localScale.y - player.routeArtworkHeight / 2.64f) < .001f, "Frame scale changed during animation.");
        if (!Seen.Add(sprite.name)) return;
        if (sprite.name.EndsWith("_06", StringComparison.Ordinal) || sprite.name == Role + "_跳跃_04") Capture(sprite.name);
    }
    static void Capture(string name)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var go = new GameObject("Stage animation QA camera"); var camera = go.AddComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = 3; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.28f, .38f, .42f);
        camera.transform.position = artwork.bounds.center + Vector3.back * 10;
        var rt = new RenderTexture(512, 512, 24); var previous = RenderTexture.active; var texture = new Texture2D(512, 512, TextureFormat.RGB24, false);
        try { camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt; texture.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); texture.Apply(); File.WriteAllBytes(Path.Combine(Output, Role + "-" + name + ".png"), texture.EncodeToPNG()); }
        finally { RenderTexture.active = previous; camera.targetTexture = null; UnityEngine.Object.DestroyImmediate(texture); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go); }
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false); Time.captureDeltaTime = 0; File.WriteAllText(Path.Combine(Output, "validation.txt"), message);
        if (success) Debug.Log(message); else Debug.LogError(message); EditorApplication.Exit(success ? 0 : 1);
    }
}
