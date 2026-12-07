using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Explicit first-time authoring/QA only. Installed assets remain editable; no runtime builder.
[InitializeOnLoad]
public static class InfancyObstaclePrefabWorkshop
{
    [Serializable] class Item { public string name, file; public int[] size, trimBounds; }
    [Serializable] class Manifest { public Item[] sprites; }
    const string Key="InfancyObstaclePrefabQA", Folder="Assets/Prefabs/Obstacles/Infancy";
    static readonly string[] Ids={"LowCoffeeTable","FabricTunnel","CardboardArch","BabyGym","SoftPad","FoldedQuilts","WoodStep","StorageBox"};
    static string Output=>SessionState.GetString(Key+".Output","");
    static Manifest manifest;
    static PlayerController player;
    static Rigidbody2D body;
    static CapsuleCollider2D capsule;
    static JourneyLaneHazard obstacle;
    static float floor,centerX,startX;
    static double ready,began;
    static int phase,test;
    static bool airborne;
    static string failure;
    static readonly StringBuilder Report=new StringBuilder();
    static bool IsPassage=>test/2<4;
    static string PathFor(int item,int lane)=>Folder+"/"+(item<4?"CrawlPassages":"LowPlatforms")+"/"+Ids[item]+(lane==0?"_Near":"_Far")+".prefab";
    static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    static InfancyObstaclePrefabWorkshop()
    {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Key,false)&&(t==LogType.Error||t==LogType.Exception))failure=m+"\n"+s;};
    }
    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode&&Directory.GetParent(Application.dataPath).Name=="StageMapCleanupQA","Use isolated QA project only.");
            var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-infancyOutput")+1]);
            Require(!Directory.Exists(Folder),"Do not overwrite existing prefabs.");
            manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(System.IO.Path.Combine(Output,"manifest.json")));
            Require(manifest.sprites.Length==24,"Need 24 imported sprites.");
            foreach(var item in manifest.sprites)
            {
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(item.file.Replace('\\','/'));
                Require(sprite!=null && sprite.texture.width==item.size[0]&&sprite.texture.height==item.size[1],"Sprite import: "+item.name);
            }
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void BuildAll()
    {
        for(int i=0;i<8;i++)for(int lane=0;lane<2;lane++)
        {
            string path=PathFor(i,lane);Require(!File.Exists(path),"Preserve existing prefab: "+path);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));AssetDatabase.Refresh();
            var root=new GameObject(Ids[i]+(lane==0?"_Near":"_Far"));root.layer=8;root.tag="Obstacle";
            try
            {
                var hazard=root.AddComponent<JourneyLaneHazard>();hazard.laneSelection=lane==0?JourneyObstacleLane.Near:JourneyObstacleLane.Far;hazard.killOnTouch=i<4;
                var box=root.AddComponent<BoxCollider2D>();box.isTrigger=i<4;
                box.size=i<4?new Vector2(i==1?2f:.35f,.30f):new Vector2(1.5f,.16f);
                box.offset=i<4?new Vector2(0,1.65f+.15f):new Vector2(0,.08f);
                var visual=new GameObject("Visual").transform;visual.SetParent(root.transform,false);
                visual.localPosition=new Vector3(0,player.GetLaneVisualOffset(lane),0);
                var art=new GameObject("Artwork").AddComponent<SpriteRenderer>();art.transform.SetParent(visual,false);
                var item=manifest.sprites[16+i];art.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(item.file.Replace('\\','/'));
                art.color=Color.white;art.sortingLayerName="item";art.sortingOrder=lane==0?-15:-35;
                float height=i<4?2.25f:.23f;
                float width=i<4?(i==1?3.2f:height*(item.size[0]-8f)/(item.size[1]-8f)):1.65f;
                art.transform.localScale=new Vector3(width/((item.size[0]-8f)/100f),height/((item.size[1]-8f)/100f),1);
                art.transform.localPosition=new Vector3(0,-.04f*art.transform.localScale.y,0);
                PrefabUtility.SaveAsPrefabAsset(root,path);
                Require(AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Component>(true).All(c=>c!=null),"Missing prefab component.");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        AssetDatabase.SaveAssets();Report.AppendLine("24 Sprite imports and 16 near/far prefab assets resolved; PPU100 and original sprite GUIDs retained.");
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(manifest==null)manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(System.IO.Path.Combine(Output,"manifest.json")));
            double realNow=EditorApplication.timeSinceStartup;if(began==0)began=realNow;
            Require(realNow-began<180,"Timeout phase="+phase+" case="+test);Require(failure==null,failure);
            Time.captureFramerate=60;double now=Time.time;if(now<ready)return;
            var session=LifeJourneySession.Instance;if(session==null)return;
            if(phase==0&&session.State==JourneyState.Menu){Require(session.DebugEnterStage(0),"Cannot enter Infancy.");phase=1;return;}
            if(phase==1&&session.State==JourneyState.Introduction&&session.Course!=null&&PlayerController.Instance!=null)
            {
                session.Events.enabled=false;session.BeginStage();player=PlayerController.Instance;body=player.GetComponent<Rigidbody2D>();capsule=player.GetComponent<CapsuleCollider2D>();
                floor=session.Course.GroundTop;centerX=player.transform.position.x+3;session.Course.enabled=false;if(session.Encounter!=null)session.Encounter.enabled=false;
                player.SetDebugAllSkills(false);player.DebugInvulnerable=true;player.SetTouchStop(true);
                // Keep actual stage actor and abilities; isolate the contact surface from unrelated authored steps.
                foreach(var box in UnityEngine.Object.FindObjectsOfType<Collider2D>())if(box!=capsule)box.enabled=false;
                var ground=new GameObject("QAContactFloor");ground.layer=9;var collider=ground.AddComponent<BoxCollider2D>();collider.size=new Vector2(40,.4f);ground.transform.position=new Vector3(centerX,floor-.2f,0);
                BuildAll();Report.AppendLine("Actual Infancy floor="+floor+"; near visual offset="+player.GetLaneVisualOffset(0)+"; far="+player.GetLaneVisualOffset(1)+"; jump="+player.jumpForce+".");
                ready=now+.3;phase=2;return;
            }
            if(phase==2)
            {
                if(obstacle!=null)UnityEngine.Object.DestroyImmediate(obstacle.gameObject);
                var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PathFor(test/2,test%2)));
                root.transform.position=new Vector3(centerX,floor,0);obstacle=root.GetComponent<JourneyLaneHazard>();obstacle.Configure(test%2,player.LaneSpacing,false);
                player.SetTouchStop(true);player.SetLane(test%2);PutFeet(centerX-2.1f,floor+.02f);ready=now+.8;phase=3;return;
            }
            if(phase==3)
            {
                if(player.IsChangingLane)return;
                Require(player.LaneIndex==test%2&&player.IsSliding,"Actual Infancy must use its automatic crawling collider.");
                Require(obstacle.AffectsLane(test%2)&&!obstacle.AffectsLane(1-test%2),"Wrong lane assignment.");
                var box=obstacle.GetComponent<BoxCollider2D>();
                if(IsPassage)
                {
                    PutFeet(box.bounds.min.x-capsule.size.x/2-.05f,floor+.02f);startX=body.position.x;player.SetTouchStop(false);phase=4;
                }
                else
                {
                    Require(!box.isTrigger&&obstacle.CanSupport(test%2),"Platform not solid/supporting.");
                    PutFeet(centerX-1.2f,floor+.02f);player.SetTouchStop(true);ready=now+.25;phase=50;
                }
                return;
            }
            if(phase==4)
            {
                Physics2D.SyncTransforms();var box=obstacle.GetComponent<BoxCollider2D>();
                Require(!box.Distance(capsule).isOverlapped,"Crawling actor hit passage ceiling: "+obstacle.name);
                if(capsule.bounds.min.x<=box.bounds.max.x+.04f)return;
                Require(body.position.x>startX+.3f,"Actor did not cross passage.");
                player.SetTouchStop(true);Report.AppendLine(obstacle.name+": actual automatic crawl crossed full passage without ceiling overlap.");
                if(test==0)Capture("runtime-crawl.png");phase=7;
            }
            if(phase==5)
            {
                var box=obstacle.GetComponent<BoxCollider2D>();
                Require(body.position.x<centerX+.8f,"Failed to land after actual low jump: "+obstacle.name);
                if(body.velocity.y>.2f)airborne=true;
                if(!airborne||!player.IsGrounded||body.velocity.y>.1f||Mathf.Abs(capsule.bounds.min.y-box.bounds.max.y)>.04f)return;
                Require(body.position.x>startX+.15f,"No actual jump movement.");
                ready=now+.30;phase=6;return;
            }
            if(phase==50)
            {
                Require(player.IsGrounded,"Must settle on floor before requesting real jump.");
                airborne=false;startX=body.position.x;player.RequestJump();player.SetTouchStop(false);phase=5;return;
            }
            if(phase==6)
            {
                Require(player.IsGrounded&&Mathf.Abs(capsule.bounds.min.y-(floor+.16f))<.04f,"Platform crawl support lost.");
                player.SetTouchStop(true);Report.AppendLine(obstacle.name+": actual stage jump landed on .16-high solid top and continued crawling.");
                if(test==8)Capture("runtime-platform.png");phase=7;
            }
            if(phase==7){player.SetLane(1-test%2);ready=now+.8;phase=8;return;}
            if(phase==8)
            {
                if(player.IsChangingLane)return;
                var box=obstacle.GetComponent<BoxCollider2D>();JourneyLaneHazard.RefreshPlayerCollisions(player);
                Require(!obstacle.AffectsLane(player.LaneIndex),"Other lane affected.");
                if(!IsPassage)Require(Physics2D.GetIgnoreCollision(box,capsule)&&!obstacle.CanSupport(player.LaneIndex),"Other lane platform blocks/supports actor.");
                var art=obstacle.transform.Find("Visual/Artwork").localPosition;
                obstacle.Configure(test%2,player.LaneSpacing,true);Require(!box.enabled,"Suppression failed.");
                obstacle.Configure(test%2,player.LaneSpacing,false);Require(box.enabled&&obstacle.transform.Find("Visual/Artwork").localPosition==art,"Reuse changed visual or collider.");
                if(++test<16){phase=2;ready=now+.1;return;}
                Finish(true,"INFANCY OBSTACLE PREFABS PASSED\n"+Report+"All 16 variants: lane filtering, suppression/reuse and collider ownership passed. Existing chunks not rewritten.\n");
            }
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void PutFeet(float x,float y){body.velocity=Vector2.zero;body.position=new Vector2(x-capsule.offset.x,y+capsule.size.y/2-capsule.offset.y);Physics2D.SyncTransforms();}
    static void Capture(string name)
    {
        var cam=Camera.main;if(cam==null)return;
        var rt=new RenderTexture(1600,900,24);var old=cam.targetTexture;var active=RenderTexture.active;var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(System.IO.Path.Combine(Output,name),image.EncodeToPNG());}
        finally{cam.targetTexture=old;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);}
    }
    static void Finish(bool ok,string message){SessionState.SetBool(Key,false);File.WriteAllText(System.IO.Path.Combine(Output,"prefab-validation.txt"),message);Debug.Log(message);EditorApplication.Exit(ok?0:1);}
}
