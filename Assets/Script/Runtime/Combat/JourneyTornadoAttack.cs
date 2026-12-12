using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Movement and damage use the shared ground plane. Artwork alone follows the visual lane.
[DefaultExecutionOrder(300)]
public sealed class JourneyTornadoAttack : MonoBehaviour
{
    LifeJourneySession journey;
    JourneyBossController boss;
    SpriteRenderer visual;
    EnemySkillTelegraphView telegraph;
    AnimationClip visualAnimation;
    PlayableGraph animationGraph;
    AnimationClipPlayable animationPlayable;
    Sprite layoutSprite;
    Bounds artworkBounds;
    int lane, initialLane, passes, passIndex;
    float warning, hidden, elapsed, hiddenRemaining, speed, width, height;
    float artworkScale = 1, groundOffsetY;
    bool fromLeft, changesLane, jumpable, shieldMode, hasHit;
    public bool IsComplete { get; private set; }
    public Bounds VisibleBounds => visual != null ? visual.bounds : new Bounds(transform.position, Vector3.zero);

    public void Initialize(LifeJourneySession session, JourneyBossController owner, int targetLane,
        Sprite sprite, int movementPasses, float warningSeconds, float travelSeconds,
        float hiddenSeconds, float bodyWidth, float bodyHeight, bool startFromLeft,
        float movementSpeed = 0, bool changeLaneOnReturn = false, bool canJumpOver = true,
        AnimationClip animation = null, float visualScale = 1, float groundOffset = 0)
    {
        journey = session;
        boss = owner;
        initialLane = lane = Mathf.Clamp(targetLane, 0, 1);
        passes = Mathf.Max(1, movementPasses);
        warning = Mathf.Max(.01f, warningSeconds);
        hidden = Mathf.Max(0, hiddenSeconds);
        width = Mathf.Max(.1f, bodyWidth);
        height = Mathf.Max(.1f, bodyHeight);
        fromLeft = startFromLeft;
        changesLane = changeLaneOnReturn;
        jumpable = canJumpOver;
        visualAnimation = animation;
        artworkScale = Mathf.Max(.1f, visualScale);
        groundOffsetY = groundOffset;
        speed = movementSpeed > 0 ? movementSpeed : (HalfWidth * 2 + width + .8f) / Mathf.Max(.05f, travelSeconds);
        CreateVisual(sprite);
        visual.enabled = false;
        var prefab = owner.Definition.skillTelegraphPrefab;
        if (prefab != null) telegraph = Instantiate(prefab, transform, false);
        PlaceAtEdge();
        RefreshWarning();
    }

    public void InitializeShield(LifeJourneySession session, JourneyBossController owner, Sprite sprite,
        AnimationClip animation, float seconds, float bodyHeight)
    {
        journey = session;
        boss = owner;
        shieldMode = true;
        height = Mathf.Max(.1f, bodyHeight);
        warning = Mathf.Max(.1f, seconds);
        visualAnimation = animation;
        CreateVisual(sprite);
        RefreshShield();
    }

    void CreateVisual(Sprite sprite)
    {
        var art = new GameObject("Artwork");
        art.transform.SetParent(transform, false);
        visual = art.AddComponent<SpriteRenderer>();
        visual.sprite = sprite;
        visual.sortingLayerID = SortingLayer.NameToID("item");
        visual.sortingOrder = 12;
        if (sprite != null)
        {
            float scale = height * artworkScale / Mathf.Max(.01f, sprite.bounds.size.y);
            art.transform.localScale = Vector3.one * scale;
        }
        if (visualAnimation != null)
        {
            var animator = art.AddComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animationGraph = PlayableGraph.Create("TornadoAnimation");
            animationGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            animationPlayable = AnimationClipPlayable.Create(animationGraph, visualAnimation);
            animationPlayable.SetSpeed(0);
            animationPlayable.SetApplyFootIK(false);
            var output = AnimationPlayableOutput.Create(animationGraph, "Artwork", animator);
            output.SetSourcePlayable(animationPlayable);
            animationGraph.Play();
        }
    }

    float HalfWidth => Camera.main != null ? Camera.main.orthographicSize * Camera.main.aspect : 8;
    float CameraX => Camera.main != null ? Camera.main.transform.position.x : 0;
    float Edge(bool left) => CameraX + (left ? -1 : 1) * (HalfWidth + width * .5f + .4f);
    float Ground => journey.Course.GroundTop;

    void PlaceAtEdge()
    {
        transform.position = new Vector3(Edge(fromLeft), Ground, 0);
        hasHit = false;
    }

    void Update() => Advance(Time.deltaTime);

