using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Blends authored sky layers. Menu controls and their layout stay in the prefab.
[ExecuteAlways, DisallowMultipleComponent]
public sealed class MainMenuSkyTimeOfDay : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Serializable]
    public sealed class CloudParallax
    {
        public RectTransform rect;
        public float horizontalPixels = 8;
        [NonSerialized] public Vector2 origin;
        [NonSerialized] public bool captured;
    }

    [Header("可编辑天空图层")]
    public CanvasGroup morningSky;
    public CanvasGroup noonSky;
    public CanvasGroup eveningSky;
    public CloudParallax[] cloudParallax = new CloudParallax[0];

    [Header("清晨 0 · 正午 0.5 · 傍晚 1")]
    [Range(0, 1)] public float progress = .5f;
    [Range(0, .45f), Tooltip("正午在进度 0.5 两侧各保持完整画面的范围。")]
    public float noonHalfWidth = .15f;
    [Min(.1f), Tooltip("真实时间下的过渡速度，越大越快。")]
    public float smoothing = 7;

    [Header("手机倾斜")]
    public bool useDeviceTilt = true;
    public bool useHorizontalTilt = true;
    public bool useVerticalTilt = true;
    [Min(0), Tooltip("打开菜单及横竖屏切换后的持握姿势校准时间；校准期间显示正午。")]
    public float calibrationSeconds = .5f;
    [Range(1, 60), Tooltip("相对打开菜单时的持握姿势，达到清晨或傍晚所需的倾斜角度。默认22度。")]
    public float fullTiltDegrees = 22;
    [Range(0, 10), Tooltip("摆正附近忽略的轻微晃动角度。")]
    public float deadZoneDegrees = 2;
    public bool invertTilt;

    [Header("拖动预览")]
    public bool allowDrag = true;
    [Min(1), Tooltip("从清晨拖到傍晚所需的 UI 设计像素距离。")]
    public float dragRangePixels = 500;

    public float DisplayedProgress => displayedProgress;
    float displayedProgress = .5f;
    bool ownsGyroscope;
    bool hasNeutralGravity;
    Vector3 neutralGravity;
    ScreenOrientation neutralOrientation;
    float calibrationRemaining;
    int dragPointer = int.MinValue;
    float dragStartX, dragStartProgress;

    void OnEnable()
    {
        dragPointer = int.MinValue;
        if (Application.IsPlaying(gameObject)) progress = .5f;
        displayedProgress = Mathf.Clamp01(progress);
        RecenterTilt();
        if (Application.IsPlaying(gameObject) && Application.isMobilePlatform && useDeviceTilt
            && SystemInfo.supportsGyroscope && !Input.gyro.enabled)
        {
            Input.gyro.enabled = true;
            ownsGyroscope = true;
        }
        ApplySky(displayedProgress);
    }

    void Update()
    {
        if (!Application.IsPlaying(gameObject))
        {
            displayedProgress = Mathf.Clamp01(progress);
            ApplySky(displayedProgress);
            return;
        }
        if (useDeviceTilt && Application.isMobilePlatform && dragPointer == int.MinValue)
        {
            if (SystemInfo.supportsGyroscope && Input.gyro.enabled)
                progress = ProcessDeviceGravity(Input.gyro.gravity, Screen.orientation, Time.unscaledDeltaTime);
            else if (SystemInfo.supportsAccelerometer)
                progress = ProcessDeviceGravity(Input.acceleration, Screen.orientation, Time.unscaledDeltaTime);
        }
        float factor = 1 - Mathf.Exp(-Mathf.Max(.1f, smoothing) * Time.unscaledDeltaTime);
        displayedProgress = Mathf.Lerp(displayedProgress, Mathf.Clamp01(progress), factor);
        ApplySky(displayedProgress);
    }

    [ContextMenu("重新校准倾斜中点")]
    public void RecenterTilt()
    {
        hasNeutralGravity = false;
        calibrationRemaining = Mathf.Max(0, calibrationSeconds);
    }

    // Opening a menu calibrates its own reference pose without changing global sensor settings.
    public float ProcessDeviceGravity(Vector3 gravity, ScreenOrientation orientation, float deltaTime)
    {
        if (gravity.sqrMagnitude < .001f) return hasNeutralGravity ? progress : .5f;
        if (!hasNeutralGravity || neutralOrientation != orientation)
        {
            neutralGravity = gravity.normalized;
            neutralOrientation = orientation;
            calibrationRemaining = Mathf.Max(0, calibrationSeconds);
            hasNeutralGravity = true;
        }
        if (calibrationRemaining > 0)
        {
            neutralGravity = gravity.normalized;
            calibrationRemaining = Mathf.Max(0, calibrationRemaining - Mathf.Max(0, deltaTime));
            return .5f;
        }
        return ProgressFromRelativeGravity(gravity, neutralGravity, orientation, fullTiltDegrees,
            deadZoneDegrees, invertTilt, useHorizontalTilt, useVerticalTilt);
    }

    static Vector3 ScreenGravity(Vector3 gravity, ScreenOrientation orientation)
    {
        switch (orientation)
        {
            case ScreenOrientation.LandscapeLeft: return new Vector3(-gravity.y, gravity.x, gravity.z);
            case ScreenOrientation.LandscapeRight: return new Vector3(gravity.y, -gravity.x, gravity.z);
            case ScreenOrientation.PortraitUpsideDown: return new Vector3(-gravity.x, -gravity.y, gravity.z);
            default: return gravity;
        }
    }

    public static float ProgressFromRelativeGravity(Vector3 gravity, Vector3 neutral,
        ScreenOrientation orientation, float fullTilt, float deadZone, bool invert = false,
        bool horizontal = true, bool vertical = true)
    {
        if (gravity.sqrMagnitude < .001f || neutral.sqrMagnitude < .001f || (!horizontal && !vertical)) return .5f;
        var reference = ScreenGravity(neutral.normalized, orientation);
        var current = ScreenGravity(gravity.normalized, orientation);
        // Tangent axes around the calibrated pose work for both flat and upright holding.
        var right = Vector3.ProjectOnPlane(Vector3.right, reference);
        if (right.sqrMagnitude < .001f) right = Vector3.ProjectOnPlane(Vector3.forward, reference);
        right.Normalize();
        var up = Vector3.Cross(right, reference).normalized;
        float cosine = Mathf.Clamp(Vector3.Dot(reference, current), -1, 1);
        float degrees = Mathf.Atan2(Vector3.Cross(reference, current).magnitude, cosine) * Mathf.Rad2Deg;
        var tangent = Vector3.ProjectOnPlane(current, reference).normalized;
        float x = horizontal ? Vector3.Dot(tangent, right) * degrees : 0;
        float y = vertical ? Vector3.Dot(tangent, up) * degrees : 0;
        float angle = Mathf.Abs(x) >= Mathf.Abs(y) ? x : y;
        float maximum = Mathf.Max(1, fullTilt);
        float quiet = Mathf.Clamp(deadZone, 0, maximum - .01f);
        float amount = Mathf.InverseLerp(quiet, maximum, Mathf.Abs(angle));
        return Mathf.Clamp01(.5f + Mathf.Sign(angle) * (invert ? -1 : 1) * amount * .5f);
    }

    // Gravity is expressed in device coordinates. Map its horizontal component into screen space.
    public static float ProgressFromGravity(Vector3 gravity, ScreenOrientation orientation,
        float fullTilt, float deadZone, bool invert = false)
    {
        if (gravity.sqrMagnitude < .001f) return .5f;
        gravity.Normalize();
        float horizontal;
        switch (orientation)
        {
            case ScreenOrientation.LandscapeLeft: horizontal = -gravity.y; break;
            case ScreenOrientation.LandscapeRight: horizontal = gravity.y; break;
            case ScreenOrientation.PortraitUpsideDown: horizontal = -gravity.x; break;
            default: horizontal = gravity.x; break;
        }
        float angle = Mathf.Asin(Mathf.Clamp(horizontal, -1, 1)) * Mathf.Rad2Deg;
        float maximum = Mathf.Max(1, fullTilt);
        float quiet = Mathf.Clamp(deadZone, 0, maximum - .01f);
        float amount = Mathf.InverseLerp(quiet, maximum, Mathf.Abs(angle));
        float direction = Mathf.Sign(angle) * (invert ? -1 : 1);
        return Mathf.Clamp01(.5f + direction * amount * .5f);
    }

    public void Sample(float value)
    {
        progress = displayedProgress = Mathf.Clamp01(value);
        ApplySky(displayedProgress);
    }

    void ApplySky(float value)
    {
        float noonStart = .5f - noonHalfWidth;
        float noonEnd = .5f + noonHalfWidth;
        float firstBlend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, noonStart, value));
        float secondBlend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(noonEnd, 1, value));
        // Keep the lower of the two visible layers opaque for correct source-over blending.
        SetAlpha(morningSky, value < noonStart ? 1 : 0);
        SetAlpha(noonSky, value < 1 ? firstBlend : 0);
        SetAlpha(eveningSky, secondBlend);
        foreach (var layer in cloudParallax)
        {
            if (layer == null || layer.rect == null) continue;
            if (!layer.captured)
            {
                layer.origin = layer.rect.anchoredPosition;
                layer.captured = true;
            }
            layer.rect.anchoredPosition = layer.origin + Vector2.right * ((value - .5f) * 2 * layer.horizontalPixels);
        }
    }

    static void SetAlpha(CanvasGroup group, float value)
    {
        if (group != null && !Mathf.Approximately(group.alpha, value)) group.alpha = value;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!allowDrag || eventData.button != PointerEventData.InputButton.Left || dragPointer != int.MinValue) return;
        if (!LocalPointer(eventData, out var position)) return;
        dragPointer = eventData.pointerId;
        dragStartX = position.x;
        dragStartProgress = progress;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != dragPointer || !LocalPointer(eventData, out var position)) return;
        progress = Mathf.Clamp01(dragStartProgress + (position.x - dragStartX) / Mathf.Max(1, dragRangePixels));
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.pointerId == dragPointer) dragPointer = int.MinValue;
    }

    bool LocalPointer(PointerEventData eventData, out Vector2 position)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)transform, eventData.position, eventData.pressEventCamera, out position);
    }

    void OnDisable()
    {
        dragPointer = int.MinValue;
        if (ownsGyroscope)
        {
            Input.gyro.enabled = false;
            ownsGyroscope = false;
        }
        foreach (var layer in cloudParallax)
        {
            if (layer == null || layer.rect == null || !layer.captured) continue;
            layer.rect.anchoredPosition = layer.origin;
            layer.captured = false;
        }
    }
}
