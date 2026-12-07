using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BossPrefabTools
{
    public const string PrefabPath = "Assets/Resources/Boss/UniversalBoss.prefab";
    const string ControllerPath = "Assets/Animation/Boss/UniversalBoss.controller";
    const string Examples = "Assets/Resources/Boss/Examples";

    [MenuItem("浮生六阶/Boss/生成通用预制体与示例")]
    public static void Generate()
    {
        Folder("Assets/Resources/Boss"); Folder(Examples); Folder("Assets/Animation/Boss/Slots");
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var machine = controller.layers[0].stateMachine;
            int index = 0;
            foreach (BossAnimationState state in Enum.GetValues(typeof(BossAnimationState)))
            {
                string path = "Assets/Animation/Boss/Slots/BossSlot_" + state + ".anim";
                var slot = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (slot == null)
                {
                    slot = new AnimationClip { name = "BossSlot_" + state, frameRate = 12 };
                    AssetDatabase.CreateAsset(slot, path);
                }
                var node = machine.AddState(state.ToString(), new Vector3(240 + index % 2 * 240, index / 2 * 80));
                node.motion = slot;
                if (state == BossAnimationState.Idle) machine.defaultState = node;
                index++;
            }
        }
        var single = Example("OneFormBoss", 1);
        Example("TwoFormBoss", 2);
        Example("ThreeFormBoss", 3);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
        {
            var root = new GameObject("UniversalBoss");
            try
            {
                root.AddComponent<JourneyBossController>();
                var appearance = new GameObject("Appearance").transform;
                appearance.SetParent(root.transform, false);
                var art = new GameObject("Visual"); art.transform.SetParent(appearance, false);
                var renderer = art.AddComponent<SpriteRenderer>();
                renderer.sprite = single.forms[0].sprite;
                renderer.sortingLayerID = SortingLayer.NameToID("item"); renderer.sortingOrder = 9;
                renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
                string materialPath = "Assets/Animation/Boss/BossSprite.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null) { material = renderer.sharedMaterial; AssetDatabase.CreateAsset(material, materialPath); }
                else { UnityEngine.Object.DestroyImmediate(renderer.sharedMaterial); renderer.sharedMaterial = material; }
                var animator = art.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var presentation = root.AddComponent<BossPresentation>();
                presentation.ConfigureReferences(appearance, renderer, animator);
                root.AddComponent<BossActor>().SetDefinition(single);
                appearance.localScale = Vector3.one * single.forms[0].visualHeight / renderer.sprite.bounds.size.y;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("BOSS PREFAB GENERATED: " + PrefabPath);
    }

    static BossDefinition Example(string name, int count)
    {
        string path = Examples + "/" + name + ".asset";
        var data = AssetDatabase.LoadAssetAtPath<BossDefinition>(path);
        if (data != null) return data; // Never overwrite user configuration on a later generation.
        data = ScriptableObject.CreateInstance<BossDefinition>();
        data.title = count + "形态 Boss 示例";
        string[] folders = { "Boss动画/童年期/黑影怪/待机", "Boss动画/少年期/试卷龙/小龙/待机", "Boss动画/少年期/试卷龙/大龙/待机" };
        string[] sprites = { "童年期Boss_00034", "少年期Boss_00048", "少年期Boss2_00025" };
        data.forms = new BossFormDefinition[count];
        for (int i = 0; i < count; i++)
        {
            string folder = "Assets/Sprite/" + folders[i] + "/";
            data.forms[i] = new BossFormDefinition
            {
                title = "形态 " + (i + 1), maxHealth = 100 + i * 80,
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + sprites[i] + ".png"),
                visualHeight = 2.2f + i * 0.3f,
                animations = new BossFormAnimations { idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(folder + "idle.anim") }
            };
            if (data.forms[i].sprite == null || data.forms[i].animations.idle == null)
                throw new InvalidOperationException("Missing Boss example art: " + folder);
        }
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = path.Substring(0, path.LastIndexOf('/')); Folder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
    }

    [MenuItem("浮生六阶/Boss/选择通用Boss预制体")]
    public static void SelectPrefab()
    {
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        EditorGUIUtility.PingObject(Selection.activeObject);
    }

    [MenuItem("浮生六阶/Boss/验证形态切换")]
    public static void Validate()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Require(prefab != null, "Universal Boss prefab missing.");
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            foreach (string name in new[] { "OneFormBoss", "TwoFormBoss", "ThreeFormBoss" })
            {
                var data = AssetDatabase.LoadAssetAtPath<BossDefinition>(Examples + "/" + name + ".asset");
                Require(data != null && data.Validate(out _), "Invalid example " + name);
                var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                try
                {
                    var actor = root.GetComponent<BossActor>();
                    int defeated = 0, changed = 0;
                    actor.Defeated += _ => defeated++;
                    actor.FormChanged += _ => changed++;
                    actor.Initialize(data);
                    var initialPosition = root.transform.localPosition;
                    var initialScale = root.transform.localScale;
                    for (int i = 0; i < data.forms.Length; i++)
                    {
                        Require(actor.FormIndex == i && actor.Health == data.forms[i].maxHealth, "Wrong form health.");
                        Require(actor.Presentation.Renderer.sprite == data.forms[i].sprite, "Wrong form sprite.");
                        var animator = root.GetComponentInChildren<Animator>();
                        var overrides = animator.runtimeAnimatorController as AnimatorOverrideController;
                        Require(overrides != null && overrides["BossSlot_Idle"] == data.forms[i].animations.idle, "Wrong form animation override.");
                        actor.SetAnimation(BossAnimationState.Attack, data.forms[i].attackSeconds);
                        Require(actor.TakeDamage(int.MaxValue), "Lethal damage rejected.");
                        Require(!actor.TakeDamage(1), "Damage accepted during transition or death.");
                        if (i + 1 < data.forms.Length)
                        {
                            Require(actor.IsTransforming && !actor.IsDefeated && defeated == 0, "Early defeat.");
                            actor.SetPaused(true); actor.Advance(100);
                            Require(actor.FormIndex == i, "Paused transformation advanced.");
                            actor.SetPaused(false); actor.Advance(data.forms[i].transformationSeconds + 0.01f);
                        }
                    }
                    Require(actor.IsDefeated && defeated == 1 && changed == data.forms.Length, "Final defeat event count incorrect.");
                    Require(root.transform.localPosition == initialPosition && root.transform.localScale == initialScale, "Animation changed gameplay root.");
                    actor.Initialize(data);
                    Require(actor.FormIndex == 0 && actor.Health == data.forms[0].maxHealth && !actor.IsDefeated, "Reinitialization failed.");
                    var second = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    try
                    {
                        var other = second.GetComponent<BossActor>(); other.Initialize(data);
                        actor.TakeDamage(10);
                        Require(other.Health == other.MaxHealth && actor.Health == actor.MaxHealth - 10, "Boss instances share health.");
                        Require(other.GetComponentInChildren<Animator>().runtimeAnimatorController != animatorController(root), "Boss instances share animation overrides.");
                    }
                    finally { UnityEngine.Object.DestroyImmediate(second); }
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
            var fallback = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            try
            {
                var actor = fallback.GetComponent<BossActor>();
                actor.Initialize(null, Resources.Load<Sprite>("JourneyArt/BossGhost"));
                Require(!actor.IsConfigured && !actor.TakeDamage(100), "Route challenge gained health.");
            }
            finally { UnityEngine.Object.DestroyImmediate(fallback); }
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
        Debug.Log("BOSS PREFAB VALIDATION PASSED: 1/2/3 forms, animation overrides, transition immunity, pause, reset, root isolation and route fallback.");
    }

    public static void GenerateAndValidate() { Generate(); Validate(); }
    static RuntimeAnimatorController animatorController(GameObject root) => root.GetComponentInChildren<Animator>().runtimeAnimatorController;
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

[CustomEditor(typeof(BossActor))]
public sealed class BossActorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var actor = (BossActor)target;
        if (actor.Definition != null && !actor.Definition.Validate(out string error))
            EditorGUILayout.HelpBox(error, MessageType.Error);
        EditorGUILayout.HelpBox("所有 Boss 共用此预制体。更换 Definition 配置各形态血量与动画；关卡中请在 JourneyDemonSettings 的 Boss 字段指定配置。", MessageType.Info);
        if (!Application.isPlaying) return;
        EditorGUILayout.LabelField("当前形态", (actor.FormIndex + 1) + " / " + actor.FormCount);
        EditorGUILayout.LabelField("血量", actor.Health + " / " + actor.MaxHealth);
        EditorGUILayout.LabelField("状态", actor.IsDefeated ? "已击败" : actor.IsTransforming ? "变身中" : "正常");
        if (GUILayout.Button("测试受伤 10 点"))
        {
            var journey = actor.GetComponent<JourneyBossController>();
            if (journey != null && journey.Definition != null) journey.TakeHit(10); else actor.TakeDamage(10);
        }
        if (GUILayout.Button("播放攻击动画（仅外观）")) actor.PlayAttack();
    }
}
