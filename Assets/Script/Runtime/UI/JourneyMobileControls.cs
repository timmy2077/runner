using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// Reads gestures without adding a full-screen raycast target or changing authored UI.
[DisallowMultipleComponent]
public sealed class JourneyMobileControls : MonoBehaviour
{
    [Header("左屏换道手势")]
    [Tooltip("按触摸起点判定区域；0.5 表示屏幕左半边。")]
    [Range(0.1f, 1f)] public float leftScreenFraction = 0.5f;
    [Tooltip("滑动距离占屏幕高度的比例，与分辨率无关。")]
    [Range(0.01f, 0.25f)] public float swipeHeightFraction = 0.045f;
    [Min(1)] public float minimumSwipePixels = 32;
    [Tooltip("竖直位移须超过水平位移的倍数，避免横划误切道。")]
    [Min(1)] public float verticalDominance = 1.3f;
    [Min(0.1f)] public float maximumSwipeSeconds = 0.75f;
    [Tooltip("编辑器开启触屏按钮后，可用鼠标在左半屏拖动测试。真机始终读取多点触摸。")]
    public bool simulateMouseInEditor = true;

    struct Gesture
    {
        public Vector2 start;
        public float beganAt;
    }

    readonly Dictionary<int, Gesture> gestures = new Dictionary<int, Gesture>();
    readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    const int MousePointer = -1;

    bool CanReadInput
    {
        get
        {
            var session = LifeJourneySession.Instance;
            bool tutorialInput = session != null && session.UI != null && session.UI.ControlTutorial != null
                && session.UI.ControlTutorial.IsWaitingForLaneInput;
            if (!isActiveAndEnabled || PlayerController.Instance == null || (Time.timeScale <= 0 && !tutorialInput)) return false;
            return session == null || (session.IsPlaying && !session.IsStageExiting
                && (session.UI == null || !session.UI.IsShowingDialog));
        }
    }

    void Update()
    {
        if (!CanReadInput) { ResetGestures(); return; }
        for (int i = 0; i < Input.touchCount; i++)
        {
            var touch = Input.GetTouch(i);
            switch (touch.phase)
            {
                case TouchPhase.Began: BeginGesture(touch.fingerId, touch.position); break;
                case TouchPhase.Moved:
                case TouchPhase.Stationary: MoveGesture(touch.fingerId, touch.position); break;
                case TouchPhase.Ended:
                    MoveGesture(touch.fingerId, touch.position);
                    gestures.Remove(touch.fingerId);
                    break;
                case TouchPhase.Canceled: gestures.Remove(touch.fingerId); break;
            }
        }

#if UNITY_EDITOR
        // Do not reinterpret Unity's touch-simulated mouse as another finger.
        if (simulateMouseInEditor && Input.touchCount == 0)
        {
            if (Input.GetMouseButtonDown(0)) BeginGesture(MousePointer, Input.mousePosition);
            if (Input.GetMouseButton(0)) MoveGesture(MousePointer, Input.mousePosition);
            if (Input.GetMouseButtonUp(0))
            {
                MoveGesture(MousePointer, Input.mousePosition);
                gestures.Remove(MousePointer);
            }
        }
#endif
    }

    void BeginGesture(int pointerId, Vector2 position)
    {
        gestures.Remove(pointerId);
        if (!CanReadInput || position.x < 0 || position.x >= Screen.width * leftScreenFraction
            || position.y < 0 || position.y > Screen.height || IsOverUI(position)) return;
        gestures[pointerId] = new Gesture { start = position, beganAt = Time.unscaledTime };
    }

    void MoveGesture(int pointerId, Vector2 position)
    {
        if (!gestures.TryGetValue(pointerId, out var gesture)) return;
        if (!CanReadInput || Time.unscaledTime - gesture.beganAt > maximumSwipeSeconds)
        {
            gestures.Remove(pointerId);
            return;
        }
        var delta = position - gesture.start;
        if (Mathf.Abs(delta.y) < Mathf.Max(minimumSwipePixels, Screen.height * swipeHeightFraction)
            || Mathf.Abs(delta.y) < Mathf.Abs(delta.x) * verticalDominance) return;
        // Consume this finger once, even when held down or moved back in the other direction.
        gestures.Remove(pointerId);
        PlayerController.Instance.SetLane(delta.y > 0 ? 1 : 0);
    }

    bool IsOverUI(Vector2 position)
    {
        var events = EventSystem.current;
        if (events == null) return false;
        uiHits.Clear();
        events.RaycastAll(new PointerEventData(events) { position = position }, uiHits);
        // Physics raycasters may report world obstacles; only UI graphics suppress gestures.
        foreach (var hit in uiHits)
            if (hit.module is UnityEngine.UI.GraphicRaycaster) return true;
        return false;
    }

    void ResetGestures() => gestures.Clear();
    void OnDisable() => ResetGestures();
    void OnApplicationFocus(bool focused) { if (!focused) ResetGestures(); }
    void OnApplicationPause(bool paused) { if (paused) ResetGestures(); }
}
