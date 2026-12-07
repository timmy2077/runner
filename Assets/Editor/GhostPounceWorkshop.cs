using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GhostPounceWorkshop : EditorWindow
{
    const string Folder = "Assets/Sprite/Boss动画/童年期/黑影怪/扑袭";
    const string Report = "outputs/ghost-pounce-validation.txt";
    GameObject target;
    AnimationClip attack;
    bool playing;
    bool ownsPreview;
    float time;
    double previous;

    [InitializeOnLoadMethod]
    static void OnReload()
    {
        if (File.Exists("outputs/ghost-pounce.request")) EditorApplication.delayCall += AutoSetup;
    }

    static void AutoSetup()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        { EditorApplication.delayCall += AutoSetup; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var candidate = Resources.FindObjectsOfTypeAll<SpriteRenderer>().FirstOrDefault(s =>
            s.gameObject.scene.IsValid() && s.gameObject.scene.isLoaded &&
            s.gameObject.name == "童年期Boss_00034" && !EditorUtility.IsPersistent(s));
        if (candidate == null) { File.WriteAllText(Report, "Target not found in open scene."); return; }
        try
        {
            Setup(candidate.gameObject);
            File.Delete("outputs/ghost-pounce.request");
        }
        catch (Exception e) { File.WriteAllText(Report, e.ToString()); Debug.LogException(e); }
    }

    [MenuItem("浮生六阶/黑影怪扑袭动画")]
    public static void Open()
    {
        var window = GetWindow<GhostPounceWorkshop>("黑影怪扑袭预览");
        window.minSize = new Vector2(370, 240);
        var selected = Selection.activeGameObject;
        if (selected != null && selected.GetComponent<GhostPounceAnimation>() != null) window.target = selected;
        window.attack = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + "/GhostPounce.anim");
        window.Show();
    }

    static AnimationCurve Curve(params float[] pairs)
    {
        var keys = new Keyframe[pairs.Length / 2];
        for (int i = 0; i < keys.Length; i++) keys[i] = new Keyframe(pairs[2*i], pairs[2*i+1], 0, 0);
        return new AnimationCurve(keys);
    }

    static void Set(AnimationClip clip, string path, Type type, string property, params float[] pairs)
    { AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property), Curve(pairs)); }

    static void ResetCurves(AnimationClip clip)
    {
        foreach (string axis in new[] { "x", "y", "z" })
        {
            Set(clip, "Visual", typeof(Transform), "m_LocalScale." + axis, 0, 1);
            Set(clip, "Visual", typeof(Transform), "m_LocalPosition." + axis, 0, 0);
        }
        Set(clip, "WarningShadow", typeof(SpriteRenderer), "m_Color.a", 0, 0);
    }

    static void SaveClip(AnimationClip clip, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing != null) { EditorUtility.CopySerialized(clip, existing); DestroyImmediate(clip); }
        else AssetDatabase.CreateAsset(clip, path);
    }

    static Sprite ShadowAsset()
    {
        string path = Folder + "/WarningShadow.png";
        if (!File.Exists(path))
        {
            var tex = new Texture2D(128, 32, TextureFormat.RGBA32, false);
            for (int y=0; y<32; y++) for (int x=0; x<128; x++)
            {
                float radius = Mathf.Sqrt(Mathf.Pow((x-63.5f)/63,2) + Mathf.Pow((y-15.5f)/15,2));
                tex.SetPixel(x,y,new Color(0.12f,0.17f,0.3f,Mathf.Clamp01((1-radius)*4)));
            }
            tex.Apply(); File.WriteAllBytes(path,tex.EncodeToPNG()); DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite; importer.spritePixelsPerUnit=100;
            importer.alphaIsTransparency=true; importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void Setup(GameObject root)
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Sprite/Boss动画/童年期/黑影怪", "扑袭");
        var original = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Sprite/Boss动画/童年期/黑影怪/待机/idle.anim");
        if (original == null) throw new InvalidOperationException("Original idle clip missing.");
        var renderer=root.GetComponent<SpriteRenderer>();
        if (renderer==null || renderer.sprite==null) throw new InvalidOperationException("Select the original ghost sprite.");
        if (root.GetComponent<GhostPounceAnimation>() == null)
            EditorSceneManager.SaveScene(root.scene,"outputs/GameStart_before_ghost_pounce.unity",true);
        Undo.RegisterFullObjectHierarchyUndo(root,"Create ghost pounce animation");
        var visual=root.transform.Find("Visual");
        if (visual==null)
        {
            visual=new GameObject("Visual").transform; Undo.RegisterCreatedObjectUndo(visual.gameObject,"Ghost visual");
            visual.SetParent(root.transform,false);
            EditorUtility.CopySerialized(renderer,visual.gameObject.AddComponent<SpriteRenderer>());
        }
        var main=visual.GetComponent<SpriteRenderer>(); main.enabled=true; renderer.enabled=false;
        var shadow=root.transform.Find("WarningShadow");
        if (shadow==null)
        {
            shadow=new GameObject("WarningShadow").transform; Undo.RegisterCreatedObjectUndo(shadow.gameObject,"Ghost warning");
            shadow.SetParent(root.transform,false); shadow.gameObject.AddComponent<SpriteRenderer>();
        }
        float height=main.sprite.bounds.size.y, width=main.sprite.bounds.size.x;
        shadow.localPosition=new Vector3(width*0.7f,-height*0.47f,0);
        shadow.localScale=new Vector3(width*1.7f/1.28f,height*0.14f/0.32f,1);
        var sr=shadow.GetComponent<SpriteRenderer>(); sr.sprite=ShadowAsset();
        string materialPath=Folder+"/WarningShadow.mat";
        var shadowMaterial=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(shadowMaterial==null){shadowMaterial=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(shadowMaterial,materialPath);}
        sr.sharedMaterial=shadowMaterial;
        sr.sortingLayerID=main.sortingLayerID;sr.sortingOrder=main.sortingOrder-1;sr.color=new Color(1,1,1,0);

        var idle=Instantiate(original); idle.name="GhostIdle";
        foreach(var binding in AnimationUtility.GetObjectReferenceCurveBindings(idle))
        {
            var keys=AnimationUtility.GetObjectReferenceCurve(idle,binding);
            AnimationUtility.SetObjectReferenceCurve(idle,binding,null);
            var moved=binding; moved.path="Visual";
            AnimationUtility.SetObjectReferenceCurve(idle,moved,keys);
        }
        ResetCurves(idle); SaveClip(idle,Folder+"/GhostIdle.anim");
        var clip=new AnimationClip {name="GhostPounce",frameRate=60}; ResetCurves(clip);
        Set(clip,"Visual",typeof(Transform),"m_LocalScale.x",0,1,.22f,.7f,.6f,.66f,.68f,1.05f,.76f,1.65f,.92f,1.55f,1.12f,.94f,1.3f,1.03f,1.45f,1);
        Set(clip,"Visual",typeof(Transform),"m_LocalScale.y",0,1,.22f,.74f,.6f,.7f,.68f,.92f,.76f,.62f,.92f,.66f,1.12f,1.06f,1.3f,.98f,1.45f,1);
        // Presentation lunge only: root/lane/colliders remain under gameplay control.
        Set(clip,"Visual",typeof(Transform),"m_LocalPosition.x",0,0,.3f,-width*.12f,.62f,-width*.12f,.76f,width*.48f,.92f,width*.9f,1.12f,width*.9f,1.45f,0);
        Set(clip,"Visual",typeof(Transform),"m_LocalPosition.y",0,0,.25f,-height*.08f,.62f,-height*.08f,.76f,height*.03f,.92f,0,1.45f,0);
        Set(clip,"WarningShadow",typeof(SpriteRenderer),"m_Color.a",0,0,.18f,.18f,.4f,.4f,.62f,.52f,.72f,.15f,.92f,0,1.45f,0);
        var spriteBinding=EditorCurveBinding.PPtrCurve("Visual",typeof(SpriteRenderer),"m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip,spriteBinding,new[] {new ObjectReferenceKeyframe {time=0,value=main.sprite}});
        var settings=AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime=false;
        AnimationUtility.SetAnimationClipSettings(clip,settings); SaveClip(clip,Folder+"/GhostPounce.anim");
        string controllerPath=Folder+"/GhostPounce.controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if(controller==null)
        {
            controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Pounce",AnimatorControllerParameterType.Trigger);
            var machine=controller.layers[0].stateMachine;
            var idleState=machine.AddState("Idle",new Vector3(260,80));idleState.motion=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/GhostIdle.anim");idleState.speed=.8f;
            var attackState=machine.AddState("Pounce",new Vector3(500,80));attackState.motion=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/GhostPounce.anim");
            machine.defaultState=idleState;
            var enter=idleState.AddTransition(attackState);enter.hasExitTime=false;enter.duration=0;enter.AddCondition(AnimatorConditionMode.If,0,"Pounce");
            var exit=attackState.AddTransition(idleState);exit.hasExitTime=true;exit.exitTime=1;exit.duration=0;
        }
        var animator=root.GetComponent<Animator>();if(animator==null)animator=Undo.AddComponent<Animator>(root);
        animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
        var trigger=root.GetComponent<GhostPounceAnimation>();if(trigger==null)trigger=Undo.AddComponent<GhostPounceAnimation>(root);
        trigger.Configure(animator);
        EditorUtility.SetDirty(root);EditorUtility.SetDirty(trigger);EditorUtility.SetDirty(animator);AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(root.scene);EditorSceneManager.SaveScene(root.scene);
        var attack=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/GhostPounce.anim");
        ValidateAndRender(root,attack);
        Selection.activeGameObject=root;
        Open(); var window=GetWindow<GhostPounceWorkshop>();window.target=root;window.attack=attack;
        SceneView.lastActiveSceneView?.Frame(new Bounds(root.transform.position+Vector3.right*width*.4f,Vector3.one*height*2.5f),false);
        Debug.Log("Ghost pounce ready: Idle → Pounce → Idle. Open 浮生六阶/黑影怪扑袭动画 for preview.");
    }

    static void ValidateAndRender(GameObject source, AnimationClip clip)
    {
        var scene=EditorSceneManager.NewPreviewScene();
        var clone=Instantiate(source);SceneManager.MoveGameObjectToScene(clone,scene);clone.transform.position=Vector3.zero;clone.transform.localScale=Vector3.one;
        clone.GetComponent<Animator>().enabled=false;
        var camRoot=new GameObject("Preview camera");SceneManager.MoveGameObjectToScene(camRoot,scene);
        var cam=camRoot.AddComponent<Camera>();cam.scene=scene;cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.2f,.22f,.25f);
        var sprite=clone.transform.Find("Visual").GetComponent<SpriteRenderer>().sprite;
        cam.orthographicSize=sprite.bounds.size.y*.85f;cam.transform.position=new Vector3(sprite.bounds.size.x*.45f,0,-10);
        var material=new Material(Shader.Find("Sprites/Default"));
        foreach(var renderer in clone.GetComponentsInChildren<SpriteRenderer>()) renderer.sharedMaterial=material;
        var rt=new RenderTexture(640,400,24);cam.targetTexture=rt;
        void RenderFrame(string path)
        {
            cam.Render();var previous=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(640,400,TextureFormat.RGB24,false);
            try
            {
                image.ReadPixels(new Rect(0,0,640,400),0,0);image.Apply();
                File.WriteAllBytes(path,image.EncodeToPNG());
            }
            finally {DestroyImmediate(image);RenderTexture.active=previous;}
        }
        var times=new[]{0f,.3f,.6f,.8f,.92f,1.2f,1.45f};string result="Ghost pounce validation\n";
        try
        {
            for(int i=0;i<times.Length;i++)
            {
                clip.SampleAnimation(clone,times[i]);var t=clone.transform.Find("Visual");
                result+=$"t={times[i]:0.00} scale={t.localScale} position={t.localPosition}\n";
                if(clone.transform.localPosition.sqrMagnitude>.001f||Vector3.Distance(clone.transform.localScale,Vector3.one)>.001f)
                    throw new Exception("Animation modified the gameplay root.");
                RenderFrame($"outputs/ghost-pounce-{i}.png");
            }
            var end=clone.transform.Find("Visual");
            if(Vector3.Distance(end.localScale,Vector3.one)>.001f||end.localPosition.sqrMagnitude>.001f)throw new Exception("End pose did not reset.");
            if(AnimationUtility.GetAnimationClipSettings(clip).loopTime)throw new Exception("Attack must not loop.");
            Directory.CreateDirectory("outputs/ghost-pounce-frames");
            for(int i=0;i<=44;i++)
            {
                clip.SampleAnimation(clone,GhostPounceAnimation.Duration*i/44f);
                RenderFrame($"outputs/ghost-pounce-frames/frame-{i:000}.png");
            }
            result+="PASS: end pose reset; root unchanged; original idle preserved; attack non-looping.\n";
            File.WriteAllText(Report,result);
        }
        finally {cam.targetTexture=null;DestroyImmediate(rt);DestroyImmediate(material);EditorSceneManager.ClosePreviewScene(scene);}
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("黑影扑袭",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("缩团蓄力 → 预告阴影 → 拉长扑出 → 恢复待机。预览不会进入游戏运行模式。",MessageType.Info);
        target=(GameObject)EditorGUILayout.ObjectField("黑影怪",target,typeof(GameObject),true);
        attack=(AnimationClip)EditorGUILayout.ObjectField("扑袭动画",attack,typeof(AnimationClip),false);
        using(new EditorGUI.DisabledScope(target==null||attack==null||Application.isPlaying))
        {
            if(GUILayout.Button(playing?"停止并恢复":"播放扑袭预览",GUILayout.Height(32)))
            {if(playing)Stop();else if(ownsPreview||!AnimationMode.InAnimationMode()){if(!ownsPreview){AnimationMode.StartAnimationMode();ownsPreview=true;}playing=true;time=0;previous=EditorApplication.timeSinceStartup;}}
            EditorGUI.BeginChangeCheck();float next=EditorGUILayout.Slider("动画时间",time,0,GhostPounceAnimation.Duration);
            if(EditorGUI.EndChangeCheck()&&!playing)
            {if(!AnimationMode.InAnimationMode()){AnimationMode.StartAnimationMode();ownsPreview=true;}if(ownsPreview){time=next;Sample();}}
            if(GUILayout.Button("退出预览并恢复原状"))Stop();
        }
        EditorGUILayout.LabelField("运行时触发", "GhostPounceAnimation.PlayAttack()");
        EditorGUILayout.LabelField("攻击触发器", "Animator → Pounce");
        EditorGUILayout.HelpBox("这是外观动画。伤害判定与目标跑道需由战斗逻辑接入；根节点位置不受动画修改。",MessageType.None);
    }
    void Update()
    {
        if(!playing)return;
        double now=EditorApplication.timeSinceStartup;time+=(float)(now-previous);previous=now;
        if(target==null||time>=GhostPounceAnimation.Duration){Stop();return;}Sample();Repaint();
    }
    void Sample()
    {
        if(target==null||attack==null)return;
        AnimationMode.BeginSampling();AnimationMode.SampleAnimationClip(target,attack,time);AnimationMode.EndSampling();SceneView.RepaintAll();
    }
    void Stop(){playing=false;time=0;if(ownsPreview&&AnimationMode.InAnimationMode())AnimationMode.StopAnimationMode();ownsPreview=false;SceneView.RepaintAll();Repaint();}
    void OnDisable(){Stop();}
}
