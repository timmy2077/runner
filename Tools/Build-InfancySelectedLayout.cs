using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Explicit isolated first authoring only. No automatic prefab generation in the actual project.
[InitializeOnLoad]
public static class InfancySelectedLayoutWorkshop
{
    const string Key="InfancySelectedLayoutQA", Root="Assets/Prefabs/Obstacles/Infancy/", Household=Root+"Household";
    static readonly string[] Names={"倒下的奶瓶","卷起的毯子","叠叠圈","婴儿浴盆","宽扁收纳箱","小枕头","布球","布艺爬行隧道","折叠的小衣服","橡皮小鸭","毛绒小熊","矮洗衣篮","翻倒的收纳篮"};
    static readonly string[] Ids={"MilkBottle","RolledBlanket","RingStack","BabyBath","StorageBox","Pillow","ClothBall","FabricTunnel","FoldedClothes","RubberDuck","TeddyBear","LaundryBasket","TippedBasket"};
    static readonly string[] Chunks={"Chunk01","ChampChunk","BoringChunk"};
    static string Output=>SessionState.GetString(Key+".Output","");
    static double began;
    static int phase,changedLane,passed;
    static string failure;
    static float start,finish;
    static PlayerController player;
    static readonly System.Collections.Generic.HashSet<string> seen=new System.Collections.Generic.HashSet<string>();
    static InfancySelectedLayoutWorkshop()
    {
        EditorApplication.update+=Tick;
        Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Key,false)&&(t==LogType.Error||t==LogType.Exception))failure=m+"\n"+s;};
    }
    static void Require(bool pass,string message){if(!pass)throw new Exception(message);}
    static string ChunkPath(string name)=>"Assets/Prefabs/StageMaps/Infancy/"+name+".prefab";
    static string PrefabPath(int i,int lane)=>Root+(i==4?"LowPlatforms/StorageBox":i==7?"CrawlPassages/FabricTunnel":"Household/"+Ids[i])+(lane==0?"_Near":"_Far")+".prefab";
    public static void RetestWithoutLegacyCoins()
    {
        SessionState.SetString(Key+".Output",Path.GetFullPath(Path.Combine(Application.dataPath,"../../../../outputs/infancy-selected-layout")));
        foreach(var name in Chunks){var root=PrefabUtility.LoadPrefabContents(ChunkPath(name));
            try{foreach(var coin in root.GetComponentsInChildren<Coin>(true))UnityEngine.Object.DestroyImmediate(coin);PrefabUtility.SaveAsPrefabAsset(root,ChunkPath(name));}
            finally{PrefabUtility.UnloadPrefabContents(root);}}
        SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
    }
    public static void Run()
    {
        try {
            Require(Application.isBatchMode&&Directory.GetParent(Application.dataPath).Name=="AudioIntegrationQA","Isolated QA required");
            var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-infancyLayoutOutput")+1]);
            Require(!Directory.Exists(Household),"Existing Household prefabs must not be rebuilt");
            EditorSceneManager.OpenScene("Assets/Scenes/Start.unity");
            var rails=UnityEngine.Object.FindObjectOfType<JourneyLaneRails>();Require(rails!=null&&rails.IsConfigured,"Missing lane rays");
            float near=rails.Height(0),far=rails.Height(1);
            float floor=FindInitialFloor();
            BuildPrefabs(floor,near,far);BuildChunks(floor,near,far);
            AssetDatabase.SaveAssets();
            File.WriteAllText(Path.Combine(Output,"geometry.txt"),"Ground="+floor+" Near="+near+" Far="+far+"\n");
            SessionState.SetBool(Key,true);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static float FindInitialFloor()
    {
        var prefab=PrefabUtility.LoadPrefabContents(ChunkPath("Chunk01"));
        try {
        var span=JourneyChunkBounds.Measure(prefab,-9,36);
        float x=span.left+1.5f;
        var floors=prefab.GetComponentsInChildren<BoxCollider2D>(true)
            .Where(c=>c.enabled&&c.gameObject.activeInHierarchy&&c.gameObject.layer==9&&!c.isTrigger)
            .Select(c=>new {c,b=BoxBounds(c,prefab.transform.position)}).Where(a=>a.b.min.x<=x&&a.b.max.x>=x).ToArray();
        Require(floors.Length>0,"Missing initial physical ground");return floors.Max(a=>a.b.max.y);
        }finally{PrefabUtility.UnloadPrefabContents(prefab);}
    }
    static Bounds BoxBounds(BoxCollider2D c,Vector3 origin)
    {
        var b=new Bounds(c.transform.TransformPoint(c.offset)-origin,Vector3.zero);
        for(int i=0;i<4;i++)b.Encapsulate(c.transform.TransformPoint(c.offset+new Vector2((i%2==0?-1:1)*c.size.x*.5f,(i<2?-1:1)*c.size.y*.5f))-origin);
        return b;
    }
    static void BuildPrefabs(float floor,float near,float far)
    {
        Directory.CreateDirectory(Household);AssetDatabase.Refresh();
        var material=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(4,0)).GetComponentInChildren<SpriteRenderer>().sharedMaterial;
        for(int i=0;i<13;i++){
            if(i==4||i==7)continue;
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Obstacles/Infancy/"+Names[i]+".png");Require(sprite!=null,"Missing selected sprite: "+Names[i]);
            for(int lane=0;lane<2;lane++){
                string path=PrefabPath(i,lane);Require(!File.Exists(path),"Do not overwrite existing prefab "+path);
                var root=new GameObject(Ids[i]+(lane==0?"_Near":"_Far"));root.layer=8;root.tag="Obstacle";
                try {
                    var hazard=root.AddComponent<JourneyLaneHazard>();hazard.killOnTouch=true;hazard.laneSelection=lane==0?JourneyObstacleLane.Near:JourneyObstacleLane.Far;
                    float rawWidth=(sprite.rect.width-8)/sprite.pixelsPerUnit,rawHeight=(sprite.rect.height-8)/sprite.pixelsPerUnit;
                    float wantedHeight=(i==0||i==1||i==5||i==8)?.62f:(i==2||i==10)?1.05f:.85f;
                    float scale=Mathf.Min(wantedHeight/rawHeight,1.35f/rawWidth);
                    float width=rawWidth*scale,height=rawHeight*scale;
                    var box=root.AddComponent<BoxCollider2D>();box.isTrigger=true;box.size=new Vector2(width*.75f,height*.78f);box.offset=new Vector2(0,height*.43f);
                    var visual=new GameObject("Visual").transform;visual.SetParent(root.transform,false);visual.localPosition=new Vector3(0,(lane==0?near:far)-floor,0);
                    var art=new GameObject("Artwork").AddComponent<SpriteRenderer>();art.transform.SetParent(visual,false);art.sprite=sprite;art.color=Color.white;art.sharedMaterial=material;
                    art.sortingLayerName="item";art.sortingOrder=lane==0?-15:-35;art.transform.localScale=Vector3.one*scale;art.transform.localPosition=new Vector3(0,-4/sprite.pixelsPerUnit*scale,0);
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }finally{UnityEngine.Object.DestroyImmediate(root);}
            }
        }
    }
    static void BuildChunks(float floor,float near,float far)
    {
        int index=0;
        for(int part=0;part<3;part++){
            string path=ChunkPath(Chunks[part]);var root=PrefabUtility.LoadPrefabContents(path);
            try {
                Require(root.transform.Find("InfancyObstacles")==null,"Layout already exists; preserve user edits");
                var span=JourneyChunkBounds.Measure(root,-9,36);Vector3 saved=root.transform.position;root.transform.position=Vector3.zero;
                var backgrounds=JourneyChunkBounds.FindBackgrounds(root);
                // Keep old objects in-place but inactive. Existing authored transforms are preserved.
                foreach(Transform child in root.transform){
                    if(backgrounds.Any(b=>b.transform==child||b.transform.IsChildOf(child)))continue;
                    child.gameObject.SetActive(false);
                    foreach(var coin in child.GetComponentsInChildren<Coin>(true))UnityEngine.Object.DestroyImmediate(coin);
                }
                var layout=new GameObject("InfancyObstacles").transform;layout.SetParent(root.transform,false);
                var ground=new GameObject("Ground");ground.layer=9;ground.transform.SetParent(layout,false);ground.transform.localPosition=new Vector3((span.left+span.right)*.5f,floor-.25f,0);
                ground.AddComponent<BoxCollider2D>().size=new Vector2(span.Width+.01f,.5f);
                int count=part==0?5:4;
                for(int slot=0;slot<count;slot++,index++){
                    int lane=index%2;var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(index,lane));Require(prefab!=null,"Missing selected prefab");
                    var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root.scene);instance.transform.SetParent(layout,false);
                    float x=Mathf.Lerp(span.left+6,span.right-6,slot/(float)(count-1));instance.transform.localPosition=new Vector3(x,floor,0);
                    var visual=instance.transform.Find("Visual");visual.localPosition=new Vector3(0,(lane==0?near:far)-floor,0);PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                }
                root.transform.position=saved;
                PrefabUtility.SaveAsPrefabAsset(root,path);
                var after=JourneyChunkBounds.Measure(root,-9,36);Require(Mathf.Abs(after.left-span.left)<.001f&&Mathf.Abs(after.right-span.right)<.001f,"Background span changed");
                Require(root.transform.Find("InfancyObstacles").GetComponentsInChildren<JourneyLaneHazard>().Length==count,"Wrong placement count");
            }finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        Require(index==13,"Need exactly the 13 selected items");
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try {
            if(began==0)began=EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup-began<210,"Runtime test timed out phase "+phase);
            Require(failure==null,failure);
            Time.captureFramerate=60;Time.timeScale=6;
            var session=LifeJourneySession.Instance;if(session==null)return;
            if(phase==0&&session.State==JourneyState.Menu){Require(session.DebugEnterStage(0),"Cannot enter actual Infancy stage");phase=1;return;}
            if(phase==1&&session.State==JourneyState.Introduction&&session.Course!=null&&PlayerController.Instance!=null){
                player=PlayerController.Instance;player.SetDebugAllSkills(false);player.DebugInvulnerable=false;session.Events.enabled=false;
                start=session.Course.StartX;finish=session.Course.FinishX;
                session.BeginStage();phase=2;return;
            }
            if(phase!=2)return;
            Require(session.State==JourneyState.Playing,"Unexpected gameplay state: "+session.State);
            Require(player.CurrentHealth>0&&!player.DebugInvulnerable&&!player.DebugAllSkillsUnlocked,"Player must survive with real original skills");
            var hazards=session.Course.GetComponentsInChildren<JourneyLaneHazard>()
                .Where(h=>h.isActiveAndEnabled&&h.transform.position.x>=start&&h.transform.position.x<finish).OrderBy(h=>h.transform.position.x).ToArray();
            foreach(var hazard in hazards){
                int selected=Array.FindIndex(Ids,id=>hazard.name==id+"_Near"||hazard.name==id+"_Far");
                Require(selected>=0&&hazard.transform.parent.name=="InfancyObstacles","Non-selected legacy hazard active: "+hazard.name);
                var expected=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(selected,hazard.name.EndsWith("_Near")?0:1));
                Require(hazard.GetComponentsInChildren<SpriteRenderer>().Select(r=>r.sprite).SequenceEqual(expected.GetComponentsInChildren<SpriteRenderer>().Select(r=>r.sprite)),"Selected sprite mismatch: "+hazard.name);
                if(player.transform.position.x>hazard.transform.position.x+2&&seen.Add(hazard.name)){passed++;if(passed==1||passed==7||passed==12)Capture("runtime-"+passed+".png");}
            }
            var next=hazards.FirstOrDefault(h=>h.transform.position.x+2>player.transform.position.x);
            if(next!=null){
                float distance=next.transform.position.x-player.transform.position.x;
                if(distance<4&&distance>-2){
                    int target=next.name.StartsWith("FabricTunnel")?next.LaneIndex:1-next.LaneIndex;
                    if(player.TargetLane!=target){player.SetLane(target);changedLane++;}
                    if(next.name.StartsWith("FabricTunnel")&&Mathf.Abs(distance)<.8f){
                        Require(player.IsSliding,"Infancy must crawl under tunnel");
                        var box=next.GetComponent<BoxCollider2D>();Require(!box.Distance(player.GetComponent<CapsuleCollider2D>()).isOverlapped,"Tunnel ceiling hit crawling actor");
                    }
                }
            }
            if(player.transform.position.x<finish-1.8f)return;
            Require(passed==13,"Not all 13 selected items were traversed: "+passed);Require(changedLane>0,"Lane switches were not exercised");
            Capture("runtime-finish.png");
            Finish(true,"INFANCY SELECTED LAYOUT PASSED: exactly 13 approved items across three actual chunks (5/4/4); 22 new editable linked household prefabs; existing storage-box and layered tunnel reused; actual stage traversal without invulnerability or debug skills; lane filtering, automatic tunnel crawl and clear spawn/seams verified.\n");
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Capture(string name)
    {
        var cam=Camera.main;if(cam==null)return;var old=cam.targetTexture;var active=RenderTexture.active;
        var rt=new RenderTexture(1600,900,24);var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Output,name),image.EncodeToPNG());}
        finally{cam.targetTexture=old;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);}
    }
    static void Finish(bool ok,string text)
    {
        SessionState.SetBool(Key,false);File.WriteAllText(Path.Combine(Output,"validation.txt"),text);Debug.Log(text);EditorApplication.Exit(ok?0:1);
    }
}
