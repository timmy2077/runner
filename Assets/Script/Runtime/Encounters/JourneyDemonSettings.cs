using System;
using UnityEngine;

public enum JourneyEncounterState { Dormant, Approaching, Active, Resolved, Warning }
public enum JourneyDemonPhase { Arriving, Telegraph, Attacking, Recovering, Departing }

[Serializable]
public class JourneyDemonDefinition
{
    public MindDemon demon;
    public string title;
    public Sprite sprite;
    [Tooltip("可选：配置后启用分形态血量与动画，击败最后形态结束遭遇；留空使用原有跑图挑战。所有 Boss 共用 UniversalBoss 预制体。")]
    public BossDefinition boss;
    [Tooltip("Boss 喷射的水弹；四个时期可复用，后续可分别替换。")]
    public Sprite projectileSprite;
    public Color tint = Color.white;
    [Range(0.1f, 0.9f)] public float startProgress = 0.72f;
    [Range(0.2f, 0.98f)] public float arenaEndProgress = 0.94f;
    [Min(0.5f)] public float arrivalSeconds = 2.6f;
    [Min(0.5f)] public float departureSeconds = 2.4f;
    [Min(0.5f)] public float visualHeight = 2.2f;
    [Min(1)] public float warningSeconds = 2;
    [Min(0.2f)] public float activeSeconds = 1.6f;
    [Min(1)] public float recoverySeconds = 3;
    [HideInInspector] public float secondPhaseRecovery = 2;
    [TextArea] public string introduction;
    [TextArea] public string resolution;
    public bool HasChallenge => demon != MindDemon.None && demon != MindDemon.Death;
    [Header("屏幕右侧活动范围（视口比例）")]
    [Range(.55f, .95f)] public float viewportMinX = .73f;
    [Range(.55f, .95f)] public float viewportMaxX = .88f;
    [Min(0)] public float horizontalSway = .6f;
    [Tooltip("开启后按图片可见右边缘贴近屏幕，不使用上方 Min/Max X 摆动。")]
    public bool anchorToRightEdge;
    [Range(0, .45f), Tooltip("图片右边缘距离屏幕最右边的比例。0.05=屏幕宽度的5%，不是5个世界单位。")]
    public float rightEdgeInset = .05f;
    [Tooltip("Boss 在近道脚底基准上的额外上下偏移，单位为世界单位；正数上移。")]
    public float verticalOffset;
    public bool IsCombat => boss != null;
    public bool IsValid => HasChallenge && !string.IsNullOrWhiteSpace(title) && startProgress >= 0.1f
        && arenaEndProgress > startProgress && arenaEndProgress < 1 && arrivalSeconds >= 0.5f
        && departureSeconds >= 0.5f && visualHeight >= 0.5f && warningSeconds >= 1 && activeSeconds > 0 && recoverySeconds >= 1;
}

[CreateAssetMenu(menuName = "Life Journey/Mind Demon Settings")]
public class JourneyDemonSettings : ScriptableObject
{
    public JourneyDemonDefinition[] demons;
    public JourneyDemonDefinition Find(MindDemon kind) => demons == null ? null : Array.Find(demons, item => item != null && item.demon == kind);
}
