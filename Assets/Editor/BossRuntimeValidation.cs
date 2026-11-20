using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Run only in an isolated batch project, without -quit: -executeMethod BossRuntimeValidation.Run
[InitializeOnLoad]
public static class BossRuntimeValidation
{
    const string Active = "BossRuntimeValidation.Active";
    static int step;
    static double started;
    static string runtimeError;

    static BossRuntimeValidation()
    {
        if (!SessionState.GetBool(Active, false)) return;
        started = EditorApplication.timeSinceStartup;
        Application.logMessageReceived += Capture;
        EditorApplication.update += Tick;
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run Boss runtime validation in an isolated batch project.");
        BossPrefabTools.Validate();
        SessionState.SetBool(Active, true);
        EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
        EditorApplication.EnterPlaymode();
    }

    static void Capture(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeError = message + "\n" + stack;
    }

    static void Tick()
    {
        if (!Application.isPlaying) return;
        try
        {
            if (runtimeError != null) throw new Exception(runtimeError);
            if (EditorApplication.timeSinceStartup - started > 90) throw new TimeoutException("Boss runtime validation timed out at step " + step);
            var journey = LifeJourneySession.Instance;
            if (journey == null) return;
            if (step == 0)
            {
                if (journey.State != JourneyState.Menu) return;
                Require(journey.DebugEnterStage(1, 0.73f), "Cannot enter Boss test stage."); step++;
            }
            else if (step == 1)
            {
                if (journey.StageIndex != 1 || journey.State != JourneyState.Introduction || journey.Course == null || PlayerController.Instance == null) return;
                journey.Events.Settings.scheduleByProgress = false;
                var definition = journey.Settings.demonSettings.Find(journey.Profile.demon);
                definition.boss = AssetDatabase.LoadAssetAtPath<BossDefinition>("Assets/Resources/Boss/Examples/ThreeFormBoss.asset");
                PlayerController.Instance.DebugInvulnerable = true;
                PlayerController.Instance.SetTouchStop(true);
                journey.BeginStage(); step++;
            }
            else if (step == 2)
            {
                if (journey.Boss == null || !journey.Boss.CanTakeHit) return;
                Require(journey.Boss.Actor.FormCount == 3 && journey.Boss.Health == 100, "Spawned Boss did not use form configuration.");
                journey.Encounter.Resolve();
                Require(!journey.EncounterResolved, "A living Boss was resolved.");
                journey.TogglePause(); journey.Boss.TakeHit(10000);
                Require(journey.Boss.Health == 100, "Paused Boss accepted damage.");
                journey.ResumeAfterEvent(0); step++;
            }
            else if (step == 3)
            {
                if (!journey.IsPlaying || !journey.Boss.CanTakeHit) return;
                var boss = journey.Boss;
                for (int form = 0; form < 3; form++)
                {
                    Require(boss.Actor.FormIndex == form, "Wrong runtime Boss form.");
                    boss.TakeHit(int.MaxValue);
                    if (form < 2)
                    {
                        Require(boss.Actor.IsTransforming && !journey.EncounterResolved && boss.ActiveAttackCount == 0, "Transformation failed to protect encounter.");
                        boss.TakeHit(10000);
                        boss.Actor.Advance(1);
                        Require(boss.Phase == JourneyDemonPhase.Recovering && boss.Health == boss.MaxHealth, "New form failed to recover with full health.");
                    }
                }
                Require(boss.IsDefeated && journey.EncounterResolved && journey.Encounter.IsResolved, "Final-form death did not resolve the encounter.");
                Require(boss.Phase == JourneyDemonPhase.Departing && boss.ActiveAttackCount == 0, "Final death left active attacks.");
                SessionState.SetBool(Active, false);
                Debug.Log("BOSS RUNTIME VALIDATION PASSED: shared prefab spawn, 3 forms, pause protection, transition cleanup, full-health recovery and final-form encounter resolution.");
                EditorApplication.Exit(0);
            }
        }
        catch (Exception error)
        {
            SessionState.SetBool(Active, false);
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
