using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[InitializeOnLoad]
public static class BirthSequenceValidation
{
    const string Key="BirthSequenceValidation.Active";
    static int step;static double began;static float letterBegan;static string failure;
    static string Output=>SessionState.GetString(Key+".Output","");
    static BirthSequenceValidation(){EditorApplication.update+=Tick;Application.logMessageReceived+=(message,stack,type)=>{if(SessionState.GetBool(Key,false)&&(type==LogType.Exception||type==LogType.Error))failure=message+"\n"+stack;};}
    public static void Run()
    {
        try {
            var args=Environment.GetCommandLineArgs();string output=args[Array.IndexOf(args,"-birthOutput")+1];Directory.CreateDirectory(output);SessionState.SetString(Key+".Output",output);
            JourneyBirthSequenceTools.CreateMissingAndBind();
            var paths=new[]{JourneyBirthSequenceTools.NamingPath,JourneyBirthSequenceTools.LetterPath,JourneyBirthSequenceTools.Art+"EnvelopeOpening.anim"};
            var hashes=paths.Select(File.ReadAllBytes).ToArray();JourneyBirthSequenceTools.CreateMissingAndBind();
            for(int i=0;i<paths.Length;i++)Require(hashes[i].SequenceEqual(File.ReadAllBytes(paths[i])),"Builder overwrote existing authored asset");
            ValidateAssets();RenderPreviews();
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void ValidateAssets()
    {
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
    }
    static void RenderPreviews()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var naming=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(JourneyBirthSequenceTools.NamingPath));
        var namingView=naming.GetComponent<JourneyNamingView>();namingView.nameInput.SetTextWithoutNotify("林小满");namingView.characterCount.text="3 / 6";namingView.validation.text="这个名字，将陪你走过这一生。";namingView.confirmButton.interactable=true;
        Render(naming,1280,720,"naming-1280");UnityEngine.Object.DestroyImmediate(naming);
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
        root.GetComponent<JourneyScreenView>().safeArea.GetComponent<JourneySafeArea>().Apply(new Rect(0,0,width,height),new Vector2(width,height));
        var target=new RenderTexture(width,height,24);camera.targetTexture=target;Canvas.ForceUpdateCanvases();
        foreach(var text in root.GetComponentsInChildren<TextMeshProUGUI>(true))if(text.gameObject.activeInHierarchy)Require(!text.isTextOverflowing,"Text overflow: "+text.name+" / "+name);
        var previous=RenderTexture.active;var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        try {camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
            foreach(var layer in root.GetComponentsInChildren<Image>(true)) {
                if(layer.name!="Flap" && layer.name!="Paper")continue;
                var corners=new Vector3[4];layer.rectTransform.GetWorldCorners(corners);
                foreach(var corner in corners){var point=camera.WorldToViewportPoint(corner);Require(point.x>=0&&point.x<=1&&point.y>=0&&point.y<=1,"Letter artwork clipped: "+layer.name+" / "+name+" at "+point+" canvasRect "+((RectTransform)canvas.transform).rect+" scale "+canvas.scaleFactor+" parentPosition "+layer.transform.parent.localPosition+" rig "+root.transform.Find("SafeArea/LetterContent/EnvelopeMotion").localPosition);}
            }
        }
        finally {RenderTexture.active=previous;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(camera.gameObject);}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try {
            if(began==0)began=EditorApplication.timeSinceStartup;Require(EditorApplication.timeSinceStartup-began<120,"Timed out step "+step);Require(failure==null,failure);
            var s=LifeJourneySession.Instance;if(s==null)return;var ui=s.UI;
            if(step==0 && s.State==JourneyState.Menu){s.NewJourney();step=1;}
            else if(step==1 && ui.IsOpeningIntroduction) {
                ui.CurrentView.GetComponent<JourneyFirstIntroductionView>().Skip();Require(ui.CurrentView.screen==JourneyScreenId.NamingPanel,"Opening did not lead to naming");step=2;
            }else if(step==2 && ui.CurrentView.screen==JourneyScreenId.NamingPanel) {
                Require(s.State==JourneyState.Introduction&&Time.timeScale==0,"Naming should pause gameplay");
                var view=ui.CurrentView.GetComponent<JourneyNamingView>();Require(!view.confirmButton.interactable,"Blank confirm enabled");view.Confirm();Require(view.IsPresenting,"Blank name advanced");
                view.nameInput.text="一二三四五六七八";Require(view.nameInput.text=="一二三四五六","Pasted text not limited");
                view.nameInput.text="林小满";view.confirmButton.onClick.Invoke();Require(s.Run.playerName=="林小满","Name not stored");
                Require(ui.CurrentView.screen==JourneyScreenId.WelcomeLetterPanel,"No letter after confirm");
                var letter=ui.CurrentView.GetComponent<JourneyWelcomeLetterView>();Require(letter.message.text.Contains("欢迎“林小满”降世"),"Name missing from letter");
                Require(letter.signature.text=="——from.xxx","Sender template");letter.ContinueJourney();Require(s.State==JourneyState.Introduction,"Letter skipped before animation end");
                s.BeginStage();Require(s.State==JourneyState.Introduction,"External begin bypassed naming/letter");
                s.NewJourney();Require(s.Run.playerName=="林小满","Duplicate new-game reset name");letterBegan=Time.unscaledTime;step=3;
            }else if(step==3) {
                var letter=ui.CurrentView.GetComponent<JourneyWelcomeLetterView>();if(!letter.IsReady)return;
                Require(Time.unscaledTime-letterBegan>=1.25f,"Animation completed early");Require(Time.timeScale==0,"Letter not paused");letter.continueButton.onClick.Invoke();
                Require(s.IsPlaying&&ui.CurrentView.screen==JourneyScreenId.GameHUD,"Letter continue failed");s.TogglePause();s.RestartCurrentStage();step=4;
            }else if(step==4 && s.IsPlaying) {
                Require(s.Run.playerName=="林小满","Same-life restart lost name");s.ReturnToMenu();step=5;
            }else if(step==5 && s.State==JourneyState.Menu){s.NewJourney();step=6;}
            else if(step==6 && ui.CurrentView.screen==JourneyScreenId.NamingPanel) {
                Require(string.IsNullOrEmpty(s.Run.playerName),"New life retained old name");var naming=ui.CurrentView.GetComponent<JourneyNamingView>();Require(naming.nameInput.text=="","Naming did not reset");
                naming.nameInput.text="第二次人生";naming.Confirm();Require(ui.CurrentView.GetComponent<JourneyWelcomeLetterView>().message.text.Contains("第二次人生"),"Reopen letter has stale name");
                Finish(true,"BIRTH SEQUENCE VALIDATION PASSED: two editable authored prefabs and catalog; initial opening -> naming -> gold envelope letter -> gameplay; six text-element limit, paste/blank/combining marks; dynamic name/sender; unscaled 1.3s non-looping animation; no early/double confirm; name retained on same-life restart and cleared on new life; later new lives name without replaying introduction; builder preserves existing assets; multi-aspect and animation keyframe renders.");
            }
        }catch(Exception e){Finish(false,"step="+step+" "+e);}
    }
    static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    static void Finish(bool success,string message){SessionState.SetBool(Key,false);if(!string.IsNullOrEmpty(Output))File.WriteAllText(Path.Combine(Output,"validation.txt"),message);Debug.Log(message);EditorApplication.Exit(success?0:1);}
}
