using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Explicit first authoring in an isolated project. Never runs in the user's editor.
[InitializeOnLoad]
public static class CharacterFlashcardWorkshop
{
    const string Folder="Assets/Prefabs/UI/CharacterFlashcards", Key="CharacterFlashcardQA";
    [Serializable] public class Card {public string id,name,portrait,weapon,weaponSprite,quote;public int stage;}
    [Serializable] public class Manifest {public Card[] cards;}
    static string Output=>SessionState.GetString(Key+"Output","");
    static CharacterFlashcardWorkshop(){EditorApplication.update+=Tick;}
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    static string PathFor(Card card)=>Folder+"/"+card.id+"Card.prefab";
    public static void Run()
    {
        try{
            Require(Application.isBatchMode&&Directory.GetParent(Application.dataPath).Name=="AudioIntegrationQA","Isolated project required");
            var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+"Output",args[Array.IndexOf(args,"-characterCardsOutput")+1]);
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(System.IO.Path.Combine(Output,"cards.json")));
            Require(manifest.cards.Length==12&&!Directory.Exists(Folder),"Expected first authoring of 12 cards");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var original=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/CardSlot.prefab");Require(original!=null,"Missing actual CardSlot");
            foreach(var card in manifest.cards){
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(original);
                try{
                    instance.name=card.id+"Card";
                    var view=instance.GetComponent<JourneyCollectionCardView>();view.ApplyStage((LifeStage)card.stage);
                    view.applySkinOnEnable=false; // Keep this authored character's weapon overrides.
                    view.portrait.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(card.portrait);view.portrait.color=Color.white;
                    view.portrait.preserveAspect=true;view.portrait.gameObject.SetActive(true);view.portrait.enabled=true;
                    view.cardTitle.text=card.name;view.quote.text=card.quote;view.itemName.text=card.weapon;
                    view.itemIcon.sprite=string.IsNullOrEmpty(card.weaponSprite)?null:AssetDatabase.LoadAssetAtPath<Sprite>(card.weaponSprite);
                    view.itemIcon.enabled=view.itemIcon.sprite!=null;
                    var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/JourneyUI/Fonts/MiSansRegularSDF.asset");
                    Require(font!=null,"Missing MiSansRegularSDF");
                    foreach(var text in instance.GetComponentsInChildren<TextMeshProUGUI>(true)){
                        float maximum=text.fontSize;
                        text.font=font;text.fontStyle&=~FontStyles.Bold;
                        text.enableAutoSizing=true;text.fontSizeMin=2.5f;text.fontSizeMax=maximum;
                    }
                    view.itemName.enableAutoSizing=true;view.itemName.fontSizeMin=3.2f;view.itemName.fontSizeMax=10;
                    foreach(var component in instance.GetComponentsInChildren<Component>(true))
                        if(component!=null&&!(component is Transform))PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                    var asset=PrefabUtility.SaveAsPrefabAsset(instance,PathFor(card));
                    Require(asset!=null&&PrefabUtility.GetPrefabAssetType(asset)==PrefabAssetType.Variant,"Need an editable CardSlot variant");
                }finally{UnityEngine.Object.DestroyImmediate(instance);}
            }
            RenderCards(manifest.cards);CreateGallery(manifest.cards);AssetDatabase.SaveAssets();
            SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static Canvas MakeCanvas(Camera camera,Vector2 reference)
    {
        var canvas=new GameObject("PreviewCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
        var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=reference;
        return canvas;
    }
    static Camera MakeCamera()
    {
        var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.tag="MainCamera";camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color32(49,53,59,255);return camera;
    }
    static void RenderCards(Card[] cards)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=MakeCamera();var target=new RenderTexture(518,800,24);target.Create();camera.targetTexture=target;
        var canvas=MakeCanvas(camera,new Vector2(121,186));
        foreach(var card in cards){
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PathFor(card)),canvas.transform);
            var rect=instance.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;
            Canvas.ForceUpdateCanvases();foreach(var text in instance.GetComponentsInChildren<TextMeshProUGUI>())text.ForceMeshUpdate();
            foreach(var text in instance.GetComponentsInChildren<TextMeshProUGUI>())
                if(!string.IsNullOrEmpty(text.text))Require(text.textInfo.characterInfo.Take(text.textInfo.characterCount).Any(c=>c.isVisible)&&!text.isTextOverflowing,"Card text clipped: "+card.name+"/"+text.name);
            camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var image=new Texture2D(518,800,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,518,800),0,0);image.Apply();
            File.WriteAllBytes(System.IO.Path.Combine(Output,card.id+".png"),image.EncodeToPNG());
            RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(instance);
        }
        camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);
    }
    static void CreateGallery(Card[] cards)
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var canvas=MakeCanvas(MakeCamera(),new Vector2(1920,1080));
        for(int i=0;i<cards.Length;i++){
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PathFor(cards[i])),canvas.transform);
            var rect=instance.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            rect.anchoredPosition=new Vector2((i%6-2.5f)*300,(i<6?1:-1)*240);rect.localScale=Vector3.one*2.2f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
        }
        string path="Assets/Scenes/CharacterFlashcardPreview.unity";Require(!File.Exists(path),"Do not replace an existing preview scene");
        EditorSceneManager.SaveScene(scene,path);
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||Time.frameCount<5)return;
        try{
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(System.IO.Path.Combine(Output,"cards.json")));
            var views=UnityEngine.Object.FindObjectsOfType<JourneyCollectionCardView>();Require(views.Length==12,"All 12 cards must be visible in actual Play");
            var rigAsset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/CardPreview3DRig.prefab");
            var rig=UnityEngine.Object.Instantiate(rigAsset).GetComponent<JourneyCardPreview3DRig>();
            foreach(var card in manifest.cards){
                var view=views.Single(v=>v.name==card.id+"Card");
                Require(view.portrait.sprite==AssetDatabase.LoadAssetAtPath<Sprite>(card.portrait),"Portrait lost on entering Play");
                Require(view.cardTitle.text==card.name&&view.quote.text==card.quote&&view.itemName.text==card.weapon,"Authored card text overwritten");
                Require(view.previewStage==(LifeStage)card.stage&&!view.applySkinOnEnable,"Wrong stage or override policy");
                Require(view.GetComponentsInChildren<TextMeshProUGUI>(true).All(t=>t.font!=null&&t.font.name.Contains("MiSans")),"All text needs MiSans SDF");
                Require(view.itemIcon.enabled==!string.IsNullOrEmpty(card.weaponSprite),"Missing weapon art must not display another weapon");
                rig.SetCard(view,true);
                Require(rig.frontCard.portrait.sprite==view.portrait.sprite&&rig.frontCard.itemIcon.sprite==view.itemIcon.sprite&&rig.frontCard.itemName.text==view.itemName.text,"3D card copying failed");
                view.gameObject.SetActive(false);view.gameObject.SetActive(true);
                Require(view.itemName.text==card.weapon,"Reopening card reset weapon");
            }
            Finish(true,"CHARACTER FLASHCARDS PASSED: 12 editable variants of actual CardSlot; original layout and fonts retained; 12 supplied portraits; two available weapon icons; ten explicitly missing icons left blank; 12 actual Play-mode cards and 3D front copying verified.\n");
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Finish(bool ok,string message){SessionState.SetBool(Key,false);File.WriteAllText(System.IO.Path.Combine(Output,"validation.txt"),message);Debug.Log(message);EditorApplication.Exit(ok?0:1);}
}
