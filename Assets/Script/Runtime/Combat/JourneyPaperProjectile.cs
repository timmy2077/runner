using UnityEngine;

// Authored paper prefab. Physics uses the shared ground plane; artwork alone has lane depth.
[DisallowMultipleComponent]
public sealed class JourneyPaperProjectile : MonoBehaviour
{
    [SerializeField] Rigidbody2D body;
    [SerializeField] BoxCollider2D hitbox;
    [SerializeField] SpriteRenderer artwork;
    [Min(0), SerializeField] float flutterHeight = .08f;
    [Min(0), SerializeField] float flutterSpeed = 12;
    [Min(0), SerializeField] float rotationDegrees = 25;
    readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    JourneyDemonAttack owner;
    LifeJourneySession journey;
    Vector2 start;
    float speed, targetHeight, settleDistance, age, seed;
    float laneArtworkOffsetY;
    Vector3 artOrigin;
    Quaternion artRotation;
    public int LaneIndex { get; private set; }
    public bool IsDangerous => isActiveAndEnabled && hitbox != null && hitbox.enabled;

    public void Initialize(LifeJourneySession session, JourneyDemonAttack attack, int lane,
        Vector2 mouth, BossPaperSpraySettings settings, int index)
    {
        journey = session;
        owner = attack;
        LaneIndex = Mathf.Clamp(lane, 0, 1);
        speed = Mathf.Max(1, settings.speed);
        laneArtworkOffsetY = LaneIndex == 0 ? settings.nearLaneArtworkOffsetY : 0;
        settleDistance = Mathf.Max(.1f, settings.settleDistance);
        seed = index * 2.399963f;
        targetHeight = session.Course.GroundTop + settings.laneHeight + Mathf.Sin(seed) * .1f;
        float laneOffset = PlayerController.Instance != null
            ? PlayerController.Instance.GetLaneVisualOffset(LaneIndex) : LaneIndex * 1.25f;
        start = new Vector2(mouth.x, mouth.y - laneOffset - laneArtworkOffsetY);
        transform.position = start;
        if (body == null || hitbox == null || artwork == null)
        {
            Debug.LogError("试卷弹预制体缺少 Rigidbody2D、BoxCollider2D 或 Artwork 引用。", this);
            Dispose(); return;
        }
        body.position = start;
        hitbox.enabled = true;
        artOrigin = artwork.transform.localPosition;
        artRotation = artwork.transform.localRotation;
        RefreshArtwork();
    }

    void FixedUpdate()
    {
        if (journey == null || !journey.IsPlaying || body == null) return;
        if (owner == null || !owner.isActiveAndEnabled) { Dispose(); return; }
        age += Time.fixedDeltaTime;
        float distance = speed * age;
        Vector2 next = new Vector2(start.x - distance,
            Mathf.Lerp(start.y, targetHeight, Mathf.SmoothStep(0, 1, distance / settleDistance)));
        var player = PlayerController.Instance;
        if (player != null && player.LaneIndex == LaneIndex)
        {
            Vector2 delta = next - body.position;
            Vector2 size = Vector2.Scale(hitbox.size, transform.lossyScale);
            int count = Physics2D.BoxCastNonAlloc(body.position + hitbox.offset, size, 0,
                delta.normalized, hits, delta.magnitude, 1 << player.gameObject.layer);
            for (int i = 0; i < count; i++)
                if (hits[i].collider != null && hits[i].collider.GetComponentInParent<PlayerController>() == player)
                { Touch(hits[i].collider); return; }
        }
        body.MovePosition(next);
        var camera = Camera.main;
        bool outside = camera != null
            && artwork.bounds.max.x < camera.transform.position.x - camera.orthographicSize * camera.aspect - .3f;
        if (outside || age >= 15) Dispose();
    }

    void LateUpdate() { if (journey != null) RefreshArtwork(); }
    void RefreshArtwork()
    {
        if (artwork == null) return;
        float laneOffset = PlayerController.Instance != null
            ? PlayerController.Instance.GetLaneVisualOffset(LaneIndex) : LaneIndex * 1.25f;
        artwork.transform.localPosition = artOrigin + Vector3.up * (laneOffset + laneArtworkOffsetY + Mathf.Sin(age * flutterSpeed + seed) * flutterHeight);
        artwork.transform.localRotation = artRotation * Quaternion.Euler(0, 0, Mathf.Sin(age * flutterSpeed * .6f + seed) * rotationDegrees);
        artwork.sortingOrder = JourneyDemonAttack.LaneSortingOrder(LaneIndex, 13, -1);
    }
    void OnTriggerEnter2D(Collider2D other) => Touch(other);
    void OnTriggerStay2D(Collider2D other) => Touch(other);
    void Touch(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (!IsDangerous || owner == null || player == null || player.LaneIndex != LaneIndex
            || journey == null || !journey.IsPlaying) return;
        owner.TouchProjectile(other, LaneIndex);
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
