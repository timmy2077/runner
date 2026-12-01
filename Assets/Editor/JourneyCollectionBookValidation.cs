using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Isolated runtime checks for real book navigation, collection data and rendering.
[InitializeOnLoad]
public static class JourneyCollectionBookValidation
{
    const string Key = "JourneyCollectionBookValidation.Active";
    static int step, capture;
    static double started;
    static RenderTexture target;
    static string failure;
    static readonly Vector2Int[] Sizes = { new Vector2Int(1280,720),new Vector2Int(1600,720),new Vector2Int(960,720) };
    static string Output => SessionState.GetString(Key+".Output","");

    static JourneyCollectionBookValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (message,stack,type) => {
            if (!SessionState.GetBool(Key,false) || (type!=LogType.Error && type!=LogType.Exception && type!=LogType.Assert)) return;
            // The user's independently edited event-result page has known missing bindings.
            if (message.Contains("JourneyEventPanelView 存在空引用")) return;
            failure=message+"\n"+stack;
        };
    }

    public static void Run()
    {
        Require(Application.isBatchMode,"Use an isolated QA project.");
        var args=Environment.GetCommandLineArgs(); int index=Array.IndexOf(args,"-collectionBookOutput");
        Require(index>=0 && index+1<args.Length,"Missing output argument.");
        SessionState.SetString(Key+".Output",args[index+1]); Directory.CreateDirectory(Output);
        try
        {
            JourneyCollectionBookBuilder.CreateAndConnect();
            var prefab=JourneyUIPrefabs.Load().Find(JourneyScreenId.FlashcardCollection);
            var view=prefab.GetComponent<JourneyCollectionBookView>();
            Require(view!=null && view.HasBindings,"Book bindings incomplete.");
            Require(view.characterSpreads.Length==2 && view.bossSpreads.Length==1,"Wrong page count.");
            Require(view.groups.Count(g=>!g.boss)==6 && view.groups.Count(g=>g.boss)==4,"Missing stage groups.");
            Require(view.groups.Sum(g=>g.slots.Length)==18,"Expected 14 character and four Boss slots.");
            foreach(var node in prefab.GetComponentsInChildren<Transform>(true)) Require(node.name.All(c=>c<128),"Non-English node: "+node.name);
            byte[] book=File.ReadAllBytes(JourneyCollectionBookBuilder.BookPath),card=File.ReadAllBytes(JourneyCollectionBookBuilder.CardPath);
            JourneyCollectionBookBuilder.CreateAndConnect();
            Require(book.SequenceEqual(File.ReadAllBytes(JourneyCollectionBookBuilder.BookPath)) && card.SequenceEqual(File.ReadAllBytes(JourneyCollectionBookBuilder.CardPath)),"Builder overwrote authored prefabs.");
            File.WriteAllText(Path.Combine(Output,"validation.txt"),"PASS serialized book/card prefabs, 2 tabs, 3 spreads, 10 stage groups, 18 slots, English nodes, repeated builder preservation.\n");
            SessionState.SetBool(Key,true); EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity"); EditorApplication.EnterPlaymode();
        }
        catch(Exception e){Finish(false,e.ToString());}
    }

    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !Application.isPlaying)return;
        try
        {
            if(started==0)started=EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup-started<210,"Book QA timed out.");
            if(failure!=null)throw new InvalidOperationException(failure);
            var session=LifeJourneySession.Instance; if(session==null)return;
            var panel=session.GetComponent<JourneyFlashcardPanel>(); if(panel==null || panel.View==null)return;
            var book=panel.View.book;
            if(step==0)
            {
                if(session.State!=JourneyState.Menu)return;
                JourneyFlashcardCollection.Clear();
                session.UI.CurrentView.Find(JourneyUIAction.Collection).button.onClick.Invoke();
                Require(panel.View.gameObject.activeSelf && book.characterSpreads[0].activeSelf,"Menu collection entry failed.");
                Require(book.collectionCount.text.Contains("0 / 14"),"Fresh character count is wrong.");
                var locked=book.groups.First(g=>g.stage==LifeStage.Childhood && !g.boss).slots[0];
                locked.button.onClick.Invoke();
                Require(book.detail.activeSelf && book.detailLocked.activeSelf && !book.detailCard.gameObject.activeSelf,"Locked card leaked artwork.");
                Require(JourneyFlashcardCollection.Data.unlocked.Count==0,"Viewing a locked card granted a reward.");
                book.detailBack.onClick.Invoke();
                book.next.onClick.Invoke(); Require(book.characterSpreads[1].activeSelf && !book.next.interactable && book.previous.interactable,"Next spread failed.");
                book.previous.onClick.Invoke(); Require(book.characterSpreads[0].activeSelf && !book.previous.interactable,"Previous spread failed.");
                book.bossTab.onClick.Invoke(); Require(book.bossSpreads[0].activeSelf && !book.next.interactable && book.pageNumber.text=="1 / 1","Boss tab failed.");
                Require(book.collectionCount.text.Contains("0 / 4"),"Boss count wrong.");
                book.characterTab.onClick.Invoke();
                foreach(string id in new[]{"stage_0","C_explorer","T_football","Y_doctor","M_family","stage_5","boss_1","boss_3"})JourneyFlashcardCollection.Unlock(id);
                panel.Show(session.UI.ShowMenu);
                Require(book.collectionCount.text.Contains("6 / 14"),"Character unlock count wrong.");
                float x=book.groups[0].slots[0].button.GetComponent<RectTransform>().anchoredPosition.x;
                panel.Hide();panel.Show(session.UI.ShowMenu);
                Require(Mathf.Approximately(x,book.groups[0].slots[0].button.GetComponent<RectTransform>().anchoredPosition.x),"Reopening rearranged slots.");
                panel.View.screen.Find(JourneyUIAction.Back).button.onClick.Invoke();
                Require(!panel.View.gameObject.activeSelf && session.UI.CurrentView.screen==JourneyScreenId.MainMenu,"Close did not return to menu.");
                session.UI.CurrentView.Find(JourneyUIAction.Collection).button.onClick.Invoke();
                Prepare(session,Sizes[0]);step=1;return;
            }
            if(step==1)
            {
                // Each size captures index, second spread, Boss index and enlarged reference card.
                int sample=capture/4,mode=capture%4;
                if(sample>=Sizes.Length)
                {
                    Release();panel.Hide();session.UI.ShowMenu();session.DebugEnterStage(0);step=3;return;
                }
                Prepare(session,Sizes[sample]);
                book.characterTab.onClick.Invoke();
                if(mode==1)book.next.onClick.Invoke();
                if(mode==2)book.bossTab.onClick.Invoke();
                if(mode==3)
                {
                    var slot=book.groups.First(g=>g.stage==LifeStage.Adolescence && !g.boss).slots[0];
                    slot.button.onClick.Invoke();Require(book.detail.activeSelf && book.detailCard.gameObject.activeSelf,"Unlocked card did not open.");
                    Require(book.detailCard.cardTitle.text=="少年小智","Reference card binding wrong.");
                }
                Canvas.ForceUpdateCanvases();step=2;return;
            }
            if(step==2)
            {
                int sample=capture/4,mode=capture%4;var size=Sizes[sample];
                var safe=book.screen.safeArea.GetComponent<JourneySafeArea>();safe.enabled=false;
                safe.Apply(sample==1?new Rect(90,20,size.x-120,size.y-40):new Rect(0,0,size.x,size.y),size);
                Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(book.screen.content);Canvas.ForceUpdateCanvases();
                Inside(book.screen.content,book.screen.safeArea);
                foreach(var group in book.groups)
                    foreach(var slot in group.slots)
                        if(slot.button.gameObject.activeInHierarchy)Inside((RectTransform)slot.button.transform,book.screen.content);
                Inside((RectTransform)book.characterTab.transform,book.screen.safeArea);Inside((RectTransform)book.bossTab.transform,book.screen.safeArea);
                Require(((RectTransform)book.characterTab.transform).rect.height>28,"Tab touch target collapsed.");
                if(mode==0)
                {
                    Touch(book.bossTab);Require(book.bossSpreads[0].activeSelf,"Boss tab pointer click failed.");
                    Touch(book.characterTab);Require(book.characterSpreads[0].activeSelf,"Character tab pointer click failed.");
                }
                Capture("book-"+sample+"-"+mode+"-"+size.x+".png");
                capture++;step=1;return;
            }
            if(step==3)
            {
                if(session.State!=JourneyState.Introduction || session.StageIndex!=0 || session.Course==null)return;
                Require(JourneyFlashcardCollection.Data.Contains("stage_0"),"Entering infancy did not unlock its character.");
                session.DebugEnterStage(1);step=4;return;
            }
            if(step==4)
            {
                if(session.State!=JourneyState.Introduction || session.StageIndex!=1 || session.Course==null)return;
                session.Events.enabled=false;session.BeginStage();PlayerController.Instance.DebugInvulnerable=true;
                session.Course.SeekProgress(session.Encounter.Definition.startProgress+.001f);step=5;return;
            }
            if(step==5)
            {
                if(session.Boss==null)return;
                session.Course.SeekProgress(session.Encounter.Definition.arenaEndProgress-.002f);step=6;return;
            }
            if(step==6)
            {
                if(!session.EncounterResolved)return;
                Require(JourneyFlashcardCollection.Data.Contains("boss_1"),"Completing a Boss challenge did not unlock its card.");
                File.AppendAllText(Path.Combine(Output,"validation.txt"),"PASS menu entry/return, locked card isolation, character and Boss counts, tab pointer clicks, first/last page controls, enlarged card, repeated opening, 1280/1600/960 widths, simulated notch, stage and Boss runtime unlocks.\n");
                Finish(true,"COLLECTION BOOK VALIDATION PASSED");
            }
        }
        catch(Exception e){if(target!=null && Camera.main!=null)Capture("failed.png");Finish(false,e.ToString());}
    }

    static void Touch(Button button)
    {
        var point=RectTransformUtility.WorldToScreenPoint(Camera.main,button.transform.TransformPoint(((RectTransform)button.transform).rect.center));
        var data=new PointerEventData(EventSystem.current){position=point};var hits=new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(data,hits);
        Require(hits.Count>0 && hits[0].gameObject.GetComponentInParent<Button>()==button,"Touch blocked: "+button.name);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    static void Prepare(LifeJourneySession session,Vector2Int size)
    {
        Release();target=new RenderTexture(size.x,size.y,24);Camera.main.targetTexture=target;
        var tools=session.transform.Find("Journey Test Interface");if(tools!=null)tools.gameObject.SetActive(false);
        foreach(var canvas in session.GetComponentsInChildren<Canvas>(true))
        {canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=1;var layers=SortingLayer.layers;canvas.sortingLayerID=layers[layers.Length-1].id;}
    }
    static void Inside(RectTransform rect,RectTransform bounds)
    {
        var corners=new Vector3[4];rect.GetWorldCorners(corners);
        foreach(var corner in corners){var p=bounds.InverseTransformPoint(corner);
            Require(p.x>=bounds.rect.xMin-1 && p.x<=bounds.rect.xMax+1 && p.y>=bounds.rect.yMin-1 && p.y<=bounds.rect.yMax+1,"Outside safe area: "+rect.name);}
    }
    static void Capture(string name)
    {
        if(target==null)return;var old=RenderTexture.active;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        try{Canvas.ForceUpdateCanvases();Camera.main.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Output,name),image.EncodeToPNG());}
        finally{RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(image);}
    }
    static void Release(){if(Camera.main!=null)Camera.main.targetTexture=null;if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);target=null;}}
    static void Finish(bool success,string message)
    {SessionState.SetBool(Key,false);Release();File.AppendAllText(Path.Combine(Output,"validation.txt"),message+"\n");if(success)Debug.Log(message);else Debug.LogError(message);EditorApplication.Exit(success?0:1);}
    static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
