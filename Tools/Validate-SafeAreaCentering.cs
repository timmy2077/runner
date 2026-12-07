using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Runs only in the small isolated QA project. Exercises the real runtime component.
public static class SafeAreaCenteringValidation
{
    static int checks;
    static readonly StringBuilder report = new StringBuilder();
    public static void Run()
    {
        string output = Argument("-safeAreaOutput");
        try
        {
            Require(Application.isBatchMode, "Use isolated batch validation.");
            var root = new GameObject("Screen", typeof(RectTransform));
            try
            {
                var screen = (RectTransform)root.transform;
                var safe = JourneySafeArea.Create(screen);
                safe.GetComponent<JourneySafeArea>().enabled = false;
                var component = safe.GetComponent<JourneySafeArea>();
                var panel = new GameObject("CenteredPanel", typeof(RectTransform)).GetComponent<RectTransform>();
                panel.SetParent(safe, false);
                panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
                panel.sizeDelta = new Vector2(800, 460);

                // Reproduce the observed shared offset with the former asymmetric anchors.
                screen.sizeDelta = new Vector2(2772, 1280);
                safe.anchorMin = new Vector2(152f / 2772, 0);
                safe.anchorMax = Vector2.one;
                safe.offsetMin = safe.offsetMax = Vector2.zero;
                Require(Mathf.Abs(panel.position.x - 76) < .01f, "Old layout must reproduce a 76-pixel right offset.");
                component.Apply(new Rect(152, 0, 2620, 1280), screen.sizeDelta);
                Require(Mathf.Abs(panel.position.x) < .01f, "Reported 2772x1280 layout must now center.");
                report.AppendLine("2772x1280, left inset 152: old center offset +76 px; fixed center offset 0 px.");

                foreach (var size in new[] {new Vector2(2772,1280), new Vector2(2400,1080),
                    new Vector2(1920,1080), new Vector2(2560,1600), new Vector2(1600,720)})
                foreach (var insets in new[] {new Vector2(152,0), new Vector2(0,152),
                    new Vector2(96,32), Vector2.zero})
                foreach (var padding in new[] {new Vector2(0,0), new Vector2(16,16), new Vector2(24,12)})
                {
                    screen.sizeDelta = size;
                    safe.offsetMin = new Vector2(padding.x, 12);
                    safe.offsetMax = new Vector2(-padding.y, -18);
                    var beforeMin = safe.offsetMin;
                    var beforeMax = safe.offsetMax;
                    var physical = new Rect(insets.x, 30, size.x - insets.x - insets.y, size.y - 50);
                    component.Apply(physical, size);
                    Require(Mathf.Abs(safe.anchorMin.x + safe.anchorMax.x - 1) < .00001f, "Horizontal anchors not centered.");
                    Require(safe.anchorMin.x * size.x >= physical.xMin - .01f
                        && safe.anchorMax.x * size.x <= physical.xMax + .01f, "Content enters physical cutout.");
                    Require(Vector2.Distance(safe.offsetMin, beforeMin) < .001f
                        && Vector2.Distance(safe.offsetMax, beforeMax) < .001f, "Authored padding changed.");
                    Require(Mathf.Abs(panel.position.x - (padding.x - padding.y) / 2) < .02f, "Authored centered panel moved horizontally.");
                    Require(Mathf.Abs(safe.anchorMin.y * size.y - 30) < .01f
                        && Mathf.Abs(safe.anchorMax.y * size.y - (size.y - 20)) < .01f, "Vertical navigation insets changed.");
                    component.Apply(physical, size);
                    Require(Vector2.Distance(safe.offsetMin, beforeMin) < .001f
                        && Vector2.Distance(safe.offsetMax, beforeMax) < .001f, "Repeated refresh accumulates padding.");
                    component.Apply(new Rect(0,0,size.x,size.y), size);
                    Require(safe.anchorMin == Vector2.zero && safe.anchorMax == Vector2.one, "Full-screen return failed.");
                }
                Require(JourneySafeArea.Normalize(new Rect(), Vector2.zero) == new Rect(0,0,1,1), "Invalid data fallback failed.");
                Require(JourneySafeArea.Normalize(new Rect(-10,-10,3000,1500), new Vector2(2772,1280)) == new Rect(0,0,1,1), "Out-of-range input clamp failed.");
                var split = JourneySafeArea.Normalize(new Rect(1800,0,972,1280), new Vector2(2772,1280));
                Require(split.xMin >= 1800f/2772-.00001f && split.width > 0, "Off-center viewport loses its usable safe region.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            report.AppendLine("SAFE AREA CENTERING PASSED: " + checks + " checks.");
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output,"validation.txt"), report.ToString());
            Debug.Log(report.ToString());
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output,"validation.txt"), report + "\nFAIL: " + e);
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }
    static string Argument(string name)
    {
        var args = Environment.GetCommandLineArgs();
        return args[Array.IndexOf(args,name)+1];
    }
    static void Require(bool condition, string message)
    {
        checks++;
        if (!condition) throw new InvalidOperationException(message);
    }
}
