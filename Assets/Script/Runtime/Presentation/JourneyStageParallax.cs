using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
[DefaultExecutionOrder(100)]
public sealed class JourneyStageParallax : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] float scrollRate = 0.42f;

    SpriteRenderer backdrop;
    Camera stageCamera;
    float courseLeft;

    public void Initialize(Camera camera, float leftEdge, float groundOffsetY)
    {
        stageCamera = camera;
        courseLeft = leftEdge;
        backdrop = GetComponent<SpriteRenderer>();
        transform.position += Vector3.up * groundOffsetY;
        LateUpdate();
    }

    void LateUpdate()
    {
        if (stageCamera == null || !stageCamera.orthographic || backdrop.sprite == null)
            return;

        Vector2 localTile = backdrop.sprite.bounds.size;
        float tileWidth = localTile.x * Mathf.Abs(transform.lossyScale.x);
        if (tileWidth <= 0f)
            return;

        float halfView = stageCamera.orthographicSize * stageCamera.aspect;
        // Use an odd number of whole tiles so adding coverage on resize preserves the phase.
        int tilesPerSide = Mathf.CeilToInt(halfView / tileWidth);
        Vector2 size = new Vector2(localTile.x * (tilesPerSide * 2 + 1), localTile.y);
        if (backdrop.size != size)
            backdrop.size = size;

        Vector3 position = transform.position;
        float cameraX = stageCamera.transform.position.x;
        // Recenter by whole tiles. As the camera moves, the visible artwork advances at scrollRate.
        position.x = cameraX - Mathf.Repeat((cameraX - courseLeft) * scrollRate, tileWidth) + tileWidth * .5f;
        transform.position = position;
    }
}
