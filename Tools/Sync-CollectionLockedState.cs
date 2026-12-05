using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Explicit requested migration on the current authored prefab, in the isolated QA copy.
public static class CollectionLockedStateSync
{
    const string BookPath = "Assets/Prefabs/UI/CollectionBook.prefab";
    public static void Run()
    {
        try
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run in isolated batch QA project.");
            var root=PrefabUtility.LoadPrefabContents(BookPath);
            try
            {
                var book=root.GetComponent<JourneyCollectionBookView>();
                var sample=book.groups.First(g=>!g.boss && g.stage==LifeStage.Childhood);
                var positions=sample.slots.Select(s=>((RectTransform)s.button.transform).anchoredPosition).ToArray();
                var status=sample.slots[0].collectionStatus;
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/CollectionBook/UnknownQuestion.png");
                if(sprite==null)throw new InvalidOperationException("Missing generated question sprite.");
                foreach(var group in book.groups)
                    for(int i=0;i<group.slots.Length;i++)
                    {
                        var slot=group.slots[i];
                        if(group.boss || group.slots.Length==positions.Length)
                            ((RectTransform)slot.button.transform).anchoredPosition=positions[group.boss?(int)group.stage-1:i];
                        CopyType(status,slot.collectionStatus);
                        var marker=slot.locked.transform.Find("UnknownPortrait") ?? slot.locked.transform.Find("UnknownMarker");
                        if(marker==null)throw new InvalidOperationException("Missing locked marker in "+slot.button.name);
                        var image=marker.GetComponent<Image>();
                        var text=marker.GetComponent<TextMeshProUGUI>();
                        var color=image!=null ? image.color : text.color;
                        if(text!=null)UnityEngine.Object.DestroyImmediate(text);
                        var question=image ?? marker.gameObject.AddComponent<Image>();
                        marker.name="UnknownMarker";
                        question.sprite=sprite;
                        question.color=color;
                        question.type=Image.Type.Simple;
                        question.preserveAspect=true;
                        question.raycastTarget=false;
                        if(slot.unlockedContent!=null && slot.locked.activeSelf)
                            slot.unlockedContent.SetActive(false);
                    }
                PrefabUtility.SaveAsPrefabAsset(root,BookPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("COLLECTION LOCKED STATE SYNC PASSED");
            EditorApplication.Exit(0);
        }
        catch(Exception e) { Debug.LogException(e);EditorApplication.Exit(1); }
    }
    static void CopyType(TextMeshProUGUI from,TextMeshProUGUI to)
    {
        if(from==null || to==null || from==to)return;
        var source=new SerializedObject(from);var target=new SerializedObject(to);
        foreach(var name in new[]{"m_fontAsset","m_sharedMaterial","m_fontSize","m_fontSizeBase","m_fontWeight","m_fontStyle",
            "m_fontColor","m_fontColor32","m_enableAutoSizing","m_fontSizeMin","m_fontSizeMax","m_characterSpacing",
            "m_wordSpacing","m_lineSpacing","m_paragraphSpacing","m_HorizontalAlignment","m_VerticalAlignment"})
            target.CopyFromSerializedProperty(source.FindProperty(name));
        target.ApplyModifiedPropertiesWithoutUndo();
    }
}
