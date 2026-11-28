using UnityEngine;

// Pool identity is explicit; names are never used to identify a pooled object.
public class JourneyObstacleView : MonoBehaviour
{
    public JourneyObstacle Kind { get; private set; }
    public bool IsRented { get; set; }

    BoxCollider2D hitbox;
    SpriteRenderer visual;
    Transform art;
    JourneyHazard gate;
    JourneyLaneHazard laneHazard;
    public void Build(JourneyObstacle kind)
    {
        Kind = kind;
        hitbox = gameObject.AddComponent<BoxCollider2D>();
        art = new GameObject("Obstacle visual").transform;
        art.SetParent(transform, false);
        visual = art.gameObject.AddComponent<SpriteRenderer>();
        visual.sortingOrder = 5;
        if (kind == JourneyObstacle.Gate)
            gate = gameObject.AddComponent<JourneyHazard>();
        else if (kind == JourneyObstacle.Step || kind == JourneyObstacle.Ceiling)
        {
            laneHazard = gameObject.AddComponent<JourneyLaneHazard>();
            laneHazard.Initialize();
        }
    }

    public void Configure(Transform parent, Vector2 position, Vector2 size, Sprite sprite, float ground, int seed)
    {
        transform.SetParent(parent, false);
        transform.position = position;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one;
        hitbox.size = size;
        hitbox.isTrigger = gate != null || laneHazard != null;
        hitbox.enabled = gate == null;
        gameObject.tag = hitbox.isTrigger ? "Untagged" : "Obstacle";
        visual.sprite = sprite;
        visual.color = Color.white;
        art.localScale = sprite == null ? Vector3.one : new Vector3(size.x / Mathf.Max(sprite.bounds.size.x, 0.01f), size.y / Mathf.Max(sprite.bounds.size.y, 0.01f), 1);
        if (gate != null)
        {
            gate.laneIndex = seed & 1;
            art.localPosition = new Vector3(0, PlayerController.Instance != null ? PlayerController.Instance.GetLaneVisualOffset(gate.laneIndex) : gate.laneIndex * 1.25f, 0);
            gate.Initialize(JourneyObstacle.Gate, ground, seed, true);
        }
        else art.localPosition = Vector3.zero;
        if (laneHazard != null)
            laneHazard.Configure(seed & 1, PlayerController.Instance != null ? PlayerController.Instance.LaneSpacing : 1.25f, false);
        IsRented = true;
        gameObject.SetActive(true);
    }

    void LateUpdate()
    {
        if (gate != null && art != null && PlayerController.Instance != null)
            art.localPosition = new Vector3(0, PlayerController.Instance.GetLaneVisualOffset(gate.laneIndex), 0);
    }
}
