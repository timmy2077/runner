using UnityEngine;
using UnityEngine.UI;

// A single camera and an authored thin card, separate from the screen-space book.
[DisallowMultipleComponent]
public sealed class JourneyCardPreview3DRig : MonoBehaviour
{
    public Camera previewCamera;
    public Transform cardPivot;
    public Canvas frontCanvas;
    public Canvas backCanvas;
    public JourneyCollectionCardView frontCard;
    public Image lockedFront;
    [Header("卡背分层素材")]
    public Image backArtwork;
    public Image backLettering;

    [Header("卡片角度反光")]
    public MeshRenderer highlightSurface;
    public bool enableHighlight = true;
    [Range(0, 1)] public float highlightStrength = .32f;
    [Header("人物白边彩虹光")]
    [Range(0, 1)] public float portraitRainbowStrength = .5f;
    public Shader portraitRainbowShader;
    Material portraitRainbowMaterial;
    Material originalPortraitMaterial;
    [Header("Boss 卡紫色幻光")]
    [Range(0, 1)] public float bossHighlightStrength = .82f;
    [Range(8, 80)] public float bossHighlightSharpness = 22f;

    [Header("渲染清晰度")]
    [Tooltip("预览贴图最小宽度；实际尺寸还会随屏幕显示像素提高。")]
    [Range(512, 4096)] public int renderWidth = 1024;
    [Range(512, 4096)] public int maximumRenderWidth = 4096;
    [Range(512, 4096)] public int maximumRenderHeight = 3072;
    [Tooltip("按显示区域实际像素超采样，1.5 可改善文字、斜边和放大后的清晰度。")]
    [Range(1, 2)] public float renderScale = 1.5f;
    [Header("拖拽、缩放与移动")]
    [Min(.01f)] public float degreesPerPixel = .35f;
    [Range(0, 80)] public float pitchLimit = 35;
    public Vector2 initialAngles = Vector2.zero;
    [Range(.25f, 1)] public float zoomMin = .7f;
    [Range(1, 3)] public float zoomMax = 1.6f;
    public Vector2 panLimit = new Vector2(1.1f, .8f);
    [Min(1)] public float smoothing = 16;

    public bool FrontVisible => unlocked && frontCanvas != null && frontCanvas.gameObject.activeSelf;
    public bool IsUnlocked => unlocked;
    public RenderTexture Target => target;
    public Vector2 TargetAngles => angles;
    public Vector2 TargetPan => pan;
    public float TargetZoom => zoom;
    RenderTexture target;
    bool unlocked;
    bool initialized;
    Sprite defaultBack;
    Vector3 restPosition, restScale;
    Vector2 angles, currentAngles, pan, currentPan;
    float zoom = 1, currentZoom = 1;
    MaterialPropertyBlock highlightProperties;
    float lastHighlightStrength = -1;
    bool lastHighlightEnabled;
    bool bossHighlight;
    float lastBossHighlightStrength = -1;
    float lastBossHighlightSharpness = -1;

    void Awake() => Initialize();

    void Initialize()
    {
        if (initialized || cardPivot == null) return;
        initialized = true;
        if (backArtwork != null) defaultBack = backArtwork.sprite;
        restPosition = cardPivot.localPosition;
        restScale = cardPivot.localScale;
        RefreshHighlight();
        ResetView(true);
    }

    public void SetCard(JourneyCollectionCardView source, bool isUnlocked)
    {
        Initialize();
        unlocked = isUnlocked;
        bossHighlight = source != null && source.bossCard;
        if (frontCard != null)
        {
            frontCard.applySkinOnEnable = false;
            frontCard.gameObject.SetActive(unlocked);
            if (unlocked && source != null)
            {
                frontCard.CopyArtworkFrom(source);
            }
        }
        if (lockedFront != null) lockedFront.gameObject.SetActive(!unlocked);
        ApplyBack(source, unlocked);
        ConfigurePortraitRainbow();
        RefreshHighlight();
        UpdateFacing();
    }

    void ConfigurePortraitRainbow()
    {
        if (frontCard == null || frontCard.portrait == null) return;
        var portrait = frontCard.portrait;
        if (portraitRainbowMaterial == null)
        {
            var shader = portraitRainbowShader != null ? portraitRainbowShader : Resources.Load<Shader>("JourneyUI/CardPreview3D/PortraitRainbow");
            if (shader == null) return;
            originalPortraitMaterial = portrait.material;
            portraitRainbowMaterial = new Material(shader) { name = "PortraitRainbow (Preview)", hideFlags = HideFlags.DontSave };
        }
        portrait.material = !bossHighlight && unlocked ? portraitRainbowMaterial : originalPortraitMaterial;
    }

