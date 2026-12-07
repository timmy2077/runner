using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit migration in the isolated QA copy. Existing visual layouts are preserved.
public static class BossArenaConfiguration
{
    static readonly List<string> Changed = new List<string>();
    const string Campaign = "Assets/Resources/Boss/Campaign";
    static string output;
    public static void Run()
    {
        try
        {
            if (!Application.isBatchMode || Directory.GetParent(Application.dataPath).Name != "StageMapCleanupQA") throw new Exception("Use isolated QA.");
            var args = Environment.GetCommandLineArgs(); output = args[Array.IndexOf(args,"-bossArenaOutput")+1];
            Configure();
            File.WriteAllLines(Path.Combine(output,"changed-assets.txt"),Changed);
            Debug.Log("BOSS ARENA CONFIGURED");
            BossArenaValidation.Run();
        }
        catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
    static T Load<T>(string path) where T:UnityEngine.Object
    { var value=AssetDatabase.LoadAssetAtPath<T>(path); if(value==null)throw new Exception("Missing asset: "+path); return value; }
    static void Folder(string path)
    {
        if(AssetDatabase.IsValidFolder(path)) return;
        var parent=path.Substring(0,path.LastIndexOf('/')); Folder(parent);
        AssetDatabase.CreateFolder(parent,path.Substring(parent.Length+1)); Changed.Add(path+".meta");
    }
    static void Track(string path) { if(!Changed.Contains(path)) Changed.Add(path); if(!Changed.Contains(path+".meta"))Changed.Add(path+".meta"); }
    static BossFormDefinition Form(string title,string sprite,string idle,string attack,float height,int hp)
    {
        return new BossFormDefinition { title=title, maxHealth=hp, visualHeight=height, transformationSeconds=1,
            sprite=Load<Sprite>(sprite), warningSeconds=2,attackSeconds=1.6f,recoverySeconds=2.5f,
            animations=new BossFormAnimations { idle=string.IsNullOrEmpty(idle)?null:Load<AnimationClip>(idle),
                attack=string.IsNullOrEmpty(attack)?null:Load<AnimationClip>(attack) } };
    }
    static BossDefinition Definition(string name,string title,params BossFormDefinition[] forms)
    {
        var path=Campaign+"/"+name+".asset";
        var data=AssetDatabase.LoadAssetAtPath<BossDefinition>(path);
        if(data==null) { data=ScriptableObject.CreateInstance<BossDefinition>();data.title=title;data.forms=forms;AssetDatabase.CreateAsset(data,path);Track(path); }
        if(!data.Validate(out string error))throw new Exception(error);
        return data;
    }
    static AnimationClip AdaptPounce()
    {
        const string path="Assets/Animation/Boss/Campaign/GhostPounceCombat.anim";
        var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(path); if(existing!=null)return existing;
        Folder("Assets/Animation/Boss/Campaign");
        var source=Load<AnimationClip>("Assets/Sprite/Boss动画/童年期/黑影怪/扑袭/GhostPounce.anim");
        var clip=new AnimationClip {name="GhostPounceCombat",frameRate=source.frameRate};
        // Source is animated from the parent of Visual; the common Boss animator is on Visual.
        foreach(var binding in AnimationUtility.GetCurveBindings(source))
            if(binding.path=="Visual") { var target=binding;target.path="";AnimationUtility.SetEditorCurve(clip,target,AnimationUtility.GetEditorCurve(source,binding)); }
        foreach(var binding in AnimationUtility.GetObjectReferenceCurveBindings(source))
            if(binding.path=="Visual") { var target=binding;target.path="";AnimationUtility.SetObjectReferenceCurve(clip,target,AnimationUtility.GetObjectReferenceCurve(source,binding)); }
        AnimationUtility.SetAnimationClipSettings(clip,AnimationUtility.GetAnimationClipSettings(source));
        AssetDatabase.CreateAsset(clip,path);Track(path);return clip;
    }
    static void Configure()
    {
        Folder(Campaign);
        const string medium="Assets/Art/Boss/MediumWhirlwind.png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(medium);
        if(importer==null)throw new Exception("Medium whirlwind image not prepared.");
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.spritePixelsPerUnit=100;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
        importer.maxTextureSize=512;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();Track(medium);
        Changed.Add("Assets/Art/Boss.meta");
        var ghost=Form("黑影怪","Assets/Sprite/Boss动画/童年期/黑影怪/待机/童年期Boss_00034.png","Assets/Sprite/Boss动画/童年期/黑影怪/待机/idle.anim",null,2.2f,12);
        ghost.animations.attack=AdaptPounce();
        var small=Form("小试卷龙","Assets/Sprite/Boss动画/少年期/试卷龙/小龙/待机/少年期Boss_00048.png","Assets/Sprite/Boss动画/少年期/试卷龙/小龙/待机/idle.anim","Assets/Sprite/Boss动画/少年期/试卷龙/小龙/哈气攻击/attack.anim",1.8f,10);
        var big=Form("大试卷龙","Assets/Sprite/Boss动画/少年期/试卷龙/大龙/待机/少年期Boss2_00025.png","Assets/Sprite/Boss动画/少年期/试卷龙/大龙/待机/idle.anim","Assets/Sprite/Boss动画/少年期/试卷龙/大龙/哈气攻击/atack1.anim",2.6f,14);
        big.animations.telegraph=Load<AnimationClip>("Assets/Sprite/Boss动画/少年期/试卷龙/大龙/仰天长笑预告/attack.anim");
        var normal=Form("路牌巨人","Assets/Sprite/Boss动画/青年期/路牌巨人/普通形态/待机/青年期Boss_1.png","Assets/Sprite/Boss动画/青年期/路牌巨人/普通形态/待机/idle.anim","Assets/Sprite/Boss动画/青年期/路牌巨人/共用攻击/列车/car.anim",2.6f,12);
        var rage=Form("暴走路牌巨人","Assets/Sprite/Boss动画/青年期/路牌巨人/暴走形态/待机/青年期Boss_暴走_1.png","Assets/Sprite/Boss动画/青年期/路牌巨人/暴走形态/待机/idle.anim","Assets/Sprite/Boss动画/青年期/路牌巨人/共用攻击/列车/car.anim",2.9f,16);
        var windSmall=Form("小旋风","Assets/Sprite/Boss动画/中年期/时间旋风/小旋风/待机/龙卷风_1.png","Assets/Sprite/Boss动画/中年期/时间旋风/小旋风/待机/idle.anim","Assets/Sprite/Boss动画/中年期/时间旋风/小旋风/待机/idle.anim",1.7f,8);
        var windMedium=Form("中旋风",medium,null,null,2.3f,10);
        var windBig=Form("大旋风","Assets/Sprite/Boss动画/中年期/时间旋风/大旋风/待机/frame_0032.png","Assets/Sprite/Boss动画/中年期/时间旋风/大旋风/待机/idle.anim","Assets/Sprite/Boss动画/中年期/时间旋风/大旋风/待机/idle.anim",3,12);
        var definitions=new[]{Definition("ChildhoodBoss","黑影怪",ghost),Definition("AdolescenceBoss","试卷长龙",small,big),
            Definition("YoungAdultBoss","路牌巨人",normal,rage),Definition("MiddleAgeBoss","时间旋风",windSmall,windMedium,windBig)};
        var settings=Load<LifeJourneySettings>("Assets/Resources/LifeJourneySettings.asset");
        for(int i=0;i<4;i++) {
            var d=settings.demonSettings.Find(settings.stages[i+1].demon);
            d.boss=definitions[i];d.title=definitions[i].title;d.sprite=definitions[i].forms[0].sprite;d.tint=Color.white;
            d.resolution="你战胜了"+d.title+"，可以继续向前了。";
        }
        EditorUtility.SetDirty(settings.demonSettings);Track(AssetDatabase.GetAssetPath(settings.demonSettings));
        settings.endingTitle="你成功走过这一生";
        settings.endingText="从懵懂出发，走过童年的恐惧、少年的迷茫、青年的岔路与中年的风雨。\n你曾跑得很快，也曾走得很慢，却始终没有停下。\n如今抵达岁月的尽头，那些勇敢与温柔，都已成为这一生的光。";
        EditorUtility.SetDirty(settings);Track(AssetDatabase.GetAssetPath(settings));
        ConfigureWarning();
        const string transitionPath="Assets/Prefabs/UI/StageTransition.prefab";
        var transition=PrefabUtility.LoadPrefabContents(transitionPath);
        try {
            var presenter=transition.GetComponent<JourneyStageIntroductionView>();
            if(presenter==null) { presenter=transition.AddComponent<JourneyStageIntroductionView>();presenter.popText=false;presenter.displaySeconds=4;presenter.entranceState="StageTransition"; }
            PrefabUtility.SaveAsPrefabAsset(transition,transitionPath);Track(transitionPath);
        } finally { PrefabUtility.UnloadPrefabContents(transition); }
        const string hudPath="Assets/Prefabs/UI/GameHUD.prefab";
        var hud=PrefabUtility.LoadPrefabContents(hudPath);
        try {
            var view=hud.GetComponent<JourneyLevelHUDView>();
            if(view!=null) { if(view.bossPortraits.Length<6)Array.Resize(ref view.bossPortraits,6);for(int i=0;i<4;i++)view.bossPortraits[i+1]=definitions[i].forms[0].sprite; }
            PrefabUtility.SaveAsPrefabAsset(hud,hudPath);Track(hudPath);
        }finally{PrefabUtility.UnloadPrefabContents(hud);}
        var bindings=new List<string>();
        string[] folders={"Childhood","Adolescence","YoungAdult","MiddleAge"};
        for(int i=0;i<4;i++) {
            string path="Assets/Prefabs/StageMaps/"+folders[i]+"/BossChunk.prefab";
            ConfigureChunk(path,folders[i]);
            string scenePath="Assets/Scenes/Start "+(i+2)+".unity";
            var scene=EditorSceneManager.OpenScene(scenePath);
            var spawner=UnityEngine.Object.FindObjectOfType<ChunkSpawner>();
            spawner.bossChunk=Load<GameObject>(path);spawner.bossWarningSeconds=2;
            // Boss is a separate terminal region, never a random ordinary chunk.
            foreach(var group in spawner.difficultyLevels) if(group?.chunks!=null)group.chunks=group.chunks.Where(p=>p!=spawner.bossChunk).ToArray();
            EditorUtility.SetDirty(spawner);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(spawner.bossChunk,out string guid,out long id);
            bindings.Add(scenePath+"|"+guid+"|"+id);
        }
        File.WriteAllLines(Path.Combine(output,"scene-bindings.txt"),bindings);
        File.WriteAllText(Path.Combine(output,"resource-notes.txt"),"四关形态：黑影怪1；试卷长龙2；路牌巨人2；旋风3。\n中旋风来自用户提供的中龙.png，为静态图，未找到独立待机/攻击序列。小/大旋风使用现有循环旋转动画，没有额外独立攻击片段。\n黑影扑袭使用原动画的 Visual 绑定重定向副本，原素材不改。小/大龙哈气、大龙仰天长笑、巨人正常/暴走/列车均已绑定。\n");
        AssetDatabase.SaveAssets();
    }
    static void ConfigureChunk(string path,string stage)
    {
        bool missing=AssetDatabase.LoadAssetAtPath<GameObject>(path)==null;
        GameObject root=missing?UnityEngine.Object.Instantiate(Load<GameObject>("Assets/Prefabs/StageMaps/Childhood/BossChunk.prefab")):PrefabUtility.LoadPrefabContents(path);
        try {
            if(missing && PrefabUtility.IsPartOfPrefabInstance(root))PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            root.name="BossChunk";
            if(missing)foreach(var renderer in JourneyChunkBounds.FindBackgrounds(root))renderer.sprite=Load<Sprite>("Assets/Art/StageMaps/"+stage+".png");
            if(!root.GetComponentsInChildren<Collider2D>(true).Any(c=>c.gameObject.layer==9 && !c.isTrigger)) {
                var span=JourneyChunkBounds.Measure(root,-9,36);
                var ground=new GameObject("Ground");ground.layer=9;ground.transform.SetParent(root.transform,false);
                ground.transform.localPosition=new Vector3((span.left+span.right)*.5f,-5.31f,0);
                var collider=ground.AddComponent<BoxCollider2D>();collider.size=new Vector2(span.Width+.02f,1);
            }
            PrefabUtility.SaveAsPrefabAsset(root,path);Track(path);
        } finally { if(missing)UnityEngine.Object.DestroyImmediate(root);else PrefabUtility.UnloadPrefabContents(root); }
    }
    static void ConfigureWarning()
    {
        const string path="Assets/Prefabs/UI/BossWarningPanel.prefab";
        var prefab=AssetDatabase.LoadAssetAtPath<JourneyBossWarningView>(path);
        if(prefab==null) {
            var root=new GameObject("BossWarningPanel",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            try {
                var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=150;
                var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
                var imageRoot=new GameObject("WarningArtwork",typeof(RectTransform),typeof(Image));imageRoot.transform.SetParent(root.transform,false);
                var rect=(RectTransform)imageRoot.transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.55f);rect.sizeDelta=new Vector2(1000,300);
                var image=imageRoot.GetComponent<Image>();image.sprite=Load<Sprite>("Assets/Resources/JourneyUI/BossWarning/BossWarning.png");image.preserveAspect=true;image.raycastTarget=false;
                var view=root.AddComponent<JourneyBossWarningView>();view.canvas=canvas;
                prefab=PrefabUtility.SaveAsPrefabAsset(root,path).GetComponent<JourneyBossWarningView>();Track(path);
            } finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        var ui=Load<JourneyUIPrefabs>("Assets/Resources/JourneyUIPrefabs.asset");ui.bossWarning=prefab;EditorUtility.SetDirty(ui);Track(AssetDatabase.GetAssetPath(ui));
    }
}
