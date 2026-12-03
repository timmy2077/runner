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

    [Header("卡片表面流光")]
    public MeshRenderer highlightSurface;
    public bool enableHighlight = true;
    [Range(0, 1)] public float highlightStrength = .16f;

    [Header("渲染清晰度")]
    [Range(512, 2048)] public int renderWidth = 1024;
    [Range(512, 2048)] public int maximumRenderHeight = 1536;
    [Header("拖拽、缩放与移动")]
    [Min(.01f)] public float degreesPerPixel = .35f;
    [Range(0, 80)] public float pitchLimit = 35;
    public Vector2 initialAngles = new Vector2(-5, -12);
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
    Vector3 restPosition, restScale;
    Vector2 angles, currentAngles, pan, currentPan;
    float zoom = 1, currentZoom = 1;
    MaterialPropertyBlock highlightProperties;
    float lastHighlightStrength = -1;
    bool lastHighlightEnabled;

    void Awake() => Initialize();

    void Initialize()
    {
        if (initialized || cardPivot == null) return;
        initialized = true;
        restPosition = cardPivot.localPosition;
        restScale = cardPivot.localScale;
        RefreshHighlight();
        ResetView(true);
    }

    public void SetCard(JourneyCollectionCardView source, bool isUnlocked)
    {
        Initialize();
        unlocked = isUnlocked;
        if (frontCard != null)
        {
            frontCard.applySkinOnEnable = false;
            frontCard.gameObject.SetActive(unlocked);
            if (unlocked && source != null)
            {
                frontCard.skinCatalog = source.skinCatalog;
                frontCard.ApplyStage(source.previewStage);
                CopyImage(source.cardBackground, frontCard.cardBackground);
                CopyImage(source.stageBadge, frontCard.stageBadge);
                CopyImage(source.stageIcon, frontCard.stageIcon);
                CopyImage(source.itemBackground, frontCard.itemBackground);
                CopyImage(source.itemIcon, frontCard.itemIcon);
                CopyImage(source.portrait, frontCard.portrait);
                if (frontCard.portrait != null && source.portrait != null)
                    frontCard.portrait.gameObject.SetActive(source.portrait.gameObject.activeSelf);
                CopyText(source.cardTitle, frontCard.cardTitle);
                CopyText(source.stage, frontCard.stage);
                CopyText(source.quote, frontCard.quote);
                CopyText(source.itemName, frontCard.itemName);
            }
        }
        if (lockedFront != null) lockedFront.gameObject.SetActive(!unlocked);
        UpdateFacing();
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
        int width = Mathf.Clamp(renderWidth, 512, 2048);
        int height = Mathf.Clamp(Mathf.RoundToInt(width / aspect), 256, maximumRenderHeight);
        width = Mathf.Clamp(Mathf.RoundToInt(height * aspect), 256, 2048);
        if (target != null && target.width == width && target.height == height) return target;
        ReleaseTarget();
        target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
        {
            name = "CardPreview3DRenderTexture", antiAliasing = 4,
            filterMode = FilterMode.Bilinear, useMipMap = false,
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
        angles.y += pixels.x * degreesPerPixel;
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
        if (lastHighlightStrength != highlightStrength || lastHighlightEnabled != enableHighlight) RefreshHighlight();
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
        highlightSurface.enabled = enableHighlight && highlightStrength > 0;
        if (highlightProperties == null) highlightProperties = new MaterialPropertyBlock();
        highlightSurface.GetPropertyBlock(highlightProperties);
        highlightProperties.SetFloat("_Strength", Mathf.Clamp01(highlightStrength));
        highlightSurface.SetPropertyBlock(highlightProperties);
    }

    void ApplyPose()
    {
        if (cardPivot == null || !initialized) return;
        cardPivot.localPosition = restPosition + new Vector3(currentPan.x, currentPan.y, 0);
        cardPivot.localRotation = Quaternion.Euler(currentAngles.x, currentAngles.y, 0);
        cardPivot.localScale = restScale * currentZoom;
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
    void OnDestroy() => ReleaseTarget();

    void ReleaseTarget()
    {
        if (previewCamera != null) { previewCamera.enabled = false; previewCamera.targetTexture = null; }
        if (target == null) return;
        target.Release();
        if (Application.isPlaying) Destroy(target); else DestroyImmediate(target);
        target = null;
    }
}