    void ApplyBack(JourneyCollectionCardView source, bool isUnlocked)
    {
        var catalog = source != null && source.skinCatalog != null ? source.skinCatalog : JourneyCardSkinCatalog.Load();
        var skin = isUnlocked && source != null && catalog != null ? catalog.Find(source.previewStage) : null;
        var background = skin != null ? catalog.LoadSprite(skin.cardBack) : null;
        var lettering = skin != null ? catalog.LoadSprite(skin.cardBackLettering) : null;
        if (backArtwork != null) backArtwork.sprite = background != null ? background : defaultBack;
        if (backLettering != null)
        {
            backLettering.sprite = lettering;
            backLettering.enabled = lettering != null;
        }
    }

    static void CopyImage(Image from, Image to)
    {
        if (from == null || to == null) return;
        to.sprite = from.sprite;
        to.color = from.color;
        to.enabled = from.enabled;
    }

    static void CopyText(TMPro.TextMeshProUGUI from, TMPro.TextMeshProUGUI to)
    {
        if (to != null) to.text = from != null ? from.text : string.Empty;
    }

    public RenderTexture EnsureTarget(float aspect)
    {
        if (previewCamera == null || aspect <= 0 || float.IsNaN(aspect) || float.IsInfinity(aspect)) return null;
        return EnsureTarget(new Vector2(renderWidth, renderWidth / aspect));
    }

    public RenderTexture EnsureTarget(Vector2 displayPixels)
    {
        if (previewCamera == null || displayPixels.x <= 0 || displayPixels.y <= 0
            || float.IsNaN(displayPixels.x) || float.IsNaN(displayPixels.y)
            || float.IsInfinity(displayPixels.x) || float.IsInfinity(displayPixels.y)) return null;
        float aspect = displayPixels.x / displayPixels.y;
        if (aspect <= 0 || float.IsNaN(aspect) || float.IsInfinity(aspect)) return null;
        int deviceLimit = Mathf.Max(1, SystemInfo.maxTextureSize);
        int widthLimit = Mathf.Min(Mathf.Clamp(maximumRenderWidth, 512, 4096), deviceLimit);
        int heightLimit = Mathf.Min(Mathf.Clamp(maximumRenderHeight, 512, 4096), deviceLimit);
        float scale = float.IsNaN(renderScale) ? 1.5f : Mathf.Clamp(renderScale, 1, 2);
        float desiredWidth = Mathf.Max(Mathf.Clamp(renderWidth, Mathf.Min(512, widthLimit), widthLimit), displayPixels.x * scale);
        float desiredHeight = desiredWidth / aspect;
        // Reduce both axes together so a resolution cap never stretches the card.
        float fit = Mathf.Min(1, Mathf.Min(widthLimit / desiredWidth, heightLimit / desiredHeight));
        int width = Mathf.Clamp(Mathf.RoundToInt(desiredWidth * fit), 1, widthLimit);
        int height = Mathf.Clamp(Mathf.RoundToInt(desiredHeight * fit), 1, heightLimit);
        previewCamera.aspect = aspect;
        if (target != null && target.IsCreated() && target.width == width && target.height == height) return target;
        ReleaseTarget();
        target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
        {
            name = "CardPreview3DRenderTexture", antiAliasing = 4,
            filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false,
            hideFlags = HideFlags.DontSave
        };
        target.Create();
        previewCamera.targetTexture = target;
        previewCamera.aspect = aspect;
        previewCamera.enabled = true;
        return target;
    }

    public void Rotate(Vector2 pixels)
    {
        angles.y -= pixels.x * degreesPerPixel;
        angles.x = Mathf.Clamp(angles.x + pixels.y * degreesPerPixel, -pitchLimit, pitchLimit);
        if (Mathf.Abs(angles.y) > 3600) { float shift = Mathf.Round(angles.y / 360) * 360; angles.y -= shift; currentAngles.y -= shift; }
    }

    public void Pan(Vector2 normalizedDelta)
    {
        if (previewCamera == null || cardPivot == null) return;
        float distance = Mathf.Abs(previewCamera.transform.InverseTransformPoint(cardPivot.position).z);
        float height = 2 * distance * Mathf.Tan(previewCamera.fieldOfView * .5f * Mathf.Deg2Rad);
        pan += Vector2.Scale(normalizedDelta, new Vector2(height * previewCamera.aspect, height));
        pan.x = Mathf.Clamp(pan.x, -Mathf.Abs(panLimit.x), Mathf.Abs(panLimit.x));
        pan.y = Mathf.Clamp(pan.y, -Mathf.Abs(panLimit.y), Mathf.Abs(panLimit.y));
    }

