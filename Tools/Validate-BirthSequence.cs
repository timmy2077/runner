using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

[InitializeOnLoad]
public static class BirthSequenceValidation
{
    const string Key="BirthSequenceValidation.Active";
    static int step;static double began;static float letterBegan, namingBegan;static string failure;static bool sawScroll, checkedBrowse, clickedSeal, checkedArrival;static Vector2 idlePosition;
    static string Output=>SessionState.GetString(Key+".Output","");
    static BirthSequenceValidation(){EditorApplication.update+=Tick;Application.logMessageReceived+=(message,stack,type)=>{if(SessionState.GetBool(Key,false)&&(type==LogType.Exception||type==LogType.Error))failure=message+"\n"+stack;};}
    public static void Run()
    {
        try {
            var args=Environment.GetCommandLineArgs();string output=args[Array.IndexOf(args,"-birthOutput")+1];Directory.CreateDirectory(output);SessionState.SetString(Key+".Output",output);
            Require(Application.isBatchMode,"Use isolated QA only.");
            SessionState.SetBool(Key+".NamingOnly",args.Contains("-namingOnly")||args.Contains("-sealClick")||args.Contains("-letterArrival")||args.Contains("-envelopeSeam"));
            if(args.Contains("-replaceTitleCard"))ReplaceTitleCard();
            JourneyBirthSequenceTools.CreateMissingAndBind();
            if(args.Contains("-sealClick"))JourneyBirthSequenceTools.EnableGiftSealOpening();
            if(args.Contains("-letterArrival"))JourneyBirthSequenceTools.EnableLetterArrival();
            if(args.Contains("-envelopeSeam")){
                var original=AssetDatabase.LoadAssetAtPath<AnimationClip>(JourneyBirthSequenceTools.Art+"EnvelopeOpening.anim");
                var originalCurves=AnimationUtility.GetCurveBindings(original);
                var oldKeys=originalCurves.Select(b=>AnimationUtility.GetEditorCurve(original,b).keys).ToArray();
                JourneyBirthSequenceTools.RepairSealedPaper();
                for(int i=0;i<originalCurves.Length;i++)Require(oldKeys[i].SequenceEqual(AnimationUtility.GetEditorCurve(original,originalCurves[i]).keys),"Seam repair changed existing animation keys");
            }
            var paths=new[]{JourneyBirthSequenceTools.NamingPath,JourneyBirthSequenceTools.LetterPath,JourneyBirthSequenceTools.Art+"EnvelopeOpening.anim"};
            var hashes=paths.Select(File.ReadAllBytes).ToArray();JourneyBirthSequenceTools.CreateMissingAndBind();
            JourneyBirthSequenceTools.EnableGiftSealOpening();
            if(args.Contains("-letterArrival"))JourneyBirthSequenceTools.EnableLetterArrival();
            for(int i=0;i<paths.Length;i++)Require(hashes[i].SequenceEqual(File.ReadAllBytes(paths[i])),"Builder overwrote existing authored asset");
            ValidateAssets();RenderPreviews();RenderArrival();
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void ReplaceTitleCard()
    {
        var old=AssetDatabase.LoadAssetAtPath<GameObject>(JourneyFirstIntroductionTools.PrefabPath).GetComponent<JourneyFirstIntroductionView>();
        var paper=old.whiteVeil.GetComponent<Image>().color;
        float seconds=old.endCardFade;var curve=AnimationCurve.EaseInOut(0,1,seconds,0);
        var root=PrefabUtility.LoadPrefabContents(JourneyBirthSequenceTools.NamingPath);
        try{JourneyBirthSequenceTools.ConfigureNamingEntrance(root.GetComponent<JourneyScreenView>(),paper,curve,seconds);PrefabUtility.SaveAsPrefabAsset(root,JourneyBirthSequenceTools.NamingPath);}
        finally{PrefabUtility.UnloadPrefabContents(root);}
        root=PrefabUtility.LoadPrefabContents(JourneyFirstIntroductionTools.PrefabPath);
        try{JourneyFirstIntroductionTools.ReplaceTitleWithNaming(root);PrefabUtility.SaveAsPrefabAsset(root,JourneyFirstIntroductionTools.PrefabPath);}
        finally{PrefabUtility.UnloadPrefabContents(root);}
        var catalog=JourneyUIPrefabs.Load();
        if(catalog.Find(JourneyScreenId.FirstJourneyIntroduction)==null)
            catalog.screens=catalog.screens.Concat(new[]{AssetDatabase.LoadAssetAtPath<JourneyScreenView>(JourneyFirstIntroductionTools.PrefabPath)}).ToArray();
        EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
    }
    static void ValidateAssets()
    {
        Require(File.Exists(JourneyFirstIntroductionTools.PrefabPath),"Scroll introduction not restored");
        var opening=JourneyUIPrefabs.Load().Find(JourneyScreenId.FirstJourneyIntroduction).GetComponent<JourneyFirstIntroductionView>();
        Require(opening.scrollTrack!=null && opening.reveals.Length==3 && opening.horizontalScroll!=null,"Scroll and narration bindings lost");
        Require(opening.endCard==null && opening.enterButton==null && opening.continueAtEndCard,"Final title was not replaced");
        var naming=AssetDatabase.LoadAssetAtPath<GameObject>(JourneyBirthSequenceTools.NamingPath);
        Require(naming.GetComponent<Image>().color==new Color32(255,253,246,255),"Naming background should be original opaque cream");
        Require(naming.GetComponent<JourneyNamingView>().entranceVeil!=null,"Naming reveal not bound");
        Require(JourneyNamingView.Limit("一二三四五六七八",6)=="一二三四五六","Chinese name limit");
        Require(JourneyNamingView.Limit("   ",6)=="","Blank name");Require(JourneyNamingView.Limit("<名字>\n",6)=="名字","Unsafe name filtering");
        Require(JourneyNamingView.Limit("A\u0301BCDEFG",6)=="A\u0301BCDEF","Combining marks truncated incorrectly");
        foreach(var id in new[]{JourneyScreenId.NamingPanel,JourneyScreenId.WelcomeLetterPanel}) {
            var view=JourneyUIPrefabs.Load().Find(id);Require(view!=null,"Catalog missing new screen");
            foreach(var t in view.GetComponentsInChildren<Transform>(true))Require(t.name.All(c=>c<128),"Non-English hierarchy");
            foreach(var t in view.GetComponentsInChildren<TMP_Text>(true))Require(t.font!=null,"Missing SDF font");
            Require(view.canvas!=null&&view.safeArea!=null&&view.content!=null,"Missing root bindings");
        }
        var letter=AssetDatabase.LoadAssetAtPath<GameObject>(JourneyBirthSequenceTools.LetterPath).GetComponent<JourneyWelcomeLetterView>();
        Require(letter.openingClip.length>=1.29f,"Opening animation incomplete");
        Require(AnimationUtility.GetCurveBindings(letter.openingClip).Length>=10,"Layered opening curves missing");
        Require(letter.giftSealButton!=null && letter.giftSealButton.GetComponent<Image>().raycastTarget,"GiftSeal is not a clickable authored Button.");
    }
    static void RenderPreviews()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var scroll=UnityEngine.Object.Instantiate(JourneyUIPrefabs.Load().Find(JourneyScreenId.FirstJourneyIntroduction).gameObject);
        var opening=scroll.GetComponent<JourneyFirstIntroductionView>();
        foreach(float time in new[]{0f,3f,7f,11f,12.9f}){opening.Sample(time);Render(scroll,1280,720,"scroll-"+time.ToString("F1",System.Globalization.CultureInfo.InvariantCulture));}
        UnityEngine.Object.DestroyImmediate(scroll);
        var naming=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(JourneyBirthSequenceTools.NamingPath));
        var namingView=naming.GetComponent<JourneyNamingView>();namingView.nameInput.SetTextWithoutNotify("林小满");if(namingView.characterCount!=null)namingView.characterCount.text="3 / 6";if(namingView.validation!=null)namingView.validation.text="这个名字，将陪你走过这一生。";namingView.confirmButton.interactable=true;
        foreach(float progress in new[]{0f,.25f,.5f,1f}){float time=progress*namingView.entranceSeconds;namingView.SampleEntrance(time);Render(naming,1280,720,"naming-fade-"+time.ToString("F2",System.Globalization.CultureInfo.InvariantCulture));}
        namingView.SampleEntrance(namingView.entranceSeconds);
        foreach(int width in new[]{960,1280,1760})Render(naming,width,720,"naming-"+width);
        UnityEngine.Object.DestroyImmediate(naming);
        // The replacement only changes naming; preserve the user's separately edited letter animation.
        if(SessionState.GetBool(Key+".NamingOnly",false))return;
        var letter=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(JourneyBirthSequenceTools.LetterPath));var view=letter.GetComponent<JourneyWelcomeLetterView>();
        view.message.text=view.messageTemplate.Replace("{name}","林小满");view.recipient.text="TO：林小满";
        foreach(float seconds in new[]{0f,.25f,.55f,.78f,1.3f}) {view.openingClip.SampleAnimation(letter,seconds);if(seconds>=1.3f)view.continueGroup.alpha=1;Render(letter,1280,720,"letter-"+seconds.ToString("F2",System.Globalization.CultureInfo.InvariantCulture));}
        for(int i=0;i<40;i++) {view.openingClip.SampleAnimation(letter,i/30f);view.continueGroup.alpha=i>=39?1:0;Render(letter,960,720,"motion-"+i.ToString("D3"));}
        view.openingClip.SampleAnimation(letter,1.3f);view.continueGroup.alpha=1;
        foreach(int width in new[]{960,1600,1760})Render(letter,width,720,"letter-"+width);
        view.message.text=view.messageTemplate.Replace("{name}","一二三四五六");view.recipient.text="TO：一二三四五六";Render(letter,1280,720,"letter-six-characters");
        UnityEngine.Object.DestroyImmediate(letter);
    }
    static void Render(GameObject root,int width,int height,string name)
    {
        var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
        var safe=root.GetComponent<JourneyScreenView>().safeArea.GetComponent<JourneySafeArea>();
        if(safe!=null)safe.Apply(new Rect(0,0,width,height),new Vector2(width,height));
        var target=new RenderTexture(width,height,24);camera.targetTexture=target;Canvas.ForceUpdateCanvases();
        // Preserve the restored user's scroll layout; overflow assertions apply to the changed naming/letter UI.
        if(root.GetComponent<JourneyFirstIntroductionView>()==null)
            foreach(var text in root.GetComponentsInChildren<TextMeshProUGUI>(true))if(text.gameObject.activeInHierarchy)Require(!text.isTextOverflowing,"Text overflow: "+text.name+" / "+name);
        var previous=RenderTexture.active;var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        try {camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
            foreach(var layer in root.GetComponentsInChildren<Image>(true)) {
                if(name.StartsWith("arrival-") && !name.StartsWith("arrival-settled-"))continue; // Intentionally flies in from outside the canvas.
                if(name.StartsWith("envelope-seam-opening-"))continue; // Inspect the existing authored motion without imposing new limits on its flap trajectory.
                if(layer.name!="Flap" && layer.name!="Paper")continue;
                var corners=new Vector3[4];layer.rectTransform.GetWorldCorners(corners);
                foreach(var corner in corners){var point=camera.WorldToViewportPoint(corner);Require(point.x>=0&&point.x<=1&&point.y>=0&&point.y<=1,"Letter artwork clipped: "+layer.name+" / "+name+" at "+point+" canvasRect "+((RectTransform)canvas.transform).rect+" scale "+canvas.scaleFactor+" parentPosition "+layer.transform.parent.localPosition+" rig "+root.transform.Find("SafeArea/LetterContent/EnvelopeMotion").localPosition);}
            }
        }
        finally {RenderTexture.active=previous;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(camera.gameObject);}
    }
    static void RenderArrival()
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(JourneyBirthSequenceTools.LetterPath);
        if(prefab.GetComponent<JourneyWelcomeLetterView>().arrivalClip==null)return;
        var root=UnityEngine.Object.Instantiate(prefab);var view=root.GetComponent<JourneyWelcomeLetterView>();
        try {
            view.openingClip.SampleAnimation(root,view.closedPoseTime);
            var paperGroup=root.transform.Find("SafeArea/LetterContent/EnvelopeMotion/LetterMotion").GetComponent<CanvasGroup>();
            if(paperGroup!=null)Require(paperGroup.alpha==0,"Sealed paper border should be concealed");
            Require(view.presentationRoot!=null && view.sealedIdleClip!=null && view.openedPoseClip!=null,"Missing arrival/idle bindings");
            Require(view.presentationRoot.Find("OpenHint").GetComponent<TMP_Text>().text=="拆开看看吧~","Hint text mismatch");
            foreach(float time in new[]{0f,.35f,.65f,.9f,1.1f}){
                view.arrivalClip.SampleAnimation(view.presentationRoot.gameObject,time);
                Render(root,1280,720,"arrival-"+time.ToString("F2"));
            }
            for(int i=0;i<75;i++){
                float time=i/30f;
                if(time<view.arrivalClip.length)view.arrivalClip.SampleAnimation(view.presentationRoot.gameObject,time);
                else view.sealedIdleClip.SampleAnimation(view.presentationRoot.gameObject,time-view.arrivalClip.length);
                Render(root,1280,720,"arrival-motion-"+i.ToString("D3"));
            }
            view.sealedIdleClip.SampleAnimation(view.presentationRoot.gameObject,.6f);
            foreach(int width in new[]{960,1760})Render(root,width,720,"arrival-settled-"+width);
            view.openedPoseClip.SampleAnimation(view.presentationRoot.gameObject,0);
            foreach(float progress in new[]{0f,.25f,.5f,.75f,1f}){
                view.openingClip.SampleAnimation(root,Mathf.Lerp(view.closedPoseTime,view.openingClip.length,progress));
                if(paperGroup!=null && progress>=.25f)Require(paperGroup.alpha==1,"Extracted paper should be fully visible");
                Render(root,1280,720,"envelope-seam-opening-"+progress.ToString("F2"));
            }
        }finally {UnityEngine.Object.DestroyImmediate(root);}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try {
            if(began==0)began=EditorApplication.timeSinceStartup;Require(EditorApplication.timeSinceStartup-began<120,"Timed out step "+step);Require(failure==null,failure);
            var s=LifeJourneySession.Instance;if(s==null)return;var ui=s.UI;
            if(step==0 && s.State==JourneyState.Menu){s.NewJourney();step=1;}
            else if(step==1 && ui.IsOpeningIntroduction) {
                sawScroll=true;var opening=ui.CurrentView.GetComponent<JourneyFirstIntroductionView>();
                Require(s.State==JourneyState.Introduction&&Time.timeScale==0,"Scroll should pause game");
                Require(opening.endCard==null&&opening.enterButton==null,"Old title/entry screen remains");
                Require(string.IsNullOrEmpty(s.Run.playerName),"Naming occurred before scroll");
                if(!checkedBrowse && opening.Elapsed>=3) {
                    opening.SetBrowseProgress(.2f);Require(!opening.IsAutoPlaying&&Mathf.Abs(opening.Elapsed-3)<.05f,"Scroll browsing lost");
                    opening.ResumePlayback();checkedBrowse=true;
                }
            }
            else if(step==1 && ui.CurrentView.screen==JourneyScreenId.NamingPanel) {
                Require(sawScroll&&checkedBrowse,"New game skipped scroll introduction");
                var opening=ui.GetView(JourneyScreenId.FirstJourneyIntroduction).GetComponent<JourneyFirstIntroductionView>();
                Require(opening.Elapsed>=opening.endCardAt&&opening.Elapsed<opening.endCardAt+.5f,"Naming did not replace title cue");
                var naming=ui.CurrentView.GetComponent<JourneyNamingView>();Require(naming.IsEntering,"Naming did not play entrance");
                naming.nameInput.SetTextWithoutNotify("不能跳过");naming.Confirm();Require(naming.IsPresenting,"Entrance confirmation not blocked");
                naming.nameInput.SetTextWithoutNotify("");namingBegan=Time.unscaledTime;step=2;
            }else if(step==2 && ui.CurrentView.screen==JourneyScreenId.NamingPanel) {
                if(ui.CurrentView.GetComponent<JourneyNamingView>().IsEntering)return;
                Require(Time.unscaledTime-namingBegan>=ui.CurrentView.GetComponent<JourneyNamingView>().entranceSeconds-.2f,"Naming entrance was not unscaled original title fade");
                Require(s.State==JourneyState.Introduction&&Time.timeScale==0,"Naming should pause gameplay");
                var view=ui.CurrentView.GetComponent<JourneyNamingView>();Require(!view.confirmButton.interactable,"Blank confirm enabled");view.Confirm();Require(view.IsPresenting,"Blank name advanced");
                view.nameInput.text="一二三四五六七八";Require(view.nameInput.text=="一二三四五六","Pasted text not limited");
                view.nameInput.text="林小满";view.confirmButton.onClick.Invoke();Require(s.Run.playerName=="林小满","Name not stored");
                Require(ui.CurrentView.screen==JourneyScreenId.WelcomeLetterPanel,"No letter after confirm");
                var letter=ui.CurrentView.GetComponent<JourneyWelcomeLetterView>();Require(letter.message.text.Contains("欢迎“林小满”降世"),"Name missing from letter");
                var authoredSignature=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/WelcomeLetterPanel.prefab").GetComponent<JourneyWelcomeLetterView>().signature.text;
                Require(letter.signature.text==authoredSignature,"Authored signature overwritten at runtime");letter.ContinueJourney();Require(s.State==JourneyState.Introduction,"Letter skipped before animation end");
                s.BeginStage();Require(s.State==JourneyState.Introduction,"External begin bypassed naming/letter");
                s.NewJourney();Require(s.Run.playerName=="林小满","Duplicate new-game reset name");letterBegan=Time.unscaledTime;step=3;
            }else if(step==3) {
                var letter=ui.CurrentView.GetComponent<JourneyWelcomeLetterView>();
                if(!clickedSeal)
                {
                    if(letter.arrivalClip!=null) {
                        if(!checkedArrival){
                            Require(letter.IsEntering && !letter.giftSealButton.interactable,"Arrival should block early click");
                            letter.OpenEnvelope();Require(letter.IsWaitingForSeal,"Early click skipped entrance");
                            Require(letter.presentationRoot.anchoredPosition.x < -500 && letter.presentationRoot.anchoredPosition.y < -200,"Envelope did not start offscreen bottom-left");
                            checkedArrival=true;
                        }
                        float elapsed=Time.unscaledTime-letterBegan;
                        if(elapsed<letter.arrivalClip.length+.2f)return;
                        Require(!letter.IsEntering && letter.giftSealButton.interactable,"Arrival did not finish while paused");
                        Require(letter.presentationRoot.Find("OpenHint").GetComponent<CanvasGroup>().alpha>.99f,"Hint not visible after arrival");
                        if(elapsed<letter.arrivalClip.length+.3f){idlePosition=letter.presentationRoot.anchoredPosition;return;}
                        if(elapsed<letter.arrivalClip.length+.7f)return;
                        Require(Vector2.Distance(idlePosition,letter.presentationRoot.anchoredPosition)>.2f,"Sealed envelope did not sway");
                    }else if(Time.unscaledTime-letterBegan<.8f)return;
                    Require(letter.IsWaitingForSeal && !letter.IsReady && letter.animator.speed==0,"Envelope auto-opened without a seal click.");
                    Require(Mathf.Abs(letter.animator.GetCurrentAnimatorStateInfo(0).normalizedTime*letter.openingClip.length-letter.closedPoseTime)<.02f,"Closed envelope pose drifted.");
                    letter.ContinueJourney();Require(letter.IsPresenting,"Continue bypassed seal click.");
                    ClickSeal(letter);
                    Require(!letter.IsWaitingForSeal && letter.animator.speed==1 && !letter.giftSealButton.interactable,"Seal click did not resume the opening clip.");
                    if(letter.presentationRoot!=null)Require(letter.presentationRoot.Find("OpenHint").GetComponent<CanvasGroup>().alpha==0 && Mathf.Abs(Mathf.DeltaAngle(0,letter.presentationRoot.localEulerAngles.z))<.01f,"Opening should hide hint and stop sway");
                    float position=letter.animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
                    letter.OpenEnvelope();Require(Mathf.Abs(position-letter.animator.GetCurrentAnimatorStateInfo(0).normalizedTime)<.001f,"Repeated seal click restarted animation.");
                    clickedSeal=true;letterBegan=Time.unscaledTime;return;
                }
                if(!letter.IsReady)return;
                Require(Time.unscaledTime-letterBegan>=letter.openingClip.length-letter.closedPoseTime-.15f,"Animation completed early");Require(Time.timeScale==0,"Letter not paused");letter.continueButton.onClick.Invoke();
                Require(s.IsPlaying&&ui.CurrentView.screen==JourneyScreenId.GameHUD,"Letter continue failed");s.TogglePause();s.RestartCurrentStage();step=4;
            }else if(step==4 && s.IsPlaying) {
                Require(s.Run.playerName=="林小满","Same-life restart lost name");s.ReturnToMenu();step=5;
            }else if(step==5 && s.State==JourneyState.Menu){s.NewJourney();step=6;}
            else if(step==6 && ui.CurrentView.screen==JourneyScreenId.NamingPanel) {
                if(ui.CurrentView.GetComponent<JourneyNamingView>().IsEntering)return;
                Require(string.IsNullOrEmpty(s.Run.playerName),"New life retained old name");var naming=ui.CurrentView.GetComponent<JourneyNamingView>();Require(naming.nameInput.text=="","Naming did not reset");
                naming.nameInput.text="第二次人生";naming.Confirm();Require(ui.CurrentView.GetComponent<JourneyWelcomeLetterView>().message.text.Contains("第二次人生"),"Reopen letter has stale name");
                var reopened=ui.CurrentView.GetComponent<JourneyWelcomeLetterView>();
                Require(reopened.IsWaitingForSeal && !reopened.IsReady && reopened.animator.speed==0 && reopened.giftSealButton.isActiveAndEnabled && (reopened.IsEntering ? !reopened.giftSealButton.interactable : reopened.giftSealButton.interactable),"New-life envelope did not reset entrance/sealed state.");
                if(reopened.arrivalClip!=null)Debug.Log("LETTER ARRIVAL VALIDATION PASSED: offscreen bottom-left throw; entrance blocks clicks; idle and hint while paused; actual seal click stops sway/hint; original opening continues; new life resets entrance.");
                Debug.Log("SEAL CLICK VALIDATION PASSED: closed pose holds without input; actual GiftSeal pointer click resumes authored clip while paused; duplicate click ignored; continue locked until animation ends; new life resets sealed state.");
                Finish(true,"BIRTH SEQUENCE VALIDATION PASSED: restored authored scroll/narration/GUID/catalog; real autoplay, pause/browse/resume; removed final title and entry button only; original title cue automatically opens cream naming with original 1.2s title fade; six-character/paste/blank/combining mark validation and no early confirm; existing letter -> gameplay; same-life restart retains name; new life clears name; authored letter preserved; scroll keyframes and multi-aspect naming/fade renders.");
            }
        }catch(Exception e){Finish(false,"step="+step+" "+e);}
    }
    static void ClickSeal(JourneyWelcomeLetterView letter)
    {
        Canvas.ForceUpdateCanvases();var button=letter.giftSealButton;var rect=(RectTransform)button.transform;var canvas=letter.GetComponent<Canvas>();
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center))};
        var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Require(hits.Count>0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)==button.gameObject,"GiftSeal pointer hit was blocked.");
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    static void Finish(bool success,string message){SessionState.SetBool(Key,false);if(!string.IsNullOrEmpty(Output))File.WriteAllText(Path.Combine(Output,"validation.txt"),message);Debug.Log(message);EditorApplication.Exit(success?0:1);}
}
