using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[InitializeOnLoad]
public static class F8FlashcardsValidation
{
    const string Key="F8FlashcardsValidation",Prefab="Assets/Resources/JourneyUI/DebugTools/UnlockAllFlashcardsButton.prefab";
    static string Output=>SessionState.GetString(Key+"Output","");
    static int phase;
    static double began;
    static int expected;
    static F8FlashcardsValidation(){EditorApplication.update+=Tick;}
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    public static void Run()
    {
        try{
            Require(Application.isBatchMode&&Directory.GetParent(Application.dataPath).Name=="AudioIntegrationQA","Isolated project required");
            var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+"Output",args[Array.IndexOf(args,"-f8FlashcardsOutput")+1]);
            Require(!File.Exists(Prefab),"Existing authored button must not be rebuilt");
            Directory.CreateDirectory(Path.GetDirectoryName(Prefab));AssetDatabase.Refresh();
            var root=new GameObject("UnlockAllFlashcardsButton",typeof(RectTransform),typeof(Image),typeof(Button),typeof(LayoutElement));root.layer=5;
            var rect=root.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(760,42);
            root.GetComponent<Image>().color=new Color32(51,61,71,255);
            root.GetComponent<LayoutElement>().preferredHeight=42;
            root.GetComponent<Button>().navigation=new Navigation{mode=Navigation.Mode.None};
            var child=new GameObject("Label",typeof(RectTransform),typeof(TextMeshProUGUI));child.layer=5;child.transform.SetParent(root.transform,false);
            var label=child.GetComponent<TextMeshProUGUI>();label.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/JourneyUI/Fonts/MiSansRegularSDF.asset");
            label.text="一键解锁所有闪卡";label.fontSize=19;label.fontStyle=FontStyles.Normal;label.color=new Color32(245,240,224,255);
            label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;
            label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
            label.rectTransform.offsetMin=new Vector2(12,4);label.rectTransform.offsetMax=new Vector2(-12,-4);
            PrefabUtility.SaveAsPrefabAsset(root,Prefab);UnityEngine.Object.DestroyImmediate(root);AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Invoke(object target,string method,object argument)=>target.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(target,new[]{argument});
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try{
            if(began==0)began=EditorApplication.timeSinceStartup;Require(EditorApplication.timeSinceStartup-began<100,"F8 test timeout");
            var session=LifeJourneySession.Instance;if(session==null)return;
            if(phase==0&&session.State==JourneyState.Menu){
                var routes=session.Events.Routes;var panel=session.GetComponent<JourneyFlashcardPanel>();var debug=session.GetComponent<JourneyDebugTools>();
                JourneyFlashcardCollection.Clear();
                routes.ShowCollection(()=>{});Require(panel.IsShowing&&panel.View.book.HasBindings,"Actual collection book must be open and bound");
                debug.Visible=true;
                var button=debug.GetComponentsInChildren<Button>(true).Single(b=>b.name=="UnlockAllFlashcardsButton");
                Require(button.gameObject.activeInHierarchy&&button.GetComponentInChildren<TextMeshProUGUI>().text=="一键解锁所有闪卡","Actual F8 button missing");
                var originalState=session.State;var run=session.Run;
                button.onClick.Invoke();
                Require(session.State==originalState&&session.Run==run&&!debug.AllSkillsUnlocked,"Unlocking cards changed gameplay state");
                var ids=new System.Collections.Generic.HashSet<string>();
                for(int i=0;i<session.Settings.stages.Length;i++){
                    ids.Add("stage_"+i);if(session.Settings.demonSettings.Find(session.Settings.stages[i].demon)!=null)ids.Add("boss_"+i);
                }
                foreach(var route in routes.Settings.routes)if(route!=null&&!string.IsNullOrWhiteSpace(route.routeId))ids.Add(route.routeId);
                expected=ids.Count;Require(ids.All(id=>JourneyFlashcardCollection.Data.Contains(id)),"Configured collection IDs remain locked");
                int count=JourneyFlashcardCollection.Data.unlocked.Count;
                button.onClick.Invoke();Require(JourneyFlashcardCollection.Data.unlocked.Count==count,"Repeated click duplicated cards");
                var book=panel.View.book;
                for(int page=0;page<6;page++){
                    foreach(var group in book.groups.Where(g=>!g.boss))
                        foreach(var slot in group.slots.Where(s=>s.button.gameObject.activeInHierarchy))
                            Require(slot.button.interactable&&!slot.locked.activeSelf,"Character card did not refresh to unlocked");
                    if(page<5)Invoke(panel,"TurnBookPage",1);
                }
                Invoke(panel,"SelectBookTab",1);
                for(int page=0;page<book.bossSpreads.Length;page++){
                    foreach(var group in book.groups.Where(g=>g.boss))
                        foreach(var slot in group.slots.Where(s=>s.button.gameObject.activeInHierarchy))
                            Require(slot.button.interactable&&!slot.locked.activeSelf,"Boss card remains locked");
                    if(page<book.bossSpreads.Length-1)Invoke(panel,"TurnBookPage",1);
                }
                int instance=button.GetInstanceID();button.GetComponentInChildren<TextMeshProUGUI>().fontSize=17;
                debug.Visible=false;debug.Visible=true;
                var reused=debug.GetComponentsInChildren<Button>(true).Single(b=>b.name=="UnlockAllFlashcardsButton");
                Require(reused.GetInstanceID()==instance&&Mathf.Approximately(reused.GetComponentInChildren<TextMeshProUGUI>().fontSize,17),"Opening F8 rebuilt authored control");
                debug.Visible=false;panel.Hide();Require(session.DebugEnterStage(2),"Cannot enter test stage");phase=1;return;
            }
            if(phase==1&&session.State==JourneyState.Introduction){
                Require(session.IsTestRun&&JourneyFlashcardCollection.Data.unlocked.Count>=expected,"Entering F8 stage hid unlocked cards");
                JourneyFlashcardCollection.ResetSession();Require(JourneyFlashcardCollection.Data.unlocked.Count==0,"Unlocked cards survived session reset");
                Finish(true,"F8 FLASHCARD UNLOCK PASSED: actual F8 button click unlocked "+expected+" configured base/route/Boss cards; open book refreshed across character and Boss pages; repeat clicks are idempotent; no gameplay/skills modified; editable button instance preserved on reopening; normal/test collections retained on stage switch; session reset clears unlocks.\n");
            }
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Finish(bool ok,string text){SessionState.SetBool(Key,false);File.WriteAllText(Path.Combine(Output,"validation.txt"),text);Debug.Log(text);EditorApplication.Exit(ok?0:1);}
}
