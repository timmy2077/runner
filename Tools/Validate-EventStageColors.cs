using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class EventStageColorValidation
{
    const string Key="EventStageColorValidation.Active";
    static int stage=1;static bool entering;static double began;static string failure;
    static string Output=>SessionState.GetString(Key+".Output","");
    static EventStageColorValidation(){EditorApplication.update+=Tick;Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Key,false)&&(t==LogType.Error||t==LogType.Exception))failure=m+"\n"+s;};}
    public static void Run()
    {
        try {
            if(!Application.isBatchMode)throw new Exception("Isolated QA only");
            var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-colorOutput")+1]);Directory.CreateDirectory(Output);
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try {
            if(began==0)began=EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup-began<120,"Timed out");Require(failure==null,failure);
            var s=LifeJourneySession.Instance;if(s==null)return;
            if(!entering && s.State==JourneyState.Menu){Require(s.DebugEnterStage(stage),"Could not enter stage");entering=true;}
            else if(entering && s.IsPlaying) {
                s.TogglePause();var director=s.GetComponent<LifeEventDirector>();var view=s.GetComponent<JourneyEventPanel>().View;
                var prefab=LifeEventSettings.Load().panelPrefab;
                var expected=view.FrameForStage((LifeStage)stage);Require(expected!=null,"Missing serialized frame "+stage);
                var fonts=view.choices.Select(c=>c.title.font).ToArray();var sizes=view.choices.Select(c=>((RectTransform)c.button.transform).sizeDelta).ToArray();
                int count=view.GetComponentsInChildren<Transform>(true).Length;
                foreach(var item in director.Settings.events.Where(e=>(int)e.stage==stage)) {
                    string error;Require(director.Preview(item.eventId,out error),error);
                    Require(view.choices.All(c=>((Image)c.button.targetGraphic).sprite==expected),"Wrong stage header "+item.eventId);
                    Require(view.choices.Select(c=>c.title.font).SequenceEqual(fonts),"Fonts changed");
                    Require(view.choices.Select(c=>((RectTransform)c.button.transform).sizeDelta).SequenceEqual(sizes),"Card layout changed");
                    Require(view.backdrop.color==prefab.backdrop.color && count==view.GetComponentsInChildren<Transform>(true).Length,"Background/hierarchy changed");
                    director.Select(1);director.Confirm();
                    Require(view.choices.All(c=>((Image)c.button.targetGraphic).sprite==expected),"Confirmation lost stage header");
                    director.Continue();Require(!director.IsPreview && s.State==JourneyState.Paused,"Continue flow changed");
                }
                if(stage<4){stage++;Require(s.DebugEnterStage(stage),"Next stage failed");}
                else {
                    Require(view.FrameForStage(LifeStage.Infancy)==null && view.FrameForStage(LifeStage.OldAge)==null,"Unrequested stages changed");
                    var saved=view.childhoodFrame;view.childhoodFrame=null;string error;
                    Require(director.Preview(director.Settings.events.First(e=>e.stage==LifeStage.Childhood).eventId,out error),error);
                    Require(view.choices.All(c=>((Image)c.button.targetGraphic).sprite.name=="CardFrame"),"Missing configuration did not restore authored frame");
                    director.ClosePreview();view.childhoodFrame=saved;
                    Finish(true,"EVENT STAGE COLORS PASSED: actual childhood/adolescence/youth/middle-age stages; every benefit/direction/demon event; all three cards and confirmed state use configured frames; font, size, background and hierarchy preserved; missing sprite falls back to authored frame.");
                }
            }
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Finish(bool success,string message){SessionState.SetBool(Key,false);File.WriteAllText(Path.Combine(Output,"validation.txt"),message);Debug.Log(message);EditorApplication.Exit(success?0:1);}
}
