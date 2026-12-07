using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class BossWarningPulseValidation
{
    const string Key="BossWarningPulseValidation";
    static string Output=>SessionState.GetString(Key+"Output","");
    static int phase;
    static double began,pauseBegan;
    static float warningBegan,peak,cycleEnd,pausedAlpha;
    static Color authoredColor;
    static JourneyBossWarningView view;
    static Graphic artwork;
    static BossWarningPulseValidation(){EditorApplication.update+=Tick;}
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    public static void Run()
    {
        Require(Application.isBatchMode&&Directory.GetParent(Application.dataPath).Name=="AudioIntegrationQA","Isolated project required");
        var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+"Output",args[Array.IndexOf(args,"-warningPulseOutput")+1]);
        EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try{
            if(began==0)began=EditorApplication.timeSinceStartup;Require(EditorApplication.timeSinceStartup-began<90,"Warning pulse test timed out");
            var session=LifeJourneySession.Instance;if(session==null)return;
            Time.captureFramerate=60;
            if(phase==0&&session.State==JourneyState.Menu){Require(session.DebugEnterStage(1),"Cannot enter childhood");phase=1;return;}
            if(phase==1&&session.State==JourneyState.Introduction&&session.Course!=null){
                PlayerController.Instance.DebugInvulnerable=true;session.Events.enabled=false;session.BeginStage();
                float progress=session.Course.HasBossArena?(session.Course.BossStartX+.1f-session.Course.StartX)/session.Course.TotalDistance:session.Encounter.Definition.startProgress+.002f;
                Require(session.Course.SeekProgress(progress),"Cannot enter real Boss warning area");phase=2;return;
            }
            if(phase==2&&session.Encounter.State==JourneyEncounterState.Warning&&session.UI.BossWarningView.gameObject.activeSelf){
                session.Encounter.enabled=false; // Hold this real warning state for lifecycle measurements.
                view=session.UI.BossWarningView;Require(view.warningBackground!=null&&Mathf.Approximately(view.pulseCycleSeconds,1),"WarningBg binding or one-second cycle missing");
                artwork=view.transform.Find("WarningArtwork").GetComponent<Graphic>();authoredColor=view.warningBackground.color;
                view.Show(false);view.Show(true);warningBegan=Time.time;
                Require(view.warningBackground.canvasRenderer.GetAlpha()<.001f,"Warning did not start faded out");
                File.WriteAllText(Path.Combine(Output,"opacity.csv"),"seconds,opacity\n");phase=3;return;
            }
            if(phase==3){
                float elapsed=Time.time-warningBegan,alpha=view.warningBackground.canvasRenderer.GetAlpha();
                File.AppendAllText(Path.Combine(Output,"opacity.csv"),elapsed.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+","+alpha.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+"\n");
                Require(view.warningBackground.color==authoredColor&&Mathf.Approximately(artwork.canvasRenderer.GetAlpha(),1),"Animation changed authored colour or warning artwork");
                if(Mathf.Abs(elapsed-.5f)<.025f)peak=Mathf.Max(peak,alpha);
                if(Mathf.Abs(elapsed-1)<.025f)cycleEnd=alpha;
                if(elapsed<1.05f)return;
                Require(peak>.98f&&cycleEnd<.02f,"Expected full fade in at 0.5 sec and fade out at 1 sec; peak="+peak+" end="+cycleEnd);
                session.TogglePause();pausedAlpha=alpha;pauseBegan=EditorApplication.timeSinceStartup;phase=4;return;
            }
            if(phase==4&&EditorApplication.timeSinceStartup-pauseBegan>.15){
                Require(session.State==JourneyState.Paused&&!view.canvas.enabled,"Paused warning must be hidden");
                Require(Mathf.Abs(view.warningBackground.canvasRenderer.GetAlpha()-pausedAlpha)<.001f,"Pulse advanced while paused");
                view.Show(false);Require(Mathf.Approximately(view.warningBackground.canvasRenderer.GetAlpha(),1),"Hiding did not restore renderer opacity");
                view.Show(true);Require(view.warningBackground.canvasRenderer.GetAlpha()<.001f,"Next warning did not restart cleanly");
                Require(view.warningBackground.color==authoredColor,"User's Image colour/alpha changed");
                Finish(true,"BOSS WARNING PULSE PASSED: actual childhood Boss warning bound WarningBg; faded in over 0.5s and out over 0.5s; image RGB/Alpha and warning artwork retained; paused warning hidden and animation frozen; hiding restores opacity and next warning starts cleanly.\n");
            }
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Finish(bool ok,string message){SessionState.SetBool(Key,false);File.WriteAllText(Path.Combine(Output,"validation.txt"),message);Debug.Log(message);EditorApplication.Exit(ok?0:1);}
}
