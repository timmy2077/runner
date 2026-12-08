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
            Check(!view.gameObject.activeSelf && view.icon.sprite==null && !view.icon.enabled,"Prefab hidden without default weapon");
            Check(view.cooldownSeconds==5,"Existing cooldown duration");
            Check(group.GetComponent<HorizontalLayoutGroup>().childAlignment==TextAnchor.MiddleRight,"Right aligned authored layout");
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
                    Stage(session,i); skill.UseSkill(); skill.StartCooldown();
                    Check(!skill.gameObject.activeSelf && !skill.HasSelectedRoute && skill.icon.sprite==null,"Ordinary form hidden "+i);
                    Check(clicks==0 && skill.RemainingCooldown==0,"Ordinary form cannot activate "+i);
                }
                Stage(session,2);
                JourneyFlashcardCollection.UnlockAllConfiguredForTesting(session.Settings,session.Events.Routes.Settings);
                var debug=session.GetComponent<JourneyDebugTools>(); Check(debug!=null,"F8 tools present");
                debug.SetAllSkillsUnlocked(true);session.UI.RefreshRouteSkill();
                Check(!skill.gameObject.activeSelf,"Collection and F8 unlock do not select route");debug.SetAllSkillsUnlocked(false);
                session.Events.Routes.Apply(new LifeEventOption{benefit=LifeBenefit.Protection,benefitAmount=1},(LifeStage)2);
                session.UI.RefreshRouteSkill();Check(!skill.gameObject.activeSelf,"Non-route benefit stays hidden");
                Capture(session.UI.HUDView,"ordinary-no-skill.png",1600,900);
                var routes=session.Events.Routes.Settings.routes;Check(routes.Length==12,"Twelve configured routes");
                foreach(var route in routes){
                    Stage(session,(int)route.stage);Check(!skill.gameObject.activeSelf,"Before choice "+route.routeId);
                    Choose(session,route);
                    Check(skill.gameObject.activeInHierarchy && skill.HasSelectedRoute,"Inactive button reactivated "+route.routeId);
                    var source=route.collectionCard.itemIcon;
                    Check(source!=null && source.enabled && source.sprite!=null,"Configured weapon "+route.routeId);
                    Check(skill.icon.enabled && skill.icon.sprite==source.sprite && AssetDatabase.GetAssetPath(source.sprite).EndsWith("Weapon.png"),"Exact card weapon "+route.routeId);
                }
                Stage(session,(int)routes[0].stage);Choose(session,routes[0]);
                group.Find("JumpButton").gameObject.SetActive(true);group.Find("SlideButton").gameObject.SetActive(true);
                Canvas.ForceUpdateCanvases();
                var jumpAt=group.Find("JumpButton").localPosition;var slideAt=group.Find("SlideButton").localPosition;
                Capture(session.UI.HUDView,"route-weapon-1600x900.png",1600,900);
                Capture(session.UI.HUDView,"route-weapon-2400x1080.png",2400,1080);
                var sourceIcon=routes[0].collectionCard.itemIcon;var saved=sourceIcon.sprite;
                try{
                    sourceIcon.sprite=null;skill.Refresh();Check(!skill.icon.enabled && skill.icon.sprite==null,"Missing weapon has no default fallback");
                    sourceIcon.sprite=saved;sourceIcon.enabled=false;skill.Refresh();Check(!skill.icon.enabled,"Disabled source respected");
                }finally{sourceIcon.sprite=saved;sourceIcon.enabled=true;skill.Refresh();}
                skill.GetComponent<Button>().onClick.Invoke();skill.UseSkill();
                Check(clicks==1 && !skill.GetComponent<Button>().interactable,"One event; repeated use blocked");
                Check(skill.cooldownFill.gameObject.activeSelf && skill.cooldownText.text=="5","Cooldown starts with seconds");
                Choose(session,routes[0]);Check(skill.RemainingCooldown==5,"Same route reapply retains cooldown");
                Choose(session,routes[1]);Check(skill.RemainingCooldown==0 && skill.icon.sprite==routes[1].collectionCard.itemIcon.sprite,"Different route resets timer and weapon");
                Choose(session,routes[0]);skill.StartCooldown();
                typeof(JourneyStageSkillButtonView).GetField("remainingCooldown",Private).SetValue(skill,2.5f);skill.Refresh();
                Check(Mathf.Abs(skill.cooldownFill.fillAmount-.5f)<.001f && skill.cooldownText.text=="3","Half circle and rounded seconds");
                Capture(session.UI.HUDView,"cooldown-1600x900.png",1600,900);
                session.UI.ShowHUD();Check(skill.RemainingCooldown==2.5f,"Reopening same stage retains timer");
                session.TogglePause();skill.Refresh();skill.UseSkill();
                Check(clicks==1 && !skill.GetComponent<Button>().interactable,"Paused use blocked");
                float before=skill.RemainingCooldown;Call(skill,"Update");Check(skill.RemainingCooldown==before,"Pause freezes timer");
                Call(session,"SetState",JourneyState.Playing);session.UI.ShowHUD();tutorial.enabled=false;
                group.Find("JumpButton").gameObject.SetActive(true);group.Find("SlideButton").gameObject.SetActive(true);
                session.Events.Routes.ResetForStage();session.UI.RefreshRouteSkill();Canvas.ForceUpdateCanvases();
                Check(!skill.gameObject.activeSelf && skill.icon.sprite==null && skill.RemainingCooldown==0,"Reset clears button, stale weapon and timer");
                Check(Vector3.Distance(group.Find("JumpButton").localPosition,jumpAt)<.01f && Vector3.Distance(group.Find("SlideButton").localPosition,slideAt)<.01f,"Jump and slide stay in place when skill hidden: "+jumpAt+" / "+group.Find("JumpButton").localPosition+"; "+slideAt+" / "+group.Find("SlideButton").localPosition);
                Choose(session,routes[0]);Set(session,"StageIndex",5);session.UI.RefreshRouteSkill();Check(!skill.gameObject.activeSelf,"Stale route for different stage stays hidden");
                Stage(session,(int)routes[0].stage);Choose(session,routes[0]);
                skill.cooldownSeconds=.08f;skill.ResetCooldown();skill.Refresh();skill.UseSkill();
                Check(clicks==2,"Reset permits next activation");
                waitAt=EditorApplication.timeSinceStartup;step=1;return;
            }
            if(step==1 && EditorApplication.timeSinceStartup-waitAt>.3){
                skill.Refresh();Check(skill.RemainingCooldown==0 && skill.GetComponent<Button>().interactable,"Timer expires and restores click");
                Check(!skill.cooldownFill.gameObject.activeSelf && !skill.cooldownText.gameObject.activeSelf,"Ready hides overlays");
                skill.gameObject.SetActive(false);skill.gameObject.SetActive(true);skill.UseSkill();Check(clicks==3,"Re-enable does not duplicate listeners");
                skill.cooldownSeconds=5;skill.StartCooldown();Stage(session,3);Check(!skill.gameObject.activeSelf && skill.RemainingCooldown==0,"New stage/life hides skill and resets cooldown");
                var size=skill.icon.rectTransform.sizeDelta=new Vector2(72,74);skill.Refresh();Check(skill.icon.rectTransform.sizeDelta==size,"Inspector layout remains authored");
                Finish(true,"ROUTE SKILL PASS: "+checks+" assertions. Six ordinary forms hidden; twelve exact route weapon icons; F8/collection not a route; inactive node reactivation; Radial360 cooldown, pause, expiry, route/stage reset; authored layout preserved; four screenshots. Android device not tested.");
            }
        }catch(Exception e){Finish(false,"step="+step+"\n"+e);}
    }
    static void Stage(LifeJourneySession session,int index)
    {
        session.Events.Routes.ResetForStage();
        Set(session,"Run",new JourneyRunState{stageIndex=index,tutorialUnlockMask=15});
        Set(session,"Profile",session.Settings.stages[index]);Set(session,"StageIndex",index);
        Call(session,"SetState",JourneyState.Playing);session.UI.ShowHUD();session.UI.ControlTutorial.enabled=false;
    }
    static void Choose(LifeJourneySession session,JourneyRouteDefinition route)
    {
        Check(session.Events.Routes.Apply(new LifeEventOption{routeId=route.routeId},route.stage),"Applied route "+route.routeId);
        session.UI.RefreshRouteSkill();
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
