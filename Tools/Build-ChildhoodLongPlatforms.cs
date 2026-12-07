using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Explicit first-time asset authoring and runtime QA in an isolated project only.
[InitializeOnLoad]
public static class ChildhoodLongPlatformWorkshop
{
    [Serializable] public class Item
    {
        public string name, id, path;
        public bool slide;
        public int pixelWidth, pixelHeight, bodyWidth, bodyHeight;
        public float surfaceFraction;
    }
    [Serializable] public class Plan { public string artFolder, prefabFolder; public Item[] items; }
    const string Key = "ChildhoodLongPlatforms";
    static string Output => SessionState.GetString(Key + ".Output", "");
    static Plan plan;
    static PlayerController player;
    static JourneyLaneHazard obstacle;
    static Rigidbody2D body;
    static CapsuleCollider2D capsule;
    static Vector2 fullSize, fullOffset;
    static Vector3 authoredArtPosition;
    static int phase, test;
    static float centerX, floor, initialX;
    static double ready, began;
    static string failure;
    static readonly StringBuilder Report = new StringBuilder();
    static readonly string[] Lanes = { "Near", "Far" };
    static ChildhoodLongPlatformWorkshop()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (m,s,t) => {
            if (SessionState.GetBool(Key, false) && (t == LogType.Error || t == LogType.Exception)) failure=m+"\n"+s;
        };
    }
    static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
    static string PrefabPath(Item item,int lane) => plan.prefabFolder + "/" + (item.slide ? "Slide" : "Platforms") + "/" + item.id + "_" + Lanes[lane] + ".prefab";
    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name == "StageMapCleanupQA", "Use the isolated QA project only.");
            var args=Environment.GetCommandLineArgs();
            SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-longPlatformOutput")+1]);
            plan=JsonUtility.FromJson<Plan>(File.ReadAllText(Path.Combine(Output,"plan.json")));
            Require(plan.items.Length==4,"Need four distinct long-platform sprites.");
            foreach (var item in plan.items)
            {
                AssetDatabase.ImportAsset(item.path,ImportAssetOptions.ForceSynchronousImport);
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(item.path);
                Require(sprite!=null && sprite.texture.width==item.pixelWidth && sprite.texture.height==item.pixelHeight,"Sprite import mismatch: "+item.name);
                for (int lane=0;lane<2;lane++) Build(item,sprite,lane);
            }
            AssetDatabase.SaveAssets();
            CaptureOverview();
            SessionState.SetBool(Key,true);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            EditorApplication.EnterPlaymode();
        }
        catch(Exception e) { Finish(false,e.ToString()); }
    }
    static void Build(Item item, Sprite sprite,int lane)
    {
        string path=PrefabPath(item,lane);
        Require(!File.Exists(path),"Never overwrite an existing prefab: "+path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)); AssetDatabase.Refresh();
        var root=new GameObject(item.id+"_"+Lanes[lane]);
        try
        {
            root.layer=8;root.tag="Obstacle";
            var hazard=root.AddComponent<JourneyLaneHazard>();
            hazard.laneSelection=lane==0?JourneyObstacleLane.Near:JourneyObstacleLane.Far;
            hazard.killOnTouch=item.slide;
            var box=root.AddComponent<BoxCollider2D>();box.isTrigger=item.slide;
            // Cross-lane beam is short along the running axis; the posts are scenery.
            box.size=item.slide?new Vector2(.20f,.55f):new Vector2(11.7f,.90f);
            box.offset=item.slide?new Vector2(0,1.45f+.275f):new Vector2(0,.45f);
            var visual=new GameObject("Visual").transform;visual.SetParent(root.transform,false);
            // Author once using actual scene lane visuals; runtime never overwrites art.
            visual.localPosition=new Vector3(0,lane==0?1.165f:2.515f,0);
            var art=new GameObject("Artwork").AddComponent<SpriteRenderer>();art.transform.SetParent(visual,false);
            art.sprite=sprite;art.color=Color.white;art.sortingLayerName="item";
            // Platforms render behind the child so their front lip does not hide his feet.
            art.sortingOrder=item.slide?(lane==0?-5:-25):(lane==0?-15:-35);
            float height=item.slide?3f:.90f/item.surfaceFraction;
            float width=item.slide?height*item.bodyWidth/item.bodyHeight:12f;
            float sx=width/(item.bodyWidth/100f),sy=height/(item.bodyHeight/100f);
            art.transform.localScale=new Vector3(sx,sy,1);
            art.transform.localPosition=new Vector3(0,(item.slide?1.45f-item.surfaceFraction*height:0)-.04f*sy,0);
            PrefabUtility.SaveAsPrefabAsset(root,path);
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Require(saved.GetComponentsInChildren<Component>(true).All(c=>c!=null),"Missing component: "+path);
            Require(saved.GetComponentsInChildren<Collider2D>(true).Length==1,"Legs must not block passage.");
            Report.AppendLine(path+": editable sprite + "+(item.slide?"overhead trigger, clearance=1.45, width=.20":"solid runnable platform, top=.90, width=11.7"));
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
    static void CaptureOverview()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        for(int i=0;i<4;i++)
        {
            var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(plan.items[i],0)),scene);
            root.transform.position=new Vector3(i%2*14f,i<2?0:-4,0);
        }
        var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=9f;
        camera.transform.position=new Vector3(7f,.1f,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(1,.957f,.875f);
        var rt=new RenderTexture(1600,900,24);var previous=RenderTexture.active;var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try {camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Output,"prefabs-preview.png"),image.EncodeToPNG());}
        finally {RenderTexture.active=previous;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(plan==null)plan=JsonUtility.FromJson<Plan>(File.ReadAllText(Path.Combine(Output,"plan.json")));
            double realNow=EditorApplication.timeSinceStartup;if(began==0)began=realNow;
            // Rendering a review PNG must not consume the action's simulation time.
            Time.captureFramerate=60;
            double now=Time.time;
            Require(realNow-began<170,"Action QA timed out, phase="+phase+" case="+test);Require(failure==null,failure);
            if(now<ready)return;
            var session=LifeJourneySession.Instance;if(session==null)return;
            if(phase==0 && session.State==JourneyState.Menu){Require(session.DebugEnterStage(1),"Cannot enter Childhood.");phase=1;return;}
            if(phase==1 && session.State==JourneyState.Introduction && PlayerController.Instance!=null && session.Course!=null)
            {
                session.Events.enabled=false;session.BeginStage();player=PlayerController.Instance;body=player.GetComponent<Rigidbody2D>();capsule=player.GetComponent<CapsuleCollider2D>();
                fullSize=capsule.size;fullOffset=capsule.offset;floor=session.Course.GroundTop;initialX=player.transform.position.x;centerX=initialX+3;
                Require(fullSize.y>2.3f && fullSize.y<2.5f,"Validate actual scene capsule, not the smaller source prefab.");
                Require(Mathf.Abs(player.GetLaneVisualOffset(0)-1.165f)<.02f && Mathf.Abs(player.GetLaneVisualOffset(1)-2.515f)<.02f,"Lane visuals changed; reauthor offsets before installation.");
                session.Course.enabled=false;if(session.Encounter!=null)session.Encounter.enabled=false;
                foreach(var old in session.Course.GetComponentsInChildren<JourneyLaneHazard>())old.gameObject.SetActive(false);
                player.SetDebugAllSkills(false);player.DebugInvulnerable=true;player.SetTouchStop(true);ready=now+.2;phase=2;return;
            }
            if(phase==2)
            {
                if(obstacle!=null)UnityEngine.Object.DestroyImmediate(obstacle.gameObject);
                var item=plan.items[test/2];int lane=test%2;
                var instance=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(item,lane)));
                instance.transform.position=new Vector3(centerX,floor,0);obstacle=instance.GetComponent<JourneyLaneHazard>();obstacle.Configure(lane,1.35f,false);
                authoredArtPosition=obstacle.transform.Find("Visual/Artwork").localPosition;
                player.SetTouchStop(true);player.SetTouchSlide(false);player.SetLane(lane);PutFeet(centerX, floor+.015f);ready=now+.8;phase=3;return;
            }
            if(phase==3)
            {
                if(player.IsSlideActionActive||player.IsChangingLane)return;
                int lane=test%2;var box=obstacle.GetComponent<BoxCollider2D>();
                Require(player.LaneIndex==lane && obstacle.AffectsLane(lane) && !obstacle.AffectsLane(1-lane),"Wrong lane filter.");
                Require(obstacle.transform.Find("Visual/Artwork").localPosition==authoredArtPosition,"Runtime moved authored art.");
                if(obstacle.killOnTouch)
                {
                    PutFeet(centerX,floor+.015f);Physics2D.SyncTransforms();Require(box.Distance(capsule).isOverlapped,"Standing child must hit beam.");
                    player.RequestSlide();ready=now+.14;phase=4;
                }
                else
                {
                    Require(obstacle.CanSupport(lane)&&!obstacle.CanSupport(1-lane),"Platform lane support mismatch.");
                    Require(!Physics2D.GetIgnoreCollision(box,capsule),"Same lane platform ignored.");
                    PutFeet(centerX-4.7f,floor+1.35f);ready=now+.65;phase=6;
                }
                return;
            }
            if(phase==4)
            {
                if(!player.IsSliding)return;
                var box=obstacle.GetComponent<BoxCollider2D>();Physics2D.SyncTransforms();
                Require(!box.Distance(capsule).isOverlapped,"Sliding child cannot clear opening.");
                if(test==0)CaptureRuntime("runtime-slide.png");
                // Start passage after the crouch is active; verify the entire crossing at stage speed.
                PutFeet(centerX-box.size.x/2-fullSize.x/2-.015f,floor+.015f);
                player.SetTouchStop(false);phase=5;return;
            }
            if(phase==5)
            {
                Physics2D.SyncTransforms();var box=obstacle.GetComponent<BoxCollider2D>();
                Require(!box.Distance(capsule).isOverlapped,"Slide traversal overlapped overhead hitbox, case="+test+" sliding="+player.IsSliding+" x="+capsule.bounds.center.x+" center="+centerX);
                if(capsule.bounds.min.x<=box.bounds.max.x+.01f)return;
                player.SetTouchStop(true);
                Report.AppendLine(obstacle.name+": actual standing capsule hits; actual slide action clears; full passage at "+player.moveSpeed+" units/s passed.");
                ready=now+.7;phase=8;return;
            }
            if(phase==6)
            {
                Require(player.IsGrounded && Mathf.Abs(capsule.bounds.min.y-(floor+.90f))<.06f,"Child failed to land on platform top.");
                player.SetTouchStop(false);ready=now+2.4;phase=7;return;
            }
            if(phase==7)
            {
                Require(player.IsGrounded && Mathf.Abs(capsule.bounds.min.y-(floor+.90f))<.06f,"Child could not run along platform.");
                if(test==0)CaptureRuntime("runtime-platform.png");
                player.SetTouchStop(true);Report.AppendLine(obstacle.name+": actual child landed and ran 8.4 units across the solid long top.");
                phase=8;
            }
            if(phase==8)
            {
                player.SetLane(1-test%2);ready=now+.8;phase=9;return;
            }
            if(phase==9)
            {
                if(player.IsChangingLane)return;
                var box=obstacle.GetComponent<BoxCollider2D>();JourneyLaneHazard.RefreshPlayerCollisions(player);
                Require(!obstacle.AffectsLane(player.LaneIndex),"Other lane affected.");
                if(!obstacle.killOnTouch)Require(Physics2D.GetIgnoreCollision(box,capsule)&&!obstacle.CanSupport(player.LaneIndex),"Other-lane platform blocks child.");
                obstacle.Configure(test%2,1.35f,true);Require(!box.enabled,"Suppression failed.");
                obstacle.Configure(test%2,1.35f,false);Require(box.enabled,"Reuse failed.");
                if(++test<8){phase=2;ready=now+.1;return;}
                Finish(true,"CHILDHOOD LONG PLATFORMS PASSED\n"+Report+"All eight near/far long-platform prefabs: lane filtering, suppression/reuse and authored art preservation passed.\n");
            }
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void PutFeet(float x,float footY)
    {
        body.velocity=Vector2.zero;
        body.position=new Vector2(x-capsule.offset.x,footY+capsule.size.y/2-capsule.offset.y);Physics2D.SyncTransforms();
    }
    static void CaptureRuntime(string filename)
    {
        var cam=Camera.main;if(cam==null)return;
        var rt=new RenderTexture(1600,900,24);var previous=RenderTexture.active;var old=cam.targetTexture;var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try {cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Output,filename),image.EncodeToPNG());}
        finally {cam.targetTexture=old;RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);}
    }
    static void Finish(bool passed,string message)
    {
        SessionState.SetBool(Key,false);File.WriteAllText(Path.Combine(Output,"prefab-validation.txt"),message);Debug.Log(message);EditorApplication.Exit(passed?0:1);
    }
}
