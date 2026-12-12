using UnityEngine;

// Decorative runner: only the gameplay camera can start it, never a Scene view.
[DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
[AddComponentMenu("浮生六阶/屏幕边缘跑动动画")]
[DefaultExecutionOrder(600)]
public sealed class JourneyScreenEdgeRunner : MonoBehaviour
{
    public SpriteRenderer spriteTarget;
    public Sprite[] runFrames;
    [Min(0.1f), Tooltip("跑步循环每秒播放的帧数。")]
    public float framesPerSecond = 10;
    [Min(0), Tooltip("世界单位/秒，不随猫的缩放改变。")]
    public float runSpeed = 2.2f;
    [Tooltip("世界空间跑动方向；默认向左，与当前小猫朝向一致。")]
    public Vector2 runDirection = Vector2.left;
    [Tooltip("可留空，自动使用带 MainCamera 标签的游戏相机。")]
    public Camera gameplayCamera;
    public bool HasStarted { get; private set; }

    Vector3 initialLocalPosition;
    Sprite initialSprite;
    float elapsed;
    readonly Plane[] planes = new Plane[6];

    void Awake()
    {
        if (spriteTarget == null) spriteTarget = GetComponent<SpriteRenderer>();
        initialLocalPosition = transform.localPosition;
        initialSprite = spriteTarget.sprite;
    }

    void OnEnable() { ResetRun(); }

    public void ResetRun()
    {
        HasStarted = false;
        elapsed = 0;
        transform.localPosition = initialLocalPosition;
        if (spriteTarget != null) spriteTarget.sprite = initialSprite;
    }

    void LateUpdate()
    {
        var session = LifeJourneySession.Instance;
        if (session == null || !session.IsPlaying || Time.deltaTime <= 0
            || spriteTarget == null || !spriteTarget.enabled || runFrames == null || runFrames.Length == 0) return;
        if (!HasStarted)
        {
            var camera = gameplayCamera != null ? gameplayCamera : Camera.main;
            if (camera == null || !camera.isActiveAndEnabled
                || (camera.cullingMask & (1 << spriteTarget.gameObject.layer)) == 0) return;
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            if (!GeometryUtility.TestPlanesAABB(planes, spriteTarget.bounds)) return;
            HasStarted = true;
        }
        elapsed += Time.deltaTime;
        int frame = Mathf.FloorToInt(elapsed * Mathf.Max(.1f, framesPerSecond)) % runFrames.Length;
        if (runFrames[frame] != null) spriteTarget.sprite = runFrames[frame];
        Vector2 step = runDirection.normalized * Mathf.Max(0, runSpeed) * Time.deltaTime;
        transform.position += new Vector3(step.x, step.y, 0);
    }
}
