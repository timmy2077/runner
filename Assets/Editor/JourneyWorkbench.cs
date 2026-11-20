using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class JourneyWorkbench : EditorWindow
{
    Vector2 scroll;
    int stage;
    UnityEditor.Editor inspector;
    Object selected;
    [MenuItem("浮生六阶/配置与测试台")]
    public static void Open() => GetWindow<JourneyWorkbench>("浮生六阶 配置与测试");

    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("先配置，再直接试玩", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("正式游戏没有续档、检查点重试或旅程模式。编辑器测试入口可以直接进入任意时期；修改资源后请退出运行再保存。", MessageType.Info);
        var campaign = AssetDatabase.LoadAssetAtPath<LifeJourneySettings>("Assets/Resources/LifeJourneySettings.asset");
        if (campaign == null) { EditorGUILayout.EndScrollView(); return; }
        string[] names = new string[campaign.stages.Length];
        for (int i = 0; i < names.Length; i++) names[i] = campaign.stages[i].title;
        stage = GUILayout.SelectionGrid(stage, names, 3);
        EditorGUILayout.HelpBox("进入时期始终从关卡起点重新开始，不保留本轮进度。跳指定位置请在运行时测试台使用传送滑块。", MessageType.None);
        if (Application.isPlaying)
        {
            if (GUILayout.Button("从头开始所选时期")) LifeJourneySession.Instance?.DebugEnterStage(stage, 0);
            if (GUILayout.Button("显示运行时测试台（F8）"))
            {
                var tool = FindObjectOfType<JourneyDebugTools>();
                if (tool != null) tool.Visible = true;
            }
        }
        else if (GUILayout.Button("打开所选关卡并运行"))
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                SessionState.SetInt("JourneyWorkbench.Stage", stage);
                SessionState.SetBool("JourneyWorkbench.Pending", true);
                EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
                EditorApplication.EnterPlaymode();
            }
        }
        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        ResourceButton("人生阶段", "LifeJourneySettings");
        ResourceButton("Boss", "JourneyDemonSettings");
        ResourceButton("抉择", "LifeEventSettings");
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        ResourceButton("走向与闪卡", "JourneyRouteSettings");
        ResourceButton("程序地形", "JourneyGenerationSettings");
        if (GUILayout.Button("选择场景 ChunkSpawner"))
        {
            var spawner = FindObjectOfType<ChunkSpawner>();
            if (spawner != null) Selection.activeGameObject = spawner.gameObject;
        }
        EditorGUILayout.EndHorizontal();
        if (selected != null)
        {
            EditorGUILayout.Space();
            if (inspector == null || inspector.target != selected)
            {
                if (inspector != null) DestroyImmediate(inspector);
                inspector = UnityEditor.Editor.CreateEditor(selected);
            }
            EditorGUI.BeginDisabledGroup(Application.isPlaying);
            inspector.OnInspectorGUI();
            EditorGUI.EndDisabledGroup();
            if (!Application.isPlaying && GUILayout.Button("保存配置资源")) AssetDatabase.SaveAssets();
        }
        if (GUILayout.Button("打开协作测试说明")) Application.OpenURL(System.IO.Path.GetFullPath("Assets/Documention/配置与测试手册.md"));
        EditorGUILayout.EndScrollView();
    }
    void ResourceButton(string label, string name)
    {
        if (GUILayout.Button(label)) selected = AssetDatabase.LoadMainAssetAtPath("Assets/Resources/" + name + ".asset");
    }
    void OnDisable() { if (inspector != null) DestroyImmediate(inspector); }
    [InitializeOnLoadMethod]
    static void ResumeTest()
    {
        EditorApplication.update -= LaunchPending;
        EditorApplication.update += LaunchPending;
    }
    static void LaunchPending()
    {
        if (!Application.isPlaying || !SessionState.GetBool("JourneyWorkbench.Pending", false)) return;
        var journey = LifeJourneySession.Instance;
        if (journey == null || journey.Settings == null || journey.State != JourneyState.Menu) return;
        SessionState.SetBool("JourneyWorkbench.Pending", false);
        journey.DebugEnterStage(SessionState.GetInt("JourneyWorkbench.Stage", 0), 0);
    }
}
