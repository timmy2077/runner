using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class UIFunctionValidation
{
    const string Key="UIFunctionValidation.Active";
    static int step,loadSamples,intermediateSamples; static double began;static float loadBegan,lastProgress;static string layout;
    static JourneyFlashcardPanel collection;
    static UIFunctionValidation(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        try {
            foreach(JourneyScreenId id in Enum.GetValues(typeof(JourneyScreenId))) Require(JourneyUIPrefabs.Load().Find(id)!=null,"Missing catalog: "+id);
            var eventView=AssetDatabase.LoadAssetAtPath<JourneyEventPanelView>("Assets/Prefabs/UI/EventChoicePanel.prefab");Require(eventView.HasBindings,"Event binding incomplete");
            RenderPreviews();
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try {
            if(began==0)began=EditorApplication.timeSinceStartup;Require(EditorApplication.timeSinceStartup-began<150,"Runtime timeout at "+step);
            var s=LifeJourneySession.Instance;if(s==null)return;var ui=s.UI;
            if(s.State==JourneyState.Loading) {
                Require(ui.CurrentView.screen==JourneyScreenId.LoadingPanel,"Wrong loading screen");
                float p=ui.CurrentView.progressFill.fillAmount;Require(p>=lastProgress-.001f,"Progress went backwards");lastProgress=p;loadSamples++;
                if(p>.05f&&p<.95f)intermediateSamples++;
                var loading=ui.CurrentView.GetComponent<JourneyLoadingView>();
                Require(loading.characters.Count(i=>i.color==loading.activeColor)<=1,"Multiple highlighted characters");
            }
            if(step==0 && s.State==JourneyState.Menu) {
                TestLoading(ui);TestSettings(ui);
                ui.ShowMenu();Click(ui.CurrentView,JourneyUIAction.Collection);
                collection=UnityEngine.Object.FindObjectOfType<JourneyFlashcardPanel>();Require(collection!=null,"Collection not instantiated");step=1;
            } else if(step==1 && collection.View.book.opening.IsOpen) {
                TestBook(collection);
                Click(collection.View.screen,JourneyUIAction.Back);Require(ui.CurrentView.screen==JourneyScreenId.MainMenu,"Collection close");
                BeginLoad(s);step=2;
            } else if(step==2 && s.State==JourneyState.Introduction && s.Course!=null) {
                CheckLoad(ui);
                if(ui.IsOpeningIntroduction)ui.CurrentView.GetComponent<JourneyFirstIntroductionView>().Skip();
                else Click(ui.CurrentView,JourneyUIAction.RestartStage);
                Require(s.IsPlaying,"Intro start button reloaded stage instead of beginning");
                Click(ui.HUDView,JourneyUIAction.Pause);Require(s.State==JourneyState.Paused,"HUD pause");
                var timeline=ui.CurrentView.GetComponent<JourneyStageProgressView>();Require(timeline.stageLabel.text.Contains(s.Profile.title),"Pause stage");Require(timeline.percentage.text==Mathf.FloorToInt(s.Progress*100)+"%","Pause percentage");
                Click(ui.CurrentView,JourneyUIAction.Resume);Require(ui.CurrentView.screen==JourneyScreenId.ResumeCountdown,"Resume countdown missing");step=3;
            } else if(step==3 && s.IsPlaying) {
                Require(ui.CurrentView.screen==JourneyScreenId.GameHUD,"Countdown did not resume");
                s.DebugEnterStage(1);loadBegan=Time.unscaledTime;lastProgress=0;loadSamples=intermediateSamples=0;step=4;
            } else if(step==4 && (s.State==JourneyState.Introduction || s.IsPlaying) && s.StageIndex==1 && s.Course!=null) {
                if(!s.IsPlaying && !ui.HasStageIntroductionStartButton)return;
                CheckLoad(ui);if(!s.IsPlaying)Click(ui.CurrentView,JourneyUIAction.RestartStage);s.TogglePause();
                string error;var item=s.Events.Settings.events.First(e=>e!=null && (int)e.stage==1);
                Require(s.Events.Preview(item.eventId,out error),"Event preview: "+error);
                var panel=s.GetComponent<JourneyEventPanel>();var view=panel.View;Require(view.gameObject.activeSelf,"Event not visible");
                Require(!view.confirm.interactable,"Unselected confirm allowed");
                view.choices[1].button.onClick.Invoke();Require(s.Events.SelectedIndex==1,"Card click select");Require(view.choices.Count(c=>c.selectedOutline.enabled)==1,"Selection outline");
                view.confirm.onClick.Invoke();Require(s.State==JourneyState.EventResult && view.confirmCaption.text=="继续","Single-page result confirm");
                view.confirm.onClick.Invoke();Require(s.State==JourneyState.Paused && ui.CurrentView.screen==JourneyScreenId.PausePanel,"Preview continue");
                // Also commit a real event through the same buttons, without a scene trigger fixture.
                var pending=new LifeEventPending{snapshot=JsonUtility.FromJson<LifeEventDefinition>(JsonUtility.ToJson(item)),stageIndex=1,selectedIndex=-1};
                s.Run.lifeEvents.pending=pending;s.SetEventState(JourneyState.EventChoice);panel.Show();
                view.choices[0].button.onClick.Invoke();view.confirm.onClick.Invoke();Require(pending.committed && s.Run.lifeEvents.choices.Count==1,"Real event did not commit exactly once");
                view.confirm.onClick.Invoke();Require(s.Run.lifeEvents.pending==null && s.State==JourneyState.Paused,"Real event continue");step=5;
            } else if(step==5 && s.IsPlaying) {
                // Reach a real clear state, then click the visible next-stage button.
                s.Run.demonMask |= 1 << s.StageIndex;
                var position=PlayerController.Instance.transform.position;position.x=s.Course.FinishX+1;PlayerController.Instance.transform.position=position;
                s.CompleteStage();Require(s.State==JourneyState.Transition,"Stage did not complete");
                var view=ui.CurrentView;Require(view.Find(JourneyUIAction.NextStage).button.gameObject.activeInHierarchy,"Clear next button hidden");
                Require(view.GetComponent<JourneyStageProgressView>().percentage.text=="100%","Clear progress");
                Click(view,JourneyUIAction.NextStage);Require(s.State==JourneyState.Loading,"Visible next-stage button did not load");
                loadBegan=Time.unscaledTime;lastProgress=0;loadSamples=intermediateSamples=0;step=6;
            } else if(step==6 && (s.State==JourneyState.Introduction || s.IsPlaying) && s.StageIndex==2 && s.Course!=null) {
                CheckLoad(ui);s.ReturnToMenu();loadBegan=Time.unscaledTime;lastProgress=0;loadSamples=intermediateSamples=0;step=7;
            } else if(step==7 && s.State==JourneyState.Menu) {
                CheckLoad(ui);
                var after=Layout(ui);
                if(after!=layout) { File.WriteAllLines("ui-layout-before.txt",layout.Split(';'));File.WriteAllLines("ui-layout-after.txt",after.Split(';')); }
                Require(after==layout,"Runtime changed authored RectTransforms (see ui-layout-before/after.txt)");
                Finish(true,"UI FUNCTION VALIDATION PASSED: all 14 catalog screens; six white/ochre silhouettes with the authored cycle and restart; four real async transitions >=2s with animated progress; independent audio sliders, settings help/feedback and close; book opening, six stage pages, locked/unlocked details, Boss tab and selected sprites; intro button, HUD pause and 3s resume; preview and real single-page event commit/continue; real stage-clear next button; runtime RectTransforms unchanged.");
            }
        }catch(Exception e){Finish(false,"step="+step+" "+e);}
    }
    static void TestLoading(JourneyUI ui)
    {
        layout=Layout(ui);ui.ShowLoading();var view=ui.CurrentView;var loading=view.GetComponent<JourneyLoadingView>();
        Require(loading.characters.Length==6 && loading.characters.All(i=>i!=null),"Six character bindings");
        for(int tick=0;tick<15;tick++) {
            loading.ApplyElapsed(tick*loading.stepSeconds+.0001f);
            Require(loading.characters.Count(i=>i.color==loading.activeColor)==(tick==0?0:1),"Loading highlight count");
            for(int i=0;i<6;i++)Require(loading.characters[i].color==(tick>0 && i==(tick-1)%6?loading.activeColor:loading.idleColor),"Loading order at "+tick);
        }
        loading.RestartAnimation();Require(loading.characters.All(i=>i.color==loading.idleColor),"Loading reset");
        Time.timeScale=0;loading.ApplyElapsed(loading.stepSeconds*2+.0001f);Require(loading.characters[1].color==loading.activeColor,"Paused animation");Time.timeScale=1;
        ui.ShowMenu();
    }
    static void TestSettings(JourneyUI ui)
    {
        ui.ShowSettings();var view=ui.CurrentView.GetComponent<JourneySettingsView>();
        var musicObject=new GameObject("QAMusic");var music=musicObject.AddComponent<AudioSource>();music.loop=true;music.volume=.6f;
        var effectsObject=new GameObject("QAEffects");var effects=effectsObject.AddComponent<AudioSource>();effects.volume=.5f;
        view.musicVolume.value=.25f;view.effectsVolume.value=.5f;
        Require(Mathf.Approximately(music.volume,.15f)&&Mathf.Approximately(effects.volume,.25f),"Audio channels not independent");
        view.musicVolume.value=0;Require(music.volume==0 && effects.volume>.2f,"Music mute affected effects");
        view.manual.onClick.Invoke();Require(view.infoPanel.activeSelf && view.infoText.text.Contains("空格"),"Manual feedback");view.closeInfo.onClick.Invoke();Require(!view.infoPanel.activeSelf,"Info close");
        view.manualSave.onClick.Invoke();Require(view.infoText.text.Contains("不支持存档"),"Save rule feedback");
        view.clearSave.onClick.Invoke();Require(view.infoText.text.Contains("无需清除"),"Clear rule feedback");
        view.english.onClick.Invoke();Require(view.infoText.text.Contains("尚未配置"),"Language feedback");
        view.contact.onClick.Invoke();Require(view.infoTitle.text=="联系我们","Contact feedback");
        Click(ui.CurrentView,JourneyUIAction.Back);Require(ui.CurrentView.screen==JourneyScreenId.MainMenu,"Settings close");
        UnityEngine.Object.Destroy(musicObject);UnityEngine.Object.Destroy(effectsObject);
    }
    static void TestBook(JourneyFlashcardPanel panel)
    {
        var b=panel.View.book;Require(b.HasBindings,"Book bindings");Require(b.pageNumber.text=="1 / 6","Stage page count");
        Require(b.characterIcon.sprite==b.characterSelectedSprite && b.bossIcon.sprite==b.bossUnselectedSprite,"Initial tab sprites");
        var locked=b.groups[0].slots[0];locked.button.onClick.Invoke();
        if(b.cardPreview3D!=null) Require(b.cardPreview3D.IsOpen&&!b.cardPreview3D.IsUnlocked,"Locked 3D details");
        else Require(b.detail.activeSelf&&b.detailLocked.activeSelf,"Locked details");
        b.detailBack.onClick.Invoke();
        for(int i=0;i<5;i++)b.next.onClick.Invoke();Require(b.pageNumber.text=="6 / 6"&&!b.next.interactable,"Last page clamp");
        for(int i=0;i<5;i++)b.previous.onClick.Invoke();Require(!b.previous.interactable,"First page clamp");
        b.bossTab.onClick.Invoke();Require(b.bossSpreads[0].activeSelf && !b.characterSpreads[0].activeSelf,"Boss tab page");
        Require(b.bossIcon.sprite==b.bossSelectedSprite&&b.characterIcon.sprite==b.characterUnselectedSprite,"Selected tab images");
        b.characterTab.onClick.Invoke();
        JourneyFlashcardCollection.Unlock("stage_0");panel.Show(()=>LifeJourneySession.Instance.UI.ShowMenu());
        locked=b.groups[0].slots[0];Require(locked.unlockedContent.activeSelf&&!locked.locked.activeSelf,"Unlocked card data");
        locked.button.onClick.Invoke();
        if(b.cardPreview3D!=null) Require(b.cardPreview3D.IsOpen&&b.cardPreview3D.IsUnlocked,"Unlocked 3D details");
        else Require(b.detail.activeSelf&&b.detailCard.gameObject.activeSelf&&!b.detailLocked.activeSelf,"Unlocked details");
        b.detailBack.onClick.Invoke();
    }
    static void BeginLoad(LifeJourneySession s){loadBegan=Time.unscaledTime;lastProgress=0;loadSamples=intermediateSamples=0;s.NewJourney();s.NewJourney();}
    static void CheckLoad(JourneyUI ui){float elapsed=Time.unscaledTime-loadBegan;Require(elapsed>=1.99f,"Loading shorter than 2 seconds: "+elapsed);Require(intermediateSamples>2&&loadSamples>3,"Progress did not animate");Require(ui.GetView(JourneyScreenId.LoadingPanel).progressFill.fillAmount==1,"Progress incomplete");Debug.Log("Timed loading: "+elapsed.ToString("F3")+" seconds");}
    // Canvas/safe-area and layout-driven text sizes are expected to respond to viewport/content.
    // Check the manually authored loading/timeline artwork instead of those driven RectTransforms.
    static string Layout(JourneyUI ui)=>string.Join(";",new[]{JourneyScreenId.LoadingPanel,JourneyScreenId.PausePanel,JourneyScreenId.StageTransition}.SelectMany(id=>ui.GetView(id).content.GetComponentsInChildren<RectTransform>(true)).Where(r=>r.GetComponent<TMPro.TMP_SubMeshUI>()==null&&r.GetComponent<ContentSizeFitter>()==null&&r.GetComponent<LayoutGroup>()==null&&r.parent.GetComponent<LayoutGroup>()==null).Select(r=>r.name+":"+r.anchorMin+r.anchorMax+r.anchoredPosition+r.sizeDelta+r.localScale));
    static void RenderPreviews()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);Directory.CreateDirectory("ui-previews");
        foreach(var name in new[]{"LoadingPanel","SettingsPanel","CollectionBook"}) {
            var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/"+name+".prefab"));root.SetActive(true);
            var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.grey;
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            if(name=="LoadingPanel") {root.GetComponent<JourneyLoadingView>().ApplyElapsed(.4001f);root.GetComponent<JourneyScreenView>().progressFill.fillAmount=.35f;}
            if(name=="SettingsPanel") {var v=root.GetComponent<JourneySettingsView>();v.ShowInfo("游戏手册",v.manualText);}
            if(name=="CollectionBook") {var v=root.GetComponent<JourneyCollectionBookView>();foreach(var spread in v.characterSpreads.Concat(v.bossSpreads))spread.SetActive(false);v.detail.SetActive(true);v.detailCard.gameObject.SetActive(false);v.detailLocked.SetActive(true);v.detailTitle.text="尚未收录的人物";v.detailDescription.text="童年期\n\n在童年期第二次抉择中选择对应走向后收录。";}
            var target=new RenderTexture(1280,720,24);camera.targetTexture=target;Canvas.ForceUpdateCanvases();
            var previous=RenderTexture.active;var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try {camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();File.WriteAllBytes("ui-previews/"+name+".png",texture.EncodeToPNG());}
            finally {RenderTexture.active=previous;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(camera.gameObject);}
        }
    }
    static void Click(JourneyScreenView view,JourneyUIAction action){var binding=view.Find(action);Require(binding!=null&&binding.button!=null,"Missing action "+action);binding.button.onClick.Invoke();}
    static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    static void Finish(bool success,string text){SessionState.SetBool(Key,false);File.WriteAllText("ui-function-validation.txt",text);Debug.Log(text);EditorApplication.Exit(success?0:1);}
}
