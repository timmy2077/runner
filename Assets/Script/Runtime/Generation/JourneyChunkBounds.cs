using System.Collections.Generic;
using UnityEngine;

// Measure authored art before initialization creates proxies or changes colliders.
public struct JourneyChunkSpan
{
    public float left, right;
    public string basis;
    public float Width => right - left;
    public JourneyChunkSpan(float left, float right, string basis)
    { this.left = left; this.right = right; this.basis = basis; }
}

public static class JourneyChunkBounds
{
    public static JourneyChunkSpan Measure(GameObject prefab, float fallbackLeft, float fallbackWidth)
    {
        if (prefab == null) return new JourneyChunkSpan(fallbackLeft, fallbackLeft + fallbackWidth, "备用长度");
        var backgrounds = FindBackgrounds(prefab);
        if (backgrounds.Count > 0)
        {
            var landscape = SpriteBounds(backgrounds[0], prefab.transform);
            foreach (var renderer in backgrounds) landscape.Encapsulate(SpriteBounds(renderer, prefab.transform));
            return Span(landscape, "背景边缘");
        }

        Bounds ground = default;
        bool hasGround = false;
        foreach (var box in prefab.GetComponentsInChildren<Collider2D>(true))
        {
            if (!box.enabled || !Active(box.transform, prefab.transform) || box.isTrigger || box.gameObject.layer != 9
                || box.GetComponentInParent<JourneyLaneHazard>(true) != null) continue;
            if (!TryGroundBounds(box, prefab.transform, out var bounds)) continue;
            if (hasGround) ground.Encapsulate(bounds); else ground = bounds;
            hasGround = true;
        }
        if (hasGround && ground.size.x > 0.01f) return Span(ground, "地面边缘");
        Bounds art = default;
        bool hasArt = false;
        foreach (var renderer in prefab.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!Visible(renderer, prefab.transform) || renderer.GetComponentInParent<JourneyLaneHazard>(true) != null) continue;
            var bounds = SpriteBounds(renderer, prefab.transform);
            if (hasArt) art.Encapsulate(bounds); else art = bounds;
            hasArt = true;
        }
        return hasArt && art.size.x > 0.01f ? Span(art, "图片边缘")
            : new JourneyChunkSpan(fallbackLeft, fallbackLeft + Mathf.Max(1, fallbackWidth), "备用长度");
    }

    // Shared by horizontal joining and camera fitting, including newly replaced landscape art.
    public static List<SpriteRenderer> FindBackgrounds(GameObject prefab)
    {
        var candidates = new List<SpriteRenderer>();
        var result = new List<SpriteRenderer>();
        if (prefab == null) return result;
        float largestArea = 0;
        Bounds largest = default;
        foreach (var renderer in prefab.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!Visible(renderer, prefab.transform)) continue;
            var bounds = SpriteBounds(renderer, prefab.transform);
            if (renderer.GetComponentInParent<JourneyLaneHazard>(true) != null || renderer.GetComponent<Collider2D>() != null
                || renderer.CompareTag("Obstacle") || renderer.CompareTag("Hole")) continue;
            candidates.Add(renderer);
            float area = bounds.size.x * bounds.size.y;
            if (area > largestArea) { largestArea = area; largest = bounds; }
        }
        if (largestArea > 0 && largest.size.x >= 2 && largest.size.y >= 1)
        {
            // Ignore small props, labels and other foreground sprites. Include all landscape tiles
            // of comparable size, even with mirrored X scale or off-center prefab roots.
            foreach (var renderer in candidates)
            {
                var bounds = SpriteBounds(renderer, prefab.transform);
                if (bounds.size.y >= largest.size.y * 0.6f && bounds.size.x >= largest.size.x * 0.25f)
                    result.Add(renderer);
            }
        }
        return result;
    }

    static JourneyChunkSpan Span(Bounds bounds, string basis) => new JourneyChunkSpan(bounds.min.x, bounds.max.x, basis);
    static bool Visible(SpriteRenderer renderer, Transform root) => renderer.enabled && renderer.sprite != null
        && renderer.color.a > 0 && Active(renderer.transform, root);
    static bool Active(Transform item, Transform root)
    {
        while (item != null) { if (!item.gameObject.activeSelf) return false; if (item == root) return true; item = item.parent; }
        return false;
    }
    static Bounds SpriteBounds(SpriteRenderer renderer, Transform root)
    {
        var bounds = renderer.sprite.bounds;
        if (renderer.drawMode != SpriteDrawMode.Simple)
            bounds = new Bounds(Vector3.zero, new Vector3(renderer.size.x, renderer.size.y, 0));
        if (renderer.flipX) bounds.center = new Vector3(-bounds.center.x, bounds.center.y, bounds.center.z);
        if (renderer.flipY) bounds.center = new Vector3(bounds.center.x, -bounds.center.y, bounds.center.z);
        return TransformBounds(bounds, renderer.transform, root);
    }
    static Bounds TransformBounds(Bounds local, Transform item, Transform root)
    {
        // Keep authored root scale/rotation; only its world translation is replaced on spawn.
        var min = local.min; var max = local.max;
        var bounds = new Bounds(item.TransformPoint(min) - root.position, Vector3.zero);
        for (int i = 0; i < 8; i++)
            bounds.Encapsulate(item.TransformPoint(new Vector3((i & 1) == 0 ? min.x : max.x,
                (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z)) - root.position);
        return bounds;
    }
    static bool TryGroundBounds(Collider2D collider, Transform root, out Bounds bounds)
    {
        Bounds local;
        if (collider is BoxCollider2D box) local = new Bounds(box.offset, box.size);
        else if (collider is CapsuleCollider2D capsule) local = new Bounds(capsule.offset, capsule.size);
        else if (collider is CircleCollider2D circle) local = new Bounds(circle.offset, Vector2.one * circle.radius * 2);
        else if (collider is PolygonCollider2D polygon && polygon.points.Length > 0)
        {
            local = new Bounds(polygon.points[0] + polygon.offset, Vector3.zero);
            foreach (var point in polygon.points) local.Encapsulate(point + polygon.offset);
        }
        else { bounds = default; return false; }
        bounds = TransformBounds(local, collider.transform, root);
        return true;
    }
}