    public void Advance(float seconds)
    {
        if (IsComplete || journey == null || !journey.IsPlaying || seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
        if (boss == null || !boss.IsAlive) { Complete(); return; }
        float previousTime = elapsed;
        elapsed += seconds;
        if (shieldMode)
        {
            if (elapsed >= warning) Complete();
            return;
        }
        RefreshWarning();
        if (elapsed < warning) return;
        float remaining = elapsed - Mathf.Max(previousTime, warning);
        while (remaining > 0 && !IsComplete)
        {
            if (hiddenRemaining > 0)
            {
                float waited = Mathf.Min(remaining, hiddenRemaining);
                hiddenRemaining -= waited;
                remaining -= waited;
                if (hiddenRemaining > 0) break;
                PlaceAtEdge();
            }
            visual.enabled = true;
            float previousX = transform.position.x;
            float target = Edge(!fromLeft);
            float duration = Mathf.Abs(target - previousX) / speed;
            float step = Mathf.Min(remaining, duration);
            float x = Mathf.MoveTowards(previousX, target, speed * step);
            transform.position = new Vector3(x, Ground, 0);
            Sweep(previousX, x);
            if (IsComplete || !journey.IsPlaying) return;
            remaining -= step;
            if (step < duration) break;
            passIndex++;
            if (passIndex >= passes) { Complete(); break; }
            visual.enabled = false;
            fromLeft = !fromLeft;
            lane = changesLane ? (initialLane + passIndex) % 2 : initialLane;
            hiddenRemaining = hidden;
            if (hiddenRemaining <= 0) PlaceAtEdge();
        }
    }

    void LateUpdate()
    {
        if (IsComplete || visual == null || journey == null) return;
        if (animationGraph.IsValid())
        {
            float animationTime = shieldMode ? elapsed : Mathf.Max(0, elapsed - warning);
            animationPlayable.SetTime(Mathf.Repeat(animationTime, Mathf.Max(.01f, visualAnimation.length)));
            animationGraph.Evaluate(0);
        }
        if (shieldMode) { RefreshShield(); return; }
        float laneOffset = PlayerController.Instance != null ? PlayerController.Instance.GetLaneVisualOffset(lane) : 0;
        if (visual.sprite != layoutSprite)
        {
            layoutSprite = visual.sprite;
            artworkBounds = layoutSprite != null ? layoutSprite.bounds : new Bounds();
            if (layoutSprite != null && layoutSprite.vertices.Length > 0)
            {
                var vertices = layoutSprite.vertices;
                artworkBounds = new Bounds(vertices[0], Vector3.zero);
                foreach (var vertex in vertices) artworkBounds.Encapsulate(vertex);
            }
        }
        // Anchor the visible feet, excluding transparent margins in each animation frame.
        float bottom = artworkBounds.min.y * visual.transform.localScale.y;
        visual.transform.localPosition = new Vector3(0, laneOffset + groundOffsetY - bottom, 0);
        visual.sortingOrder = JourneyDemonAttack.LaneSortingOrder(lane, 12, -1);
        RefreshWarning();
    }

    void RefreshWarning()
    {
        if (telegraph == null) return;
        bool showing = elapsed < warning;
        telegraph.gameObject.SetActive(showing);
        if (!showing) return;
        telegraph.ConfigureFootprint(HalfWidth * 2);
        float laneY = PlayerController.Instance != null ? PlayerController.Instance.GetLaneHeight(lane) : Ground;
        Vector2 offset = telegraph.GroundOffset(lane);
        telegraph.transform.position = new Vector3(CameraX + offset.x, laneY + offset.y + groundOffsetY, 0);
        telegraph.RefreshLaneSorting(lane);
        telegraph.SetWarning(elapsed / warning, false);
    }

    void RefreshShield()
    {
        if (boss == null || visual == null) return;
        if (visual.sprite == null) return;
        var bounds = boss.Actor.Presentation.VisibleBounds;
        float halfWidth = visual.sprite.bounds.extents.x * Mathf.Abs(visual.transform.lossyScale.x);
        transform.position = new Vector3(bounds.min.x - halfWidth - .15f,
            bounds.center.y - visual.sprite.bounds.center.y * visual.transform.lossyScale.y, 0);
    }

    void Sweep(float previousX, float x)
    {
        var player = PlayerController.Instance;
        if (hasHit || player == null || player.LaneIndex != lane) return;
        var bounds = player.GetComponent<Collider2D>().bounds;
        bool crossesX = bounds.max.x >= Mathf.Min(previousX, x) - width * .5f
            && bounds.min.x <= Mathf.Max(previousX, x) + width * .5f;
        bool crossesY = !jumpable || (bounds.min.y < Ground + height && bounds.max.y > Ground);
        if (!crossesX || !crossesY) return;
        hasHit = true;
        player.HitHazard();
    }

    void Complete()
    {
        IsComplete = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (animationGraph.IsValid()) animationGraph.Destroy();
    }
}
