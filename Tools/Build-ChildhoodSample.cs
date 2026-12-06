using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Explicit, isolated first-time authoring only. Never imported into the main project.
[InitializeOnLoad]
public static class ChildhoodSampleWorkshop
{
    const string PrefabPath = "Assets/Prefabs/StageMaps/Childhood/Chunk01.prefab";
    const string ArtPath = "Assets/Art/Obstacles/Childhood";
    const string Key = "ChildhoodSampleWorkshop";
    const float Floor = -4.81f;
    static Sprite shape;
    static int phase, test;
    static double began, ready;
    static string failure;
    static PlayerController player;
    static JourneyLaneHazard[] hazards;
    static readonly StringBuilder Report = new StringBuilder();
    static string Output => SessionState.GetString(Key + ".Output", "");
    static readonly Color Cream = Hex("FFF8E8");
    static readonly Color Ink = Hex("765C4A");

    static ChildhoodSampleWorkshop()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (m, s, t) => {
            if (SessionState.GetBool(Key, false) && (t == LogType.Error || t == LogType.Exception)) failure = m + "\n" + s;
        };
    }

    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name == "StageMapCleanupQA", "Use the isolated QA project only.");
            var args = Environment.GetCommandLineArgs();
            SessionState.SetString(Key + ".Output", args[Array.IndexOf(args, "-childhoodOutput") + 1]);
            Directory.CreateDirectory(Output);
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Require(root.transform.Find("Obstacles") == null, "Already authored: edit the existing prefab, do not rebuild.");
                var span = JourneyChunkBounds.Measure(root, 0, 18);
                MakeShape();
                var group = Node(root.transform, "Obstacles", Vector3.zero);
                var near = Node(group, "NearLane", Vector3.zero);
                var far = Node(group, "FarLane", Vector3.zero);
                ToyBox(near, "NearToyBox", -2.5f, 0);
                ToyBox(far, "FarToyBox", 2f, 1);
                Hurdle(near, "NearLowHurdle", 6.5f, 0);
                SlideGate(far, "FarSlideGate", 11f, 1);
                SlideGate(near, "NearSlideGate", 15.5f, 0);
                Hurdle(far, "FarLowHurdle", 20f, 1);
                var after = JourneyChunkBounds.Measure(root, 0, 18);
                Require(Mathf.Abs(span.left - after.left) < .001f && Mathf.Abs(span.right - after.right) < .001f, "Obstacle art changed chunk joining.");
                Require(root.transform.Find("Square").GetComponent<BoxCollider2D>().bounds.max.y < -4.8f, "Shared floor changed.");
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Report.AppendLine("Authored six editable obstacles; original ground/backgrounds retained; span=" + span.left + ".." + span.right);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            CaptureAuthored();
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Require(saved.GetComponentsInChildren<JourneyLaneHazard>().Length == 6, "Save/reload lost obstacles.");
            Require(saved.GetComponentsInChildren<Component>(true).All(c => c != null), "Missing component.");
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }

    public static void Preview()
    {
        try
        {
            Require(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name == "StageMapCleanupQA", "Use isolated QA.");
            var args = Environment.GetCommandLineArgs();
            SessionState.SetString(Key + ".Output", args[Array.IndexOf(args, "-childhoodOutput") + 1]);
            CaptureAuthored(); Debug.Log("CHILDHOOD PREVIEW PASSED"); EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    // Explicit correction of the four existing frames, preserving IDs, colors and lane positions.
    public static void Reorient()
    {
        try
        {
            Require(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name == "StageMapCleanupQA", "Use isolated QA.");
            var args = Environment.GetCommandLineArgs();
            SessionState.SetString(Key + ".Output", args[Array.IndexOf(args, "-childhoodOutput") + 1]);
            Directory.CreateDirectory(Output);
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                foreach (var hazard in root.GetComponentsInChildren<JourneyLaneHazard>(true))
                {
                    if (!hazard.name.EndsWith("LowHurdle") && !hazard.name.EndsWith("SlideGate")) continue;
                    bool gate = hazard.name.EndsWith("SlideGate");
                    var currentBeam = hazard.transform.Find("Visual/" + (gate ? "PaddedBeamOutline" : "CrossbarOutline"));
                    Require(currentBeam != null && Quaternion.Angle(currentBeam.localRotation, Quaternion.identity) < .1f, "Frame already reoriented: edit it directly.");
                    OrientAcrossLane(hazard.transform.Find("Visual"), gate);
                    var box = hazard.GetComponent<BoxCollider2D>();
                    box.size = new Vector2(gate ? .74f : .68f, box.size.y);
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets(); CaptureAuthored();
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }

    [Serializable] public class SpriteSpec
    {
        public string role;
        public float worldHeight, pivotY, collisionWidth, collisionHeight, collisionBottom;
        public int maxSize;
    }
    [Serializable] public class SpriteSpecs { public SpriteSpec[] items; }

    // Deliberate replacement requested by the user; does not run on import/open/play.
    public static void Restyle()
    {
        try
        {
            Require(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name == "StageMapCleanupQA", "Use isolated QA.");
            var args = Environment.GetCommandLineArgs();
            SessionState.SetString(Key + ".Output", args[Array.IndexOf(args, "-childhoodOutput") + 1]);
            var specs = JsonUtility.FromJson<SpriteSpecs>(File.ReadAllText(Path.Combine(Output, "prepared-assets.json")));
            Require(specs.items.Length == 3, "Need three prepared obstacle types.");
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                foreach (var spec in specs.items)
                {
                    string oldSuffix = spec.role == "BlockCastle" ? "ToyBox" : spec.role == "ToyCar" ? "LowHurdle" : "SlideGate";
                    for (int lane = 0; lane < 2; lane++)
                    {
                        string prefix = lane == 0 ? "Near" : "Far";
                        var obstacle = root.transform.Find("Obstacles/" + prefix + "Lane/" + prefix + oldSuffix);
                        Require(obstacle != null && obstacle.Find("Visual/Artwork") == null, "Already replaced or missing existing obstacle: " + prefix + oldSuffix);
                        string filename = spec.role + prefix + ".png";
                        string assetPath = ArtPath + "/" + filename;
                        Require(!File.Exists(assetPath), "Protect existing imported artwork: " + assetPath);
                        File.Copy(Path.Combine(Output, "Prepared", filename), assetPath);
                        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                        var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
                        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                        importer.spritePixelsPerUnit = 100; importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
                        importer.filterMode = FilterMode.Bilinear; importer.wrapMode = TextureWrapMode.Clamp;
                        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = spec.maxSize;
                        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                        settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteAlignment = (int)SpriteAlignment.Custom;
                        settings.spritePivot = new Vector2(.5f, spec.pivotY); importer.SetTextureSettings(settings);
                        var platform = importer.GetPlatformTextureSettings("Standalone");
                        platform.overridden = false; platform.maxTextureSize = spec.maxSize; platform.textureCompression = TextureImporterCompression.Uncompressed;
                        importer.SetPlatformTextureSettings(platform); importer.SaveAndReimport();
                        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                        var visual = obstacle.Find("Visual");
                        foreach (Transform child in visual.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(child.gameObject);
                        var artwork = Node(visual, "Artwork", Vector3.zero);
                        artwork.localScale = Vector3.one * (spec.worldHeight / sprite.bounds.size.y);
                        var renderer = artwork.gameObject.AddComponent<SpriteRenderer>(); renderer.sprite = sprite;
                        renderer.color = Color.white; renderer.sortingLayerName = "item"; renderer.sortingOrder = lane == 0 ? -5 : -25;
                        var box = obstacle.GetComponent<BoxCollider2D>();
                        box.size = new Vector2(spec.collisionWidth, spec.collisionHeight);
                        box.offset = new Vector2(0, spec.collisionBottom + spec.collisionHeight / 2);
                        obstacle.name = prefix + spec.role;
                    }
                }
                Require(root.GetComponentsInChildren<JourneyLaneHazard>().Length == 6, "Lost lane hazards.");
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets(); CaptureAuthored();
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity"); EditorApplication.EnterPlaymode();
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }
    static void CaptureAuthored()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
        try
        {
            Capture(root, "overview", 8.36f, 4.705f, 3344, 941);
            Capture(root, "first-half", 0, 4.705f, 1672, 941);
            Capture(root, "second-half", 16.72f, 4.705f, 1672, 941);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static void MakeShape()
    {
        Directory.CreateDirectory(ArtPath);
        string path = ArtPath + "/RoundedShape.png";
        Require(!File.Exists(path), "Existing shape must not be replaced.");
        var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        // Supersampled, white, flat rounded rectangle; tint stays editable per renderer.
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
        {
            int inside = 0;
            for (int sy = 0; sy < 4; sy++) for (int sx = 0; sx < 4; sx++)
            {
                float px = x + (sx + .5f) / 4, py = y + (sy + .5f) / 4;
                float dx = Mathf.Max(Mathf.Abs(px - 32) - 16, 0), dy = Mathf.Max(Mathf.Abs(py - 32) - 16, 0);
                if (dx * dx + dy * dy <= 16 * 16) inside++;
            }
            texture.SetPixel(x, y, new Color(1, 1, 1, inside / 16f));
        }
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.spriteBorder = new Vector4(16, 16, 16, 16);
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
        importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = FilterMode.Bilinear; importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 64; importer.SaveAndReimport();
        shape = AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Transform Node(Transform parent, string name, Vector3 position)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = position; return t;
    }
    static Transform Obstacle(Transform parent, string name, float x, int lane, bool lethal, Vector2 size, float bottom)
    {
        var t = Node(parent, name, new Vector3(x, Floor, 0));
        t.gameObject.layer = 8; t.gameObject.tag = "Obstacle";
        var box = t.gameObject.AddComponent<BoxCollider2D>(); box.size = size; box.offset = new Vector2(0, bottom + size.y / 2); box.isTrigger = lethal;
        var hazard = t.gameObject.AddComponent<JourneyLaneHazard>();
        hazard.laneSelection = lane == 0 ? JourneyObstacleLane.Near : JourneyObstacleLane.Far;
        hazard.killOnTouch = lethal;
        return Node(t, "Visual", new Vector3(0, lane == 0 ? 1.165f : 2.515f, 0));
    }
    static Color Tint(Color c, int lane)
    {
        if (lane == 0) return c;
        Color.RGBToHSV(c, out float h, out float s, out float v);
        return Color.HSVToRGB(h, s * .78f, Mathf.Min(1, v + .12f));
    }
    static SpriteRenderer Part(Transform parent, string name, float x, float y, float w, float h, Color color, int lane, int order = 0, float angle = 0)
    {
        var t = Node(parent, name, new Vector3(x, y, 0)); t.localRotation = Quaternion.Euler(0, 0, angle);
        var r = t.gameObject.AddComponent<SpriteRenderer>(); r.sprite = shape;
        r.drawMode = SpriteDrawMode.Sliced; r.size = new Vector2(w, h); r.color = Tint(color, lane);
        r.sortingLayerName = "item"; r.sortingOrder = (lane == 0 ? -5 : -25) + order;
        return r;
    }
    static void Panel(Transform parent, string name, float x, float y, float w, float h, Color color, int lane)
    {
        Part(parent, name + "Outline", x, y, w, h, Ink, lane);
        Part(parent, name + "Fill", x, y, w - .065f, h - .065f, color, lane, 1);
    }
    static void ToyBox(Transform parent, string name, float x, int lane)
    {
        var v = Obstacle(parent, name, x, lane, false, new Vector2(1.25f, .78f), 0);
        var color = Hex("B9654E");
        Panel(v, "Box", 0, .36f, 1.32f, .72f, color, lane);
        Panel(v, "Lid", 0, .72f, 1.42f, .16f, color, lane);
        Part(v, "LeftStrap", -.43f, .35f, .09f, .55f, Cream, lane, 2);
        Part(v, "RightStrap", .43f, .35f, .09f, .55f, Cream, lane, 2);
        Part(v, "HandleInset", 0, .47f, .38f, .14f, Ink, lane, 2);
        Part(v, "Handle", 0, .48f, .26f, .055f, Cream, lane, 3);
    }
    static void Hurdle(Transform parent, string name, float x, int lane)
    {
        var v = Obstacle(parent, name, x, lane, false, new Vector2(1.3f, 1.02f), 0);
        Color color = Hex("50877C");
        Panel(v, "LeftPost", -.51f, .47f, .19f, .94f, color, lane);
        Panel(v, "RightPost", .51f, .47f, .19f, .94f, color, lane);
        Panel(v, "Crossbar", 0, .85f, 1.42f, .34f, color, lane);
        Part(v, "StripeLeft", -.36f, .85f, .10f, .22f, Cream, lane, 2, -22);
        Part(v, "StripeCenter", 0, .85f, .10f, .22f, Cream, lane, 2, -22);
        Part(v, "StripeRight", .36f, .85f, .10f, .22f, Cream, lane, 2, -22);
        Part(v, "LeftFoot", -.51f, .055f, .39f, .11f, Ink, lane, 2);
        Part(v, "RightFoot", .51f, .055f, .39f, .11f, Ink, lane, 2);
        OrientAcrossLane(v, false);
        v.parent.GetComponent<BoxCollider2D>().size = new Vector2(.68f, 1.02f);
    }
    static void SlideGate(Transform parent, string name, float x, int lane)
    {
        var v = Obstacle(parent, name, x, lane, true, new Vector2(1.65f, .38f), 1.45f);
        Color color = Hex("B9854B");
        // Supports sit behind the running plane. The padded transverse beam is the hitbox.
        Panel(v, "LeftBackSupport", -.83f, .83f, .16f, 1.66f, color, lane);
        Panel(v, "RightBackSupport", .83f, .83f, .16f, 1.66f, color, lane);
        Part(v, "LeftFoot", -.83f, .055f, .38f, .11f, Ink, lane);
        Part(v, "RightFoot", .83f, .055f, .38f, .11f, Ink, lane);
        Panel(v, "PaddedBeam", 0, 1.65f, 1.92f, .42f, color, lane);
        Part(v, "BandLeft", -.61f, 1.65f, .12f, .33f, Cream, lane, 2);
        Part(v, "BandRight", .61f, 1.65f, .12f, .33f, Cream, lane, 2);
        Part(v, "DownArrowLeft", -.07f, 1.65f, .10f, .24f, Cream, lane, 2, 42);
        Part(v, "DownArrowRight", .07f, 1.65f, .10f, .24f, Cream, lane, 2, -42);
        OrientAcrossLane(v, true);
        v.parent.GetComponent<BoxCollider2D>().size = new Vector2(.74f, .38f);
    }

    static void OrientAcrossLane(Transform visual, bool gate)
    {
        Require(visual != null, "Missing authored Visual group.");
        const float angle = -63.43495f;
        Vector2 axis = new Vector2(.4472136f, -.8944272f);
        float height = gate ? 1.66f : .94f;
        float beamY = gate ? 1.65f : .85f;
        string back = gate ? "LeftBackSupport" : "LeftPost";
        string front = gate ? "RightBackSupport" : "RightPost";
        string beam = gate ? "PaddedBeam" : "Crossbar";
        int order = visual.Find(beam + "Outline").GetComponent<SpriteRenderer>().sortingOrder;
        SetPanel(visual, back, -.18f, height / 2 + .36f, gate ? .16f : .19f, height, 0, order - 2);
        SetPanel(visual, front, .18f, height / 2 - .36f, gate ? .16f : .19f, height, 0, order);
        SetPanel(visual, beam, 0, beamY, gate ? .98f : .92f, gate ? .42f : .34f, angle, order + 2);
        SetPart(visual, "LeftFoot", -.18f, .415f, .30f, .11f, 0, order - 2);
        SetPart(visual, "RightFoot", .18f, -.305f, .30f, .11f, 0, order);
        if (gate)
        {
            SetPart(visual, "BandLeft", -axis.x * .28f, beamY - axis.y * .28f, .10f, .33f, angle, order + 4);
            SetPart(visual, "BandRight", axis.x * .28f, beamY + axis.y * .28f, .10f, .33f, angle, order + 4);
            SetPart(visual, "DownArrowLeft", -.06f, beamY, .08f, .18f, 42, order + 4);
            SetPart(visual, "DownArrowRight", .06f, beamY, .08f, .18f, -42, order + 4);
        }
        else
        {
            SetPart(visual, "StripeLeft", -axis.x * .25f, beamY - axis.y * .25f, .08f, .22f, angle, order + 4);
            SetPart(visual, "StripeCenter", 0, beamY, .08f, .22f, angle, order + 4);
            SetPart(visual, "StripeRight", axis.x * .25f, beamY + axis.y * .25f, .08f, .22f, angle, order + 4);
        }
    }
    static void SetPanel(Transform visual, string name, float x, float y, float w, float h, float angle, int order)
    {
        SetPart(visual, name + "Outline", x, y, w, h, angle, order);
        SetPart(visual, name + "Fill", x, y, w - .065f, h - .065f, angle, order + 1);
    }
    static void SetPart(Transform visual, string name, float x, float y, float w, float h, float angle, int order)
    {
        var part = visual.Find(name); Require(part != null, "Missing existing part: " + name);
        part.localPosition = new Vector3(x, y, 0); part.localRotation = Quaternion.Euler(0, 0, angle);
        var r = part.GetComponent<SpriteRenderer>(); r.size = new Vector2(w, h); r.sortingOrder = order;
    }

    static void Capture(GameObject root, string name, float x, float size, int width, int height)
    {
        var cameraObject = new GameObject("SamplePreviewCamera");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, root.scene);
        var cam = cameraObject.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = size;
        cam.scene = root.scene;
        cam.transform.position = new Vector3(x, 0, -10); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("C8E8EF");
        var rt = new RenderTexture(width, height, 24); var previous = RenderTexture.active;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        try { cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply(); File.WriteAllBytes(Path.Combine(Output, name + ".png"), image.EncodeToPNG()); }
        finally { RenderTexture.active = previous; rt.Release(); UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(cameraObject); }
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying) return;
        try
        {
            double now = EditorApplication.timeSinceStartup;
            if (began == 0) began = now;
            Require(now - began < 100, "Runtime timeout phase " + phase + " case " + test);
            Require(failure == null, failure);
            if (now < ready) return;
            var session = LifeJourneySession.Instance; if (session == null) return;
            if (phase == 0 && session.State == JourneyState.Menu) { Require(session.DebugEnterStage(1), "Cannot enter Childhood."); phase = 1; }
            else if (phase == 1 && session.State == JourneyState.Introduction && PlayerController.Instance != null && session.Course != null)
            {
                session.Events.enabled = false; session.BeginStage(); player = PlayerController.Instance;
                player.SetTouchStop(true); player.DebugInvulnerable = true; player.SetDebugAllSkills(false);
                Physics2D.simulationMode = SimulationMode2D.Script;
                player.GetComponent<Rigidbody2D>().gravityScale = 0;
                FindFirstHazards(session);
                Require(Mathf.Abs(session.Course.GroundTop - Floor) < .01f, "Physical floor baseline mismatch.");
                Require(Mathf.Abs(player.GetLaneHeight(0) + 3.645f) < .01f && Mathf.Abs(player.GetLaneHeight(1) + 2.295f) < .01f, "Lane rays changed.");
                phase = 2;
            }
            else if (phase == 2)
            {
                int lane = test % 2;
                player.SetLane(lane); ready = now + .7; phase = 3;
            }
            else if (phase == 3)
            {
                if (player.IsChangingLane) return;
                var hazard = hazards[test / 2]; var box = hazard.GetComponent<BoxCollider2D>();
                bool matches = hazard.laneSelection == (test % 2 == 0 ? JourneyObstacleLane.Near : JourneyObstacleLane.Far);
                Require(player.LaneIndex == test % 2 && hazard.AffectsLane(player.LaneIndex) == matches, "Wrong lane routing: " + hazard.name);
                JourneyLaneHazard.RefreshPlayerCollisions(player);
                Require(box.isTrigger == hazard.killOnTouch, "Wrong collider mode.");
                if (!hazard.killOnTouch)
                {
                    Require(Physics2D.GetIgnoreCollision(box, player.GetComponent<CapsuleCollider2D>()) == !matches, "Other-lane solid blocks player.");
                    Require(hazard.CanSupport(player.LaneIndex) == matches, "Platform support wrong lane.");
                }
                var authored = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponentsInChildren<JourneyLaneHazard>().Single(h => h.name == hazard.name);
                foreach (var r in hazard.GetComponentsInChildren<SpriteRenderer>())
                {
                    var a = authored.GetComponentsInChildren<SpriteRenderer>().Single(v => v.name == r.name);
                    Require(r.enabled && r.sprite == a.sprite && r.color == a.color && r.transform.localPosition == a.transform.localPosition, "Runtime overwrote authored artwork.");
                }
                Report.AppendLine(hazard.name + " lane=" + player.LaneIndex + ": selection/collision/support/authored-art passed.");
                if (++test < 12) phase = 2;
                else { phase = 4; test = 0; }
            }
            else if (phase == 4)
            {
                var gate = hazards.Where(h => h.killOnTouch).ToArray()[test];
                player.SetLane(gate.laneSelection == JourneyObstacleLane.Near ? 0 : 1);
                PutFeetOnFloor(gate.transform.position.x);
                ready = now + .7; phase = 5;
            }
            else if (phase == 5)
            {
                var gate = hazards.Where(h => h.killOnTouch).ToArray()[test];
                var box = gate.GetComponent<Collider2D>(); var capsule = player.GetComponent<CapsuleCollider2D>();
                Physics2D.SyncTransforms(); Require(box.Distance(capsule).isOverlapped, "Standing player should meet padded beam.");
                player.SetTouchSlide(true); ready = now + .15; phase = 6;
            }
            else if (phase == 6)
            {
                if (!player.IsSliding) return;
                var gate = hazards.Where(h => h.killOnTouch).ToArray()[test];
                Physics2D.SyncTransforms(); Require(!gate.GetComponent<Collider2D>().Distance(player.GetComponent<CapsuleCollider2D>()).isOverlapped, "Slide cannot clear beam.");
                Report.AppendLine(gate.name + ": actual standing capsule hits; actual slide capsule clears " + (gate.GetComponent<Collider2D>().bounds.min.y - Floor).ToString("F2") + "m opening.");
                player.SetTouchSlide(false); ready = now + .8;
                if (++test < 2) phase = 4; else phase = 7;
            }
            else if (phase == 7)
            {
                Require(session.Course.SeekProgress(.8f) && session.Course.SeekProgress(0), "Pool/seek failed.");
                FindFirstHazards(session); player.DebugInvulnerable = true; player.SetTouchStop(true);
                foreach (var h in hazards) Require(h.laneSelection != JourneyObstacleLane.Automatic && h.GetComponentsInChildren<SpriteRenderer>().All(r => r.enabled), "Pool lost explicit lane or artwork.");
                Report.AppendLine("Actual Childhood startup + 80%/0% seek/pool retained all six explicit lanes and visuals.");
                ready = now + .8; phase = 8;
            }
            else if (phase == 8)
            {
                var root = hazards[0].transform.parent.parent.parent.gameObject;
                Capture(root, "runtime", root.transform.position.x, 4.705f, 1672, 941);
                Finish(true, "CHILDHOOD SAMPLE PASSED\n" + Report);
            }
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }
    static void PutFeetOnFloor(float x)
    {
        var box = player.GetComponent<CapsuleCollider2D>(); var body = player.GetComponent<Rigidbody2D>();
        body.velocity = Vector2.zero; body.position = new Vector2(x - box.offset.x, Floor + box.size.y / 2 - box.offset.y + .01f); Physics2D.SyncTransforms();
    }
    static void FindFirstHazards(LifeJourneySession session)
    {
        hazards = session.Course.GetComponentsInChildren<JourneyLaneHazard>().Where(h => h.transform.parent != null && (h.transform.parent.name == "NearLane" || h.transform.parent.name == "FarLane")).OrderBy(h => h.transform.position.x).Take(6).ToArray();
        Require(hazards.Length == 6, "Actual chunk did not contain sample obstacles.");
    }
    static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
    static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
    static void Finish(bool ok, string message)
    {
        SessionState.SetBool(Key, false); File.WriteAllText(Path.Combine(Output, "validation.txt"), message); Debug.Log(message); EditorApplication.Exit(ok ? 0 : 1);
    }
}
