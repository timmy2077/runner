using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothing;
    public Vector3 offset = new Vector3(0, 0, 0); // 相机相对玩家的偏移
    public Vector2 minPosition;
    bool hasCourseStart;
    float courseStartX;
    void Start()
    {
    }

    void FixedUpdate()
    {
        if (target != null)
        {
            Vector3 targetPos = target.position + offset;
            targetPos.x = TargetX(target.position.x);
            targetPos.y = transform.position.y;
            targetPos.z = transform.position.z; // 保持相机 Z 轴不变
            transform.position = Vector3.Lerp(transform.position, targetPos, smoothing * Time.deltaTime);
        }
    }

    public void SetCamPosLimit(Vector2 minPos)
    {
        minPosition = minPos;
    }

    public void SetCourseStart(float leftEdge)
    {
        hasCourseStart = true;
        courseStartX = leftEdge;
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
        }
        return Mathf.Max(playerX + lookAhead, minPosition.x);
    }

    public void SnapToTarget(Transform player)
    {
        target = player;
        Vector3 position = transform.position;
        position.x = TargetX(player.position.x);
        transform.position = position;
    }
}
