using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(JourneyCollectionCardView)), CanEditMultipleObjects]
public sealed class JourneyCollectionCardViewEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.HelpBox("修改 Preview Stage 后点下方按钮预览。按目录切换卡底、图片字、多角形角标、物品及底签颜色；位置和字体仍在 UI 子节点编辑，时期颜色在 JourneyCardSkinCatalog 的 Item Background 配置。运行时通过 ApplyStage 切换时期。", MessageType.Info);
        if (GUILayout.Button("应用所选时期素材预览"))
            foreach (var selected in targets)
            {
                var card = (JourneyCollectionCardView)selected;
                Undo.RecordObjects(card.GetComponentsInChildren<UnityEngine.UI.Graphic>(true), "Preview card theme");
                card.ApplyStage(card.previewStage);
                foreach (var graphic in card.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                {
                    EditorUtility.SetDirty(graphic);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(graphic);
                }
            }
    }
}
