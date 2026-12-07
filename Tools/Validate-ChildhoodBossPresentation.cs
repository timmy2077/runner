using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Read/configure the isolated copy only; never saves changes to the user's project.
[InitializeOnLoad]
public static class ChildhoodBossPresentationValidation
{
    const string Key="ChildhoodBossPresentationQA";
    static string Output=>SessionState.GetString(Key+".Output","");
    static int step,stage=1,aspectCase,health;
    static double began,realAt;
    static float ready,previousY;
    static Vector3 exitCamera;
    static string failure;
    static readonly StringBuilder Report=new StringBuilder();
    static readonly Vector2Int[] Sizes={new Vector2Int(1600,900),new Vector2Int(2340,1080),new Vector2Int(2400,1080)};
    static ChildhoodBossPresentationValidation()
    {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Key,false)&&(t==LogType.Error||t==LogType.Exception))failure=m+"\n"+s;};
    }
    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode&&Directory.GetParent(Application.dataPath).Name=="StageMapCleanupQA","Use isolated QA only.");
            var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-bossPresentationOutput")+1]);
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Start 2.unity");
            var source=UnityEngine.Object.FindObjectOfType<ChunkSpawner>();var before=JourneyChunkLayout.Build(source,0);
            Require(before!=null&&source.bossRevealProgress==.25f&&source.bossRevealInsideScreen,"Childhood appearance point not configured.");
            SessionState.SetInt(Key+".OrdinaryCount",before.Count);
            // Reproduce the user's duplicate BossChunk in an ordinary group. All consumers must ignore it.
            source.difficultyLevels=source.difficultyLevels.Concat(new[]{new ChunkSpawner.ChunkDifficulty{chunks=new[]{source.bossChunk,source.bossChunk},appearanceCount=3}}).ToArray();
            var after=JourneyChunkLayout.Build(source,0);
            Require(after.Count==before.Count&&Mathf.Abs(after.TotalDistance-before.TotalDistance)<.001f,"Duplicate BossChunk extended ordinary layout.");
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene); // QA project only.
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            double real=EditorApplication.timeSinceStartup;if(began==0)began=real;
            Require(real-began<210,"Timeout stage="+stage+" step="+step);Require(failure==null,failure);
            Time.captureFramerate=60;
            var s=LifeJourneySession.Instance;var p=PlayerController.Instance;if(s==null)return;
            if(Camera.main!=null)Camera.main.aspect=stage==1?(float)Sizes[Mathf.Min(aspectCase,2)].x/Sizes[Mathf.Min(aspectCase,2)].y:16f/9;
            if(stage==1&&p!=null&&step>=2&&step<=12)p.SetTouchStop(true);
            if(step==0){Require(s.DebugEnterStage(1),"Cannot enter Childhood.");step=1;return;}
            if(step==1&&s.State==JourneyState.Introduction&&s.StageIndex==1&&s.Course!=null&&p!=null)
            {
                Begin(s,p);Require(s.Course.HasBossArena,"Missing Childhood Boss arena.");
                Require(s.Course.SegmentCount==SessionState.GetInt(Key+".OrdinaryCount",-1),"Runtime catalogue counted duplicate BossChunk.");
                Require(Mathf.Abs(s.Course.BossRevealX-s.Course.BossStartX-(s.Course.TotalDistance-(s.Course.BossStartX-s.Course.StartX))*.25f)<.002f,"Reveal X is not first-arena quarter.");
                Require(s.Course.SeekProgress(s.Course.ProgressInSegment(s.Course.SegmentCount,0)+.00001f),"Cannot seek first BossChunk entry.");p.SetTouchStop(true);step=2;return;
            }
            if(step==2&&s.Encounter.State==JourneyEncounterState.Warning)
            {
                Require(s.Boss==null&&s.UI.BossWarningView.gameObject.activeSelf,"Entry warning failed.");
                s.TogglePause();realAt=real;step=3;return;
            }
            if(step==3&&real-realAt>.2)
            {
                Require(s.State==JourneyState.Paused&&s.Boss==null,"Paused warning spawned Boss.");s.ResumeAfterEvent();
                ready=Time.time+s.Course.BossWarningSeconds+.15f;step=4;return;
            }
            if(step==4&&Time.time>=ready)
            {
                Require(s.Boss==null&&!s.UI.BossWarningView.gameObject.activeSelf,"Warning did not hide while waiting for reveal position.");
                MoveX(p,s.Course.BossRevealX-.04f);ready=Time.time+.12f;step=5;return;
            }
            if(step==5&&Time.time>=ready)
            {
                Require(s.Boss==null,"Boss appeared before arena quarter.");MoveX(p,s.Course.BossRevealX+.01f);ready=Time.time+.08f;step=6;return;
            }
            if(step==6&&Time.time>=ready&&s.Boss!=null)
            {
                Require(s.Course.IsAtBossRevealPoint,"Boss appeared outside reveal point.");
                var view=s.Boss.Actor.Presentation;
                Require(Mathf.Abs(view.VisualHeight-4.4f)<.001f&&view.FlipX&&view.Renderer.transform.lossyScale.x<0,"Twofold height/mirrored animated mount failed.");
                if(!(view.VisibleBounds.size.y>4.0f&&view.VisibleBounds.size.y<4.8f))Capture("height-diagnostic",Sizes[0]);
                Require(view.VisibleBounds.size.y>4.0f&&view.VisibleBounds.size.y<4.8f,"Actual on-screen sprite not 2x height: bounds="+view.VisibleBounds+" sprite="+view.Renderer.sprite.name);
                Require(Right(s)>.94f&&Right(s)<.96f,"Boss not immediately visible at 5% right margin.");
                Report.AppendLine("PASS Childhood first arena quarter: no early spawn, finished/paused warning, duplicate catalogue ignored, immediately visible 4.4-high mirrored actor.");
                ready=Time.time+.08f;step=7;return;
            }
            if(step==7&&Time.time>=ready)
            {
                Require(Mathf.Abs(Right(s)-.95f)<.008f,"Right edge failed for aspect "+aspectCase+": "+Right(s));
                Capture("childhood-boss-"+Sizes[aspectCase].x+"x"+Sizes[aspectCase].y,Sizes[aspectCase]);
                if(++aspectCase<3){ready=Time.time+.08f;return;}
                previousY=s.Boss.transform.position.y;s.Boss.Definition.rightEdgeInset=.1f;s.Boss.Definition.verticalOffset=.4f;
                ready=Time.time+.1f;step=8;return;
            }
            if(step==8&&Time.time>=ready)
            {
                Require(Mathf.Abs(Right(s)-.9f)<.008f,"Right margin inspector control not applied.");
                Require(s.Boss.transform.position.y>previousY+.32f&&s.Boss.transform.position.y<previousY+.48f,"Vertical offset inspector control not applied.");
                s.Boss.Definition.rightEdgeInset=.05f;s.Boss.Definition.verticalOffset=0;ready=Time.time+.1f;step=9;return;
            }
            if(step==9&&Time.time>=ready&&s.Boss.CanTakeHit)
            {
                health=s.Boss.Health;p.TryAttack();p.TryAttack();Require(s.Boss.Health==health-1,"X damage/cooldown changed.");
                health=s.Boss.Health;s.TogglePause();realAt=real;step=10;return;
            }
            if(step==10&&real-realAt>.2)
            {
                p.TryAttack();Require(s.Boss.Health==health&&s.State==JourneyState.Paused,"Paused attack accepted.");
                s.ResumeAfterEvent();ready=Time.time+.1f;step=11;return;
            }
            if(step==11&&Time.time>=ready&&s.Boss.CanTakeHit)
            {
                Report.AppendLine("PASS visible right edge at 16:9 / 19.5:9 / 20:9; adjustable inset and vertical offset; X cooldown and pause.");
                s.Boss.TakeHit(int.MaxValue);Require(s.EncounterResolved&&s.IsStageExiting&&Camera.main.GetComponent<CameraFollow>().IsExitLocked,"Victory/exit changed.");
                exitCamera=Camera.main.transform.position;Time.timeScale=4;step=13;return;
            }
            if(step==13)
            {
                Require(Camera.main.transform.position==exitCamera,"Exit camera moved.");
                if(s.State!=JourneyState.Transition)return;
                Require(s.HasPlayerExitedScreen,"Transition opened before full player exit.");
                Report.AppendLine("PASS enlarged Childhood Boss defeated; frozen camera, full player exit and real transition retained.");
                stage=2;Require(s.DebugEnterStage(stage),"Cannot enter next regression stage.");step=20;return;
            }
            if(step==20&&s.StageIndex==stage&&s.State==JourneyState.Introduction&&s.Course!=null&&p!=null)
            {
                Begin(s,p);Require(s.Course.HasBossArena&&s.Course.BossRevealProgress==0&&!s.Course.BossRevealInsideScreen,"Other stage entrance defaults changed.");
                Require(!s.Encounter.Definition.anchorToRightEdge&&s.Encounter.Definition.boss.forms.All(f=>!f.flipX),"Other stage display config changed.");
                Require(s.Course.SeekProgress(s.Course.ProgressInSegment(s.Course.SegmentCount,0)+.00001f),"Cannot enter regression arena.");p.SetTouchStop(true);step=21;return;
            }
            if(step==21&&s.Boss!=null)
            {
                Require(s.Boss.Phase==JourneyDemonPhase.Arriving&&Camera.main.WorldToViewportPoint(s.Boss.transform.position).x>1,"Other stage no longer enters from right outside.");step=22;return;
            }
            if(step==22&&s.Boss!=null&&s.Boss.CanTakeHit)
            {
                float x=Camera.main.WorldToViewportPoint(s.Boss.transform.position).x;var d=s.Boss.Definition;
                Require(x>=d.viewportMinX-.03f&&x<=d.viewportMaxX+.03f,"Other stage activity band changed.");
                Report.AppendLine("PASS stage "+stage+": original right-outside entry, viewport band, original form size/orientation settings retained.");
                if(++stage<=4){Require(s.DebugEnterStage(stage),"Cannot enter regression stage.");step=20;return;}
                Finish(true,"CHILDHOOD BOSS PRESENTATION PASSED\n"+Report);
            }
        }
        catch(Exception e){Finish(false,"Stage="+stage+" step="+step+"\n"+e);}
    }
    static void Begin(LifeJourneySession s,PlayerController p)
    {
        s.Events.ClearRuntime();s.Events.enabled=false;p.DebugInvulnerable=true;s.UI.CurrentView.GetComponent<JourneyStageIntroductionView>()?.Cancel();s.BeginStage();p.SetTouchStop(true);
    }
    static void MoveX(PlayerController p,float x){var body=p.GetComponent<Rigidbody2D>();body.velocity=Vector2.zero;body.position=new Vector2(x,body.position.y);Physics2D.SyncTransforms();}
    static float Right(LifeJourneySession s){var bounds=s.Boss.Actor.Presentation.VisibleBounds;return Camera.main.WorldToViewportPoint(new Vector3(bounds.max.x,bounds.center.y,0)).x;}
    static void Capture(string name,Vector2Int size)
    {
        var camera=Camera.main;var previous=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(size.x,size.y,24);
        var image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
        var canvases=UnityEngine.Object.FindObjectsOfType<Canvas>().Where(c=>c.isActiveAndEnabled&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
        var oldCameras=canvases.Select(c=>c.worldCamera).ToArray();var oldDistances=canvases.Select(c=>c.planeDistance).ToArray();
        try
        {
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;}
            Canvas.ForceUpdateCanvases();camera.targetTexture=target;camera.Render();RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(image);
            for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=oldCameras[i];canvases[i].planeDistance=oldDistances[i];}
            Canvas.ForceUpdateCanvases();
        }
    }
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    static void Finish(bool ok,string message)
    {
        SessionState.SetBool(Key,false);Time.timeScale=1;File.WriteAllText(Path.Combine(Output,"validation.txt"),message);
        if(ok)Debug.Log(message);else Debug.LogError(message);EditorApplication.Exit(ok?0:1);
    }
}
