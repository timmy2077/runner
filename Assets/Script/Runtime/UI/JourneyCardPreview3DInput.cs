using UnityEngine;
using UnityEngine.EventSystems;

// Input is confined to the authored RawImage; the book underneath remains blocked.
[DisallowMultipleComponent]
public sealed class JourneyCardPreview3DInput : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    public JourneyCardPreview3DView viewer;
    [Range(.01f, .5f)] public float wheelZoom = .12f;
    RectTransform Area => transform as RectTransform;
    bool twoFingerGesture;

    void OnDisable() => twoFingerGesture = false;

    public void OnBeginDrag(PointerEventData eventData) { }
    public void OnEndDrag(PointerEventData eventData) { }

    public void OnDrag(PointerEventData eventData)
    {
        if (viewer == null || !viewer.IsOpen || viewer.Rig == null || Input.touchCount > 1) return;
        var rect = Area;
        Vector2 now, before;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out now)
            || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position-eventData.delta, eventData.pressEventCamera, out before)) return;
        Vector2 delta = now - before;
        if (eventData.button == PointerEventData.InputButton.Left)
            viewer.Rig.Rotate(delta * (600 / Mathf.Max(1, rect.rect.height)));
        else viewer.Rig.Pan(new Vector2(delta.x / Mathf.Max(1, rect.rect.width), delta.y / Mathf.Max(1, rect.rect.height)));
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (viewer != null && viewer.IsOpen && viewer.Rig != null)
            viewer.Rig.Zoom(Mathf.Exp(eventData.scrollDelta.y * wheelZoom));
    }

    void Update()
    {
        if (viewer == null || !viewer.IsOpen || viewer.Rig == null || Input.touchCount != 2)
        { twoFingerGesture = false; return; }
        Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
        var canvas = GetComponentInParent<Canvas>();
        var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        if (!twoFingerGesture)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(Area, a.position, camera)
                || !RectTransformUtility.RectangleContainsScreenPoint(Area, b.position, camera)) return;
            twoFingerGesture = true;
            return;
        }
        Vector2 previousA = a.position-a.deltaPosition, previousB = b.position-b.deltaPosition;
        float beforeDistance = Vector2.Distance(previousA, previousB);
        if (beforeDistance > 1) viewer.Rig.Zoom(Vector2.Distance(a.position,b.position) / beforeDistance);
        Vector2 now, before;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, (a.position+b.position)*.5f, camera, out now);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, (previousA+previousB)*.5f, camera, out before);
        viewer.Rig.Pan(new Vector2((now.x-before.x) / Mathf.Max(1,Area.rect.width), (now.y-before.y) / Mathf.Max(1,Area.rect.height)));
    }
}
