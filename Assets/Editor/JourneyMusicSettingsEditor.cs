using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(JourneyMusicSettings))]
public sealed class JourneyMusicSettingsEditor : Editor
{
    [MenuItem("浮生六阶/音频/打开音乐配置")]
    public static void SelectSettings()
    {
        var settings = JourneyMusicSettings.Load();
        if (settings == null) { Debug.LogWarning("找不到 JourneyMusicSettings.asset"); return; }
        Selection.activeObject = settings;
        EditorGUIUtility.PingObject(settings);
    }
    [MenuItem("浮生六阶/音频/打开音乐试听页")]
    public static void OpenAudition() => Application.OpenURL(new System.Uri(
        System.IO.Path.Combine(Application.dataPath, "Audio/MusicPreview~/音乐试听.html")).AbsoluteUri);

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("主界面、图鉴与Boss分别使用独立音乐，六时期自动切换；结局无音乐。Boss入场切曲，结束恢复时期音乐，暂停保留战斗曲并降低音量。Boss槽关闭或缺失时回退时期音乐。加载页默认静音，场景激活后按目标场景重新选曲；如需在加载页保留上一首曲子，关闭 Mute During Loading。MIDI 和母带保留在 Assets/Audio/MusicSource~。", MessageType.Info);
        if (GUILayout.Button("打开九首完整试听")) OpenAudition();
        DrawDefaultInspector();
    }
}
