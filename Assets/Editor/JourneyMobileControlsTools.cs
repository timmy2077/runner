using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit first-time addition only. Never runs on import or rebuilds an existing layout.
public static class JourneyMobileControlsTools
{
    public const string PrefabPath = "Assets/Prefabs/UI/GameHUD.prefab";
    const string ArtPath = "Assets/Resources/JourneyUI/MobileControls/";

    [MenuItem("Tools/Journey/Mobile Controls/Add Missing HUD Controls")]
    public static void InstallMissing()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before editing GameHUD.");
        var stage = PrefabStageUtility.GetCurrentPrefabStage();
        bool openHUD = stage != null && stage.assetPath == PrefabPath;
        var root = openHUD ? stage.prefabContentsRoot : PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var backup = Path.GetFullPath("outputs/runner-mobile-controls");
            Directory.CreateDirectory(backup);
            string before = Path.Combine(backup, "GameHUD-before-install.prefab");
            if (!File.Exists(before)) File.Copy(PrefabPath, before);
            if (openHUD) Undo.RegisterFullObjectHierarchyUndo(root, "Add mobile HUD controls");
            AddMissing(root);
            if (openHUD)
                EditorSceneManager.MarkSceneDirty(stage.scene);
            else PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (openHUD) Selection.activeGameObject = root.GetComponent<JourneyScreenView>().touchControls;
            File.WriteAllText(Path.Combine(backup, "installation.txt"),
                "PASS: added only missing TouchControls/ActionButtons and Jump/Slide bindings.\n"
                + (openHUD ? "Applied to current Prefab Stage; save with Ctrl+S.\n" : "Saved prefab asset.\n"));
        }
        finally { if (!openHUD) PrefabUtility.UnloadPrefabContents(root); }
    }

    public static void AddMissing(GameObject root)
    {
        var screen = root.GetComponent<JourneyScreenView>();
        if (screen == null || screen.safeArea == null) throw new InvalidOperationException("Missing HUD/safe area.");
        if (screen.touchControls != null || screen.safeArea.Find("TouchControls") != null)
            throw new InvalidOperationException("TouchControls already exists; preserve authored controls.");
        var jumpArt = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "JumpButton.png");
        var slideArt = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "SlideButton.png");
        if (jumpArt == null || slideArt == null) throw new InvalidOperationException("Import both button sprites first.");

        var controls = Rect("TouchControls", screen.safeArea);
        controls.anchorMin = Vector2.zero; controls.anchorMax = Vector2.one;
        controls.offsetMin = controls.offsetMax = Vector2.zero;
        controls.gameObject.AddComponent<JourneyMobileControls>();
        var row = Rect("ActionButtons", controls);
        row.anchorMin = row.anchorMax = row.pivot = new Vector2(1, 0);
        row.anchoredPosition = new Vector2(-24, 28); row.sizeDelta = new Vector2(256, 116);
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 24; layout.childAlignment = TextAnchor.MiddleRight;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var jump = Button("JumpButton", row, jumpArt);
        var slide = Button("SlideButton", row, slideArt);
        var bindings = new List<JourneyScreenView.ActionBinding>(screen.actions);
        Bind(bindings, JourneyUIAction.Jump, jump);
        Bind(bindings, JourneyUIAction.Slide, slide);
        screen.actions = bindings.ToArray(); screen.touchControls = controls.gameObject;
        LayoutRebuilder.ForceRebuildLayoutImmediate(row);
        EditorUtility.SetDirty(screen);
    }

    static void Bind(List<JourneyScreenView.ActionBinding> bindings, JourneyUIAction action, Button button)
    {
        var binding = bindings.Find(item => item != null && item.action == action);
        if (binding == null) { binding = new JourneyScreenView.ActionBinding { action = action }; bindings.Add(binding); }
        if (binding.button != null || binding.hold != null)
            throw new InvalidOperationException("Action already bound: " + action);
        binding.button = button;
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = 5; rect.SetParent(parent, false); return rect;
    }

    static Button Button(string name, Transform parent, Sprite sprite)
    {
        var rect = Rect(name, parent); rect.sizeDelta = new Vector2(116, 116);
        var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite;
        image.preserveAspect = true; image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
        var colors = button.colors; colors.normalColor = colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(.8f, .8f, .8f, 1); colors.selectedColor = Color.white;
        colors.disabledColor = new Color(1, 1, 1, .4f); colors.fadeDuration = .06f; button.colors = colors;
        return button;
    }
}
