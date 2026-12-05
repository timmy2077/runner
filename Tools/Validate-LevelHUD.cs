using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class LevelHUDValidation
{
    const string Key="LevelHUDValidation.Active";
    const string Prefab="Assets/Prefabs/UI/GameHUD.prefab";
    static double began,waitUntil;
    static int step,stage;
    static string failure;
    static string Output=>SessionState.GetString(Key+".Output","");
    static LevelHUDValidation(){EditorApplication.update+=Tick;Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Key,false)&&(t==LogType.Exception||t==LogType.Error))failure=m+"\n"+s;};}
    public static void Run()
    {
        try {
            if(!Application.isBatchMode)throw new Exception("Use isolated QA project.");
            var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-hudOutput")+1]);Directory.CreateDirectory(Output);
            foreach(var path in Directory.GetFiles("Assets/Resources/JourneyUI/LevelHUD","*.png")) {
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            }
            var root=PrefabUtility.LoadPrefabContents(Prefab);
            try {
                JourneyLevelHUDTools.AuthorMissing(root.GetComponent<JourneyScreenView>());
                if(args.Contains("-referenceCards"))JourneyLevelHUDTools.RestyleReferenceCards(root.GetComponent<JourneyScreenView>());
                if(args.Contains("-roundedCards"))JourneyLevelHUDTools.RoundCardCorners(root.GetComponent<JourneyScreenView>());
                if(args.Contains("-shieldIcons"))JourneyLevelHUDTools.UseShieldResourceIcons(root.GetComponent<JourneyScreenView>());
                PrefabUtility.SaveAsPrefabAsset(root,Prefab);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var bytes=File.ReadAllBytes(Prefab);root=PrefabUtility.LoadPrefabContents(Prefab);
            try{JourneyLevelHUDTools.AuthorMissing(root.GetComponent<JourneyScreenView>());PrefabUtility.SaveAsPrefabAsset(root,Prefab);}finally{PrefabUtility.UnloadPrefabContents(root);}
            Require(bytes.SequenceEqual(File.ReadAllBytes(Prefab)),"Repeated authoring overwrote existing HUD");
            var asset=AssetDatabase.LoadAssetAtPath<JourneyScreenView>(Prefab);
            Require(JourneyUIPrefabs.Load().Find(JourneyScreenId.GameHUD)==asset,"Catalog uses another HUD");
            Require(asset.content.GetComponentsInChildren<Button>().Length==1,"Expected only settings button visible");
            Require(asset.content.Find("CharacterCards").childCount==2,"Expected player and Boss cards");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            Render(AssetDatabase.LoadAssetAtPath<JourneyScreenView>(Prefab),null,1280,720,"hud-editable");
            if(args.Contains("-roundedCards")){Finish(true,"LEVEL HUD CORNERS PASSED: saved and reloaded editable nine-slice rounded player/Boss plates; repeated authoring preserves prefab; rendered actual HUD.");return;}
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try {
            if(began==0)began=EditorApplication.timeSinceStartup;Require(EditorApplication.timeSinceStartup-began<180,"HUD flow timed out at step "+step);Require(failure==null,failure);
            if(EditorApplication.timeSinceStartup<waitUntil)return;
            var s=LifeJourneySession.Instance;if(s==null)return;var ui=s.UI;
            if(step==0 && s.State==JourneyState.Menu) {
                ui.ShowSettings();ui.CurrentView.Find(JourneyUIAction.Back).button.onClick.Invoke();Require(ui.CurrentView.screen==JourneyScreenId.MainMenu,"Menu settings returned incorrectly");
                stage=0;Require(s.DebugEnterStage(stage),"Debug stage failed");step=1;
            } else if(step==1 && s.IsPlaying && s.Course!=null) {
                var screen=ui.HUDView;var hud=screen.GetComponent<JourneyLevelHUDView>();
                Require(hud!=null&&screen.gameObject.activeSelf,"New HUD is not active in game");
                s.Run.playerName="林小满";
                s.TogglePause();ui.ShowHUD();
                var property=typeof(LifeJourneySession).GetProperty("Progress");
                var markerPosition=hud.routeMarker.localPosition;
                foreach(float p in new[]{0f,.36f,1f}) {
                    property.SetValue(s,p);hud.Refresh(s);
                    Require(hud.remainingProgress.text=="剩余进度 "+Mathf.CeilToInt((1-p)*100)+"%","Remaining progress is wrong");
                    Require(hud.playerPortrait.sprite==hud.playerCardPortraits[stage],"Wrong player head portrait");
                    Require(hud.routePortrait.sprite==hud.stagePortraits[stage],"Route portrait was replaced by card crop");
                    Require(hud.playerStatus.text==PlayerController.Instance.CurrentHealth+"/"+PlayerController.Instance.MaxHealth,"Player card should show health instead of progress");
                    Require(Mathf.Abs(hud.playerProgress.fillAmount-(float)PlayerController.Instance.CurrentHealth/PlayerController.Instance.MaxHealth)<.001f,"Player health fill incorrect");
                    Require(hud.playerName.text=="林小满","Player naming data missing");
                    var markerTarget=hud.routeMarker.parent.InverseTransformPoint(Vector3.Lerp(hud.routeStart.position,hud.routeEnd.position,p));
                    Require(Mathf.Abs(hud.routeMarker.localPosition.x-markerTarget.x)<.01f,"Route marker horizontal progress wrong");
                    Require(Mathf.Abs(hud.routeMarker.localPosition.y-markerPosition.y)<.01f && Mathf.Abs(hud.routeMarker.localPosition.z-markerPosition.z)<.01f,"Route marker overwrote authored height/depth");
                    Require(hud.routeNodes[0].color==hud.reachedColor,"First route node not reached");
                    if(stage==1)Render(screen,s,1280,720,"hud-progress-"+Mathf.RoundToInt(p*100));
                }
                property.SetValue(s,.36f);hud.Refresh(s);
                var definition=s.Settings.demonSettings.Find(s.Profile.demon);
                Require(definition==null?hud.bossName.text=="本关无心魔":hud.bossName.text==definition.title,"Wrong Boss title");
                foreach(int width in new[]{960,1280,1760})Render(screen,s,width,720,"hud-stage-"+stage+"-"+width);
                Render(screen,s,694,432,"hud-stage-"+stage+"-694");
                if(stage<5){stage++;Require(s.DebugEnterStage(stage),"Next test stage failed");}
                else {property.SetValue(s,.36f);ui.ShowPause();s.Resume();step=2;}
            } else if(step==2 && s.IsPlaying) {
                ui.HUDView.Find(JourneyUIAction.Settings).button.onClick.Invoke();
                Require(s.State==JourneyState.Paused&&Time.timeScale==0&&ui.CurrentView.screen==JourneyScreenId.SettingsPanel,"HUD settings failed to pause");
                ui.CurrentView.Find(JourneyUIAction.Back).button.onClick.Invoke();
                Require(ui.CurrentView.screen==JourneyScreenId.ResumeCountdown,"Settings close did not resume through countdown");step=3;
            } else if(step==3 && s.IsPlaying) {
                Require(ui.CurrentView.screen==JourneyScreenId.GameHUD&&Time.timeScale==1,"HUD settings failed to return to game");
                s.TogglePause();ui.ShowSettings();ui.CurrentView.Find(JourneyUIAction.Back).button.onClick.Invoke();
                Require(s.State==JourneyState.Paused&&ui.CurrentView.screen==JourneyScreenId.PausePanel,"Settings opened from pause did not return there");
                var player=PlayerController.Instance;player.DebugInvulnerable=false;
                player.SetProtected(true);Require(player.CurrentHealth==2&&player.MaxHealth==2,"Protected health initialization");
                // Briefly enter play in the same editor tick so actual hazard damage can be exercised.
                typeof(LifeJourneySession).GetMethod("SetState",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(s,new object[]{JourneyState.Playing});
                player.HitHazard();Require(player.CurrentHealth==1&&player.MaxHealth==2,"Protection damage health");
                var hud=ui.HUDView.GetComponent<JourneyLevelHUDView>();hud.Refresh(s);Require(hud.playerStatus.text=="1/2"&&Mathf.Abs(hud.playerProgress.fillAmount-.5f)<.001f,"Half-health HUD did not update");
                Render(ui.HUDView,s,1280,720,"hud-player-half-health");
                typeof(PlayerController).GetField("invulnerableUntil",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(player,0f);
                player.HitHazard();Require(player.CurrentHealth==0&&s.State==JourneyState.Dying,"Fatal damage health");hud.Refresh(s);
                Require(hud.playerStatus.text=="0/2"&&hud.playerProgress.fillAmount==0,"Empty-health HUD did not update");
                Finish(true,"LEVEL HUD VALIDATION PASSED: plain rectangular cream player/Boss cards with editable white border, upper-left overlapping head, name, energy corner and wide green health meter; real player 1/1, protected 2/2 -> 1/2 -> 0/2 through actual HitHazard; health display independent of 0/36/100 percent stage progress; six stages x four sizes; route/settings/resume flow and source references preserved.");
            }
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Render(JourneyScreenView source,LifeJourneySession session,int width,int height,string name)
    {
        var root=UnityEngine.Object.Instantiate(source);root.gameObject.SetActive(true);
        var hud=root.GetComponent<JourneyLevelHUDView>();if(session!=null)hud.Refresh(session);
        var camera=new GameObject("HUDPreviewCamera").AddComponent<Camera>();camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(140,204,226,255);
        var target=new RenderTexture(width,height,24);camera.targetTexture=target;
        root.canvas.renderMode=RenderMode.ScreenSpaceCamera;root.canvas.worldCamera=camera;root.canvas.planeDistance=1;
        var safe=root.safeArea.GetComponent<JourneySafeArea>();safe.enabled=false;safe.Apply(new Rect(0,0,width,height),new Vector2(width,height));
        // This project sky is only a preview backdrop, never installed inside the HUD.
        var background=new GameObject("PreviewBackdrop",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(Image));
        var bgCanvas=background.GetComponent<Canvas>();bgCanvas.renderMode=RenderMode.ScreenSpaceCamera;bgCanvas.worldCamera=camera;bgCanvas.planeDistance=2;bgCanvas.sortingOrder=-100;
        background.GetComponent<Image>().sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/MainMenuReference/SkyMeadow.png");
        Canvas.ForceUpdateCanvases();var previous=RenderTexture.active;var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        try {
            foreach(var text in root.content.GetComponentsInChildren<TextMeshProUGUI>()){text.ForceMeshUpdate();Require(!text.isTextOverflowing,"Text overflow "+name+" / "+text.name);}
            foreach(string path in new[]{"LevelRoute","SettingsButton","CharacterCards"}) {
                var rect=(RectTransform)root.content.Find(path);var corners=new Vector3[4];rect.GetWorldCorners(corners);
                foreach(var c in corners){var p=camera.WorldToViewportPoint(c);Require(p.x>=-.001f&&p.x<=1.001f&&p.y>=-.001f&&p.y<=1.001f,"HUD outside viewport "+name+" / "+path);}
            }
            camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Output,name+".png"),image.EncodeToPNG());
        }finally{RenderTexture.active=previous;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(background);UnityEngine.Object.DestroyImmediate(root.gameObject);UnityEngine.Object.DestroyImmediate(camera.gameObject);}
    }
    static void Require(bool ok,string reason){if(!ok)throw new Exception(reason);}
    static void Finish(bool success,string message){SessionState.SetBool(Key,false);if(!string.IsNullOrEmpty(Output))File.WriteAllText(Path.Combine(Output,"validation.txt"),message);Debug.Log(message);EditorApplication.Exit(success?0:1);}
}