    public void Zoom(float ratio)
    {
        if (float.IsNaN(ratio) || float.IsInfinity(ratio) || ratio <= 0) return;
        zoom = Mathf.Clamp(zoom * ratio, zoomMin, zoomMax);
    }

    public void Flip() => angles.y += 180;

    public void ResetView(bool immediate = false)
    {
        if (!immediate) currentAngles.y = initialAngles.y + Mathf.DeltaAngle(initialAngles.y, currentAngles.y);
        angles = initialAngles;
        pan = Vector2.zero;
        zoom = 1;
        if (immediate)
        {
            currentAngles = angles; currentPan = pan; currentZoom = zoom;
            ApplyPose();
        }
    }

    void LateUpdate()
    {
        if (lastHighlightStrength != highlightStrength || lastHighlightEnabled != enableHighlight
            || lastBossHighlightStrength != bossHighlightStrength || lastBossHighlightSharpness != bossHighlightSharpness)
            RefreshHighlight();
        float factor = 1 - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
        currentAngles = Vector2.Lerp(currentAngles, angles, factor);
        currentPan = Vector2.Lerp(currentPan, pan, factor);
        currentZoom = Mathf.Lerp(currentZoom, zoom, factor);
        ApplyPose();
    }

    public void RefreshHighlight()
    {
        if (highlightSurface == null) return;
        lastHighlightStrength = highlightStrength;
        lastHighlightEnabled = enableHighlight;
        lastBossHighlightStrength = bossHighlightStrength;
        lastBossHighlightSharpness = bossHighlightSharpness;
        float strength = bossHighlight ? bossHighlightStrength : highlightStrength;
        highlightSurface.enabled = enableHighlight && strength > 0;
        if (highlightProperties == null) highlightProperties = new MaterialPropertyBlock();
        highlightSurface.GetPropertyBlock(highlightProperties);
        highlightProperties.SetFloat("_Strength", Mathf.Clamp01(strength));
        float ordinarySharpness = highlightSurface.sharedMaterial != null && highlightSurface.sharedMaterial.HasProperty("_Sharpness")
            ? highlightSurface.sharedMaterial.GetFloat("_Sharpness") : 40;
        highlightProperties.SetFloat("_Sharpness", bossHighlight ? Mathf.Max(8, bossHighlightSharpness) : ordinarySharpness);
        highlightProperties.SetFloat("_PurpleMode", bossHighlight ? 1 : 0);
        highlightSurface.SetPropertyBlock(highlightProperties);
    }

    void ApplyPose()
    {
        if (cardPivot == null || !initialized) return;
        cardPivot.localPosition = restPosition + new Vector3(currentPan.x, currentPan.y, 0);
        cardPivot.localRotation = Quaternion.Euler(currentAngles.x, currentAngles.y, 0);
        cardPivot.localScale = restScale * currentZoom;
        if (portraitRainbowMaterial != null && frontCard != null && frontCard.portrait != null && !bossHighlight)
        {
            var pose = new Vector4(currentAngles.x * Mathf.Deg2Rad, currentAngles.y * Mathf.Deg2Rad, 0, 0);
            portraitRainbowMaterial.SetFloat("_Strength", enableHighlight ? portraitRainbowStrength : 0);
            portraitRainbowMaterial.SetVector("_CardAngles", pose);
            var rendered = frontCard.portrait.materialForRendering;
            if (rendered != null && rendered.shader == portraitRainbowMaterial.shader)
            {
                rendered.SetFloat("_Strength", enableHighlight ? portraitRainbowStrength : 0);
                rendered.SetVector("_CardAngles", pose);
            }
        }
        UpdateFacing();
    }

    public void UpdateFacing()
    {
        if (cardPivot == null || previewCamera == null) return;
        bool front = Vector3.Dot(-cardPivot.forward, previewCamera.transform.position - cardPivot.position) >= 0;
        if (frontCanvas != null) frontCanvas.gameObject.SetActive(front);
        if (backCanvas != null) backCanvas.gameObject.SetActive(!front);
    }

    void OnDisable() => ReleaseTarget();
    void OnDestroy()
    {
        ReleaseTarget();
        if (portraitRainbowMaterial == null) return;
        if (frontCard != null && frontCard.portrait != null) frontCard.portrait.material = originalPortraitMaterial;
        if (Application.isPlaying) Destroy(portraitRainbowMaterial); else DestroyImmediate(portraitRainbowMaterial);
    }

    void ReleaseTarget()
    {
        if (previewCamera != null) { previewCamera.enabled = false; previewCamera.targetTexture = null; }
        if (target == null) return;
        target.Release();
        if (Application.isPlaying) Destroy(target); else DestroyImmediate(target);
        target = null;
    }
}
