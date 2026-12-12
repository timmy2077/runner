using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Follow the rendered character after lane projection and animation have updated.
// The icon's art, color, size and local offset remain authored in GameHUD.prefab.
[DefaultExecutionOrder(600), DisallowMultipleComponent]
public sealed class JourneyPlayerShieldView : MonoBehaviour
{
    public RectTransform followAnchor;
    public Image icon;
    [Tooltip("相对角色可见轮廓顶部的世界坐标偏移。Y减小则下移；细调请改 ShieldIcon 的 RectTransform / Pos Y。")]
    public Vector2 headOffset = new Vector2(0, .08f);

    [Tooltip("使用图片导入时已有的轮廓排除透明留白；不生成或更改角色碰撞体。")]
    public bool useSpriteOutline = true;
    readonly Dictionary<Sprite, Bounds> visibleSpriteBounds = new Dictionary<Sprite, Bounds>();
    readonly List<Vector2> outlinePoints = new List<Vector2>();
    readonly List<SpriteRenderer> artwork = new List<SpriteRenderer>();
    PlayerController trackedPlayer;
    Transform trackedRoot;
    JourneyRouteDefinition trackedRoute;
    JourneyStrollerRide trackedRide;
    Canvas canvas;
    Camera worldCamera;

    void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        SetVisible(false);
    }

    void OnDisable() => SetVisible(false);

    void LateUpdate()
    {
        var session = LifeJourneySession.Instance;
        var player = PlayerController.Instance;
        var routes = session != null && session.Events != null ? session.Events.Routes : null;
        if (routes == null || routes.ProtectionCharges <= 0 || !session.IsStageScene
            || player == null || !player.isActiveAndEnabled || player.CurrentHealth <= 0
            || followAnchor == null || icon == null || canvas == null)
        {
            SetVisible(false);
            return;
        }

        var root = player.LaneVisualRoot;
        if (trackedPlayer != player || trackedRoot != root || trackedRoute != routes.CurrentRoute
            || trackedRide != player.MountedStroller)
        {
            trackedPlayer = player;
            trackedRoot = root;
            trackedRoute = routes.CurrentRoute;
            trackedRide = player.MountedStroller;
            artwork.Clear();
            root.GetComponentsInChildren(false, artwork);
        }

        bool found = false;
        Bounds bounds = default;
        foreach (var renderer in artwork)
        {
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy
                || renderer.sprite == null || renderer.color.a <= 0) continue;
            Bounds visible = useSpriteOutline ? VisibleBounds(renderer) : renderer.bounds;
            if (!found) { bounds = visible; found = true; }
            else bounds.Encapsulate(visible);
        }
        if (worldCamera == null) worldCamera = Camera.main;
        var parent = followAnchor.parent as RectTransform;
        if (!found || worldCamera == null || parent == null)
        {
            SetVisible(false);
            return;
        }

        Vector3 head = new Vector3(bounds.center.x + headOffset.x, bounds.max.y + headOffset.y, bounds.center.z);
        Vector3 screen = worldCamera.WorldToScreenPoint(head);
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (screen.z <= 0 || !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCamera, out var local))
        {
            SetVisible(false);
            return;
        }
        followAnchor.localPosition = new Vector3(local.x, local.y, 0);
        SetVisible(true);
    }

    Bounds VisibleBounds(SpriteRenderer renderer)
    {
        var sprite = renderer.sprite;
        if (!visibleSpriteBounds.TryGetValue(sprite, out var localBounds))
        {
            // Unity's generated sprite outline follows opaque content even when
            // the rendered mesh uses the complete rectangular animation canvas.
            bool found = false;
            localBounds = sprite.bounds;
            for (int shape = 0; shape < sprite.GetPhysicsShapeCount(); shape++)
            {
                outlinePoints.Clear();
                sprite.GetPhysicsShape(shape, outlinePoints);
                foreach (var point in outlinePoints)
                {
                    var vertex = new Vector3(point.x, point.y, 0);
                    if (!found) { localBounds = new Bounds(vertex, Vector3.zero); found = true; }
                    else localBounds.Encapsulate(vertex);
                }
            }
            if (!found)
            {
                foreach (var point in sprite.vertices)
                {
                    var vertex = new Vector3(point.x, point.y, 0);
                    if (!found) { localBounds = new Bounds(vertex, Vector3.zero); found = true; }
                    else localBounds.Encapsulate(vertex);
                }
            }
            visibleSpriteBounds.Add(sprite, localBounds);
        }
        Bounds worldBounds = default;
        for (int corner = 0; corner < 4; corner++)
        {
            float x = (corner & 1) == 0 ? localBounds.min.x : localBounds.max.x;
            float y = (corner & 2) == 0 ? localBounds.min.y : localBounds.max.y;
            var point = renderer.transform.TransformPoint(new Vector3(renderer.flipX ? -x : x,
                renderer.flipY ? -y : y, 0));
            if (corner == 0) worldBounds = new Bounds(point, Vector3.zero);
            else worldBounds.Encapsulate(point);
        }
        return worldBounds;
    }

    void SetVisible(bool value)
    {
        if (icon != null && icon.enabled != value) icon.enabled = value;
    }
}
