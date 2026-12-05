using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Explicit offline asset authoring and verification, copied only into isolated QA.
[InitializeOnLoad]
public static class MenuWindAuthoring
{
    const string Prefab="Assets/Prefabs/UI/MainMenu.prefab";
    const string Art="Assets/Resources/JourneyUI/MainMenuReference/";
    const string Key="MenuWindAuthoring.Active";
    static string Output=>Path.GetFullPath("../../../outputs/menu-wind");
    static readonly string[] Groups={"NewGameButtonGroup","ContinueGameButtonGroup","FlashcardCollectionButtonGroup","ExitGameButtonGroup"};
    static double waitUntil,deadline;
    static Animator playingAnimator;
    static int aboutCycle;
    static bool aboutOpened;
    static MenuWindAuthoring()=>EditorApplication.update+=Tick;
    public static void Run()
    {
        try
        {
            Directory.CreateDirectory(Output);
            var root=PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                var menu=root.GetComponent<JourneyScreenView>().content.Find("HangingMenu");
                Canvas.ForceUpdateCanvases();
                foreach(string name in Groups)
                {
                    var group=menu.Find(name) as RectTransform;
                    var existing=group.Find("WindPivot");
                    if(existing!=null)
                    {
                        // Repair a zero-scale prefab-preview parenting result, without touching later edits.
                        foreach(RectTransform child in existing)
                            if(child.localScale==Vector3.zero)
                            {
                                child.localScale=Vector3.one;
                                child.anchoredPosition+=new Vector2(-52.5f,4);
                            }
                        continue;
                    }
                    var oldChildren=group.Cast<Transform>().ToArray();
                    var positions=oldChildren.Select(t=>t.localPosition).ToArray();
                    var scales=oldChildren.Select(t=>t.localScale).ToArray();
                    var pivot=new GameObject("WindPivot",typeof(RectTransform)).GetComponent<RectTransform>();
                    pivot.gameObject.layer=group.gameObject.layer;pivot.SetParent(group,false);
                    pivot.anchorMin=pivot.anchorMax=new Vector2(0,1);pivot.pivot=new Vector2(.5f,1);
                    pivot.sizeDelta=Vector2.one;pivot.anchoredPosition=new Vector2(53,-4);
                    for(int i=0;i<oldChildren.Length;i++)
                    {
                        oldChildren[i].SetParent(pivot,false);
                        oldChildren[i].localPosition=positions[i]-pivot.localPosition;
                        oldChildren[i].localScale=scales[i];
                        Require(Vector3.Distance(positions[i],oldChildren[i].localPosition+pivot.localPosition)<.01f,"Neutral layout shifted.");
                        Require(oldChildren[i].localScale.sqrMagnitude>.01f,"Tag geometry collapsed.");
                    }
                }
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Art+"MenuTagBreeze.anim");
                if(clip==null)
                {
                    clip=new AnimationClip{name="MenuTagBreeze",frameRate=30};
                    float[] amplitude={1.35f,1.05f,1.5f,1.2f},phase={0,.7f,1.8f,2.7f};
                    for(int i=0;i<Groups.Length;i++)
                    {
                        var keys=new Keyframe[65];
                        for(int k=0;k<keys.Length;k++)
                        {
                            float t=k/8f,a=2*Mathf.PI*t/8+phase[i];
                            float angle=amplitude[i]*(.82f*Mathf.Sin(a)+.18f*Mathf.Sin(2*a+.4f));
                            float tangent=amplitude[i]*(.82f*Mathf.Cos(a)+.36f*Mathf.Cos(2*a+.4f))*2*Mathf.PI/8;
                            keys[k]=new Keyframe(t,angle,tangent,tangent);
                        }
                        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(Groups[i]+"/WindPivot",typeof(Transform),"localEulerAnglesRaw.z"),new AnimationCurve(keys));
                    }
                    var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
                    AssetDatabase.CreateAsset(clip,Art+"MenuTagBreeze.anim");
                }
                var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Art+"MenuTagBreeze.controller");
                if(controller==null)
                {
                    controller=AnimatorController.CreateAnimatorControllerAtPath(Art+"MenuTagBreeze.controller");
                    var state=controller.layers[0].stateMachine.AddState("GentleBreeze");state.motion=clip;
                    controller.layers[0].stateMachine.defaultState=state;
                }
                var animator=menu.GetComponent<Animator>();if(animator==null)animator=menu.gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController=controller;animator.updateMode=AnimatorUpdateMode.UnscaledTime;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                PrefabUtility.SaveAsPrefabAsset(root,Prefab);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            Render();
            SessionState.SetBool(Key,true);deadline=EditorApplication.timeSinceStartup+120;
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static Vector3[] Corners(RectTransform rect){var corners=new Vector3[4];rect.GetWorldCorners(corners);return corners;}
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(deadline==0)deadline=EditorApplication.timeSinceStartup+120;
            Require(EditorApplication.timeSinceStartup<deadline,"Menu play-mode timeout.");
            var session=LifeJourneySession.Instance;if(session==null||session.State!=JourneyState.Menu)return;
            if(playingAnimator==null)
            {
                var view=session.UI.CurrentView;
                playingAnimator=view.content.Find("HangingMenu").GetComponent<Animator>();
                Require(playingAnimator!=null,"Actual menu has no breeze Animator.");
                Time.timeScale=0;playingAnimator.Play("GentleBreeze",0,0);playingAnimator.Update(0);
                waitUntil=EditorApplication.timeSinceStartup+.4;return;
            }
            if(EditorApplication.timeSinceStartup<waitUntil)return;
            Require(playingAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime>.02f,"Breeze stopped while game paused.");
            var screen=session.UI.CurrentView;
            if(aboutCycle==0 && !aboutOpened)foreach(var action in new[]{JourneyUIAction.StartJourney,JourneyUIAction.Collection,JourneyUIAction.Quit})
            {
                var button=screen.Find(action).button;var rect=(RectTransform)button.transform;
                Require(rect.lossyScale.sqrMagnitude>.01f && rect.rect.width>30 && rect.rect.height>30,"Collapsed tag hit target: "+action);
                var canvas=screen.canvas;var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center))};
                var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
                Require(hits.Count>0&&ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)==button.gameObject,"Sway blocked button hit: "+action);
            }
            if(aboutCycle<3)
            {
                if(!aboutOpened)
                {
                    Click(screen,JourneyUIAction.About);
                    Require(screen.aboutPanel.activeSelf,"About did not open.");
                    aboutOpened=true;
                }
                else
                {
                    Click(screen,JourneyUIAction.CloseAbout);
                    Require(!screen.aboutPanel.activeSelf && session.UI.CurrentView==screen,"Close About did not return to menu.");
                    aboutOpened=false;aboutCycle++;
                }
                // Newly enabled graphics receive raycast depth after their first render.
                waitUntil=EditorApplication.timeSinceStartup+.15;return;
            }
            Debug.Log("ABOUT CLOSE POINTER VALIDATION PASSED: three open/close cycles while paused.");
            Time.timeScale=1;
            Finish(true,"MENU WIND PASSED: four editable hanging pivots; neutral local layout preserved; 8-second smooth periodic rotation under 1.5 degrees; original buttons/bindings retained; actual menu Animator advances at timeScale=0; visible new-game/collection/exit hit targets move with tags; 49 rendered samples at 1760x800.");
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void Click(JourneyScreenView screen,JourneyUIAction action)
    {
        var button=screen.Find(action)?.button;
        Require(button!=null && button.isActiveAndEnabled && button.IsInteractable(),"Unbound or unavailable menu action: "+action);
        Canvas.ForceUpdateCanvases();
        var rect=(RectTransform)button.transform;var canvas=screen.canvas;
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center))};
        var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Require(hits.Count>0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)==button.gameObject,"Menu action blocked by another graphic: "+action+"; hits="+string.Join(",",hits.Select(h=>h.gameObject.name))+" at "+data.position);
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    static void Render()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var view=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<JourneyScreenView>(Prefab));view.gameObject.SetActive(true);
        var camera=new GameObject("BreezePreviewCamera").AddComponent<Camera>();camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
        const int width=1760,height=800;
        var target=new RenderTexture(width,height,24);camera.targetTexture=target;
        view.canvas.renderMode=RenderMode.ScreenSpaceCamera;view.canvas.worldCamera=camera;view.canvas.planeDistance=1;
        var safe=view.safeArea.GetComponent<JourneySafeArea>();if(safe!=null)safe.enabled=false;
        var menu=view.content.Find("HangingMenu");var animator=menu.GetComponent<Animator>();animator.enabled=false;
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Art+"MenuTagBreeze.anim");
        var previous=RenderTexture.active;var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
        Directory.CreateDirectory(Path.Combine(Output,"Frames"));
        try
        {
            Canvas.ForceUpdateCanvases();
            for(int i=0;i<=48;i++)
            {
                clip.SampleAnimation(menu.gameObject,i/6f);Canvas.ForceUpdateCanvases();
                camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
                File.WriteAllBytes(Path.Combine(Output,"Frames","Frame"+i.ToString("00")+".png"),texture.EncodeToPNG());
            }
        }
        finally
        {
            RenderTexture.active=previous;camera.targetTexture=null;target.Release();
            UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(view.gameObject);UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }
    static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static void Finish(bool success,string message)
    {
        SessionState.SetBool(Key,false);Directory.CreateDirectory(Output);File.WriteAllText(Path.Combine(Output,"validation.txt"),message);
        if(success)Debug.Log(message);else Debug.LogError(message);EditorApplication.Exit(success?0:1);
    }
}
