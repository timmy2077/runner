using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(JourneyAudioSettings))]
public sealed class JourneyAudioSettingsEditor : Editor
{
    string search = "";

    [MenuItem("浮生六阶/音频/打开音效配置")]
    public static void SelectSettings()
    {
        var settings = JourneyAudioSettings.Load();
        if (settings == null) { Debug.LogWarning("找不到 Assets/Audio/Resources/JourneyAudioSettings.asset"); return; }
        Selection.activeObject = settings;
        EditorGUIUtility.PingObject(settings);
    }

    [MenuItem("浮生六阶/音频/打开完整试听页")]
    public static void OpenAudition() => Application.OpenURL(new System.Uri(
        System.IO.Path.Combine(Application.dataPath, "Audio/Preview~/音效试听.html")).AbsoluteUri);

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "sounds");
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("展开条目可替换 Clip、调整音量与间隔。Key 由游戏事件使用，请保持唯一。选中音频后可在 Inspector 底部试听。环境草案默认关闭。", MessageType.Info);
        if (GUILayout.Button("打开完整中文试听页")) OpenAudition();
        search = EditorGUILayout.TextField("搜索音效（中文 / Key）", search);
        var sounds = serializedObject.FindProperty("sounds");
        EditorGUILayout.LabelField("完整音效", sounds.arraySize + " 项");
        for (int i = 0; i < sounds.arraySize; i++)
        {
            var sound = sounds.GetArrayElementAtIndex(i);
            string key = sound.FindPropertyRelative("key").stringValue;
            string label = sound.FindPropertyRelative("label").stringValue;
            if (!string.IsNullOrEmpty(search) && (key + label).IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
            EditorGUILayout.PropertyField(sound, new GUIContent(label + " · " + key), true);
            if (sound.isExpanded && GUILayout.Button("选中此音频，在 Inspector 试听"))
            {
                var clip = sound.FindPropertyRelative("clip").objectReferenceValue;
                if (clip != null) { serializedObject.ApplyModifiedProperties(); Selection.activeObject = clip; EditorGUIUtility.PingObject(clip); GUIUtility.ExitGUI(); }
            }
        }
        serializedObject.ApplyModifiedProperties();
    }
}
