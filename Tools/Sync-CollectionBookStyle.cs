using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Explicit user-requested migration, run only on the isolated QA copy.
// Copies current authored components; does not rebuild any page or card.
public static class CollectionBookStyleSync
{
    const string Path = "Assets/Prefabs/UI/CollectionBook.prefab";
    public static void Run()
    {
        try
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use isolated QA copy.");
            var root = PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var book = root.GetComponent<JourneyCollectionBookView>();
                var infancy = book.characterSpreads[0].transform;
                var title = infancy.Find("StageTitle").GetComponent<TextMeshProUGUI>();
                var description = infancy.Find("StageDescription").GetComponent<TextMeshProUGUI>();
                var number = infancy.Find("ChapterNumber").GetComponent<TextMeshProUGUI>();
                var chapter = infancy.Find("ChapterTitle").GetComponent<TextMeshProUGUI>();
                var status = book.groups.First(g => !g.boss && g.stage == LifeStage.Infancy).slots[0].collectionStatus;
                var geometry = book.groups.First(g => !g.boss && g.stage == LifeStage.Childhood).slots[0].button.transform;
                book.collectionCountFormat = "{0} 第{1}章 / 本章已收录 {2} / {3}";
                float statusGap = status != null ? Bottom(status.transform.parent.Find("Sleeve") as RectTransform) - status.rectTransform.anchoredPosition.y : 0;

                // The user's second trial card becomes the real second slot, preserving its edits.
                var childhood = book.characterSpreads[1].transform;
                var trial = childhood.Find("Card01 (1)");
                var childGroup = book.groups.First(g => !g.boss && g.stage == LifeStage.Childhood);
                if (trial != null)
                {
                    childGroup.slots[1].button.gameObject.name = "LegacyCard02";
                    childGroup.slots[1].button.gameObject.SetActive(false);
                    trial.name = "Card02";
                    childGroup.slots[1] = BindSlot(trial);
                }

                foreach (var page in book.characterSpreads.Select(p => p.transform).Concat(book.bossSpreads.Select(p => p.transform)))
                {
                    var left = page.Find("StageTitle") ?? page.Find("BossHeading");
                    var right = page.Find("PageHeading") ?? page.Find("BossCaption");
                    if (left != null)
                    {
                        CopyType(title, left.GetComponent<TextMeshProUGUI>());
                        ((RectTransform)left).anchoredPosition = title.rectTransform.anchoredPosition;
                    }
                    if (right != null)
                    {
                        CopyType(title, right.GetComponent<TextMeshProUGUI>());
                        var rect = (RectTransform)right;
                        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, title.rectTransform.anchoredPosition.y);
                    }
                    Hide(page, "ChapterCaption");
                    Hide(page, "PageNote");
                    Hide(page, "PageDivider");
                    Hide(page, "BossNote");
                    var stageDescription = page.Find("StageDescription");
                    if (stageDescription != null)
                    {
                        CopyType(description, stageDescription.GetComponent<TextMeshProUGUI>());
                        if (page.Find("ChapterNumber") != null)
                            CopyRect(description.rectTransform, (RectTransform)stageDescription);
                        else
                        {
                            var rect = (RectTransform)stageDescription;
                            rect.anchoredPosition = new Vector2(225,188);
                            rect.sizeDelta = new Vector2(360,55);
                        }
                    }
                    foreach (var noteName in new[]{"BossNote", "BossRightNote"})
                    {
                        var note = page.Find(noteName);
                        if (note == null) continue;
                        CopyType(description,note.GetComponent<TextMeshProUGUI>());
                        var rect = (RectTransform)note;
                        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x,188);
                        rect.sizeDelta = new Vector2(365,55);
                    }
                    if (page.Find("ChapterNumber") != null)
                    {
                        CopyType(number,page.Find("ChapterNumber").GetComponent<TextMeshProUGUI>());
                        CopyType(chapter,page.Find("ChapterTitle").GetComponent<TextMeshProUGUI>());
                    }
                    foreach(var stageName in new[]{"BossStage1","BossStage2","BossStage3","BossStage4"})
                    {
                        var label=page.Find(stageName);
                        if(label!=null)CopyType(book.collectionCount,label.GetComponent<TextMeshProUGUI>());
                    }
                }

                // Preserve the user's wider two-card spacing and mirror it on the right paper page.
                float outer = Mathf.Abs(((RectTransform)geometry).anchoredPosition.x);
                float inner = trial != null ? Mathf.Abs(((RectTransform)trial).anchoredPosition.x) : 120.8f;
                foreach (var group in book.groups)
                {
                    for (int i=0;i<group.slots.Length;i++)
                    {
                        var slot = group.slots[i];
                        var rect = (RectTransform)slot.button.transform;
                        rect.sizeDelta = ((RectTransform)geometry).sizeDelta;
                        foreach(var childName in new[]{"Sleeve","CardContent","LockedState","TopLeftCorner","BottomRightCorner"})
                            CopyRect((RectTransform)geometry.Find(childName),(RectTransform)rect.Find(childName));
                        foreach(var childName in new[]{"UnknownPortrait","LockedCaption","UnlockHint"})
                            CopyRect((RectTransform)geometry.Find("LockedState/"+childName),(RectTransform)rect.Find("LockedState/"+childName));
                        rect.localScale = Vector3.one*1.2f;
                        if (group.boss || group.slots.Length>1)
                        {
                            int column = group.boss ? (int)group.stage-1 : i;
                            float[] positions = {-outer,-inner,inner,outer};
                            rect.anchoredPosition = new Vector2(positions[column],-18);
                        }
                        if (slot.collectionLabel != null) slot.collectionLabel.gameObject.SetActive(false);
                        if(status != null && slot.collectionStatus != null)
                        {
                            CopyType(status,slot.collectionStatus);
                            slot.collectionStatus.rectTransform.sizeDelta = new Vector2(172,status.rectTransform.sizeDelta.y);
                            slot.collectionStatus.rectTransform.anchoredPosition = new Vector2(0,Bottom((RectTransform)rect.Find("Sleeve"))-statusGap);
                        }
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root,Path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("COLLECTION BOOK STYLE SYNC PASSED");
            EditorApplication.Exit(0);
        }
        catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
    static float Bottom(RectTransform rect) => rect.anchoredPosition.y-rect.sizeDelta.y*rect.pivot.y;
    static void Hide(Transform page,string name) { var child=page.Find(name);if(child!=null)child.gameObject.SetActive(false); }
    static JourneyCollectionBookView.Slot BindSlot(Transform root) => new JourneyCollectionBookView.Slot {
        button=root.GetComponent<Button>(),card=root.GetComponentInChildren<JourneyCollectionCardView>(true),
        unlockedContent=root.Find("CardContent").gameObject,locked=root.Find("LockedState").gameObject,
        lockedCaption=root.Find("LockedState/LockedCaption").GetComponent<TextMeshProUGUI>(),
        lockedHint=root.Find("LockedState/UnlockHint").GetComponent<TextMeshProUGUI>(),
        collectionLabel=root.Find("CollectionLabel")?.GetComponent<TextMeshProUGUI>(),
        collectionStatus=root.Find("CollectionStatus").GetComponent<TextMeshProUGUI>()
    };
    static void CopyRect(RectTransform source,RectTransform target)
    {
        if(source==null || target==null || source==target)return;
        target.anchorMin=source.anchorMin;target.anchorMax=source.anchorMax;target.pivot=source.pivot;
        target.sizeDelta=source.sizeDelta;target.anchoredPosition=source.anchoredPosition;
        target.localScale=source.localScale;target.localRotation=source.localRotation;
    }
    static void CopyType(TextMeshProUGUI source,TextMeshProUGUI target)
    {
        if(source==null || target==null || source==target)return;
        // Copy the user's typography without copying text, transform, binding, or visibility.
        var from=new SerializedObject(source);var to=new SerializedObject(target);
        foreach(var field in new[]{"m_fontAsset","m_sharedMaterial","m_fontSize","m_fontSizeBase","m_fontWeight","m_fontStyle",
            "m_fontColor","m_fontColor32","m_enableAutoSizing","m_fontSizeMin","m_fontSizeMax","m_characterSpacing",
            "m_wordSpacing","m_lineSpacing","m_paragraphSpacing","m_HorizontalAlignment","m_VerticalAlignment",
            "m_enableWordWrapping","m_overflowMode","m_enableVertexGradient","m_fontColorGradient","m_fontColorGradientPreset"})
        {
            var property=from.FindProperty(field);
            if(property!=null && to.FindProperty(field)!=null)to.CopyFromSerializedProperty(property);
        }
        to.ApplyModifiedPropertiesWithoutUndo();
    }
}
