using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Isolated Play-mode integration of actual scene geometry and authored UI buttons.
[InitializeOnLoad]
public static class ChoiceMilestoneValidation
{
    const string Key="ChoiceMilestoneValidation.Active";
    static int stage=1,step,checks;
    static double began;
    static string failure;
    static string Output=>SessionState.GetString(Key+".Output","");
    static ChoiceMilestoneValidation()
    {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(m,s,t)=>{
            if(SessionState.GetBool(Key,false)&&(t==LogType.Error||t==LogType.Exception))failure=m+"\n"+s;
        };
    }
    public static void Run()
    {
        var args=Environment.GetCommandLineArgs();
        SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-choiceOutput")+1]);
        try
        {
            Check(Application.isBatchMode,"Isolated batch only");
            Directory.CreateDirectory(Output);
            LifeEventValidation.Run();
            var settings=LifeEventSettings.Load();
            Check(settings.events.Length==8&&settings.scheduleByProgress,"Expected eight automatic events");
            Check(settings.ValidateContent().Count==0,"Invalid event content");
            SessionState.SetBool(Key,true);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            EditorApplication.EnterPlaymode();
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(began==0)began=EditorApplication.timeSinceStartup;
            Check(EditorApplication.timeSinceStartup-began<180,"Timeout step="+step+" stage="+stage);
            Check(failure==null,failure);
            var s=LifeJourneySession.Instance;if(s==null)return;
            if(step==0&&s.State==JourneyState.Menu)
            {Check(s.DebugEnterStage(stage),"Enter stage");step=1;return;}
            if(step==1&&s.StageIndex==stage&&s.State==JourneyState.Introduction&&s.Course!=null
                &&PlayerController.Instance!=null&&PlayerController.Instance.Profile==s.Profile)
            {
                s.Run.tutorialUnlockMask=int.MaxValue;
                s.BeginStage();
                if(!s.IsPlaying)return;
                s.Events.enabled=false;s.Encounter.enabled=false;
                var player=PlayerController.Instance;player.DebugInvulnerable=true;player.enabled=false;
                player.GetComponent<Rigidbody2D>().simulated=false;
                Exercise(s,player);
                if(stage<4){stage++;Check(s.DebugEnterStage(stage),"Enter next stage");return;}
                Finish(true,"CHOICE MILESTONES PASSED: "+checks+" checks across four real stages; 50% boundary in midair, preloaded Boss chunk ignored, exact Boss entry pauses before warning, actual select/confirm/continue and route collection, looping arena deduplication, preview isolation. Runtime and UI assets preserved.");
            }
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void Exercise(LifeJourneySession s,PlayerController player)
    {
        var c=s.Course;var d=s.Events;var panel=s.GetComponent<JourneyEventPanel>().View;
        Check(c.HasBossArena&&panel!=null&&panel.HasBindings,"Real Boss arena/UI bindings "+stage);
        var midpoint=d.Settings.events.Single(e=>(int)e.stage==stage&&e.kind==LifeChoiceKind.StageBenefit);
        var direction=d.Settings.events.Single(e=>(int)e.stage==stage&&e.kind==LifeChoiceKind.Direction);
        Check(c.SeekProgress(.49f),"Seek midpoint approach");
        Position(player,c.XAtProgress(.4999f));Call(d,"LateUpdate");
        Check(d.Pending==null&&s.IsPlaying,"No early midpoint");
        Position(player,c.XAtProgress(.5f));Call(d,"LateUpdate");
        Check(!player.IsGrounded&&d.Pending?.snapshot.eventId==midpoint.eventId,"Immediate 50% midair choice");
        Check(s.State==JourneyState.EventChoice&&Time.timeScale==0&&panel.gameObject.activeSelf,"Real panel pauses world");
        Complete(s,panel,stage%3);
        Call(d,"LateUpdate");Check(d.Pending==null,"Midpoint must not repeat");

        float boundary=(c.BossStartX-c.StartX)/c.TotalDistance;
        Check(c.SeekProgress(Mathf.Min(.994f,boundary-.0001f)),"Seek before Boss entry");
        Position(player,c.BossStartX-.01f);Call(c,"GenerateAhead");
        Check(!c.IsInBossArena,"Still outside Boss chunk");
        // GenerateAhead has instantiated the arena while the player is outside it.
        string bossName=c.PrefabNameAt(c.SegmentCount);
        Check(c.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith(bossName)),"Boss chunk is preloaded");
        Call(s.Encounter,"Update");Call(d,"LateUpdate");
        Check(d.Pending==null&&s.Encounter.State==JourneyEncounterState.Dormant,"Preload cannot trigger direction or warning");
        Position(player,c.BossStartX);Call(s.Encounter,"Update");
        Check(c.IsInBossArena&&d.Pending?.snapshot.eventId==direction.eventId&&!player.IsGrounded,"Exact Boss boundary opens route in midair");
        Check(s.State==JourneyState.EventChoice&&s.Encounter.State==JourneyEncounterState.Dormant&&s.Boss==null,"Route pauses before Boss warning/reveal");
        var route=direction.options[(stage+1)%3].routeId;
        Complete(s,panel,(stage+1)%3);
        Check(d.Routes.CurrentRoute?.routeId==route&&JourneyFlashcardCollection.Data.Contains(route),"Route appearance and flashcard applied");
        Call(s.Encounter,"Update");
        Check(s.Encounter.State==JourneyEncounterState.Warning,"Boss warning starts after direction completes");
        Check(s.Run.lifeEvents.choices.Count==2,"Exactly one choice and one direction");
        float width=c.TotalDistance-(c.BossStartX-c.StartX);
        Position(player,c.BossStartX+width*2.1f);Call(d,"LateUpdate");
        Check(s.Run.lifeEvents.choices.Count==2&&d.Pending==null,"Repeated Boss chunks do not trigger extra event");
        Check(d.Preview(midpoint.eventId,out string error),error);
        d.Select(0);d.Confirm();d.Continue();
        Check(s.IsPlaying&&s.Run.lifeEvents.choices.Count==2,"Preview does not consume extra node");
        File.AppendAllText(Path.Combine(Output,"stages.txt"),"PASS stage "+stage+" 50%="+c.XAtProgress(.5f)+" BossEntry="+c.BossStartX+" route="+route+"\n");
    }
    static void Position(PlayerController player,float x)
    {
        player.transform.position=new Vector3(x,player.transform.position.y+2,0);
        player.GetComponent<Rigidbody2D>().velocity=new Vector2(1,3);
        typeof(PlayerController).GetProperty("IsGrounded").SetValue(player,false);
        Physics2D.SyncTransforms();
    }
    static void Complete(LifeJourneySession s,JourneyEventPanelView panel,int index)
    {
        panel.choices[index].button.onClick.Invoke();panel.confirm.onClick.Invoke();
        Check(s.State==JourneyState.EventResult&&s.Events.Pending.committed,"Actual buttons commit choice");
        int count=s.Run.lifeEvents.choices.Count;s.Events.Confirm();
        Check(s.Run.lifeEvents.choices.Count==count,"Duplicate confirm cannot grant another reward");
        if(panel.HasResultPage)panel.continueButton.onClick.Invoke();else panel.confirm.onClick.Invoke();
        Check(s.IsPlaying&&Time.timeScale==1&&s.Events.Pending==null&&!panel.gameObject.activeSelf,"Continue resumes immediately");
    }
    static void Call(object target,string method)=>target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,null);
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    static void Finish(bool ok,string text)
    {
        SessionState.SetBool(Key,false);Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output,"validation.txt"),text);
        if(ok)Debug.Log(text);else Debug.LogError(text);
        EditorApplication.Exit(ok?0:1);
    }
}
