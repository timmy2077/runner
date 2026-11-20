using UnityEditor;
using UnityEngine;

public static class JourneyRouteTools
{
    [MenuItem("Life Journey/走向与闪卡/打开配置")]
    public static void OpenSettings() => Selection.activeObject = JourneyRouteSettings.Load();

    [MenuItem("Life Journey/走向与闪卡/查看当前图鉴")]
    public static void ShowCollection()
    {
        var journey = LifeJourneySession.Instance;
        if (journey == null || (journey.State != JourneyState.Menu && journey.State != JourneyState.Paused))
        { Debug.LogWarning("请在运行中的主界面或暂停界面查看图鉴。"); return; }
        journey.Events.Routes.ShowCollection(null);
    }

    [MenuItem("Life Journey/走向与闪卡/清空测试图鉴")]
    public static void ClearTestCollection()
    {
        if (!Application.isPlaying || LifeJourneySession.Instance == null || !LifeJourneySession.Instance.IsTestRun)
        { Debug.LogWarning("仅在测试人生中清空测试图鉴；正式收藏独立保留。"); return; }
        JourneyFlashcardCollection.Clear();
        Debug.Log("已清空测试图鉴。");
    }
}

[CustomEditor(typeof(JourneyRouteSettings))]
public class JourneyRouteSettingsEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("走向影响阶段视觉与对应闪卡，不改变年龄能力。当前仅少年小智具有正式参考卡面；其余方向复用样例角色。请为每条配置 Character Sprite / Animator 或仅含视觉的 Prefab，再配置 Card Sprite，完成后关闭 Uses Preview Art。", MessageType.Info);
        DrawDefaultInspector();
        if (GUILayout.Button("验证走向、闪卡与事件引用")) LifeEventValidation.Run();
        if (GUILayout.Button("打开人生抉择配置")) LifeEventTools.OpenSettings();
    }
}
