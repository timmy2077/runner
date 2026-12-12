using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Uses authored world/UI prefabs. Only motion, opacity and sequence timing change at runtime.
[DefaultExecutionOrder(500)]
public sealed class JourneyOldAgeFarewell : MonoBehaviour
{
    [Header("实际使用的可编辑资产")]
    public GameObject tombstonePrefab;
    public Image blackFade;
    [Header("离场节奏")]
    [Min(.1f), InspectorName("向右行走速度")] public float walkSpeed = 2.2f;
    [Min(.1f), InspectorName("逐渐变为墓碑（秒）")] public float transformSeconds = 1.8f;
    [Range(.01f, .2f), InspectorName("距右边缘屏宽比例")] public float rightPadding = .06f;
    [InspectorName("墓碑上下偏移")] public float tombstoneOffsetY = -.25f;
    [Min(0), InspectorName("墓碑停留（秒）")] public float tombstoneHold = .6f;
    [Min(.1f), InspectorName("渐黑时长（秒）")] public float fadeSeconds = 2;
    [Min(0), InspectorName("全黑停留（秒）")] public float blackHold = .15f;

    PlayerController player;
    Camera cameraView;
    CameraFollow cameraFollow;
    bool cameraWasLocked, running, completed;
    GameObject tombstone;
    SpriteRenderer[] stoneRenderers;
    readonly Dictionary<SpriteRenderer, Color> playerColors = new Dictionary<SpriteRenderer, Color>();
    readonly Dictionary<SpriteRenderer, Color> stoneColors = new Dictionary<SpriteRenderer, Color>();
    Action finished;
    Vector3 startPosition;
    float elapsed, walkDuration, opacity, playerRightExtent, stoneRightExtent, groundY;
    public float RouteProgress => running || completed ? Mathf.Clamp01(elapsed / Mathf.Max(.01f, walkDuration)) : 0;

    public void Begin(PlayerController actor, Action onFinished)
    {
        player = actor;
        finished = onFinished;
        cameraView = Camera.main;
        cameraFollow = cameraView != null ? cameraView.GetComponent<CameraFollow>() : null;
        cameraWasLocked = cameraFollow != null && cameraFollow.IsExitLocked;
        cameraFollow?.LockForStageExit();
        SetBlack(0);
        elapsed = opacity = 0;
        completed = false;
        if (player != null && cameraView != null && tombstonePrefab != null)
        {
            player.BeginFarewellWalk();
            startPosition = player.transform.position;
            groundY = player.GetLaneHeight(player.LaneIndex) + .02f + tombstoneOffsetY;
            foreach (var renderer in player.GetComponentsInChildren<SpriteRenderer>(true))
            {
                playerColors[renderer] = renderer.color;
                if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                    playerRightExtent = Mathf.Max(playerRightExtent, renderer.bounds.max.x - startPosition.x);
            }
            // A world obstacle stays outside the screen-space Canvas hierarchy.
            tombstone = Instantiate(tombstonePrefab, new Vector3(startPosition.x, groundY, startPosition.z), Quaternion.identity);
            foreach (var hazard in tombstone.GetComponentsInChildren<JourneyLaneHazard>(true)) hazard.enabled = false;
            foreach (var collider in tombstone.GetComponentsInChildren<Collider2D>(true)) collider.enabled = false;
            stoneRenderers = tombstone.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var renderer in stoneRenderers)
            {
                stoneColors[renderer] = renderer.color;
                stoneRightExtent = Mathf.Max(stoneRightExtent, renderer.bounds.max.x - tombstone.transform.position.x);
                if (player.SkillRenderer != null)
                {
                    renderer.sortingLayerID = player.SkillRenderer.sortingLayerID;
                    renderer.sortingOrder = player.SkillRenderer.sortingOrder + 1;
                }
            }
            walkDuration = Mathf.Max(Mathf.Max(.1f, transformSeconds), (RightEdgeTarget() - startPosition.x) / Mathf.Max(.1f, walkSpeed));
            ApplyOpacity();
        }
        else
        {
            // Missing actor/camera must not trap the run. Still complete the full black fade.
            Debug.LogWarning("老年离场缺少角色、相机或墓碑，只播放渐黑。", this);
            walkDuration = 0;
        }
        running = true;
    }

    float RightEdgeTarget()
    {
        float depth = cameraView.WorldToViewportPoint(startPosition).z;
        float right = cameraView.ViewportToWorldPoint(new Vector3(1 - rightPadding, .5f, depth)).x;
        return Mathf.Max(startPosition.x, right - Mathf.Max(playerRightExtent, stoneRightExtent));
    }

    void Update() => Advance(Time.unscaledDeltaTime);

    // A single clock allows deterministic validation without waiting through a full life.
    public void Advance(float seconds)
    {
        if (!running || seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
        elapsed += seconds;
        if (player != null && tombstone != null && cameraView != null)
        {
            float progress = Mathf.Clamp01(elapsed / Mathf.Max(.01f, walkDuration));
            var position = startPosition;
            position.x = Mathf.Lerp(startPosition.x, RightEdgeTarget(), progress);
            player.transform.position = position;
            tombstone.transform.position = new Vector3(position.x, groundY, position.z);
            opacity = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Mathf.Max(0, walkDuration - transformSeconds), walkDuration, elapsed));
            if (elapsed >= walkDuration) player.StopFarewellWalk();
        }
        float fadeStart = walkDuration + Mathf.Max(0, tombstoneHold);
        SetBlack(Mathf.Clamp01((elapsed - fadeStart) / Mathf.Max(.1f, fadeSeconds)));
        if (elapsed < fadeStart + Mathf.Max(.1f, fadeSeconds) + Mathf.Max(0, blackHold)) return;
        running = false;
        completed = true;
        opacity = 1;
        ApplyOpacity();
        var callback = finished;
        finished = null;
        callback?.Invoke();
        // The existing ending screen takes over only after a fully black frame.
        if (blackFade != null) blackFade.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (running || completed) ApplyOpacity();
    }

    void ApplyOpacity()
    {
        // Runs after PlayerController copies animation sprites/colors to its visible renderer.
        foreach (var entry in playerColors)
            if (entry.Key != null)
            {
                var color = entry.Value;
                color.a *= 1 - opacity;
                entry.Key.color = color;
            }
        foreach (var entry in stoneColors)
            if (entry.Key != null)
            {
                var color = entry.Value;
                color.a *= opacity;
                entry.Key.color = color;
            }
    }

    void SetBlack(float alpha)
    {
        if (blackFade == null) return;
        var color = blackFade.color;
        color.a = alpha;
        blackFade.color = color;
    }

    public void Cancel()
    {
        running = completed = false;
        finished = null;
        foreach (var entry in playerColors) if (entry.Key != null) entry.Key.color = entry.Value;
        playerColors.Clear();
        stoneColors.Clear();
        if (player != null) player.EndFarewellWalk();
        if (cameraFollow != null && !cameraWasLocked) cameraFollow.ReleaseStageExit();
        if (tombstone != null) Destroy(tombstone);
        tombstone = null;
        SetBlack(0);
    }

    void OnDestroy() => Cancel();
}
