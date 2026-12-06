using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Uses the actual authored Chunk01 and Unity trigger callbacks in an isolated project.
[InitializeOnLoad]
public static class JourneyObstacleLaneValidation
{
    const string Key = "JourneyObstacleLaneValidation";
    const string PrefabPath = "Assets/Prefabs/StageMaps/Childhood/Chunk01.prefab";
    static readonly string[] Names = {
        "TopDownHouse_DoorsAndWindows_1 (1)", "TopDownHouse_FloorsAndWalls_0 (3)",
        "TopDownHouse_DoorsAndWindows_1", "TopDownHouse_FloorsAndWalls_0 (1)",
        "TopDownHouse_FloorsAndWalls_0"
    };
    static int step, test;
    static double started, changed;
    static string error;
    static PlayerController player;
    static JourneyLaneHazard obstacle;
    static Rigidbody2D body;
    static Vector3 position;
    static bool shouldDie;
    static readonly List<Collider2D> mutedTerrain = new List<Collider2D>();
    static string Output => SessionState.GetString(Key + ".Output", "");

    static JourneyObstacleLaneValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (message, stack, type) => {
            if (SessionState.GetBool(Key, false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                error = message + "\n" + stack;
        };
    }

    public static void Run()
    {
        Require(Application.isBatchMode, "Use an isolated batch project.");
        var args = Environment.GetCommandLineArgs();
        int output = Array.IndexOf(args, "-characterClarityOutput");
        Require(output >= 0 && output + 1 < args.Length && Path.IsPathRooted(args[output + 1]), "Missing absolute output folder.");
        SessionState.SetString(Key + ".Output", args[output + 1]);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output, "cases.txt"), "");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Require(prefab != null && prefab.GetComponentsInChildren<JourneyLaneHazard>(true).Length == 6, "Chunk01 must expose six obstacle lane selectors.");
        foreach (string name in Names)
        {
            var item = prefab.transform.Find(name);
            Require(item != null && item.gameObject.layer == 8 && item.CompareTag("Obstacle"), "Wrong authored obstacle layer/tag: " + name);
            Require(item.GetComponent<JourneyLaneHazard>().laneSelection == JourneyObstacleLane.Near, "Near lane default missing: " + name);
            Require(!item.GetComponent<JourneyLaneHazard>().killOnTouch && !item.GetComponent<Collider2D>().isTrigger,
                "Chunk01 steps should default to non-lethal solid platforms: " + name);
        }
        var floor = prefab.transform.Find("Square");
        Require(floor.gameObject.layer == 9 && !floor.GetComponent<Collider2D>().isTrigger && floor.GetComponent<JourneyLaneHazard>() == null,
            "Shared supporting floor was converted into a hazard.");
        Require(prefab.transform.Find("Dead").GetComponent<JourneyLaneHazard>().laneSelection == JourneyObstacleLane.Both,
            "Existing shared death region must remain dangerous on both lanes.");
        Require(prefab.transform.Find("Dead").GetComponent<JourneyLaneHazard>().killOnTouch, "Death region must remain lethal.");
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
            Require(EditorApplication.timeSinceStartup - started < 90, "Obstacle lane validation timed out at " + step + "/" + test);
            if (error != null) throw new Exception(error);
            var session = LifeJourneySession.Instance;
            if (session == null) return;
            if (step == 0)
            {
                if (session.State != JourneyState.Menu) return;
                Require(session.DebugEnterStage(1), "Cannot enter childhood.");
                step = 1;
            }
            else if (step == 1)
            {
                player = PlayerController.Instance;
                if (session.State != JourneyState.Introduction || player == null || player.Profile == null || session.Course == null) return;
                session.Events.enabled = false;
                session.BeginStage();
                player.SetTouchStop(true);
                player.DebugInvulnerable = false;
                body = player.GetComponent<Rigidbody2D>();
                body.gravityScale = 0;
                body.velocity = Vector2.zero;
                Physics2D.simulationMode = SimulationMode2D.Script;
                Prepare(session);
            }
            else if (step == 2)
            {
                // Allow lane switching cooldown and LateUpdate visual positioning to settle.
                if (EditorApplication.timeSinceStartup - changed < 0.25) return;
                int lane = test < 5 || test == 7 || test == 9 || test == 12 || test == 13 || test == 15 ? 1 : 0;
                player.SetLane(lane);
                if (player.IsChangingLane) return;
                Require(player.LaneIndex == lane, "Lane switch rejected for case " + test);
                var box = obstacle.GetComponent<Collider2D>();
                body.position = box.bounds.center;
                if (test == 10) body.position += Vector2.up * (box.bounds.extents.y + 2);
                bool standing = test == 11 || test >= 13;
                if (standing)
                {
                    var capsule = player.GetComponent<CapsuleCollider2D>();
                    body.position = new Vector2(box.bounds.center.x, box.bounds.max.y + capsule.size.y * 0.5f - capsule.offset.y + 0.005f);
                }
                body.velocity = Vector2.zero;
                Physics2D.SyncTransforms();
                position = body.position;
                Require(box.isTrigger == obstacle.killOnTouch && box.gameObject.layer != 9, "Death toggle did not update collider mode.");
                Require(Physics2D.GetIgnoreCollision(box, player.GetComponent<CapsuleCollider2D>()) == (!obstacle.killOnTouch && !obstacle.AffectsLane(lane)),
                    "Solid collision did not follow lane selection immediately.");
                Require(obstacle.transform.Find("Lane hazard art") == null
                    && obstacle.transform.Find("Lane hazard art (far)") == null,
                    "Lane filtering created offset or duplicate artwork.");
                var authored = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).transform.Find(obstacle.name);
                Require(authored != null && (obstacle.transform.localPosition - authored.localPosition).sqrMagnitude < 0.000001f,
                    "Obstacle moved from its authored position after configuring lanes and moving rays.");
                var artwork = obstacle.GetComponent<SpriteRenderer>();
                if (artwork != null) Require(artwork.enabled == authored.GetComponent<SpriteRenderer>().enabled,
                    "Original authored artwork was hidden.");
                Physics2D.Simulate(0.02f);
                if (standing)
                {
                    Require(session.IsPlaying, "Safe platform contact killed the player.");
                    changed = EditorApplication.timeSinceStartup;
                    step = 3;
                    return;
                }
                if (shouldDie) Require(session.State == JourneyState.Dying, "Actual same-lane trigger failed to damage, case " + test);
                else
                {
                    Require(session.IsPlaying, "Other lane or jump was damaged, case " + test);
                    Require((body.position - (Vector2)position).sqrMagnitude < 0.00001f, "Other lane physically blocked the player.");
                }
                File.AppendAllText(Path.Combine(Output, "cases.txt"), "PASS " + test + ": " + obstacle.name + ", selection=" + obstacle.laneSelection + ", player=" + lane + ", damage=" + shouldDie + "\n");
                Next(session);
            }
            else if (step == 3)
            {
                if (EditorApplication.timeSinceStartup - changed < 0.06) return;
                Require(player.IsGrounded && obstacle.CanSupport(player.LaneIndex), "Non-lethal platform did not count as ground.");
                body.velocity = Vector2.down;
                Physics2D.Simulate(0.1f);
                Require(Mathf.Abs(body.position.y - position.y) < 0.03f && session.IsPlaying, "Safe platform did not physically support the player.");
                player.RequestJump();
                changed = EditorApplication.timeSinceStartup;
                step = 4;
            }
            else if (step == 4)
            {
                if (EditorApplication.timeSinceStartup - changed < 0.05) return;
                Require(body.velocity.y > 1, "Cannot jump from a non-lethal lane platform.");
                Physics2D.Simulate(0.1f);
                Require(body.position.y > position.y + 0.1f && session.IsPlaying, "Jump did not lift from safe platform.");
                File.AppendAllText(Path.Combine(Output, "cases.txt"), "PASS " + test + ": solid " + obstacle.laneSelection + ", standing + support + jump, death toggle off\n");
                Next(session);
            }
        }
        catch (Exception exception) { Finish(false, exception.ToString()); }
    }

    static void Prepare(LifeJourneySession session)
    {
        if (obstacle != null)
        {
            obstacle.laneSelection = obstacle.name == "Dead" ? JourneyObstacleLane.Both : JourneyObstacleLane.Near;
            obstacle.killOnTouch = obstacle.name == "Dead";
        }
        foreach (var hazard in session.Course.GetComponentsInChildren<JourneyLaneHazard>(true)) hazard.enabled = true;
        foreach (var box in mutedTerrain) if (box != null) box.enabled = true;
        mutedTerrain.Clear();
        // Recycle the authored chunk, then regenerate it through the real course loader.
        body.position = new Vector2(-7.5f, 5);
        body.velocity = Vector2.zero;
        Require(session.Course.SeekProgress(0.85f) && session.Course.SeekProgress(0), "Cannot recycle and reload Chunk01.");
        Transform chunk = null;
        foreach (var t in session.Course.GetComponentsInChildren<Transform>())
            if (t.name == "Chunk01(Clone)") { chunk = t; break; }
        Require(chunk != null, "No actual Chunk01 instance.");
        foreach (var hazard in chunk.GetComponentsInChildren<JourneyLaneHazard>())
        {
            var expected = hazard.name == "Dead" ? JourneyObstacleLane.Both : JourneyObstacleLane.Near;
            Require(hazard.laneSelection == expected && hazard.LaneIndex == JourneyLaneHazard.ResolveSelection(expected, 1),
                "Course loader overrode manual selection: " + hazard.name);
            Require(hazard.killOnTouch == (hazard.name == "Dead"), "Course loader overrode the death toggle.");
        }
        obstacle = chunk.Find(test < 5 ? Names[test] : test == 8 || test == 9 ? "Dead" : test >= 11 ? Names[1] : Names[0]).GetComponent<JourneyLaneHazard>();
        foreach (var hazard in session.Course.GetComponentsInChildren<JourneyLaneHazard>())
            if (hazard != obstacle)
            {
                hazard.enabled = false;
                foreach (var box in hazard.GetComponentsInChildren<Collider2D>())
                    if (box.enabled) { mutedTerrain.Add(box); box.enabled = false; }
            }
        // Other chunk boundaries are irrelevant to this one actual obstacle probe.
        foreach (var box in session.Course.GetComponentsInChildren<Collider2D>())
            if (box.enabled && box.GetComponentInParent<JourneyLaneHazard>() == null) { mutedTerrain.Add(box); box.enabled = false; }
        obstacle.laneSelection = test == 5 || test == 7 || test == 13 ? JourneyObstacleLane.Far : test == 8 || test == 9 || test >= 14 ? JourneyObstacleLane.Both : JourneyObstacleLane.Near;
        obstacle.killOnTouch = test <= 10;
        if (test == 13) obstacle.gameObject.layer = 0; // Newly added Default-layer platforms must also support jumping.
        int wanted = JourneyLaneHazard.ResolveSelection(obstacle.laneSelection, 0);
        obstacle.Configure(wanted == 0 ? 1 : 0, player.LaneSpacing, false);
        Require(obstacle.LaneIndex == wanted, "Configure overwrote the explicit lane.");
        // Test rays independently from obstacle authoring coordinates.
        player.LaneRays.nearRay.position += Vector3.up * 0.1f;
        player.LaneRays.farRay.position -= Vector3.up * 0.1f;
        shouldDie = test >= 6 && test <= 9;
        body.gravityScale = 0;
        body.velocity = Vector2.zero;
        changed = EditorApplication.timeSinceStartup;
        step = 2;
    }

    static void Next(LifeJourneySession session)
    {
        test++;
        if (test > 15)
        {
            Finish(true, "OBSTACLE LANES VALIDATION PASSED: actual Chunk01; independent lane selection; lethal near/far/both trigger damage; death toggle off preserves solid support and jumping on near/far/both; other-lane solids ignored immediately; manual selection and death toggle survive pooled regeneration; shared floor preserved; authored obstacle art stays fixed with no lane proxies or duplicates.");
            return;
        }
        if (shouldDie)
        {
            Require(session.DebugEnterStage(1), "Cannot restart after test collision.");
            step = 1;
        }
        else Prepare(session);
    }

    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false);
        Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
        File.WriteAllText(Path.Combine(Output, "validation.txt"), message);
        if (success) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(success ? 0 : 1);
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
