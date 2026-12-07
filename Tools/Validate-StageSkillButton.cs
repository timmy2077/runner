using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class StageSkillButtonValidation
{
    const string Key="StageSkillQA";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static int step, checks, clicks;
    static double began, waitAt;
    static JourneyStageSkillButtonView skill;
    static string Output=>SessionState.GetString(Key+".Output","");
    static StageSkillButtonValidation(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        SessionState.SetString(Key+".Output",Environment.GetEnvironmentVariable("JOURNEY_SKILL_OUTPUT"));
        try {
            Check(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name=="AudioIntegrationQA","Isolated project");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/GameHUD.prefab");
            Check(prefab!=null,"HUD imports");
            var group=prefab.transform.Find("TouchControls/ActionButtons");
            Check(group.childCount==3 && group.GetChild(0).name=="SkillButton","Three sibling controls");
            foreach(var name in new[]{"JumpButton","SlideButton"}){
                var node=group.Find(name);Check(node.GetComponent<RectTransform>().sizeDelta==new Vector2(116,116),name+" hit target preserved");
                Check(node.Find("Icon").GetComponent<RectTransform>().sizeDelta==new Vector2(80,80),name+" icon 80x80");
            }
            var view=group.GetChild(0).GetComponent<JourneyStageSkillButtonView>();
            Check(view.stageIcons.Length==6 && view.cooldownSeconds==5,"Stage icons and duration");
            string[] items={"奶瓶","风车","足球","电脑","公文包","拐杖"};
            for(int i=0;i<6;i++)Check(AssetDatabase.GetAssetPath(view.stageIcons[i])=="Assets/Resources/JourneyUI/CardDeck/"+items[i]+".png","Original item "+i);
            Check(view.cooldownFill.type==Image.Type.Filled && view.cooldownFill.fillMethod==Image.FillMethod.Radial360,"Radial360");
            Check(!view.cooldownFill.raycastTarget && !view.cooldownText.raycastTarget,"Overlays do not intercept input");
            Check(view.GetComponent<Button>().onClick.GetPersistentEventCount()==0,"Skill does not reuse jump binding");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying)return;
        try{
            if(began==0)began=EditorApplication.timeSinceStartup;
            if(EditorApplication.timeSinceStartup-began>90)throw new Exception("Timeout at "+step);
            var session=LifeJourneySession.Instance;if(session==null||session.UI==null)return;
            if(step==0){
                session.Events.enabled=false;session.Settings.showTouchControls=true;
                new GameObject("QA Audio Listener").AddComponent<AudioListener>();
                Set(session,"Run",new JourneyRunState{stageIndex=2,tutorialUnlockMask=15});
                Set(session,"Profile",session.Settings.stages[2]);Set(session,"StageIndex",2);
                Call(session,"SetState",JourneyState.Playing);
                session.UI.ShowHUD();
                var tutorial=session.UI.ControlTutorial;tutorial.enabled=false;
                var group=session.UI.HUDView.transform.Find("TouchControls/ActionButtons");
                skill=group.Find("SkillButton").GetComponent<JourneyStageSkillButtonView>();
                group.Find("JumpButton").gameObject.SetActive(true);group.Find("SlideButton").gameObject.SetActive(true);
                skill.onSkillClicked.AddListener(()=>clicks++);
                skill.Refresh();
                for(int i=0;i<6;i++){
                    Set(session,"StageIndex",i);skill.Refresh();
                    Check(skill.icon.sprite==skill.stageIcons[i],"Runtime stage "+i);
                }
                Set(session,"StageIndex",2);skill.Refresh();
                Capture(session.UI.HUDView,"ready-1600x900.png",1600,900);
                Capture(session.UI.HUDView,"ready-2340x1080.png",2340,1080);
                Capture(session.UI.HUDView,"ready-2400x1080.png",2400,1080);
                skill.GetComponent<Button>().onClick.Invoke();skill.UseSkill();
                Check(clicks==1 && !skill.GetComponent<Button>().interactable,"One event; repeated use blocked");
                Check(skill.cooldownFill.gameObject.activeSelf && skill.cooldownText.text=="5","Cooldown starts with seconds");
                typeof(JourneyStageSkillButtonView).GetField("remainingCooldown",Private).SetValue(skill,2.5f);skill.Refresh();
                Check(Mathf.Abs(skill.cooldownFill.fillAmount-.5f)<.001f && skill.cooldownText.text=="3","Half circle and rounded seconds");
                Capture(session.UI.HUDView,"cooldown-1600x900.png",1600,900);
                session.TogglePause();skill.Refresh();skill.UseSkill();
                Check(clicks==1 && !skill.GetComponent<Button>().interactable,"Paused use blocked");
                float before=skill.RemainingCooldown;Call(skill,"Update");Check(skill.RemainingCooldown==before,"Pause freezes timer");
                Call(session,"SetState",JourneyState.Playing);session.UI.ShowHUD();tutorial.enabled=false;
                skill.cooldownSeconds=.08f;skill.ResetCooldown();skill.Refresh();skill.UseSkill();
                Check(clicks==2,"Reset permits next activation");
                waitAt=EditorApplication.timeSinceStartup;step=1;return;
            }
            if(step==1 && EditorApplication.timeSinceStartup-waitAt>.3){
                skill.Refresh();Check(skill.RemainingCooldown==0 && skill.GetComponent<Button>().interactable,"Timer expires and restores click");
                Check(!skill.cooldownFill.gameObject.activeSelf && !skill.cooldownText.gameObject.activeSelf,"Ready hides overlays");
                skill.gameObject.SetActive(false);skill.gameObject.SetActive(true);skill.UseSkill();Check(clicks==3,"Re-enable does not duplicate listeners");
                skill.cooldownSeconds=5;skill.StartCooldown();Set(session,"StageIndex",3);skill.Refresh();Check(skill.RemainingCooldown==0,"New stage resets cooldown");
                var size=skill.icon.rectTransform.sizeDelta=new Vector2(72,74);skill.Refresh();Check(skill.icon.rectTransform.sizeDelta==size,"Inspector layout remains authored");
                Finish(true,"STAGE SKILL PASS: "+checks+" assertions. Real HUD, original six item assets, 80x80 jump/slide icons, Radial360/seconds, cooldown expiry, repeated input, pause, stage reset, re-enable, editable layout; 4 screenshots. Android device not tested.");
            }
        }catch(Exception e){Finish(false,"step="+step+"\n"+e);}
    }
    static void Capture(JourneyScreenView view,string file,int width,int height)
    {
        var camera=Camera.main;if(camera==null){camera=new GameObject("QA Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.transform.position=new Vector3(0,0,-10);}
        var canvas=view.canvas;var mode=canvas.renderMode;var world=canvas.worldCamera;float distance=canvas.planeDistance;
        var rt=RenderTexture.GetTemporary(width,height,24);var prior=camera.targetTexture;var active=RenderTexture.active;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
        try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Output,file),tex.EncodeToPNG());}
        finally{camera.targetTexture=prior;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);canvas.renderMode=mode;canvas.worldCamera=world;canvas.planeDistance=distance;}
    }
    static void Set(object o,string name,object value)=>o.GetType().GetProperty(name).GetSetMethod(true).Invoke(o,new[]{value});
    static void Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,Private).Invoke(o,args);
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    static void Finish(bool ok,string message){SessionState.SetBool(Key,false);Time.timeScale=1;File.WriteAllText(Path.Combine(Output,"validation.txt"),message);if(ok)Debug.Log(message);else Debug.LogError(message);EditorApplication.Exit(ok?0:1);}
}
