using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ButtonSwitchSoundValidation
{
    const string Key="ButtonSwitchSoundQA";
    static string Output=>SessionState.GetString(Key+".Output","");
    static int step;
    static double began;
    static string failure;
    static ButtonSwitchSoundValidation()
    {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Key,false)&&(t==LogType.Exception||t==LogType.Error))failure=m+"\n"+s;};
    }
    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode&&Directory.GetParent(Application.dataPath).Name=="AudioIntegrationQA","Use isolated project only.");
            var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-buttonSoundOutput")+1]);
            int count=0;
            foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs/UI"}))
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                foreach(var button in prefab.GetComponentsInChildren<Button>(true))
                {
                    Require(button.GetComponents<JourneyButtonClickSound>().Length==1,"Missing/duplicate click binding: "+prefab.name+"/"+button.name);count++;
                }
            }
            Require(count>=100,"Too few covered buttons.");
            var settings=JourneyAudioSettings.Load();var sound=settings.Find("UI_Click");
            Require(sound!=null&&sound.clip!=null&&sound.domain==JourneyAudioSettings.Domain.Interface&&!sound.loop,"Switch clip not usable in paused UI.");
            Require(sound.clip.channels==1&&sound.clip.frequency==44100&&sound.clip.samples==4630,"Wrong switch PCM format/duration.");
            SessionState.SetInt(Key+".Count",count);SessionState.SetBool(Key,true);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static int ClickVoices()=>JourneyAudio.Instance.GetComponentsInChildren<AudioSource>().Count(s=>s.isPlaying&&s.clip==JourneyAudio.Instance.Settings.Find("UI_Click").clip);
    static void Click(Button button,bool submit=false)
    {
        Require(button!=null&&button.IsActive()&&button.IsInteractable(),"Button unavailable.");
        JourneyAudio.Instance.StopAll();
        if(submit)ExecuteEvents.Execute(button.gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);
        else ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
        Require(ClickVoices()==1,"Accepted click did not emit exactly one switch voice: "+button.name);
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(began==0)began=EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup-began<100,"Timeout at step "+step);Require(failure==null,failure);
            var session=LifeJourneySession.Instance;var audio=JourneyAudio.Instance;if(session==null||audio==null)return;
            var ui=session.UI;
            if(step==0&&session.State==JourneyState.Menu)
            {
                var menu=ui.CurrentView;Click(menu.Find(JourneyUIAction.Settings).button);
                Require(ui.CurrentView.screen==JourneyScreenId.SettingsPanel,"Settings interaction changed.");
                var settings=ui.CurrentView.GetComponent<JourneySettingsView>();Click(settings.manual);
                Require(settings.infoPanel.activeSelf,"Manual did not open.");Click(settings.closeInfo,true);
                Require(!settings.infoPanel.activeSelf,"Submit did not close manual.");
                // Disabled buttons reject pointer input before our listener is invoked.
                audio.StopAll();settings.manual.interactable=false;
                ExecuteEvents.Execute(settings.manual.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
                Require(ClickVoices()==0&&!settings.infoPanel.activeSelf,"Disabled button emitted sound or ran action.");settings.manual.interactable=true;
                // Sound volume follows effects, while music volume remains independent.
                float music=ui.MusicVolume;ui.SetEffectsVolume(.4f);audio.StopAll();Click(settings.manual);
                var voice=audio.GetComponentsInChildren<AudioSource>().Single(s=>s.isPlaying&&s.clip==audio.Settings.Find("UI_Click").clip);
                Require(Mathf.Abs(voice.volume-audio.Settings.masterVolume*audio.Settings.Find("UI_Click").volume*.4f)<.001f&&ui.MusicVolume==music,"Volume mixing changed.");
                Click(settings.closeInfo);Click(ui.CurrentView.Find(JourneyUIAction.Back).button,true);
                Require(ui.CurrentView.screen==JourneyScreenId.MainMenu,"Back did not return to menu.");
                Require(session.DebugEnterStage(1),"Cannot enter childhood.");step=1;return;
            }
            if(step==1&&session.State==JourneyState.Introduction&&session.Course!=null&&PlayerController.Instance!=null)
            {
                PlayerController.Instance.DebugInvulnerable=true;session.UI.CurrentView.GetComponent<JourneyStageIntroductionView>()?.Cancel();session.BeginStage();
                session.TogglePause();Require(Time.timeScale==0,"Game not paused.");ui.ShowSettings();
                var settings=ui.CurrentView.GetComponent<JourneySettingsView>();Click(settings.manual);
                Require(Time.timeScale==0&&ClickVoices()==1,"Paused UI switch sound failed.");
                // Disabling effects silences the common click and leaves the button action functional.
                audio.Settings.effectsEnabled=false;audio.StopAll();settings.closeInfo.onClick.Invoke();
                Require(ClickVoices()==0&&!settings.infoPanel.activeSelf,"Effects toggle or button behaviour failed.");audio.Settings.effectsEnabled=true;
                Finish(true,"BUTTON SWITCH SOUND PASSED: "+SessionState.GetInt(Key+".Count",0)+" prefab buttons including inherited slots; PCM switch clip; pointer/submit clicks; exactly one switch voice; disabled button rejection; menu/settings/back actions; paused UI audio; effects volume and mute; music independent.\n");
            }
        }
        catch(Exception e){Finish(false,"Step="+step+"\n"+e);}
    }
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    static void Finish(bool ok,string message)
    {
        SessionState.SetBool(Key,false);Time.timeScale=1;File.WriteAllText(Path.Combine(Output,"validation.txt"),message);
        if(ok)Debug.Log(message);else Debug.LogError(message);EditorApplication.Exit(ok?0:1);
    }
}
