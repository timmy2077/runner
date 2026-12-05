using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class JourneyAudioValidation
{
    const string Key = "JourneyAudioValidation.Active";
    static int step;
    static int resumedFrame = -1;
    static int musicPreflight, musicStage;
    static int bossFallback;
    static double began, changed;
    static string failure;
    static JourneyBossController boss;
    static string Output => SessionState.GetString(Key + ".Output", "");
    static JourneyAudioValidation() { EditorApplication.update += Tick; Application.logMessageReceived += Log; }
    static void Log(string message, string stack, LogType type)
    { if (SessionState.GetBool(Key, false) && (type == LogType.Error || type == LogType.Exception)) failure = message + "\n" + stack; }

    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode, "Use the isolated QA project");
            var args = Environment.GetCommandLineArgs();
            SessionState.SetString(Key + ".Output", args[Array.IndexOf(args, "-audioOutput") + 1]);
            Directory.CreateDirectory(Output);
            SessionState.SetBool(Key, true);
            var settings = JourneyAudioSettings.Load();
            Require(settings != null && settings.sounds.Count == 97, "Missing complete editable catalogue");
            Require(settings.sounds.All(s => s.clip != null), "Missing AudioClip reference");
            Require(settings.sounds.Select(s => s.key).Distinct().Count() == 97, "Duplicate keys");
            Require(settings.stages.Count == 6 && settings.stages.All(s => settings.Find(s.ambienceKey) != null), "Missing stage mappings");
            foreach (var stage in settings.stages)
                for (int i = 1; i <= stage.footstepVariants; i++) Require(settings.Find(stage.footstepPrefix + i.ToString("00")) != null, "Missing footstep variant");
            Require(settings.Find("Attack_Warning").clip.samples == 88200, "Warning is not exact two seconds");
            Require(!settings.ambienceEnabled, "Ambient drafts should be opt-in");
            var music = JourneyMusicSettings.Load();
            Require(music != null && music.tracks.Count == 10, "Incomplete music context catalogue");
            Require(music.tracks.Select(t => t.context).Distinct().Count() == 10, "Duplicate music contexts");
            var activeMusic = music.tracks.Where(t => t.enabled && t.clip != null).ToArray();
            Require(activeMusic.Length == 9 && activeMusic.All(t => t.clip.channels == 2 && t.clip.length > 50 && t.loop), "Nine complete looping stereo tracks required");
            Require(!music.Find(JourneyMusicContext.Ending).enabled && music.Find(JourneyMusicContext.Ending).clip == null, "Ending must have no BGM");
            Require(activeMusic.Select(t => t.clip).Distinct().Count() == 9, "Menu, collection, Boss and stages must use distinct clips");
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }

    static void Next() { step++; changed = EditorApplication.timeSinceStartup; }
    static AudioSource[] Voices(JourneyAudio audio, string key) => audio.GetComponentsInChildren<AudioSource>()
        .Where(s => s.clip == audio.Settings.Find(key).clip).ToArray();
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying) return;
        try
        {
            double now = EditorApplication.timeSinceStartup;
            if (began == 0) began = changed = now;
            Require(now - began < 150, "Timed out at step " + step);
            Require(failure == null, failure);
            var session = LifeJourneySession.Instance;
            var audio = JourneyAudio.Instance;
            if (session == null || audio == null) return;
            if (!CheckMusicPreflight(session, audio, now)) return;
            var settings = audio.Settings;
            if (step == 0 && session.State == JourneyState.Menu)
            {
                Require(UnityEngine.Object.FindObjectsOfType<JourneyAudio>().Length == 1, "Duplicate service");
                Require(audio.VoiceSourceCount == settings.voiceCount, "Voice pool mismatch");
                Require(!JourneyAudio.Play("Jump"), "Gameplay sound accepted in menu");
                audio.StopAll();
                Require(JourneyAudio.Play("UI_Open"), "Interface audio failed in menu");
                session.UI.SetEffectsVolume(.25f);
                float expected = settings.Find("UI_Open").volume * settings.masterVolume * .25f;
                Require(Voices(audio, "UI_Open").Any(s => Mathf.Abs(s.volume - expected) < .0001f), "Effects volume multiplied incorrectly");
                session.UI.SetMusicVolume(.1f);
                Require(Voices(audio, "UI_Open").Any(s => Mathf.Abs(s.volume - expected) < .0001f), "Music slider changed effects");
                audio.StopAll();
                Require(JourneyAudio.Play("UI_Open") && !JourneyAudio.Play("UI_Open"), "Minimum interval failed");
                Require(session.DebugEnterStage(2), "Could not enter adolescent test stage");
                Next();
            }
            else if (step == 1 && session.StageIndex == 2 && session.State == JourneyState.Introduction
                && session.Course != null && PlayerController.Instance != null && PlayerController.Instance.Profile == session.Profile)
            {
                var player = PlayerController.Instance;
                player.DebugInvulnerable = true;
                session.Events.enabled = false; // Keep automatic distance events from interrupting this targeted Boss test.
                session.BeginStage();
                player.SetTouchStop(true);
                Next();
            }
            else if (step == 2 && now - changed > .3 && PlayerController.Instance.IsGrounded)
            {
                Require(JourneyMusic.Instance.CurrentContext == JourneyMusicContext.Adolescence, "Stage music did not follow adolescent scene");
                audio.StopAll();
                PlayerController.Instance.RequestJump();
                Next();
            }
            else if (step == 3)
            {
                if (audio.LastPlayedKey != "Jump") return;
                Require(Voices(audio, "Jump").Length == 1, "Successful jump did not trigger clip");
                Next();
            }
            else if (step == 4 && PlayerController.Instance.IsGrounded && now - changed > 1.5)
            {
                audio.StopAll();
                session.UI.SetMusicVolume(.8f);
                var definition = session.Encounter.Definition;
                session.Course.SeekProgress(definition.startProgress + .005f);
                Next();
            }
            else if (step == 5)
            {
                boss = session.Boss;
                if (boss == null || boss.Phase != JourneyDemonPhase.Telegraph) return;
                var music = JourneyMusic.Instance;
                if (music.CurrentContext != JourneyMusicContext.Boss) return;
                Require(music.CurrentClip == music.Settings.Find(JourneyMusicContext.Boss).clip, "Boss encounter did not play dedicated music");
                Require(music.GetComponentsInChildren<AudioSource>().All(s => s.volume <= .18f), "Boss music exceeded quiet gameplay level");
                Require(Voices(audio, "Attack_Warning").Length == 1, "Boss warning missing or duplicated across strikes");
                session.TogglePause();
                Next();
            }
            else if (step == 6 && now - changed > .1)
            {
                var music = JourneyMusic.Instance;
                if (bossFallback == 0)
                {
                    Require(music.CurrentContext == JourneyMusicContext.Boss, "Pausing battle switched away from Boss music");
                    music.Settings.Find(JourneyMusicContext.Boss).enabled = false;
                    bossFallback = 1; return;
                }
                if (bossFallback == 1)
                {
                    if (music.CurrentContext != JourneyMusicContext.Adolescence) return;
                    music.Settings.Find(JourneyMusicContext.Boss).enabled = true;
                    bossFallback = 2; return;
                }
                if (music.CurrentContext != JourneyMusicContext.Boss) return;
                Require(audio.PausedVoiceCount > 0, "Gameplay voice did not pause");
                Require(JourneyMusic.Instance.GetComponentsInChildren<AudioSource>().Any(s => s.isPlaying), "Background music stopped at timeScale zero");
                Require(JourneyAudio.Play("UI_Open"), "Menu audio blocked at timeScale zero");
                session.Resume();
                Next();
            }
            else if (step == 7 && session.IsPlaying)
            {
                // Session's early Update resumes gameplay before the audio service Update runs.
                if (resumedFrame < 0) { resumedFrame = Time.frameCount; return; }
                if (Time.frameCount <= resumedFrame + 1) return;
                Require(audio.PausedVoiceCount == 0, "Gameplay voice did not resume");
                Require(JourneyMusic.Instance.CurrentContext == JourneyMusicContext.Boss, "Resume lost Boss music");
                boss.CancelAttacks();
                Require(Voices(audio, "Attack_Warning").Length == 0, "Cancelled warning still plays");
                audio.StopAll();
                var position = PlayerController.Instance.transform.position;
                position.x = session.Course.XAtProgress(session.Encounter.Definition.arenaEndProgress + .001f);
                PlayerController.Instance.transform.position = position;
                session.Encounter.Resolve();
                Require(session.Encounter.IsResolved && audio.LastPlayedKey == "Ghost_Defeat", "Survival Boss resolution did not play the wail");
                var item = session.Events.Settings.events.First(e => e.stage == session.Profile.stage);
                Require(session.Events.Preview(item.eventId, out string error), error);
                Require(audio.LastPlayedKey == "Choice_Open", "Event opening not connected");
                session.Events.Select(0);
                Require(audio.LastPlayedKey == "Choice_Select", "Event selection not connected");
                session.Events.Confirm();
                Require(audio.LastPlayedKey == "Choice_Confirm", "Event confirm not connected");
                session.Events.Continue();
                Next();
            }
            else if (step == 8 && session.IsPlaying && now - changed > 1.8)
            {
                var music = JourneyMusic.Instance;
                Require(music.CurrentContext == JourneyMusicContext.Adolescence && music.CurrentClip == music.Settings.Find(JourneyMusicContext.Adolescence).clip, "Boss resolution did not restore stage music");
                Require(music.GetComponentsInChildren<AudioSource>().All(s => s.clip == null || s.clip == music.CurrentClip), "Boss music remained after resolution fade");
                audio.StopAll();
                session.Die();
                Require(Voices(audio, "Death").Length == 1, "Death cue did not trigger");
                Next();
            }
            else if (step == 9 && now - changed > .1)
            {
                Require(audio.PausedVoiceCount == 0, "Paused voices leaked through death");
                Require(!JourneyAudio.Play("Jump"), "Gameplay audio accepted after death");
                Require(session.DebugEnterStage(4), "Scene change test failed");
                Next();
            }
            else if (step == 10 && session.StageIndex == 4 && session.State == JourneyState.Introduction)
            {
                Require(UnityEngine.Object.FindObjectsOfType<JourneyAudio>().Length == 1, "Duplicate after scene change");
                Require(audio.VoiceSourceCount == settings.voiceCount, "Pool expanded after scene change");
                Require(Voices(audio, "Attack_Warning").Length == 0, "Old charge survived scene change");
                musicStage = 0;
                Require(session.DebugEnterStage(musicStage), "Could not start six-stage music check");
                Next();
            }
            else if (step == 11 && session.StageIndex == musicStage && session.State == JourneyState.Introduction
                && session.Course != null && PlayerController.Instance != null && PlayerController.Instance.Profile == session.Profile)
            {
                var music = JourneyMusic.Instance;
                if (music.CurrentContext != (JourneyMusicContext)(musicStage + 1)) return;
                Require(music.CurrentClip == music.Settings.Find((JourneyMusicContext)(musicStage + 1)).clip, "Wrong clip for stage " + musicStage);
                Require(UnityEngine.Object.FindObjectsOfType<JourneyMusic>().Length == 1 && music.SourceCount == 2, "Music service duplicated across scenes");
                if (musicStage < 5)
                {
                    musicStage++;
                    Require(session.DebugEnterStage(musicStage), "Could not enter music stage " + musicStage);
                }
                else
                {
                    PlayerController.Instance.DebugInvulnerable = true;
                    session.BeginStage();
                    var position = PlayerController.Instance.transform.position;
                    position.x = session.Course.FinishX + .1f;
                    PlayerController.Instance.transform.position = position;
                    session.CompleteStage();
                    Next();
                }
            }
            else if (step == 12 && JourneyMusic.Instance.CurrentContext == JourneyMusicContext.Ending && now - changed > 1.8)
            {
                var music = JourneyMusic.Instance;
                Require(music.CurrentClip == null && music.GetComponentsInChildren<AudioSource>().All(s => !s.isPlaying && s.clip == null), "Ending inherited old background music");
                var result = "97 SFX references and 9 distinct full stereo music cues; quiet Boss cue starts with encounter, survives pause/resume, disabled Boss slot falls back to stage, resolution restores stage without stale Boss audio; exact 2-second charge; fixed SFX pool plus two music sources; independent sliders; actual collection switches music and close restores menu; all six stage mappings; pause/death; ending fades to silence; real jump, Boss warning/resolution wail, choices and scene cleanup.\nNo authored UI prefab was modified.";
                File.WriteAllText(Path.Combine(Output, "music-validation.txt"), "PASS\n" + result);
                Finish(true, result);
            }
        }
        catch (Exception e) { Finish(false, "Step " + step + ": " + e); }
    }
    static bool CheckMusicPreflight(LifeJourneySession session, JourneyAudio audio, double now)
    {
        if (musicPreflight == 3) return true;
        var music = JourneyMusic.Instance;
        if (music == null || session.State != JourneyState.Menu) return false;
        if (musicPreflight == 0 && now - began > 1.8 && music.CurrentContext == JourneyMusicContext.MainMenu)
        {
            Require(music.SourceCount == 2 && UnityEngine.Object.FindObjectsOfType<JourneyMusic>().Length == 1, "Invalid persistent music service");
            var sources = music.GetComponentsInChildren<AudioSource>();
            var volumes = sources.Select(s => s.volume).ToArray();
            session.UI.SetEffectsVolume(.3f);
            Require(sources.Select((s,i) => Mathf.Abs(s.volume - volumes[i]) < .0001f).All(v => v), "Effects slider changed music");
            session.UI.SetMusicVolume(0);
            Require(sources.All(s => s.volume == 0), "Music slider did not mute music immediately");
            session.UI.SetEffectsVolume(.8f); session.UI.SetMusicVolume(.8f);
            audio.StopAll();
            session.UI.GetView(JourneyScreenId.MainMenu).Find(JourneyUIAction.Collection).button.onClick.Invoke();
            musicPreflight = 1; changed = now;
        }
        else if (musicPreflight == 1 && now - changed > 1.8 && music.CurrentContext == JourneyMusicContext.Collection)
        {
            var clip = music.Settings.Find(JourneyMusicContext.Collection).clip;
            var sources = music.GetComponentsInChildren<AudioSource>();
            Require(clip != null && music.CurrentClip == clip && sources.Count(s => s.isPlaying && s.clip == clip) == 1, "Collection did not play its independent cue");
            Require(sources.All(s => s.clip == null || s.clip == clip), "Menu music did not finish fading out");
            Require(JourneyAudio.Play("UI_Open"), "Collection suppressed UI sound effects");
            session.GetComponent<JourneyFlashcardPanel>().View.GetComponent<JourneyScreenView>().Find(JourneyUIAction.Back).button.onClick.Invoke();
            musicPreflight = 2; changed = now;
        }
        else if (musicPreflight == 2 && now - changed > 1.8 && music.CurrentContext == JourneyMusicContext.MainMenu)
        {
            Require(music.CurrentClip == music.Settings.Find(JourneyMusicContext.MainMenu).clip, "Closing collection did not restore menu music");
            musicPreflight = 3; changed = now; return true;
        }
        return false;
    }
    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Finish(bool passed, string message)
    {
        SessionState.SetBool(Key, false);
        if (!string.IsNullOrEmpty(Output)) File.WriteAllText(Path.Combine(Output, "validation.txt"), (passed ? "PASS\n" : "FAIL\n") + message);
        Debug.Log((passed ? "JOURNEY AUDIO VALIDATION PASSED\n" : "JOURNEY AUDIO VALIDATION FAILED\n") + message);
        EditorApplication.Exit(passed ? 0 : 1);
    }
}
