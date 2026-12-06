using UnityEngine;

// A fixed lane warning followed by one shadow obstacle or one genuinely moving water projectile.
public class JourneyDemonAttack : MonoBehaviour
{
    public bool IsDangerous => (hitbox != null && hitbox.enabled) || (projectile != null && projectile.IsDangerous);
    public int LaneIndex => strike.lane;
    public bool IsProjectileAttack => strike.projectile;
    public float WarningSeconds => warningSeconds;
    LifeJourneySession journey;
    JourneyDemonDefinition definition;
    JourneyDemonStrike strike;
    BoxCollider2D hitbox;
    SpriteRenderer visual, marker;
    Transform body;
    Transform markerRoot, sign;
    JourneyProjectile projectile;
    float elapsed, ground, warningSeconds, activeSeconds;
    bool fired;
    static Sprite square;

    public void Initialize(LifeJourneySession session, JourneyDemonDefinition settings, JourneyDemonStrike plan, float warningOverride = -1, float activeOverride = -1)
    {
        journey = session;
        definition = settings;
        strike = plan;
        warningSeconds = warningOverride >= 1 ? warningOverride : settings.warningSeconds;
        activeSeconds = activeOverride > 0 ? activeOverride : settings.activeSeconds;
        ground = session.Course.GroundTop;
        transform.position = new Vector3(plan.x, ground, 0);
        float laneY = LaneY;
        markerRoot = new GameObject("Warning footprint - lane " + plan.lane).transform;
        markerRoot.SetParent(transform, false);
        markerRoot.localPosition = new Vector3(0, laneY + 0.08f, 0);
        marker = markerRoot.gameObject.AddComponent<SpriteRenderer>();
        marker.sprite = WarningSprite();
        marker.sortingLayerID = SortingLayer.NameToID("item");
        marker.sortingOrder = 14;
        Size(markerRoot.transform, marker.sprite, new Vector2(Mathf.Max(1.4f, plan.width + 0.6f), 0.16f));
        sign = new GameObject("Warning exclamation").transform;
        sign.SetParent(transform, false);
        sign.localPosition = new Vector3(0, laneY + 0.28f, 0);
        var label = sign.gameObject.AddComponent<TextMesh>();
        label.text = "!";
        label.anchor = TextAnchor.LowerCenter;
        label.fontSize = 40;
        label.characterSize = 0.12f;
        label.color = new Color(1, 0.94f, 0.6f);
        label.GetComponent<MeshRenderer>().sortingLayerID = SortingLayer.NameToID("item");
        label.GetComponent<MeshRenderer>().sortingOrder = 15;
        if (!plan.projectile)
        {
            body = new GameObject("Shadow body").transform;
            body.SetParent(transform, false);
            body.localPosition = new Vector3(0, plan.height * 0.5f, 0);
            hitbox = body.gameObject.AddComponent<BoxCollider2D>();
            hitbox.size = new Vector2(plan.width, plan.height);
            hitbox.isTrigger = true;
            hitbox.enabled = false;
            body.gameObject.AddComponent<JourneyDemonHitbox>().Initialize(this);
            var art = new GameObject("Shadow visual");
            art.transform.SetParent(body, false);
            art.transform.localPosition = new Vector3(0, laneY, 0);
            visual = art.AddComponent<SpriteRenderer>();
            visual.sprite = session.Boss != null && session.Boss.Actor != null && session.Boss.Actor.CurrentForm != null
                ? session.Boss.Actor.CurrentForm.sprite : settings.sprite;
            if (visual.sprite == null) visual.sprite = Resources.Load<Sprite>("JourneyArt/BossGhost");
            visual.sortingLayerID = SortingLayer.NameToID("item");
        visual.sortingOrder = 11;
            Size(art.transform, visual.sprite, hitbox.size);
        }
        Apply();
    }

    float LaneY => PlayerController.Instance != null ? PlayerController.Instance.GetLaneVisualOffset(strike.lane) : strike.lane * 1.25f;

    void LateUpdate()
    {
        if (markerRoot != null) markerRoot.localPosition = new Vector3(0, LaneY + 0.08f, 0);
        if (sign != null) sign.localPosition = new Vector3(0, LaneY + 0.28f, 0);
        if (visual != null) visual.transform.localPosition = new Vector3(0, LaneY, 0);
    }

    void Update()
    {
        if (journey == null || !journey.IsPlaying) return;
        elapsed += Time.deltaTime;
        if (elapsed >= warningSeconds + activeSeconds)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }
        Apply();
    }

    void Apply()
    {
        bool active = elapsed >= warningSeconds;
        if (hitbox != null) hitbox.enabled = active;
        if (visual != null)
            visual.color = new Color(definition.tint.r, definition.tint.g, definition.tint.b, active ? 0.92f : 0.15f);
        marker.color = new Color(1, 0.52f, 0.22f, active ? 0.85f : 0.35f + 0.45f * Mathf.PingPong(elapsed * 2, 1));
        if (active && !strike.projectile && !fired)
        {
            fired = true;
            JourneyAudio.Play("Shadow_Stretch");
        }
        if (active && strike.projectile && !fired)
        {
            fired = true;
            var shot = new GameObject("Boss water projectile - lane " + strike.lane);
            shot.transform.SetParent(transform, false);
            var player = PlayerController.Instance;
            float spawnX = journey.Boss != null ? journey.Boss.transform.position.x : strike.x + 4;
            if (player != null) spawnX = Mathf.Max(spawnX, player.transform.position.x + 3.5f);
            shot.transform.position = new Vector3(spawnX, ground + 0.65f, 0);
            projectile = shot.AddComponent<JourneyProjectile>();
            var sprite = definition.projectileSprite != null ? definition.projectileSprite : Resources.Load<Sprite>("JourneyArt/BossWater");
            projectile.Initialize(journey, this, sprite, strike.lane, strike.projectileSpeed, strike.height);
        }
        if (journey != null && journey.UI != null)
        {
            string lane = strike.lane == 0 ? "近道" : "远道";
            journey.UI.SetHazardHint(active ? lane + (strike.projectile ? "有水弹 · 跳跃或换道" : "有阴影 · 换到另一跑道")
                : lane + (strike.projectile ? "即将喷射水弹！留意叹号" : "即将出现阴影！留意叹号"), 0.3f);
        }
    }

    public void Touch(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (IsDangerous && journey != null && journey.IsPlaying && player != null && player.LaneIndex == strike.lane)
            player.HitHazard();
    }
    void OnDisable()
    {
        if (hitbox != null) hitbox.enabled = false;
        if (projectile != null) projectile.gameObject.SetActive(false);
    }
    static Sprite WarningSprite()
    {
        if (square == null)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            square = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        }
        return square;
    }
    static void Size(Transform target, Sprite sprite, Vector2 dimensions)
    {
        if (sprite != null)
            target.localScale = new Vector3(dimensions.x / Mathf.Max(0.01f, sprite.bounds.size.x), dimensions.y / Mathf.Max(0.01f, sprite.bounds.size.y), 1);
    }
}
