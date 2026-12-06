using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class BossArenaValidation
{
    const string Key="BossArenaValidation";
    static int step,stage=1,form,healthBefore,firstSegment;
    static double began,at;
    static float gameAt;
    static Vector3 lockedCamera;
    static string failure;
    static readonly StringBuilder Report=new StringBuilder();
    static string Output=>SessionState.GetString(Key+".Output","");
    static BossArenaValidation() {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(m,s,t)=> { if(SessionState.GetBool(Key,false)&&(t==LogType.Error||t==LogType.Exception))failure=m+"\n"+s; };
    }
    public static void Run() {
        var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-bossArenaOutput")+1]);
        SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
    }
    static void Tick() {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying)return;
        double now=EditorApplication.timeSinceStartup;if(began==0)began=now;
        try {
            if(failure!=null)throw new Exception(failure);
            Require(now-began<240,"Timed out at stage="+stage+", step="+step);
            var s=LifeJourneySession.Instance;var player=PlayerController.Instance;
            if(s==null)return;
            if(Camera.main!=null)Camera.main.aspect=1280f/720f;
            if(step==0) { Require(s.DebugEnterStage(1),"Cannot enter childhood");step=1; }
            else if(step==1&&s.StageIndex==stage&&s.State==JourneyState.Introduction&&s.Course!=null&&player!=null&&player.Profile==s.Profile) {
                s.Events.ClearRuntime();s.Events.enabled=false;player.DebugInvulnerable=true;
                s.UI.CurrentView.GetComponent<JourneyStageIntroductionView>()?.Cancel();s.BeginStage();
                Require(s.Course.HasBossArena,"BossChunk missing for stage "+stage);
                Require(s.Encounter.Definition.boss.forms.Length==new[]{0,1,2,2,3}[stage],"Wrong form count");
                Require(s.Course.SeekProgress(.1f),"Cannot seek ordinary route");gameAt=Time.time;step=2;
            }
            else if(step==2&&s.IsPlaying&&Time.time-gameAt>.2f) {
                Require(s.Boss==null&&s.Encounter.State==JourneyEncounterState.Dormant,"Boss appeared before BossChunk entry");
                float progress=(s.Course.BossStartX+.25f-s.Course.StartX)/s.Course.TotalDistance;
                Require(s.Course.SeekProgress(progress),"Cannot seek BossChunk");step=3;
            }
            else if(step==3&&s.Encounter.State==JourneyEncounterState.Warning) {
                Require(s.Boss==null,"Boss appeared before warning finished");
                Require(s.UI.BossWarningView!=null&&s.UI.BossWarningView.gameObject.activeSelf,"Warning prefab not shown");
                Capture("stage-"+stage+"-warning");at=now;
                if(stage==1) { s.TogglePause();step=4; } else step=5;
            }
            else if(step==4&&now-at>.35) {
                Require(s.State==JourneyState.Paused&&s.Boss==null,"Paused warning advanced");
                s.Resume();step=5;
            }
            else if(step==5&&s.IsPlaying&&s.Boss!=null) {
                Require(s.Boss.Phase==JourneyDemonPhase.Arriving&&!s.Boss.CanTakeHit,"Boss skipped arrival");
                var x=Camera.main.WorldToViewportPoint(s.Boss.transform.position).x;
                Require(x>1,"Boss did not enter from outside the right edge: "+x);
                step=6;
            }
            else if(step==6&&s.IsPlaying&&s.Boss!=null&&s.Boss.CanTakeHit) {
                var x=Camera.main.WorldToViewportPoint(s.Boss.transform.position).x;
                var d=s.Boss.Definition;
                Require(x>=d.viewportMinX-.03f&&x<=d.viewportMaxX+.03f,"Boss escaped right-side band: "+x);
                healthBefore=s.Boss.Health;player.TryAttack();player.TryAttack();
                Require(s.Boss.Health==healthBefore-1,"Player attack damage/cooldown failed");
                s.TogglePause();player.TryAttack();Require(s.Boss.Health==healthBefore-1,"Paused attack hurt Boss");
                s.ResumeAfterEvent();Time.timeScale=12;
                firstSegment=s.Course.CurrentSegmentIndex;gameAt=Time.time;step=7;
            }
            else if(step==7&&s.IsPlaying) {
                Require(!s.EncounterResolved&&!s.IsStageExiting&&s.Course.Progress<=.99f,"Boss arena finished without defeat");
                Require(s.Course.CurrentPrefabName=="BossChunk","Arena streamed an ordinary chunk");
                if(s.Course.CurrentSegmentIndex>=firstSegment+(stage==1?3:1)) {
                    Require(s.Course.ActiveSegmentCount<15,"Infinite arena leaked active chunks");
                    Capture("stage-"+stage+"-form-1");form=0;step=8;
                }
            }
            else if(step==8&&s.IsPlaying&&s.Boss!=null&&s.Boss.CanTakeHit) {
                var actor=s.Boss.Actor;Require(actor.FormIndex==form,"Wrong active form");
                Require(actor.CurrentForm.sprite!=null,"Missing form art");
                int count=actor.FormCount;s.Boss.TakeHit(int.MaxValue);
                if(form+1<count) {
                    Require(actor.IsTransforming&&!s.EncounterResolved&&!s.IsStageExiting,"Early victory between forms");
                    int hp=actor.Health;s.Boss.TakeHit(1);Require(actor.Health==hp,"Transformation accepted damage");
                    form++;step=9;
                } else {
                    Require(s.EncounterResolved&&s.IsStageExiting,"Final defeat did not start exit");
                    Require(Camera.main.GetComponent<CameraFollow>().IsExitLocked,"Camera still following after victory");
                    lockedCamera=Camera.main.transform.position;Capture("stage-"+stage+"-victory");step=10;
                }
            }
            else if(step==9&&s.Boss!=null&&!s.Boss.Actor.IsTransforming&&s.Boss.CanTakeHit) {
                Capture("stage-"+stage+"-form-"+(form+1));step=8;
            }
            else if(step==10) {
                Require(Camera.main.transform.position==lockedCamera,"Exit camera moved");
                if(s.State==JourneyState.Transition) {
                    Require(s.HasPlayerExitedScreen,"Transition opened before player exit");
                    Require(UnityEngine.Object.FindObjectsOfType<JourneyDemonAttack>().Length==0,"Attacks survived victory");
                    Require(s.UI.CurrentView.screen==JourneyScreenId.StageTransition,"Wrong transition prefab");
                    Capture("stage-"+stage+"-transition");
                    Report.AppendLine("PASS stage "+stage+": entry-only warning, right-edge arrival/band, X damage/cooldown/pause, looping BossChunk, all forms, final defeat, frozen camera, full player exit, authored StageTransition.");
                    stage++;step=stage<=4?1:11;
                }
            }
            else if(step==11&&s.StageIndex==5&&s.State==JourneyState.Introduction&&s.Course!=null&&player!=null&&player.Profile==s.Profile) {
                s.UI.CurrentView.GetComponent<JourneyStageIntroductionView>()?.Cancel();s.BeginStage();
                player.DebugInvulnerable=true;s.Events.enabled=false;Require(!s.Course.HasBossArena&&s.Boss==null,"Old age unexpectedly has Boss");
                Require(s.Course.SeekProgress(.995f),"Cannot seek old-age finish");Time.timeScale=12;step=12;
            }
            else if(step==12&&s.State==JourneyState.Ending) {
                Require(s.Run.finished&&s.HasPlayerExitedScreen,"Old age ending before exit");
                Require(!player.gameObject.activeSelf,"Departed player still visible under ending panel");
                Require(s.UI.CurrentView.screen==JourneyScreenId.StageIntroduction,"Ending did not reuse StageIntroduction");
                Require(s.UI.CurrentView.title.text=="你成功走过这一生"&&!string.IsNullOrWhiteSpace(s.UI.CurrentView.body.text),"Ending copy wrong");
                Report.AppendLine("PASS automatic next-stage loads and peaceful old-age offscreen exit, StageIntroduction ending title/description.");
                step=14;
            }
            else if(step==14&&s.UI.IsStageIntroductionPresenting&&s.UI.CurrentView.GetComponent<JourneyStageIntroductionView>().Elapsed>.8f) {
                Require(s.UI.CurrentView.title.rectTransform.localScale.x>.95f,"Ending title pop-in stayed hidden");
                Capture("old-age-ending");s.ReturnToMenu();step=13;
            }
            else if(step==13&&s.State==JourneyState.Menu) {
                Require(s.Boss==null&&!s.UI.BossWarningView.gameObject.activeSelf,"Stale Boss/warning on menu");
                Finish(true,"BOSS ARENA PASSED\n"+Report);
            }
        } catch(Exception e) { Finish(false,"Stage "+stage+" step "+step+"\n"+e); }
    }
    static void Capture(string name) {
        var camera=Camera.main;if(camera==null)return;
        var previous=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(1280,720,24);
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var canvases=UnityEngine.Object.FindObjectsOfType<Canvas>().Where(c=>c.isActiveAndEnabled&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        var canvasCameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();
        try {
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;}
            Canvas.ForceUpdateCanvases();camera.targetTexture=target;camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        }
        finally {
            camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);
            for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=canvasCameras[i];canvases[i].planeDistance=distances[i];}
            Canvas.ForceUpdateCanvases();
        }
    }
    static void Require(bool value,string message) {if(!value)throw new Exception(message);}
    static void Finish(bool passed,string message) {
        SessionState.SetBool(Key,false);Time.timeScale=1;File.WriteAllText(Path.Combine(Output,"validation.txt"),message);
        if(passed)Debug.Log(message);else Debug.LogError(message);EditorApplication.Exit(passed?0:1);
    }
}
