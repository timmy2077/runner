using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Runs only in an isolated QA project; exercises the authored panel's actual buttons.
[InitializeOnLoad]
public static class EventResumeValidation
{
    const string Key = "EventResumeValidation.Active";
    static int step, stage = 1, index, checkedEvents;
    static double began, resumedAt;
    static string failure;
    static LifeEventDefinition[] events;
    static string Output => SessionState.GetString(Key + ".Output", "");
    static EventResumeValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (m, s, t) => {
            if (SessionState.GetBool(Key, false) && (t == LogType.Error || t == LogType.Exception)) failure = m + "\n" + s;
        };
    }
    public static void Run()
    {
        try {
            Require(Application.isBatchMode, "Use isolated QA project");
            var args = Environment.GetCommandLineArgs();
            SessionState.SetString(Key + ".Output", args[Array.IndexOf(args, "-eventResumeOutput") + 1]);
            Directory.CreateDirectory(Output);
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            EditorApplication.EnterPlaymode();
        } catch (Exception e) { Finish(false, e.ToString()); }
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying) return;
        try {
            if (began == 0) began = EditorApplication.timeSinceStartup;
            double now = EditorApplication.timeSinceStartup;
            Require(now - began < 150, "Timed out at " + step + ", stage " + stage + ", event " + index);
            Require(failure == null, failure);
            var s = LifeJourneySession.Instance;
            if (s == null) return;
            if (step == 0 && s.State == JourneyState.Menu) {
                Require(s.DebugEnterStage(stage), "Could not enter stage"); step = 1;
            }
            else if (step == 1 && s.StageIndex == stage && s.State == JourneyState.Introduction && s.Course != null
                && PlayerController.Instance != null && PlayerController.Instance.Profile == s.Profile) {
                s.BeginStage(); s.Encounter.enabled = false; PlayerController.Instance.DebugInvulnerable = true;
                events = s.Events.Settings.events.Where(e => (int)e.stage == stage).OrderBy(e => e.triggerProgress).ToArray();
                Require(events.Length == 3, "Expected three event kinds per stage"); index = 0; step = 2;
            }
            else if (step == 2 && s.IsPlaying) {
                Require(s.Course.SeekProgress(events[index].triggerProgress + .002f), "Could not seek to real event"); step = 3;
            }
            else if (step == 3 && s.State == JourneyState.EventChoice) {
                var d = s.Events; var view = s.GetComponent<JourneyEventPanel>().View;
                Require(!d.IsPreview && d.Pending.snapshot.eventId == events[index].eventId, "Wrong real event");
                view.choices[index % 3].button.onClick.Invoke(); view.confirm.onClick.Invoke();
                Require(s.State == JourneyState.EventResult && s.Run.lifeEvents.HasChoice(events[index].eventId), "Choice not committed");
                JourneyAudio.Instance.StopAll();
                if (view.HasResultPage) view.continueButton.onClick.Invoke(); else view.confirm.onClick.Invoke();
                DirectlyPlaying(s);
                Require(d.Pending == null && !view.gameObject.activeSelf, "Event panel/pending not cleared");
                Require(d.Routes.TryProtect(), "Recovery protection missing");
                Require(JourneyAudio.Instance.LastPlayedKey == "UI_Close", "Countdown sound played on continue");
                checkedEvents++; step = 4;
            }
            else if (step == 4) {
                DirectlyPlaying(s); // Also check the next editor update for delayed countdown takeover.
                if (++index < events.Length) step = 2;
                else if (stage < 4) { stage++; Require(s.DebugEnterStage(stage), "Next stage failed"); step = 1; }
                else {
                    s.Events.enabled = false;
                    int count = s.Run.lifeEvents.choices.Count;
                    Require(s.Events.Preview(events[0].eventId, out string error), error);
                    s.Events.Select(0); s.Events.Confirm(); s.Events.Continue(); DirectlyPlaying(s);
                    Require(s.Run.lifeEvents.choices.Count == count && !s.Events.IsPreview, "Preview changed real choices");
                    s.TogglePause();
                    Require(s.Events.Preview(events[0].eventId, out error), error);
                    s.Events.Select(0); s.Events.Confirm(); s.Events.Continue();
                    Require(s.State == JourneyState.Paused && s.UI.CurrentView.screen == JourneyScreenId.PausePanel, "Paused preview did not stay paused");
                    s.Resume(); resumedAt = now;
                    Require(s.State == JourneyState.Paused && s.UI.GetView(JourneyScreenId.ResumeCountdown).gameObject.activeSelf, "Normal resume lost countdown");
                    step = 5;
                }
            }
            else if (step == 5) {
                if (now - resumedAt < 2.5) Require(s.State == JourneyState.Paused, "Pause countdown ended early");
                if (s.IsPlaying) {
                    Require(now - resumedAt >= 2.8, "Pause countdown no longer lasts three seconds"); DirectlyPlaying(s);
                    Finish(true, "EVENT RESUME PASSED: " + checkedEvents + " real events across four stages, all three choice kinds, actual select/confirm/continue buttons, same-call Playing/timeScale/HUD, no countdown UI or sound, cleared pending and preserved recovery protection; playing preview resumes directly, paused preview remains paused; normal pause retains three-second countdown.");
                }
            }
        } catch (Exception e) { Finish(false, e.ToString()); }
    }
    static void DirectlyPlaying(LifeJourneySession s)
    {
        Require(s.State == JourneyState.Playing && Time.timeScale == 1, "Event did not immediately resume world");
        Require(s.UI.CurrentView.screen == JourneyScreenId.GameHUD && s.UI.HUDView.gameObject.activeSelf, "HUD not restored");
        Require(!s.UI.GetView(JourneyScreenId.ResumeCountdown).gameObject.activeSelf, "Countdown visible after choice");
    }
    static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
    static void Finish(bool ok, string message)
    {
        SessionState.SetBool(Key, false); File.WriteAllText(Path.Combine(Output, "validation.txt"), message);
        Debug.Log(message); EditorApplication.Exit(ok ? 0 : 1);
    }
}
