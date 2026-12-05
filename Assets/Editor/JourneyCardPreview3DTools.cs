using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Explicit first-time asset creation only; later artwork and geometry remain editable.
public static class JourneyCardPreview3DTools
{
    public const string ViewPath = "Assets/Prefabs/UI/CardPreview3D.prefab";
    public const string RigPath = "Assets/Prefabs/UI/CardPreview3DRig.prefab";
    const string BookPath = "Assets/Prefabs/UI/CollectionBook.prefab";
    const string Art = "Assets/Resources/JourneyUI/CardPreview3D";
    const string BackPath = "Assets/Resources/JourneyUI/CardDeck/CardBack.png";
    static readonly Color Ink = new Color32(53, 53, 49, 255);
    static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/JourneyUI/Fonts/MiSansRegularSDF.asset");

    [MenuItem("浮生六阶/闪卡/打开3D展示预制体")]
    public static void OpenView() => Open(ViewPath);

    [MenuItem("浮生六阶/闪卡/打开3D卡片模型")]
    public static void OpenRig() => Open(RigPath);

    static void Open(string path)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset != null) { Selection.activeObject = asset; AssetDatabase.OpenAsset(asset); }
        else Debug.LogWarning("尚未创建展示资产，请先执行“创建缺失展示并绑定图鉴”。");
    }

    [MenuItem("浮生六阶/闪卡/应用居中暗幕展示样式（明确修改UI）")]
    public static void RestyleLightbox()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
        var root=PrefabUtility.LoadPrefabContents(ViewPath);
        try{StyleLightbox(root);PrefabUtility.SaveAsPrefabAsset(root,ViewPath);}
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();
    }

    [MenuItem("浮生六阶/闪卡/创建缺失展示并绑定图鉴")]
    public static void CreateMissingAndBind()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出播放模式。");
        if (Font == null || AssetDatabase.LoadAssetAtPath<Sprite>(BackPath) == null)
            throw new InvalidOperationException("缺少 MiSansRegularSDF 或 JourneyUI/CardDeck/CardBack.png Sprite。");
        Directory.CreateDirectory(Art);
        AssetDatabase.Refresh();
        int layer = PreviewLayer();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RigPath) == null) CreateRig(layer);
        BindMissingHighlight();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ViewPath) == null) CreateView();
        var root = PrefabUtility.LoadPrefabContents(BookPath);
        try
        {
            var book = root.GetComponent<JourneyCollectionBookView>();
            if (book == null) throw new InvalidOperationException("CollectionBook 缺少图鉴绑定。");
            if (book.cardPreview3D != null) return;
            var existing = root.GetComponentInChildren<JourneyCardPreview3DView>(true);
            if (existing == null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ViewPath), root.transform);
                go.name = "CardPreview3D";
                existing = go.GetComponent<JourneyCardPreview3DView>();
            }
            book.cardPreview3D = existing;
            existing.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, BookPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    static int PreviewLayer()
    {
        int current = LayerMask.NameToLayer("CardPreview3D");
        if (current >= 0) return current;
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("layers");
        int chosen = -1;
        for (int i = 30; i >= 10; i--) if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)) { chosen = i; break; }
        if (chosen < 0) throw new InvalidOperationException("需要一个空闲的预览 Layer。");
        layers.GetArrayElementAtIndex(chosen).stringValue = "CardPreview3D";
        tags.ApplyModifiedPropertiesWithoutUndo();
        return chosen;
    }

    static void CreateRig(int layer)
    {
        var root = new GameObject("CardPreview3DRig");
        try
        {
            var rig = root.AddComponent<JourneyCardPreview3DRig>();
            var camera = new GameObject("PreviewCamera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.transform.localPosition = new Vector3(0, 0, -9.5f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.fieldOfView = 28;
            camera.nearClipPlane = .1f; camera.farClipPlane = 30;
            camera.cullingMask = 1 << layer;
            camera.allowHDR = false; camera.allowMSAA = true;
            camera.enabled = false;
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = false;
            cameraData.renderShadows = false;
            rig.previewCamera = camera;
            rig.cardPivot = new GameObject("CardPivot").transform;
            rig.cardPivot.SetParent(root.transform, false);
            var meshPath = Art + "/RoundedCard.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null) { mesh = CardMesh(2.42f, 3.72f, .05f, .07f); AssetDatabase.CreateAsset(mesh, meshPath); }
            var body = new GameObject("CardBody", typeof(MeshFilter), typeof(MeshRenderer));
            body.transform.SetParent(rig.cardPivot, false);
            body.GetComponent<MeshFilter>().sharedMesh = mesh;
            body.GetComponent<MeshRenderer>().sharedMaterials = new[]
            {
                Matte("CardPaper", new Color32(237,235,222,255)),
                Matte("CardEdge", new Color32(186,177,156,255))
            };
            var mask = CornerMask();
            rig.frontCanvas = Face("FrontCanvas", rig.cardPivot, camera, -.028f, false);
            var clip = Region("CardClip", rig.frontCanvas.transform, 0, 0, 1, 1).gameObject.AddComponent<Image>();
            clip.sprite = mask; clip.raycastTarget = false;
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var card = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/CardSlot.prefab"), clip.transform);
            card.name = "CardFront";
            var rect = card.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(121,186);
            rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
            rig.frontCard = card.GetComponent<JourneyCollectionCardView>();
            rig.frontCard.applySkinOnEnable = false;
            foreach (var graphic in card.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            foreach (var button in card.GetComponentsInChildren<Button>(true)) button.enabled = false;
            rig.lockedFront = Region("LockedCardBack", clip.transform, 0,0,1,1).gameObject.AddComponent<Image>();
            rig.lockedFront.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackPath);
            rig.lockedFront.raycastTarget = false;
            rig.lockedFront.gameObject.SetActive(false);
            rig.backCanvas = Face("BackCanvas", rig.cardPivot, camera, .028f, true);
            var backClip = Region("BackClip", rig.backCanvas.transform, 0,0,1,1).gameObject.AddComponent<Image>();
            backClip.sprite = mask; backClip.raycastTarget = false;
            backClip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var back = Region("CardBack", backClip.transform, 0,0,1,1).gameObject.AddComponent<Image>();
            back.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackPath); back.raycastTarget = false;
            rig.backArtwork = back;
            rig.backLettering = Region("BackLettering", back.transform, 0,0,1,1).gameObject.AddComponent<Image>();
            rig.backLettering.raycastTarget = false;
            rig.backLettering.enabled = false;
            foreach (var node in root.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = layer;
            PrefabUtility.SaveAsPrefabAsset(root, RigPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static void BindMissingHighlight()
    {
        var root=PrefabUtility.LoadPrefabContents(RigPath);
        try
        {
            var rig=root.GetComponent<JourneyCardPreview3DRig>();
            if(rig.highlightSurface!=null)return;
            // Add only the newly requested coating. Keep every existing pose, face,
            // layout, camera setting and material from the previously authored rig.
            var meshPath=Art+"/CardHighlightSurface.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(mesh==null)
            {
                var body=rig.cardPivot.Find("CardBody").GetComponent<MeshFilter>().sharedMesh;
                mesh=new Mesh{name="CardHighlightSurface"};
                var vertices=body.vertices;
                var uv=new Vector2[vertices.Length];
                for(int i=0;i<vertices.Length;i++)
                {
                    uv[i]=new Vector2(vertices[i].x/2.42f+.5f,vertices[i].y/3.72f+.5f);
                    vertices[i].z=Mathf.Sign(vertices[i].z)*.030f;
                }
                mesh.vertices=vertices;mesh.uv=uv;mesh.SetTriangles(body.GetTriangles(0),0);
                mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,meshPath);
            }
            string materialPath=Art+"/CardSurfaceHighlight.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null)
            {
                var shader=Shader.Find("LifeJourney/Card Surface Highlight");
                if(shader==null)throw new InvalidOperationException("缺少 CardSurfaceHighlight.shader。");
                material=new Material(shader){name="CardSurfaceHighlight"};
                material.SetFloat("_Strength",.32f);material.SetFloat("_Iridescence",1);
                material.SetFloat("_Sharpness",40);
                AssetDatabase.CreateAsset(material,materialPath);
            }
            var surface=new GameObject("HighlightSurface",typeof(MeshFilter),typeof(MeshRenderer));
            surface.transform.SetParent(rig.cardPivot,false);surface.layer=rig.cardPivot.gameObject.layer;
            surface.GetComponent<MeshFilter>().sharedMesh=mesh;
            rig.highlightSurface=surface.GetComponent<MeshRenderer>();rig.highlightSurface.sharedMaterial=material;
            rig.RefreshHighlight();PrefabUtility.SaveAsPrefabAsset(root,RigPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }

    static Canvas Face(string name, Transform parent, Camera camera, float z, bool back)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent,false);
        rect.sizeDelta = new Vector2(121,186); rect.localScale = Vector3.one * .02f;
        rect.localPosition = new Vector3(0,0,z);
        rect.localRotation = back ? Quaternion.Euler(0,180,0) : Quaternion.identity;
        var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = camera;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
        return canvas;
    }

    static Material Matte(string name, Color color)
    {
        string path = Art + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
        material.SetColor("_BaseColor",color);
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    static Sprite CornerMask()
    {
        string path = Art + "/RoundedCardMask.png";
        if (!File.Exists(path))
        {
            const int w=242,h=372; const float r=7;
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,false);
            var colors = new Color32[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                float dx=Mathf.Max(Mathf.Abs(x+.5f-w*.5f)-(w*.5f-r),0);
                float dy=Mathf.Max(Mathf.Abs(y+.5f-h*.5f)-(h*.5f-r),0);
                float alpha=Mathf.Clamp01(r-Mathf.Sqrt(dx*dx+dy*dy)+.5f);
                colors[y*w+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(alpha*255));
            }
            texture.SetPixels32(colors);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spritePixelsPerUnit=100;
            importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency=true;importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Mesh CardMesh(float width,float height,float depth,float radius)
    {
        var ring=new List<Vector2>();
        Vector2[] centers={new Vector2(width*.5f-radius,height*.5f-radius),new Vector2(-width*.5f+radius,height*.5f-radius),new Vector2(-width*.5f+radius,-height*.5f+radius),new Vector2(width*.5f-radius,-height*.5f+radius)};
        for(int corner=0;corner<4;corner++) for(int i=0;i<=12;i++)
        {float a=(corner*90+i*7.5f)*Mathf.Deg2Rad;ring.Add(centers[corner]+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius);}
        var vertices=new List<Vector3>(); var caps=new List<int>();var sides=new List<int>();
        vertices.Add(new Vector3(0,0,-depth*.5f));vertices.Add(new Vector3(0,0,depth*.5f));
        foreach(var p in ring){vertices.Add(new Vector3(p.x,p.y,-depth*.5f));vertices.Add(new Vector3(p.x,p.y,depth*.5f));}
        for(int i=0;i<ring.Count;i++)
        {
            int a=2+i*2,b=2+((i+1)%ring.Count)*2;
            caps.AddRange(new[]{0,b,a,1,a+1,b+1});
            sides.AddRange(new[]{a,b,b+1,a,b+1,a+1});
        }
        var mesh=new Mesh{name="RoundedCard"};mesh.SetVertices(vertices);mesh.subMeshCount=2;
        mesh.SetTriangles(caps,0);mesh.SetTriangles(sides,1);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }

    static void CreateView()
    {
        var root = new GameObject("CardPreview3D", typeof(RectTransform));
        try
        {
            var rect=root.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var view=root.AddComponent<JourneyCardPreview3DView>();
            view.rigPrefab=AssetDatabase.LoadAssetAtPath<JourneyCardPreview3DRig>(RigPath);
            Panel("InputBlocker",root.transform,0,0,1,1,new Color(0.035f,.055f,.065f,.82f),true);
            var dialog=Panel("CardPreviewPanel",root.transform,.035f,.055f,.93f,.89f,new Color32(244,241,229,255),true).transform;
            Label("PanelTitle",dialog,.035f,.035f,.75f,.07f,"闪卡珍藏",30,Ink);
            view.closeButton=Button("CloseButton",dialog,.87f,.035f,.095f,.075f,"关闭",new Color32(84,108,118,255));
            var stage=Panel("PreviewStage",dialog,.025f,.14f,.56f,.70f,new Color32(221,233,234,255),true).transform;
            view.renderView=Region("RenderView",stage,0,0,1,1).gameObject.AddComponent<RawImage>();
            view.renderView.color=Color.white;view.renderView.raycastTarget=true;
            var input=view.renderView.gameObject.AddComponent<JourneyCardPreview3DInput>();input.viewer=view;
            view.title=Label("CardTitle",dialog,.63f,.16f,.32f,.10f,"卡片名称",30,Ink);
            view.title.enableAutoSizing=true;view.title.fontSizeMin=18;view.title.fontSizeMax=30;
            var scroll=Region("DescriptionScroll",dialog,.63f,.29f,.32f,.38f).gameObject.AddComponent<ScrollRect>();
            var viewport=Region("Viewport",scroll.transform,0,0,1,1);viewport.gameObject.AddComponent<RectMask2D>();
            var body=Region("Description",viewport,0,0,1,1).gameObject.AddComponent<TextMeshProUGUI>();
            body.font=Font;body.fontSize=20;body.color=Ink;body.text="每一段人生，都有值得珍藏的故事。";
            body.alignment=TextAlignmentOptions.TopLeft;body.enableWordWrapping=true;body.raycastTarget=false;
            body.rectTransform.anchorMin=new Vector2(0,1);body.rectTransform.anchorMax=Vector2.one;
            body.rectTransform.pivot=new Vector2(.5f,1);body.rectTransform.sizeDelta=Vector2.zero;
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport=viewport;scroll.content=body.rectTransform;scroll.horizontal=false;scroll.vertical=true;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=24;
            // Transparent Graphic allows dragging the scroll area without intercepting the preview.
            var scrollHit=scroll.gameObject.AddComponent<Image>();scrollHit.color=Color.clear;scrollHit.raycastTarget=true;
            view.description=body;view.descriptionScroll=scroll;
            view.hint=Label("InteractionHint",dialog,.63f,.70f,.32f,.12f,"拖动旋转 · 右键拖动移动 · 滚轮缩放",16,new Color32(91,102,104,255));
            view.hint.enableWordWrapping=true;
            view.resetButton=Button("ResetButton",dialog,.13f,.875f,.16f,.075f,"回正",new Color32(84,108,118,255));
            view.flipButton=Button("FlipButton",dialog,.32f,.875f,.16f,.075f,"翻面",new Color32(84,108,118,255));
            Label("CollectionHint",dialog,.63f,.87f,.32f,.075f,"把这一刻，留在心里。",17,new Color32(113,108,96,255));
            StyleLightbox(root);
            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root,ViewPath);
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }

    static void StyleLightbox(GameObject root)
    {
        var view=root.GetComponent<JourneyCardPreview3DView>();
        var backdrop=root.transform.Find("InputBlocker").GetComponent<Image>();
        backdrop.color=new Color(0,0,0,.88f);
        var panel=root.transform.Find("CardPreviewPanel") as RectTransform;
        panel.anchorMin=Vector2.zero;panel.anchorMax=Vector2.one;panel.offsetMin=panel.offsetMax=Vector2.zero;
        panel.GetComponent<Image>().enabled=false;
        foreach(string name in new[]{"PanelTitle","CardTitle","DescriptionScroll","InteractionHint","ResetButton","FlipButton","CollectionHint"})
        {var node=panel.Find(name);if(node!=null)node.gameObject.SetActive(false);}
        var stage=panel.Find("PreviewStage") as RectTransform;
        stage.anchorMin=new Vector2(.08f,.035f);stage.anchorMax=new Vector2(.92f,.965f);stage.offsetMin=stage.offsetMax=Vector2.zero;
        stage.GetComponent<Image>().enabled=false;
        var close=view.closeButton.GetComponent<RectTransform>();
        close.anchorMin=close.anchorMax=Vector2.one;close.pivot=new Vector2(.5f,.5f);
        close.sizeDelta=new Vector2(44,44);close.anchoredPosition=new Vector2(-34,-34);close.SetAsLastSibling();
        var image=view.closeButton.GetComponent<Image>();image.sprite=CircleSprite();image.color=new Color32(48,50,52,245);
        var label=view.closeButton.GetComponentInChildren<TextMeshProUGUI>(true);label.text="×";label.fontSize=28;label.color=new Color32(225,228,230,255);
    }

    static Sprite CircleSprite()
    {
        string path=Art+"/CloseCircle.png";
        if(!File.Exists(path))
        {
            const int size=64;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {float distance=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(32,32));pixels[y*size+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(Mathf.Clamp01(32-distance)*255));}
            texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;
            importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static RectTransform Region(string name,Transform parent,float x,float y,float w,float h)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.gameObject.layer=5;r.SetParent(parent,false);
        r.anchorMin=new Vector2(x,1-y-h);r.anchorMax=new Vector2(x+w,1-y);r.offsetMin=r.offsetMax=Vector2.zero;return r;
    }

    static Image Panel(string name,Transform parent,float x,float y,float w,float h,Color color,bool raycast)
    {var image=Region(name,parent,x,y,w,h).gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=raycast;return image;}

    static TextMeshProUGUI Label(string name,Transform parent,float x,float y,float w,float h,string text,float size,Color color)
    {
        var t=Region(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();t.font=Font;t.fontSharedMaterial=Font.material;
        t.text=text;t.fontSize=size;t.color=color;t.alignment=TextAlignmentOptions.MidlineLeft;t.enableWordWrapping=false;t.raycastTarget=false;return t;
    }

    static Button Button(string name,Transform parent,float x,float y,float w,float h,string text,Color color)
    {
        var image=Panel(name,parent,x,y,w,h,color,true);var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
        button.navigation=new Navigation{mode=Navigation.Mode.None};var label=Label("Label",image.transform,.07f,.05f,.86f,.9f,text,20,Color.white);
        label.alignment=TextAlignmentOptions.Center;return button;
    }
}
