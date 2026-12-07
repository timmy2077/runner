using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Production passage/hazard components; isolated lane API stub and explicit collider shapes.
public static class SlideObstacleLayersValidation
{
    static int checks;
    static Camera camera;
    static RenderTexture target;
    static Texture2D readback;
    static SpriteRenderer actor;
    static void Check(bool ok,string message) { if(!ok)throw new Exception(message);checks++; }
    static Color32[] Render()
    {
        camera.Render();RenderTexture.active=target;
        readback.ReadPixels(new Rect(0,0,target.width,target.height),0,0);readback.Apply();
        return readback.GetPixels32();
    }
    static int VisiblePixels()
    {
        actor.enabled=true;var on=Render();actor.enabled=false;var off=Render();actor.enabled=true;
        int count=0;
        for(int i=0;i<on.Length;i++)
            if(Math.Abs(on[i].r-off[i].r)+Math.Abs(on[i].g-off[i].g)+Math.Abs(on[i].b-off[i].b)>40)count++;
        return count;
    }
    public static void Run()
    {
        string output=Environment.GetEnvironmentVariable("JOURNEY_SLIDE_LAYERS_OUTPUT");
        try
        {
            Check(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name=="FabricTunnelLayersQA","Only isolated QA project");
            var p=new GameObject("QA Player").AddComponent<PlayerController>();PlayerController.Instance=p;
            var capsule=p.gameObject.AddComponent<CapsuleCollider2D>();capsule.direction=CapsuleDirection2D.Vertical;
            var material=new Material(Shader.Find("Sprites/Default"));
            actor=new GameObject("Actual Child Slide Artwork").AddComponent<SpriteRenderer>();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SlideActor.png");
            actor.sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,0),100);
            actor.sharedMaterial=material;actor.sortingLayerName="item";actor.sortingOrder=0;
            actor.transform.localScale=Vector3.one*(.95f/actor.sprite.bounds.size.y);
            camera=new GameObject("Preview Camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.9f;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.83f,.89f,.79f);
            target=new RenderTexture(720,540,24);camera.targetTexture=target;
            readback=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            foreach(string id in new[]{"TrainingGoal","PingPongTable"})
            foreach(string lane in new[]{"Near","Far"})
            {
                string name=id+"_"+lane;int own=lane=="Near"?0:1;
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/"+name+".prefab");Check(prefab!=null,"Prefab imports: "+name);
                var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var hazard=go.GetComponent<JourneyLaneHazard>();var layers=go.GetComponent<JourneyPassageLayers>();
                var visual=go.transform.Find("Visual");
                var bg=visual.Find("Background").GetComponent<SpriteRenderer>();
                var fg=visual.Find("Foreground").GetComponent<SpriteRenderer>();
                Check(hazard!=null && layers!=null && layers.laneHazard==hazard && layers.foreground==fg,"Component references: "+name);
                Check(go.GetComponentsInChildren<SpriteRenderer>().Length==2 && bg.sprite!=null && fg.sprite!=null && bg.sprite!=fg.sprite,"Two distinct user layers");
                Check(bg.sortingLayerName=="item" && fg.sortingLayerName=="item","Correct sorting layer");
                Check(fg.sprite.texture.width==(id=="TrainingGoal"?1395:1512) && fg.sprite.texture.height==(id=="TrainingGoal"?2780:2696),"Native cutout dimensions, no unexpected import shrink");
                Check(Math.Abs(visual.localPosition.y-(own==0?1.165f:2.515f))<.0001f,"Authored lane position retained");
                var box=go.GetComponent<BoxCollider2D>();
                Check(go.GetComponentsInChildren<Collider2D>(true).Length==1 && box.isTrigger && box.size==new Vector2(.2f,.55f) && box.offset==new Vector2(0,1.725f),"Original short overhead trigger retained");
                p.LaneIndex=own;hazard.Configure(own,1.35f,false);layers.RefreshSorting();
                capsule.size=new Vector2(.7f,2.4f);capsule.offset=new Vector2(0,1.2f);Physics2D.SyncTransforms();
                Check(box.Distance(capsule).isOverlapped,"Standing capsule reaches beam");
                capsule.size=new Vector2(.7f,1.2f);capsule.offset=new Vector2(0,.6f);Physics2D.SyncTransforms();
                Check(!box.Distance(capsule).isOverlapped,"Crouched capsule fits below beam");
                foreach(int selected in new[]{own,1-own,own})
                {
                    p.LaneIndex=selected;layers.RefreshSorting();
                    Check(hazard.AffectsLane(selected)==(selected==own),"Lane selection retained");
                    Check(bg.sortingOrder<0 && (selected==own?fg.sortingOrder>0:fg.sortingOrder<0),"Actor between layers only on same lane");
                }
                hazard.Configure(own,1.35f,true);Check(!bg.enabled && !fg.enabled && !box.enabled,"Suppression hides both layers");
                go.SetActive(false);go.SetActive(true);hazard.Configure(own,1.35f,false);layers.RefreshSorting();
                Check(bg.enabled && fg.enabled && box.enabled,"Pool reuse restores both layers");
                bg.sharedMaterial=fg.sharedMaterial=material;
                float vy=visual.position.y;camera.transform.position=new Vector3(0,vy+1.4f,-10);
                int maximumCovered=0;float bestX=0;
                for(int i=0;i<9;i++)
                {
                    float x=Mathf.Lerp(fg.bounds.min.x,fg.bounds.max.x,i/8f);
                    actor.transform.position=new Vector3(x,vy,0);
                    p.LaneIndex=own;layers.RefreshSorting();int inLane=VisiblePixels();
                    p.LaneIndex=1-own;layers.RefreshSorting();int otherLane=VisiblePixels();
                    if(otherLane-inLane>maximumCovered){maximumCovered=otherLane-inLane;bestX=x;}
                }
                Check(maximumCovered>30,"Rendered front layer occludes actor; other lane leaves actor visible: "+name);
                actor.transform.position=new Vector3(bestX,vy,0);
                foreach(bool same in new[]{true,false})
                {
                    p.LaneIndex=same?own:1-own;layers.RefreshSorting();Render();
                    File.WriteAllBytes(Path.Combine(output,name+(same?"-same-lane.png":"-other-lane.png")),readback.EncodeToPNG());
                }
                UnityEngine.Object.DestroyImmediate(go);
            }
            File.WriteAllText(Path.Combine(output,"validation.txt"),"PASS: "+checks+" Unity checks across four Near/Far prefabs.\nUser cutout imports, registered transforms, collider standing/crouch clearance, lane switching, foreground occlusion, suppression/pool reuse; eight rendered previews.\nProduction JourneyPassageLayers and JourneyLaneHazard; player lane API stub and explicit capsule shapes. Full gameplay input not exercised.\n");
            EditorApplication.Exit(0);
        }
        catch(Exception e)
        {
            File.WriteAllText(Path.Combine(output,"validation.txt"),"FAILED: "+e);Debug.LogException(e);EditorApplication.Exit(1);
        }
    }
}
