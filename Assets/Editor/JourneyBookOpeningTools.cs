using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

// Explicit installation into the user's existing prefab; never rebuild its hierarchy.
public static class JourneyBookOpeningTools
{
    public const string PrefabPath = "Assets/Prefabs/UI/CollectionBook.prefab";
    public const string ClipPath = "Assets/Animations/UI/CollectionBook/BookOpening.anim";
    public const string ControllerPath = "Assets/Animations/UI/CollectionBook/BookOpening.controller";
    const string FrameFolder = "Assets/Resources/JourneyUI/CollectionBook/OpeningFrames/";

    [Serializable] sealed class Endpoint
    {
        public int[] bounds;
        public int[] output_position;
        public int[] output_size;
    }
    [Serializable] sealed class Endpoints { public Endpoint OpenBook; }

    [MenuItem("浮生六阶/UI/接入已有书本开启动画")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("请退出运行后配置开书动画。");
        AssetDatabase.Refresh();
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var existing = root.GetComponent<JourneyBookOpening>();
            if (existing != null && existing.HasBindings)
            {
                Debug.Log("开书动画已接入，保留现有动画、预制体布局和Inspector设置。");
                return;
            }
            var closeNode = root.transform.Find("SafeArea/CloseBook");
            var openNode = root.transform.Find("SafeArea/OpenBook");
            if (closeNode == null || openNode == null)
                throw new InvalidOperationException("需要现有 SafeArea/CloseBook 与 SafeArea/OpenBook 节点。");
            var close = closeNode.GetComponent<Image>();
            var open = openNode.GetComponent<Image>();
            if (close == null || open == null) throw new InvalidOperationException("两个书本节点都需要Image。");
            var sprites = Enumerable.Range(1, 12).Select(i => AssetDatabase.LoadAssetAtPath<Sprite>(
                FrameFolder + "BookOpening_" + i.ToString("00") + ".png")).ToArray();
            if (sprites.Any(s => s == null)) throw new InvalidOperationException("开书12帧Sprite缺失。");
            Directory.CreateDirectory(Path.GetDirectoryName(ClipPath));
            AssetDatabase.Refresh();
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = "BookOpening", frameRate = 14 };
                var keys = sprites.Select((sprite, i) => new ObjectReferenceKeyframe {
                    time = i / 14f, value = sprite }).ToList();
                keys.Add(new ObjectReferenceKeyframe { time = 12 / 14f, value = sprites[11] });
                AnimationUtility.SetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite"), keys.ToArray());
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = false; AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, ClipPath);
            }
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                var state = controller.layers[0].stateMachine.AddState("BookOpening");
                state.motion = clip; state.writeDefaultValues = false;
                controller.layers[0].stateMachine.defaultState = state;
            }
            var animator = close.GetComponent<Animator>();
            if (animator == null) animator = close.gameObject.AddComponent<Animator>();
            // This node's former controller reference is missing; preserve any valid custom controller.
            if (animator.runtimeAnimatorController != null && animator.runtimeAnimatorController != controller)
                throw new InvalidOperationException("CloseBook已有有效Animator控制器，请手动配置组件，避免覆盖自定义动画。");
            animator.runtimeAnimatorController = controller;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            close.sprite = sprites[0]; close.type = Image.Type.Simple; close.preserveAspect = true;
            AlignLastFrame(close, open, sprites[11]);
            var player = existing != null ? existing : root.AddComponent<JourneyBookOpening>();
            player.closeBook = close; player.openBook = open.gameObject;
            var content = open.transform.Find("BookContent");
            player.bookContent = content != null ? content.gameObject : null;
            player.closeBookAnimator = animator; player.openingClip = clip;
            var book = root.GetComponent<JourneyCollectionBookView>();
            if (book != null) book.opening = player;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("BOOK OPENING INSTALLED: preserved authored hierarchy; aligned final sprite; CloseBook -> OpenBook/BookContent.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // One-time calibration. Runtime playback never writes a RectTransform.
    static void AlignLastFrame(Image close, Image open, Sprite last)
    {
        string manifest = Path.GetFullPath("outputs/图鉴开书动画/source_manifest.json");
        var endpoint = JsonUtility.FromJson<Endpoints>(File.ReadAllText(manifest)).OpenBook;
        var source = open.sprite;
        if (source == null) throw new InvalidOperationException("OpenBook需要展开原图。");
        var rect = open.rectTransform.rect;
        float scale = open.preserveAspect ? Mathf.Min(rect.width/source.rect.width, rect.height/source.rect.height) : 0;
        if (scale <= 0) throw new InvalidOperationException("请给OpenBook启用Preserve Aspect并配置有效尺寸。");
        float pixelScale = (float)endpoint.output_size[0] / (endpoint.bounds[2]-endpoint.bounds[0]);
        float offsetX = endpoint.output_position[0] - endpoint.bounds[0]*pixelScale;
        float offsetY = endpoint.output_position[1] + 160 - endpoint.bounds[1]*pixelScale;
        float width = last.rect.width, height = last.rect.height;
        var target = close.rectTransform;
        var localPoint = new Vector3(rect.center.x-source.rect.width*scale/2
            +(target.pivot.x*width-offsetX)*scale/pixelScale,
            rect.center.y+source.rect.height*scale/2
            -((1-target.pivot.y)*height-offsetY)*scale/pixelScale, 0);
        var parent = target.parent;
        Vector3 targetPosition;
        float targetWidth, targetHeight;
        if (parent == open.rectTransform.parent)
        {
            // Prefab-content canvases can have a zero world scale before the editor
            // lays them out. Sibling-space calibration does not depend on that scale.
            var openRect = open.rectTransform;
            targetPosition = openRect.localPosition + openRect.localRotation*Vector3.Scale(openRect.localScale, localPoint);
            targetWidth = width*scale/pixelScale*Mathf.Abs(openRect.localScale.x/target.localScale.x);
            targetHeight = height*scale/pixelScale*Mathf.Abs(openRect.localScale.y/target.localScale.y);
        }
        else
        {
            targetPosition = parent.InverseTransformPoint(open.rectTransform.TransformPoint(localPoint));
            targetWidth = parent.InverseTransformVector(open.rectTransform.TransformVector(Vector3.right*width*scale/pixelScale)).magnitude;
            targetHeight = parent.InverseTransformVector(open.rectTransform.TransformVector(Vector3.up*height*scale/pixelScale)).magnitude;
        }
        if (targetWidth <= 0 || targetHeight <= 0) throw new InvalidOperationException("书本画布尚未布局，无法校准尺寸。");
        target.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetWidth);
        target.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetHeight);
        targetPosition.z = target.localPosition.z;
        target.localPosition = targetPosition;
    }
}
