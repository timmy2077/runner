using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothing;
    public Vector3 offset = new Vector3(0, 0, 0); // 相机相对玩家的偏移
    public Vector2 minPosition;
    bool hasCourseStart;
    float courseStartX;
    bool hasCourseEnd;
    float courseEndX;
    float previousHalfWidth = -1;
    public bool IsExitLocked { get; private set; }
    public void LockForStageExit() { IsExitLocked = true; }
    public void ReleaseStageExit() { IsExitLocked = false; }

    void LateUpdate()
    {
        if (IsExitLocked) return;
        var camera = GetComponent<Camera>();
        float halfWidth = camera != null && camera.orthographic ? camera.orthographicSize * camera.aspect : 0;
        bool resized = !Mathf.Approximately(previousHalfWidth, halfWidth);
        previousHalfWidth = halfWidth;
        if (target != null)
        {
            Vector3 targetPos = target.position + offset;
            targetPos.x = TargetX(target.position.x);
            targetPos.y = transform.position.y;
            targetPos.z = transform.position.z; // 保持相机 Z 轴不变
            // A resized view must fit immediately, including while gameplay is paused.
            transform.position = resized ? targetPos : Vector3.Lerp(transform.position, targetPos, smoothing * Time.deltaTime);
        }
        ClampToCourseStart();
    }

    public void SetCamPosLimit(Vector2 minPos)
    {
        minPosition = minPos;
    }

    public void SetCourseStart(float leftEdge)
    {
        hasCourseStart = true;
        courseStartX = leftEdge;
        ClampToCourseStart();
    }

    public void SetCourseEnd(float rightEdge)
    {
        hasCourseEnd = true;
        courseEndX = rightEdge;
        ClampToCourseStart();
    }

    void ClampToCourseStart()
    {
        var camera = GetComponent<Camera>();
        if (!hasCourseStart || camera == null || !camera.orthographic) return;
        minPosition.x = courseStartX + camera.orthographicSize * camera.aspect;
        var position = transform.position;
        position.x = Mathf.Max(position.x, minPosition.x);
        if (hasCourseEnd)
            position.x = Mathf.Min(position.x, Mathf.Max(minPosition.x, courseEndX - camera.orthographicSize * camera.aspect));
        transform.position = position;
    }

    float TargetX(float playerX)
    {
        float lookAhead = offset.x;
        var camera = GetComponent<Camera>();
        if (hasCourseStart && camera != null && camera.orthographic)
        {
            float halfWidth = camera.orthographicSize * camera.aspect;
            // Recalculate after window/aspect changes. Fixed six-unit look-ahead can hide the player.
            minPosition.x = courseStartX + halfWidth;
            lookAhead = Mathf.Clamp(lookAhead, -halfWidth * 0.6f, halfWidth * 0.6f);
            var session = LifeJourneySession.Instance;
            var encounter = session != null ? session.Encounter : null;
            if (encounter != null && encounter.IsPresent && encounter.Definition != null && encounter.Definition.playerViewportX > 0)
                lookAhead = (.5f - encounter.Definition.playerViewportX) * halfWidth * 2;
        }
        float x = Mathf.Max(playerX + lookAhead, minPosition.x);
        if (hasCourseEnd && camera != null && camera.orthographic)
            x = Mathf.Min(x, Mathf.Max(minPosition.x, courseEndX - camera.orthographicSize * camera.aspect));
        return x;
    }

    public void SnapToTarget(Transform player)
    {
        ReleaseStageExit();
        target = player;
        Vector3 position = transform.position;
        position.x = TargetX(player.position.x);
        transform.position = position;
    }
}
