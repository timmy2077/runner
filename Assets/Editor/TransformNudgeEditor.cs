using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Decorate Unity's own inspector so its position/rotation/scale and UI anchor controls remain available.
[CustomEditor(typeof(Transform)), CanEditMultipleObjects]
public sealed class TransformNudgeEditor : TransformNudgeInspector
{
    protected override string NativeEditorName => "UnityEditor.TransformInspector";
}

[CustomEditor(typeof(RectTransform)), CanEditMultipleObjects]
public sealed class RectTransformNudgeEditor : TransformNudgeInspector
{
    protected override string NativeEditorName => "UnityEditor.RectTransformEditor";
}

public abstract class TransformNudgeInspector : Editor
{
    const string EnabledKey = "Journey.TransformNudge.Enabled";
    const string StepKey = "Journey.TransformNudge.Step";
    static float movementStep = 0.5f;
    Editor nativeEditor;
    MethodInfo nativeSceneGUI;
    protected abstract string NativeEditorName { get; }

    protected virtual void OnEnable()
    {
        movementStep = EditorPrefs.GetFloat(StepKey, 0.5f);
        if (!IsValidStep(movementStep)) movementStep = 0.5f;
        Type nativeType = typeof(Editor).Assembly.GetType(NativeEditorName);
        if (nativeType == null) return;
        nativeEditor = CreateEditor(targets, nativeType);
        nativeSceneGUI = nativeType.GetMethod("OnSceneGUI", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    }

    protected virtual void OnDisable()
    {
        if (nativeEditor != null) DestroyImmediate(nativeEditor);
    }

    public override void OnInspectorGUI()
    {
        if (nativeEditor != null) nativeEditor.OnInspectorGUI();
        else DrawDefaultInspector();

        EditorGUILayout.Space(3);
        bool enabled = EditorPrefs.GetBool(EnabledKey, true);
        bool nextEnabled = EditorGUILayout.ToggleLeft(new GUIContent("方向微移", "默认开启。上下调整 Y，左右调整 X；只对齐正在移动的轴。支持 Ctrl+Z 撤销。"), enabled);
        if (enabled != nextEnabled) EditorPrefs.SetBool(EnabledKey, nextEnabled);
        if (!nextEnabled) return;

        bool isUI = target is RectTransform;
        EditorGUILayout.LabelField(new GUIContent(isUI ? "UI 像素坐标 · Anchored Position" : "本地坐标 · Position", "普通 Transform 使用场景单位；UI 使用 anchoredPosition 像素坐标。"), EditorStyles.miniLabel);
        EditorGUI.BeginChangeCheck();
        movementStep = EditorGUILayout.FloatField(new GUIContent("移动步长", "输入任意大于 0 的步长，例如 0.1、0.5、1 或 2。按方向对齐到下一个步长刻度；默认 0.5 时，0.65 向右到 1，向左到 0.5。"), movementStep);
        if (EditorGUI.EndChangeCheck() && IsValidStep(movementStep)) EditorPrefs.SetFloat(StepKey, movementStep);
        if (!IsValidStep(movementStep))
        {
            EditorGUILayout.HelpBox("请输入大于 0 的有限步长。", MessageType.Info);
            return;
        }
        const float buttonWidth = 34;
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.FlexibleSpace();
            DrawArrow("↑", "向上：Y 对齐到下一个步长刻度", 1, 1, buttonWidth);
            GUILayout.FlexibleSpace();
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.FlexibleSpace();
            DrawArrow("←", "向左：X 对齐到上一个步长刻度", 0, -1, buttonWidth);
            DrawArrow("↓", "向下：Y 对齐到上一个步长刻度", 1, -1, buttonWidth);
            DrawArrow("→", "向右：X 对齐到下一个步长刻度", 0, 1, buttonWidth);
            GUILayout.FlexibleSpace();
        }
    }

    void DrawArrow(string text, string tooltip, int axis, int direction, float width)
    {
        if (GUILayout.Button(new GUIContent(text, tooltip), GUILayout.Width(width), GUILayout.Height(24)))
            Nudge(targets, axis, direction, movementStep);
    }

    // RectTransform's native scene handles (anchors/pivot) belong to its editor.
    protected virtual void OnSceneGUI()
    {
        if (nativeEditor != null && nativeSceneGUI != null) nativeSceneGUI.Invoke(nativeEditor, null);
    }

    public override bool RequiresConstantRepaint()
    {
        return nativeEditor != null && nativeEditor.RequiresConstantRepaint();
    }

    public static void Nudge(UnityEngine.Object[] selection, int axis, int direction, float step = 0.5f)
    {
        if (axis < 0 || axis > 1 || direction == 0 || !IsValidStep(step)) return;
        // Record the full selection together: one click is one Undo operation.
        Undo.RecordObjects(selection, "方向微移");
        foreach (UnityEngine.Object item in selection)
        {
            Transform transform = item as Transform;
            if (transform == null || (transform.hideFlags & HideFlags.NotEditable) != 0) continue;
            RectTransform rect = transform as RectTransform;
            Vector3 position = rect != null ? rect.anchoredPosition3D : transform.localPosition;
            float snapped = Snap(position[axis], direction, step);
            if (snapped == position[axis]) continue;
            position[axis] = snapped;
            if (rect != null) rect.anchoredPosition3D = position;
            else transform.localPosition = position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
            EditorUtility.SetDirty(transform);
        }
        SceneView.RepaintAll();
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    static bool IsValidStep(float step)
    {
        return step > 0 && !float.IsNaN(step) && !float.IsInfinity(step);
    }

    public static float Snap(float value, int direction, float step = 0.5f)
    {
        if (direction == 0 || float.IsNaN(value) || float.IsInfinity(value) || !IsValidStep(step)) return value;
        double scaled = (double)value / step;
        double nearest = Math.Round(scaled);
        // Float noise around a grid point must not consume a click without visibly moving.
        double tolerance = Math.Min(0.25, Math.Max(0.000001, Math.Abs(scaled) * 0.0000001));
        if (Math.Abs(scaled - nearest) <= tolerance) scaled = nearest;
        double next = direction > 0 ? Math.Floor(scaled) + 1 : Math.Ceiling(scaled) - 1;
        float result = (float)(next * step);
        return float.IsInfinity(result) ? value : result;
    }
}
