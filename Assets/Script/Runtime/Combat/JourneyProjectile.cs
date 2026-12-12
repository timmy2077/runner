using UnityEngine;

// Boss-owned water, never a player weapon. Physical height stays on the shared ground plane;
// only the art is offset into the lane. Lane filtering happens before any collision can hurt the player.
public class JourneyProjectile : MonoBehaviour
{
    public int LaneIndex { get; private set; }
    public bool IsDangerous => isActiveAndEnabled && hitbox != null && hitbox.enabled;
    JourneyDemonAttack owner;
    LifeJourneySession journey;
    BoxCollider2D hitbox;
    Rigidbody2D body;
    Transform artwork;
    SpriteRenderer visual;
    float speed, lifetime;

    public void Initialize(LifeJourneySession session, JourneyDemonAttack attack, Sprite sprite, int lane, float travelSpeed, float height)
    {
        journey = session;
        owner = attack;
        LaneIndex = lane;
        JourneyAudio.Play("Water_Shot");
        speed = Mathf.Max(1, travelSpeed);
        body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        hitbox = gameObject.AddComponent<BoxCollider2D>();
        hitbox.isTrigger = true;
        hitbox.size = new Vector2(0.9f, Mathf.Max(0.2f, height));
        var art = new GameObject("Water art");
        art.transform.SetParent(transform, false);
        artwork = art.transform;
        visual = art.AddComponent<SpriteRenderer>();
        visual.sprite = sprite;
        visual.sortingLayerID = SortingLayer.NameToID("item");
        visual.color = Color.white;
        if (sprite != null)
            art.transform.localScale = new Vector3(1.25f / Mathf.Max(0.01f, sprite.bounds.size.x), Mathf.Max(0.55f, height) / Mathf.Max(0.01f, sprite.bounds.size.y), 1);
        RefreshLane();
    }
    void LateUpdate() { RefreshLane(); }
    void RefreshLane()
    {
        if (artwork != null)
            artwork.localPosition = new Vector3(0, PlayerController.Instance != null ? PlayerController.Instance.GetLaneVisualOffset(LaneIndex) : LaneIndex * 1.25f, 0);
        if (visual != null) visual.sortingOrder = JourneyDemonAttack.LaneSortingOrder(LaneIndex, 13, -1);
    }
    void FixedUpdate()
    {
        if (journey == null || !journey.IsPlaying || body == null) return;
        lifetime += Time.fixedDeltaTime;
        body.MovePosition(body.position + Vector2.left * speed * Time.fixedDeltaTime);
        var camera = Camera.main;
        // Do not expire on the Boss's attack timer or player-relative distance.
        // The tail (right edge) must clear the left viewport before disposal.
        bool outside = camera != null && visual != null
            && visual.bounds.max.x < camera.transform.position.x - camera.orthographicSize * camera.aspect - .3f;
        if (owner == null || outside || (camera == null && lifetime > 30)) Dispose();
    }
    void OnTriggerEnter2D(Collider2D other) { Touch(other); }
    void OnTriggerStay2D(Collider2D other) { Touch(other); }
    void Touch(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (owner == null || player == null || player.LaneIndex != LaneIndex || journey == null || !journey.IsPlaying) return;
        if (!isActiveAndEnabled) return;
        JourneyAudio.Play("Water_HitPlayer");
        owner.Touch(other);
        Dispose();
    }
    void Dispose()
    {
        if (hitbox != null) hitbox.enabled = false;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
    void OnDisable() { if (hitbox != null) hitbox.enabled = false; }
}
