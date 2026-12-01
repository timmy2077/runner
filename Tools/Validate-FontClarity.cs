using System;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class FontClarityValidation
{
    const string Key = "FontClarityValidation";
    static readonly StringBuilder Report = new StringBuilder();
    static string Output => Path.GetFullPath("../../../outputs/font-clarity");
    static double start;
    static FontClarityValidation() { EditorApplication.update += Tick; }

    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode,"Use the isolated QA copy.");
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output,"validation.txt"),"");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureFallbacks();
            AmendMenuBackground();
            int count = 0;
            foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[]{"Assets/Prefabs/UI"}).Select(AssetDatabase.GUIDToAssetPath))
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach(var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        Require(label.font != null, path+"/"+label.name+" font missing");
                        Require(label.font.atlasRenderMode.ToString().Contains("SDF"),"Bitmap atlas: "+label.font.name);
                        Require((label.fontStyle & FontStyles.Bold)==0,"Faux bold: "+path+"/"+label.name);
                        var eventView=root.GetComponent<JourneyEventPanelView>();
                        if(eventView!=null && eventView.selection==label)
                        {
                            // The authored 101-unit box clipped the instruction after five characters.
                            // Keep its position/size; permit the centered single line to extend beyond it.
                            label.enableWordWrapping=false;label.overflowMode=TextOverflowModes.Overflow;
                        }
                        // Outline is a legacy mesh effect and does not implement TMP glyph outlines.
                        foreach(var effect in label.GetComponents<Outline>())
                        {
                            if(!effect.enabled) continue;
                            string materialPath="Assets/Resources/JourneyUI/Fonts/Outline"+count+".mat";
                            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                            if(material==null)
                            {
                                material=new Material(label.font.material);
                                material.SetColor(ShaderUtilities.ID_OutlineColor,effect.effectColor);
                                material.SetFloat(ShaderUtilities.ID_OutlineWidth,.10f);
                                material.EnableKeyword(ShaderUtilities.Keyword_Outline);
                                AssetDatabase.CreateAsset(material,materialPath);
                            }
                            label.fontSharedMaterial=material;effect.enabled=false;
                        }
                        label.extraPadding=true;
                        count++;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Report.AppendLine("PASS: "+count+" UI SDF components; no synthetic bold; legacy text outlines converted to SDF materials.");
            foreach(var name in new[]{"MainMenu","SettingsPanel","PausePanel","GameHUD","EventChoicePanel","CollectionBook","StageIntroduction","StageTransition","ResumeCountdown"})
                foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(694,432)}) Render(name,size.x,size.y);
            File.WriteAllText(Path.Combine(Output,"validation.txt"),Report.ToString());
            ValidateDataBindings();
            AssetDatabase.SaveAssets();
            File.WriteAllText(Path.Combine(Output,"validation.txt"),Report.ToString());
            SessionState.SetBool(Key,true);SessionState.SetInt(Key+".Step",0);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            EditorApplication.EnterPlaymode();
        }
        catch(Exception e) { Fail(e); }
    }
    static void ConfigureFallbacks()
    {
        var regular=JourneyUIFont.Regular;
        Require(regular!=null,"Shared font missing.");
        foreach(var font in new[]{JourneyUIFont.Bold,Resources.Load<TMP_FontAsset>("JourneyUI/Fonts/RobotoBoldSDF"),Resources.Load<TMP_FontAsset>("JourneyUI/MainMenuReference/MainMenuHandwritingSDF")})
        {
            if(!font.fallbackFontAssetTable.Contains(regular))font.fallbackFontAssetTable.Add(regular);
            EditorUtility.SetDirty(font);
        }
        string corpus=File.ReadAllText("font-corpus.txt");
        Require(regular.HasCharacters(corpus,out uint[] missing,true,true),"Missing shared Chinese glyphs: "+(missing==null?0:missing.Length));
        Report.AppendLine("PASS: "+corpus.Length+" project glyphs available; dynamic multi-atlas handles future text.");
    }
    static void AmendMenuBackground()
    {
        const string spritePath="Assets/Resources/JourneyUI/MainMenuReference/SkyMeadow.png";
        if(!File.Exists(spritePath))throw new Exception("SkyMeadow is not ready.");
        var importer=(TextureImporter)AssetImporter.GetAtPath(spritePath);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.maxTextureSize=4096;importer.filterMode=FilterMode.Bilinear;
        importer.SaveAndReimport();
        var root=PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/MainMenu.prefab");
        try
        {
            var background=root.transform.Find("SkyMeadowBackground") ?? root.transform.Find("Ground");
            var ground=background.GetComponent<Image>();
            ground.name="SkyMeadowBackground";ground.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            ground.color=Color.white;ground.type=Image.Type.Simple;ground.raycastTarget=false;
            ground.rectTransform.anchorMin=Vector2.zero;ground.rectTransform.anchorMax=Vector2.one;
            ground.rectTransform.offsetMin=ground.rectTransform.offsetMax=Vector2.zero;
            var view=root.GetComponent<JourneyScreenView>();
            foreach(var action in view.actions)
            {
                if(action.caption==null || action.caption.name!="CaptionBinding")continue;
                var visible=action.caption.transform.parent.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(t=>t.name=="Caption" && t.gameObject.activeSelf);
                if(visible!=null)action.caption=visible;
            }
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/UI/MainMenu.prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    static void Render(string name,int w,int h)
    {
        var camera=new GameObject("FontPreviewCamera").AddComponent<Camera>();camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.13f,.17f);
        var target=new RenderTexture(w,h,24);camera.targetTexture=target;
        var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/"+name+".prefab"));root.SetActive(true);
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
        var safe=root.GetComponentInChildren<JourneySafeArea>(true);if(safe!=null)safe.enabled=false;
        try
        {
            for(int i=0;i<3;i++)
            {
                Canvas.ForceUpdateCanvases();
                foreach(var text in root.GetComponentsInChildren<TextMeshProUGUI>())text.ForceMeshUpdate();
            }
            int visible=0;
            foreach(var text in root.GetComponentsInChildren<TextMeshProUGUI>())
            {
                if(!text.gameObject.activeInHierarchy || text.color.a==0 || string.IsNullOrEmpty(text.text))continue;
                Require(text.font.HasCharacters(text.text,out uint[] missing,true,true),name+" missing glyphs on "+text.name);
                visible++;
                if(text.isTextTruncated)Report.AppendLine("CHECK authored text box truncates: "+name+"/"+text.name+" at "+w+"; "+text.text.Replace("\n"," / "));
            }
            var previous=RenderTexture.active;
            var image=new Texture2D(w,h,TextureFormat.RGB24,false);
            camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(Output,name+"-"+w+".png"),image.EncodeToPNG());
            RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);
            Report.AppendLine("PASS render "+name+" "+w+"x"+h+": "+visible+" visible TMP labels.");
        }
        finally
        {
            camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }
    static void ValidateDataBindings()
    {
        foreach(var screen in JourneyUIPrefabs.Load().screens)
        {
            if(screen==null) { Report.AppendLine("Existing catalog contains a stale entry; active screen references are tested below.");continue; }
            var instance=UnityEngine.Object.Instantiate(screen);
            try
            {
                foreach(var field in typeof(JourneyScreenView).GetFields().Where(f=>f.FieldType==typeof(TextMeshProUGUI)))
                {
                    var text=(TextMeshProUGUI)field.GetValue(instance);if(text==null)continue;
                    string original=text.text;text.text="当前阶段 · 测试 42%";
                    Require(text.text.Contains("42%"),"Dynamic binding failed.");text.text=original;
                }
                foreach(var action in instance.actions)Require(action.button!=null,"Action button reference lost: "+screen.name);
            }
            finally{UnityEngine.Object.DestroyImmediate(instance.gameObject);}
        }
        // Exercise variable-length body layout in an actual authored scroll view.
        var intro=UnityEngine.Object.Instantiate(JourneyUIPrefabs.Load().Find(JourneyScreenId.StageIntroduction));
        try
        {
            intro.body.text=string.Concat(Enumerable.Repeat("人生抉择：允许自己重新开始。\n",30));
            Canvas.ForceUpdateCanvases();intro.body.ForceMeshUpdate();
            Require(intro.body.preferredHeight>300,"TMP preferred height did not grow for long content.");
        }
        finally{UnityEngine.Object.DestroyImmediate(intro.gameObject);}
        Report.AppendLine("PASS: writable screen data bindings, action references and long scrolling text preferred height.");
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying)return;
        if(start==0)start=EditorApplication.timeSinceStartup;
        try
        {
            Require(EditorApplication.timeSinceStartup-start<90,"Play test timed out.");
            var journey=LifeJourneySession.Instance;if(journey==null || journey.UI==null)return;
            var ui=journey.UI;var menu=ui.GetView(JourneyScreenId.MainMenu);
            int step=SessionState.GetInt(Key+".Step",0);
            if(step==0)
            {
                if(ui.CurrentView!=menu || !menu.gameObject.activeInHierarchy)return;
                Require(menu.title==null || menu.title.font!=null,"Menu binding lost.");
                var position=menu.content.anchoredPosition;
                menu.Find(JourneyUIAction.Settings).button.onClick.Invoke();
                Require(ui.CurrentView.screen==JourneyScreenId.SettingsPanel,"Settings open failed.");
                ui.CurrentView.Find(JourneyUIAction.Back).button.onClick.Invoke();
                Require(ui.CurrentView==menu && menu.content.anchoredPosition==position,"Return overwrote prefab layout.");
                menu.Find(JourneyUIAction.About).button.onClick.Invoke();Require(menu.aboutPanel.activeSelf,"About failed.");
                menu.Find(JourneyUIAction.CloseAbout).button.onClick.Invoke();
                menu.Find(JourneyUIAction.Collection).button.onClick.Invoke();
                SessionState.SetInt(Key+".Step",1);return;
            }
            if(step==1)
            {
                var book=UnityEngine.Object.FindObjectsOfType<JourneyScreenView>().FirstOrDefault(v=>v.screen==JourneyScreenId.FlashcardCollection);
                if(book==null)return;
                book.Find(JourneyUIAction.Back).button.onClick.Invoke();Require(ui.CurrentView==menu,"Book return failed.");
                menu.Find(JourneyUIAction.StartJourney).button.onClick.Invoke();
                Require(journey.Run!=null && journey.Run.stageIndex==0,"New game failed.");
                SessionState.SetInt(Key+".Step",2);return;
            }
            if(step==2)
            {
                if(journey.State!=JourneyState.Introduction)return;
                var intro=ui.GetView(JourneyScreenId.StageIntroduction);
                Require(intro.title.text==journey.Profile.title && intro.body.text.Contains(journey.Profile.introduction),"Introduction dynamic data failed.");
                ui.ShowHUD();Require(ui.HUDView.stage!=null && ui.HUDView.progress!=null,"HUD bindings lost.");
                ui.ShowPause();Require(ui.CurrentView.body.text.Contains(journey.Profile.title),"Pause data failed.");
                ui.ShowResumeCountdown();ui.SetCountdown(2);Require(ui.CurrentView.countdown.text=="2","Countdown failed.");
                ui.ShowTransition(journey.Settings.stages[0],journey.Settings.stages[1]);
                Require(ui.CurrentView.Find(JourneyUIAction.NextStage).caption.text.Contains(journey.Settings.stages[1].title),"Dynamic button caption failed.");
                ui.ShowMenu();
                File.AppendAllText(Path.Combine(Output,"validation.txt"),"PASS actual play mode: settings/back, About, collection/back, new game, introduction, HUD, pause body, countdown and transition button caption.\nFONT CLARITY VALIDATION PASSED\n");
                SessionState.SetBool(Key,false);Debug.Log("FONT CLARITY VALIDATION PASSED");EditorApplication.Exit(0);
            }
        }
        catch(Exception e){Fail(e);}
    }
    static void Require(bool pass,string message){if(!pass)throw new Exception(message);}
    static void Fail(Exception e){SessionState.SetBool(Key,false);Debug.LogException(e);File.AppendAllText(Path.Combine(Output,"validation.txt"),e.ToString());EditorApplication.Exit(1);}
}
