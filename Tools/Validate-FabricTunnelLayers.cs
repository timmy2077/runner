using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Isolated prefab/render tests. Player/session stubs expose only lane and hazard APIs;
// the passage component and JourneyLaneHazard are the production sources.
public static class FabricTunnelLayersValidation
{
    static int checks;
    static void Check(bool value, string message)
    { if (!value) throw new Exception(message); checks++; }

    public static void Run()
    {
        string output = Environment.GetEnvironmentVariable("JOURNEY_TUNNEL_OUTPUT");
        try
        {
            var player = new GameObject("Player").AddComponent<PlayerController>();
            PlayerController.Instance = player;
            player.gameObject.AddComponent<CapsuleCollider2D>();
            var actor = player.gameObject.AddComponent<SpriteRenderer>();
            actor.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Actor.png");
            Check(actor.sprite != null, "Infant crawl frame imported");
            actor.sortingLayerName = "item";
            actor.sortingOrder = 0;
            // Formal assets use the game's URP sprite material. This tiny QA project
            // has no URP pipeline, so use the built-in transparent sprite shader here.
            var spriteMaterial = new Material(Shader.Find("Sprites/Default"));
            actor.sharedMaterial = spriteMaterial;
            actor.transform.localScale = Vector3.one * (.8f / actor.sprite.bounds.size.y);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 1.65f;
            camera.transform.position = new Vector3(0, 1.3f, -10);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.83f,.87f,.78f);
            var rt = new RenderTexture(900,540,24);
            camera.targetTexture = rt;
            foreach (string lane in new[]{"Near","Far"})
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FabricTunnel_"+lane+".prefab");
                Check(source != null, "Prefab imported");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
                var component = go.GetComponent<JourneyPassageLayers>();
                var hazard = go.GetComponent<JourneyLaneHazard>();
                Check(component != null && component.foreground != null && component.laneHazard == hazard, "References retained");
                var bg = go.transform.Find("Visual/Background").GetComponent<SpriteRenderer>();
                var fg = go.transform.Find("Visual/Foreground").GetComponent<SpriteRenderer>();
                bg.sharedMaterial = fg.sharedMaterial = spriteMaterial;
                Check(bg.sprite != null && fg.sprite != null && bg.sprite != fg.sprite, "Two separate sprites");
                Check(bg.transform.localPosition == fg.transform.localPosition && bg.transform.localScale == fg.transform.localScale, "Layers registered");
                Check(bg.sprite.pivot == fg.sprite.pivot && bg.sprite.rect == fg.sprite.rect && bg.sprite.pixelsPerUnit == fg.sprite.pixelsPerUnit, "Matching sprite import");
                var boxes = go.GetComponentsInChildren<Collider2D>(true);
                var box = go.GetComponent<BoxCollider2D>();
                Check(boxes.Length == 1 && box.isTrigger && box.offset == new Vector2(0,1.8f) && box.size == new Vector2(2,.3f), "Original overhead collider retained");
                foreach (int selectedLane in new[]{0,1,0,1})
                {
                    player.LaneIndex = selectedLane;
                    hazard.Configure(0,1.56f,false);
                    component.RefreshSorting();
                    bool own = hazard.AffectsLane(selectedLane);
                    Check(fg.sortingOrder == (own ? component.occupiedSortingOrder : component.otherLaneSortingOrder), "Lane sorting");
                    Check(own ? fg.sortingOrder > actor.sortingOrder : fg.sortingOrder < actor.sortingOrder, "Correct actor occlusion");
                    Check(bg.sortingOrder < actor.sortingOrder, "Cavity behind actor");
                }
                hazard.Configure(0,1.56f,true);
                component.RefreshSorting();
                Check(!bg.enabled && !fg.enabled && !box.enabled,"Suppression hides both layers and collider");
                go.SetActive(false); go.SetActive(true);
                hazard.Configure(0,1.56f,false);
                Check(bg.enabled && fg.enabled && box.enabled,"Pool reuse restores both layers");
                hazard.laneSelection = JourneyObstacleLane.Automatic;
                foreach(int assigned in new[]{0,1})
                {
                    hazard.Configure(assigned,1.56f,false);
                    player.LaneIndex=assigned;
                    component.RefreshSorting();
                    Check(fg.sortingOrder == component.occupiedSortingOrder,"Automatic assignment");
                }
                hazard.laneSelection = lane=="Near" ? JourneyObstacleLane.Near : JourneyObstacleLane.Far;
                player.LaneIndex = lane=="Near" ? 0 : 1;
                component.RefreshSorting();
                // Normalize only the QA camera framing; formal authored lane height is preserved.
                float visualY = go.transform.Find("Visual").position.y;
                camera.transform.position = new Vector3(0,1.3f+visualY,-10);
                for(int step=0; step<4; step++)
                {
                    // Actor spans approach -> opening -> hidden under shell -> exit.
                    float[] positions = {-2f,-.85f,.25f,2.1f};
                    actor.transform.position = new Vector3(positions[step],visualY+.45f,0);
                    camera.Render();
                    var texture = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                    RenderTexture.active=rt;
                    texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); texture.Apply();
                    File.WriteAllBytes(Path.Combine(output,lane+"-"+step+".png"),texture.EncodeToPNG());
                    if (step == 1 || step == 2)
                    {
                        var withActor = texture.GetPixels32();
                        actor.enabled=false;
                        camera.Render();
                        texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); texture.Apply();
                        var withoutActor = texture.GetPixels32();
                        int changed=0;
                        for(int i=0;i<withActor.Length;i++)
                            if(!withActor[i].Equals(withoutActor[i])) changed++;
                        Check(step==1 ? changed>200 : changed==0, "Pixel rendering: actor visible in opening, hidden under shell");
                        actor.enabled=true;
                    }
                    UnityEngine.Object.DestroyImmediate(texture);
                }
                UnityEngine.Object.DestroyImmediate(go);
            }
            File.WriteAllText(Path.Combine(output,"validation.txt"),"PASS: "+checks+" prefab/lane/suppression/reuse checks.\nProduction JourneyPassageLayers and JourneyLaneHazard; isolated player/session API stubs.\n8 Unity rendered crawl positions (Near/Far). Full gameplay not exercised.\n");
            EditorApplication.Exit(0);
        }
        catch(Exception e)
        {
            File.WriteAllText(Path.Combine(output,"validation.txt"),"FAILED: "+e);
            Debug.LogException(e); EditorApplication.Exit(1);
        }
    }
}
