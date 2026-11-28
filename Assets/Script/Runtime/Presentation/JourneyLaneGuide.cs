using UnityEngine;

// Two quiet ground guides make the shared physical floor's front/back lane positions visible.
public class JourneyLaneGuide : MonoBehaviour
{
    SpriteRenderer[] lines;
    LifeCourseGenerator course;
    Texture2D texture;
    Sprite sprite;
    void Start()
    {
        course = GetComponent<LifeCourseGenerator>();
        texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        lines = new SpriteRenderer[2];
        for (int i = 0; i < 2; i++)
        {
            var line = new GameObject(i == 0 ? "Near lane guide" : "Far lane guide");
            line.transform.SetParent(transform, false);
            lines[i] = line.AddComponent<SpriteRenderer>();
            lines[i].sprite = sprite;
            lines[i].sortingLayerID = SortingLayer.NameToID("item");
        lines[i].sortingOrder = 3;
        }
    }
    void LateUpdate()
    {
        var player = PlayerController.Instance;
        var camera = Camera.main;
        if (lines == null || player == null || course == null || camera == null) return;
        for (int i = 0; i < 2; i++)
        {
            lines[i].enabled = player.LaneRays == null || player.LaneRays.showInGame;
            lines[i].transform.position = new Vector3(camera.transform.position.x, player.GetLaneHeight(i), 0);
            lines[i].transform.localScale = new Vector3(camera.orthographicSize * camera.aspect * 2.1f, 0.035f, 1);
            lines[i].color = new Color(1, 0.95f, 0.72f, player.LaneIndex == i ? 0.55f : 0.18f);
        }
    }
    void OnDestroy()
    {
        if (sprite != null) Destroy(sprite);
        if (texture != null) Destroy(texture);
    }
}
