using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Authored UI overlay. Only its data, visibility and render target change at runtime.
[DisallowMultipleComponent]
public sealed class JourneyCardPreview3DView : MonoBehaviour
{
    public JourneyCardPreview3DRig rigPrefab;
    public RawImage renderView;
    public TextMeshProUGUI title;
    public TextMeshProUGUI description;
    public TextMeshProUGUI hint;
    public ScrollRect descriptionScroll;
    public Button closeButton;
    public Button flipButton;
    public Button resetButton;
    [Tooltip("独立的预览空间，避免受书本 Canvas 缩放与关卡相机影响。")]
    public Vector3 previewOrigin = new Vector3(0, -8000, 0);

    public bool IsOpen => shown && isActiveAndEnabled;
    public bool IsUnlocked { get; private set; }
    public JourneyCardPreview3DRig Rig { get; private set; }
    bool shown;
    bool bound;
    Action closed;
    readonly Vector3[] renderCorners = new Vector3[4];

    void Awake() => Bind();

    void Bind()
    {
        if (bound) return;
        bound = true;
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (flipButton != null) flipButton.onClick.AddListener(Flip);
        if (resetButton != null) resetButton.onClick.AddListener(ResetView);
    }

    public void Show(JourneyCollectionCardView source, bool unlocked, string cardTitle,
        string cardDescription, string lockedHint, Action onClose)
    {
        if (!unlocked) { IsUnlocked = false; Hide(); return; }
        Bind();
        closed = onClose;
        IsUnlocked = unlocked;
        if (title != null) title.text = unlocked ? cardTitle : "尚未收录的卡片";
        if (description != null) description.text = unlocked ? cardDescription : lockedHint;
        if (hint != null) hint.text = unlocked
            ? "拖动旋转 · 右键拖动移动 · 滚轮缩放\n触屏：单指旋转 · 双指移动与缩放"
            : "这段相遇尚未收录，暂时只能查看卡背。\n单指拖动旋转 · 双指移动与缩放";
        gameObject.SetActive(true);
        shown = true;
        Canvas.ForceUpdateCanvases();
        if (Rig == null)
        {
            // Recover a missing instance reference from the authored runtime catalog.
            var prefab = rigPrefab != null ? rigPrefab : JourneyUIPrefabs.Load()?.cardPreviewRig;
            if (prefab != null)
            {
                rigPrefab = prefab;
                // One independent rig per viewer; never rebuild the card UI on opening.
                Rig = Instantiate(prefab);
                Rig.name = "CardPreview3DRenderRig";
                Rig.transform.position = previewOrigin;
            }
        }
        if (Rig == null)
        {
            Debug.LogError("3D 卡片展示缺少 Rig Prefab，请检查 CardPreview3D 预制体或 JourneyUIPrefabs 的 Card Preview Rig。", this);
            var callback = closed;
            Hide();
            callback?.Invoke();
            return;
        }
        Rig.gameObject.SetActive(true);
        Rig.SetCard(source, unlocked);
        JourneyAudio.Play("Card_Expand3D");
        // Older Boss thumbnails contain a portrait only. Fill their absent text
        // from the selected entry instead of retaining the previous character.
        if (unlocked && Rig.frontCard != null)
        {
            if ((source == null || source.cardTitle == null) && Rig.frontCard.cardTitle != null)
                Rig.frontCard.cardTitle.text = cardTitle ?? string.Empty;
            if ((source == null || source.quote == null) && Rig.frontCard.quote != null)
            {
                string excerpt = cardDescription ?? string.Empty;
                int separator = excerpt.IndexOf("\n\n", StringComparison.Ordinal);
                if (separator >= 0) excerpt = excerpt.Substring(separator + 2);
                excerpt = excerpt.Replace("\n", " ");
                Rig.frontCard.quote.text = excerpt.Length > 18 ? excerpt.Substring(0,18) + "…" : excerpt;
            }
        }
        Rig.ResetView(true);
        UpdateRenderTarget();
        if (descriptionScroll != null)
        {
            descriptionScroll.StopMovement();
            descriptionScroll.verticalNormalizedPosition = 1;
        }
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
    }

    void LateUpdate()
    {
        if (IsOpen) UpdateRenderTarget();
    }

    void Update()
    {
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.R)) ResetView();
        if (Input.GetKeyDown(KeyCode.F)) Flip();
    }

    void UpdateRenderTarget()
    {
        if (renderView == null || Rig == null) return;
        var rect = renderView.rectTransform;
        if (rect.rect.width <= 0 || rect.rect.height <= 0) return;
        var canvas = renderView.canvas;
        var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        rect.GetWorldCorners(renderCorners);
        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(camera, renderCorners[0]);
        Vector2 topLeft = RectTransformUtility.WorldToScreenPoint(camera, renderCorners[1]);
        Vector2 bottomRight = RectTransformUtility.WorldToScreenPoint(camera, renderCorners[3]);
        // RectTransform units omit CanvasScaler, ancestor scaling and camera viewport size.
        var pixels = new Vector2(Mathf.Round(Vector2.Distance(bottomLeft, bottomRight)),
            Mathf.Round(Vector2.Distance(bottomLeft, topLeft)));
        if (pixels.x < 1 || pixels.y < 1) return;
        renderView.texture = Rig.EnsureTarget(pixels);
    }

    public void Flip() { if (IsOpen && Rig != null) { JourneyAudio.Play("Card_Flip"); Rig.Flip(); } }
    public void ResetView() { if (IsOpen && Rig != null) Rig.ResetView(); }

    public void Close()
    {
        if (IsOpen) JourneyAudio.Play("Card_Put");
        var callback = closed;
        closed = null;
        Hide();
        callback?.Invoke();
    }

    public void Hide()
    {
        shown = false;
        closed = null;
        if (Rig != null) Rig.gameObject.SetActive(false);
        if (renderView != null) renderView.texture = null;
        gameObject.SetActive(false);
    }

    void OnDisable()
    {
        shown = false;
        if (Rig != null) Rig.gameObject.SetActive(false);
        if (renderView != null) renderView.texture = null;
    }

    void OnDestroy()
    {
        if (Rig != null) Destroy(Rig.gameObject);
    }
}
