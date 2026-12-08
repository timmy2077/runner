using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit config binding and integration checks in the closed QA project only.
[InitializeOnLoad]
public static class CharacterFlashcardIntegrationValidation
{
    const string Key="CharacterFlashcardIntegrationQA";
    static readonly string[] Ids={"C_explorer","C_artist","C_sport","T_football","T_science","T_literature","Y_doctor","Y_teacher","Y_creator","M_professional","M_family","M_balance"};
    static readonly string[] Cards={"ChildFrog","ChildPupil","ChildHero","TeenAthlete","TeenStudent","TeenRebel","YouthSuit","YouthCourier","YouthUntidy","MiddleWorker","MiddleBelly","MiddleAngler"};
    static string Output=>SessionState.GetString(Key+"Output","");
    static int phase,page=1,checks;
    static double began;
    static string failure;
    static CharacterFlashcardIntegrationValidation(){
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Key,false)&&(t==LogType.Error||t==LogType.Exception))failure=m+"\n"+s;};
    }
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    public static void Run()
    {
        SessionState.SetString(Key+"Output",Environment.GetEnvironmentVariable("JOURNEY_CHARACTER_INTEGRATION_OUTPUT"));
        try{
            Check(Application.isBatchMode&&Directory.GetParent(Application.dataPath).Name=="AudioIntegrationQA","Isolated QA only");
            var settings=JourneyRouteSettings.Load();Check(settings.routes.Length==12,"Keep 12 existing collection IDs");
            for(int i=0;i<Ids.Length;i++){
                var route=settings.Find(Ids[i]);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/CharacterFlashcards/"+Cards[i]+"Card.prefab");
                Check(route!=null&&prefab!=null,"Configured route/card "+Ids[i]);
                route.collectionCard=prefab.GetComponent<JourneyCollectionCardView>();
                Check(route.collectionCard!=null&&route.collectionCard.previewStage==route.stage,"Card stage "+Ids[i]);
                var icon=route.collectionCard.itemIcon;
                Check(icon!=null&&icon.enabled&&icon.sprite!=null,"All twelve weapons must be present "+Cards[i]);
                Check(icon.sprite.name==Cards[i]+"Weapon"&&icon.sprite.rect.width==256&&icon.sprite.rect.height==256,"Correct 256x256 weapon "+Cards[i]);
                Check(route.CollectionPortrait!=route.characterSprite,"Real card portrait replaces sample "+Ids[i]);
            }
            Check(settings.ValidateContent().Count==0,"Route content remains valid");
            EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
            File.Copy("Assets/Resources/JourneyRouteSettings.asset",Path.Combine(Output,"JourneyRouteSettings-bound.asset"),true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying)return;
        try{
            if(began==0)began=EditorApplication.timeSinceStartup;
            if(EditorApplication.timeSinceStartup-began>100)throw new Exception("Timeout phase "+phase);
            if(failure!=null)throw new Exception(failure);
            var session=LifeJourneySession.Instance;if(session==null||session.State!=JourneyState.Menu)return;
            var panel=session.GetComponent<JourneyFlashcardPanel>();var book=panel.View.book;
            if(phase==0){
                Check(book.HasBindings,"Actual book binding");
                book.unlockInfancyCardForTesting=false;book.unlockAllStageBaseCardsForTesting=false;
                JourneyFlashcardCollection.Clear();session.Events.Routes.ShowCollection(()=>{});
                phase=1;return;
            }
            if(book.opening!=null&&!book.opening.IsOpen)return;
            if(phase==1){
                Call(panel,"TurnBookPage",1);
                var group=Group(book,1);
                foreach(var slot in group.slots.Skip(1)){
                    Check(!slot.button.interactable&&slot.locked.activeSelf,"Route locked until collected");
                    slot.button.onClick.Invoke();Check(!book.cardPreview3D.IsOpen,"Locked click rejected");
                }
                var debug=session.GetComponent<JourneyDebugTools>();debug.Visible=true;
                var unlock=debug.GetComponentsInChildren<Button>(true).Single(b=>b.name=="UnlockAllFlashcardsButton");
                unlock.onClick.Invoke();debug.Visible=false;
                Check(JourneyFlashcardCollection.Data.unlocked.Count==22,"F8 unlock retains 22 configured cards");
                phase=2;return;
            }
            if(phase==2){
                var group=Group(book,page);
                var routes=session.Events.Routes.Settings.routes.Where(r=>(int)r.stage==page).ToArray();
                Check(group.slots.Length>=4,"Base plus three skin cards");
                Check(group.slots[0].card.portrait.sprite==book.baseCards.Single(b=>(int)b.stage==page).portrait,"Base card retained");
                for(int i=0;i<3;i++){
                    var slot=group.slots[i+1];var source=routes[i].collectionCard;
                    Check(slot.button.interactable&&!slot.locked.activeSelf,"Unlocked route clickable");
                    Compare(source,slot.card,"book "+routes[i].routeId);
                    Vector2 authored=slot.card.portrait.rectTransform.sizeDelta;
                    float fontSize=slot.card.cardTitle.fontSize;
                    slot.card.CopyArtworkFrom(source);
                    Check(slot.card.portrait.rectTransform.sizeDelta==authored&&slot.card.cardTitle.fontSize==fontSize,"No layout/font override");
                    slot.card.gameObject.SetActive(false);slot.card.gameObject.SetActive(true);
                    Compare(source,slot.card,"reactivation "+routes[i].routeId);
                    slot.button.onClick.Invoke();
                    Check(book.cardPreview3D.IsOpen&&book.cardPreview3D.Rig!=null,"Actual click opens 3D skin");
                    Compare(source,book.cardPreview3D.Rig.frontCard,"3D "+routes[i].routeId);
                    book.cardPreview3D.Close();
                }
                Capture(panel.View.screen,"stage-"+page+".png");
                if(page<4){Call(panel,"TurnBookPage",1);page++;return;}
                var route=session.Events.Routes.Settings.routes[0];var saved=route.collectionCard;
                route.collectionCard=null;panel.RefreshCollection();
                Check(Group(book,1).slots[1].card.portrait.sprite==route.characterSprite,"Unconfigured routes retain fallback");
                route.collectionCard=saved;panel.RefreshCollection();
                Compare(saved,Group(book,1).slots[1].card,"Restored authored card");
                Call(panel,"SelectBookTab",1);
                foreach(var boss in book.groups.Where(g=>g.boss)){
                    var profile=session.Settings.stages[(int)boss.stage];var demon=session.Settings.demonSettings.Find(profile.demon);
                    if(demon!=null)Check(boss.slots[0].card.portrait.sprite==demon.sprite,"Boss portrait retained");
                }
                panel.Hide();session.Events.Routes.ShowCollection(()=>{});
                Call(panel,"TurnBookPage",1);Compare(saved,Group(book,1).slots[1].card,"Reopened book");
                // Exercise every ordinary form through the actual reused book slots and click handler.
                for(int stageIndex=0;stageIndex<6;stageIndex++){
                    Call(panel,"SelectBookTab",0);
                    if(stageIndex>0)Call(panel,"TurnBookPage",stageIndex);
                    var slot=Group(book,stageIndex).slots[0];
                    Check(slot.card.previewStage==(LifeStage)stageIndex,"Actual base stage "+stageIndex);
                    CheckBase(slot.card,"base "+stageIndex);
                    var badge=slot.card.stageIcon.sprite;
                    Check(badge!=null,"Keep stage badge "+stageIndex);
                    slot.card.gameObject.SetActive(false);slot.card.gameObject.SetActive(true);
                    CheckBase(slot.card,"reactivated base "+stageIndex);
                    slot.button.onClick.Invoke();
                    Check(book.cardPreview3D.IsOpen,"Base click opens 3D "+stageIndex);
                    CheckBase(book.cardPreview3D.Rig.frontCard,"3D base "+stageIndex);
                    Check(book.cardPreview3D.Rig.frontCard.stageIcon.sprite==badge,"3D stage badge retained");
                    book.cardPreview3D.Close();
                    Capture(panel.View.screen,"base-"+stageIndex+".png");
                }
                Finish(true,"BASE FORMS NO WEAPON PASS: "+checks+" runtime assertions. 12 existing editable cards bound to actual routes; original 22 unlock IDs retained; F8 button, locked rejection, all four stage spreads, skin portraits/names/quotes/weapon visibility, 3D clicks, reactivation/reopen, fallback/base/Boss data, layout preserved; all six ordinary cards show 无 with no weapon image in book/3D/reactivation; all twelve special weapons retained. No device test.");
            }
        }catch(Exception e){Finish(false,"phase="+phase+", page="+page+"\n"+e);}
    }
    static void CheckBase(JourneyCollectionCardView card,string context){
        Check(card.itemName.text=="无",context+" text must be 无");
        Check(card.itemIcon.sprite==null&&!card.itemIcon.enabled,context+" must have no weapon image");
        Check(!card.applySkinOnEnable,context+" must survive reactivation");
    }
    static JourneyCollectionBookView.Group Group(JourneyCollectionBookView book,int stage)=>book.groups.First(g=>!g.boss&&(book.characterStagePages||(int)g.stage==stage));
    static void Compare(JourneyCollectionCardView source,JourneyCollectionCardView actual,string context){
        Check(source!=null&&actual!=null,context+" views");
        Check(actual.portrait.sprite==source.portrait.sprite&&actual.portrait.enabled==source.portrait.enabled,context+" portrait");
        Check(actual.cardTitle.text==source.cardTitle.text&&actual.quote.text==source.quote.text,context+" title/quote");
        Check(actual.itemName.text==source.itemName.text&&actual.itemIcon.sprite==source.itemIcon.sprite&&actual.itemIcon.enabled==source.itemIcon.enabled,context+" weapon");
        if(actual.gameObject.activeInHierarchy){actual.itemName.ForceMeshUpdate();Check(!actual.itemName.isTextOverflowing,context+" full weapon name fits");}
        Check(actual.previewStage==source.previewStage&&actual.stageIcon.sprite==source.stageIcon.sprite,context+" stage");
    }
    static void Capture(JourneyScreenView view,string file){
        var cam=Camera.main;if(cam==null){cam=new GameObject("QA Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.transform.position=new Vector3(0,0,-10);}
        var canvas=view.canvas;var mode=canvas.renderMode;var world=canvas.worldCamera;float distance=canvas.planeDistance;
        var rt=RenderTexture.GetTemporary(1600,900,24);var prior=cam.targetTexture;var active=RenderTexture.active;var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=1;cam.targetTexture=rt;Canvas.ForceUpdateCanvases();cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Output,file),tex.EncodeToPNG());}
        finally{cam.targetTexture=prior;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);canvas.renderMode=mode;canvas.worldCamera=world;canvas.planeDistance=distance;}
    }
    static void Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,args);
    static void Finish(bool ok,string message){SessionState.SetBool(Key,false);File.WriteAllText(Path.Combine(Output,"validation.txt"),message);if(ok)Debug.Log(message);else Debug.LogError(message);EditorApplication.Exit(ok?0:1);}
}
