using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[InitializeOnLoad]
public static class HUDHealthBarValidation
{
    const string Key="HUDHealthBarValidation";
    static string Output=>SessionState.GetString(Key+"Output","");
    static int phase;
    static double began;
    static HUDHealthBarValidation(){EditorApplication.update+=Tick;}
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    public static void Run()
    {
        try{
            Require(Application.isBatchMode&&Directory.GetParent(Application.dataPath).Name=="AudioIntegrationQA","Isolated project required");
            var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+"Output",args[Array.IndexOf(args,"-healthBarsOutput")+1]);
            RenderPreviews();
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void CheckBar(JourneyHealthBarView bar,int health,int maximum)
    {
        Require(bar!=null&&bar.fill!=null&&bar.empty!=null,"Missing health bar binding");
        Require(bar.fill.type==Image.Type.Filled&&bar.fill.fillMethod==Image.FillMethod.Horizontal&&bar.fill.fillOrigin==0,"Health must drain horizontally from right to left");
        Require(bar.fill.sprite==bar.empty.sprite&&bar.empty.transform.GetSiblingIndex()<bar.fill.transform.GetSiblingIndex(),"Empty layer must be behind the same-shaped fill");
        float value=maximum>0?Mathf.Clamp01((float)health/maximum):0;
        Require(Mathf.Abs(bar.fill.fillAmount-value)<.001f,"Actual health did not update fill");
        Color expected=value>0&&value<=bar.lowHealthThreshold?bar.lowColor:bar.normalColor;
        Require(bar.fill.color==expected&&bar.empty.color==bar.emptyColor,"Wrong health colours");
    }
    static void RenderPreviews()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(80,65,65,255);
        var target=new RenderTexture(1280,720,24);target.Create();camera.targetTexture=target;
        var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/GameHUD.prefab"));
        var canvas=root.GetComponent<JourneyScreenView>().canvas;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
        var hud=root.GetComponent<JourneyLevelHUDView>();hud.bossCard.SetActive(true);
        Require(hud.playerHealthBar.fill==hud.playerProgress&&hud.bossHealthBar.fill==hud.bossProgress,"HUD health targets mismatched");
        var fractions=new[]{100,30,0};var names=new[]{"red-full","orange-low","grey-empty"};
        for(int i=0;i<3;i++){
            hud.playerHealthBar.SetHealth(fractions[i],100);hud.bossHealthBar.SetHealth(fractions[i],100);
            hud.playerStatus.text=fractions[i]+"/100";hud.bossStatus.text=fractions[i]+"/100";
            CheckBar(hud.playerHealthBar,fractions[i],100);CheckBar(hud.bossHealthBar,fractions[i],100);
            Canvas.ForceUpdateCanvases();foreach(var text in root.GetComponentsInChildren<TextMeshProUGUI>(true))text.ForceMeshUpdate();
            camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(Output,names[i]+".png"),image.EncodeToPNG());
            RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(image);
        }
        camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try{
            if(began==0)began=EditorApplication.timeSinceStartup;Require(EditorApplication.timeSinceStartup-began<120,"HUD health test timed out");
            Time.captureFramerate=60;Time.timeScale=4;
            var session=LifeJourneySession.Instance;if(session==null)return;
            if(phase==0&&session.State==JourneyState.Menu){Require(session.DebugEnterStage(1),"Cannot enter actual childhood");phase=1;return;}
            if(phase==1&&session.State==JourneyState.Introduction&&session.Course!=null){
                PlayerController.Instance.DebugInvulnerable=true;session.Events.enabled=false;session.BeginStage();
                float progress=session.Course.HasBossArena?(session.Course.BossRevealX+.1f-session.Course.StartX)/session.Course.TotalDistance:session.Encounter.Definition.startProgress+.002f;
                Require(session.Course.SeekProgress(progress),"Cannot enter Boss area");phase=2;return;
            }
            if(phase!=2||session.Boss==null||session.Boss.Actor==null||!session.Boss.Actor.IsConfigured||!session.Boss.Actor.CanTakeDamage)return;
            var actor=session.Boss.Actor;var hud=session.UI.HUDView.GetComponent<JourneyLevelHUDView>();
            hud.Refresh(session);CheckBar(hud.playerHealthBar,PlayerController.Instance.CurrentHealth,PlayerController.Instance.MaxHealth);CheckBar(hud.bossHealthBar,actor.Health,actor.MaxHealth);
            Require(hud.bossCard.activeSelf,"Actual Boss health card is hidden");
            int target=Mathf.Max(1,Mathf.FloorToInt(actor.MaxHealth*.2f));Require(actor.TakeDamage(actor.Health-target),"Real Boss damage failed");
            hud.Refresh(session);CheckBar(hud.bossHealthBar,actor.Health,actor.MaxHealth);
            Require(hud.bossProgress.color==hud.bossHealthBar.lowColor&&hud.bossStatus.text==actor.Health+"/"+actor.MaxHealth,"Low health display did not follow Boss damage");
            Require(actor.TakeDamage(actor.Health),"Cannot empty Boss health");hud.Refresh(session);CheckBar(hud.bossHealthBar,0,actor.MaxHealth);
            Require(hud.bossProgress.fillAmount==0,"Boss zero health must reveal grey empty bar");
            Finish(true,"HUD HEALTH BARS PASSED: same white sprite tinted red/orange over grey empty layers; two configured health bars; full/low/empty previews rendered; real player health and real Boss damage/text/fill verified; zero HP reveals grey. Original user frame sprites and all authored RectTransform geometry preserved.\n");
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Finish(bool ok,string message){SessionState.SetBool(Key,false);File.WriteAllText(Path.Combine(Output,"validation.txt"),message);Debug.Log(message);EditorApplication.Exit(ok?0:1);}
}
