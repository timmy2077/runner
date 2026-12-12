using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
public sealed class JourneyBossCardSafeLayout : MonoBehaviour
{
    [SerializeField] RectTransform[] routeGraphics = new RectTransform[0];
    [SerializeField] RectTransform[] bossCardGraphics = new RectTransform[0];
    [SerializeField] RectTransform edgeSafeArea;
    [SerializeField, Min(0f)] float spacing = 6f;

    readonly Vector3[] corners = new Vector3[4];
    RectTransform positioner;
    RectTransform layout;
    Rect[] routeBounds;
    float appliedDrop;

    void Awake()
    {
        positioner = (RectTransform)transform;
        layout = (RectTransform)positioner.parent;
        routeBounds = new Rect[routeGraphics.Length];
    }

    void LateUpdate()
    {
        if (bossCardGraphics.Length == 0 || !bossCardGraphics[0].gameObject.activeInHierarchy)
            return;

        for (int i = 0; i < routeGraphics.Length; i++)
            routeBounds[i] = GetBounds(routeGraphics[i]);

        float drop = 0f;
        float safeTop = edgeSafeArea != null ? GetBounds(edgeSafeArea).yMax : float.PositiveInfinity;
        foreach (var graphic in bossCardGraphics)
        {
            var card = GetBounds(graphic);
            drop = Mathf.Max(drop, card.yMax + appliedDrop - safeTop);
            foreach (var route in routeBounds)
            {
                if (card.xMin >= route.xMax + spacing || card.xMax <= route.xMin - spacing)
                    continue;
                // Measure from the authored position, even when the card is already lowered.
                drop = Mathf.Max(drop, card.yMax + appliedDrop - route.yMin + spacing);
            }
        }

        if (!Mathf.Approximately(appliedDrop, drop))
            positioner.anchoredPosition += Vector2.down * (drop - appliedDrop);
        appliedDrop = drop;
    }

    void OnDisable()
    {
        if (appliedDrop == 0f)
            return;
        positioner.anchoredPosition += Vector2.up * appliedDrop;
        appliedDrop = 0f;
    }

    Rect GetBounds(RectTransform graphic)
    {
        graphic.GetWorldCorners(corners);
        Vector2 min = layout.InverseTransformPoint(corners[0]);
        Vector2 max = min;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 corner = layout.InverseTransformPoint(corners[i]);
            min = Vector2.Min(min, corner);
            max = Vector2.Max(max, corner);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
