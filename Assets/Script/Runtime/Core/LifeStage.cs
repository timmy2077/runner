using System;
using UnityEngine;

public enum LifeStage
{
    Infancy,
    Childhood,
    Adolescence,
    YoungAdult,
    MiddleAge,
    OldAge
}

public enum JourneyState
{
    Menu,
    Loading,
    Introduction,
    Playing,
    Paused,
    Dying,
    Dead,
    Transition,
    Ending,
    EventChoice,
    EventResult,
    ReflectionInput,
    Farewell
}

public enum MindDemon
{
    None,
    Fear,
    Anxiety,
    Confusion,
    Pressure,
    Death
}

[Serializable]
public class LifeStageProfile
{
    public LifeStage stage;
    public string sceneName;
    public string title;
    public GameObject backgroundPrefab;
    [TextArea]
    public string introduction;
    [TextArea]
    public string deathText;
    [TextArea]
    public string departureText;
    [Min(0.1f)]
    public float moveSpeed = 3;
    [Min(0.1f)]
    public float sprintSpeed = 6;
    [Min(0)]
    public float sprintCooldownSeconds = 3;
    [Min(0)]
    public float jumpForce = 8;
    [HideInInspector] public float doubleJumpForce; // Legacy serialized field; no longer used.
    public bool canSprint;
    [HideInInspector] public bool canDoubleJump; // Legacy serialized field; no longer used.
    public bool canSlide;
    public MindDemon demon;
    public bool CanJump => jumpForce > 0;
    public bool HasCombatEncounter => demon != MindDemon.None && demon != MindDemon.Death;
    public string Controls => "↑ / W：远道  ↓ / S：近道  Tab：换道  Z：停下" + (CanJump ? "  空格：跳跃" : "  慢慢爬行") + (canSprint ? "  Shift：冲刺" : "") + (canSlide ? "  C：滑铲" : "") + (HasCombatEncounter ? "  X：攻击心魔" : "") + "  Esc：暂停";

    public float JumpHeight(float gravity) => CanJump ? jumpForce * jumpForce / (2 * Mathf.Max(0.1f, gravity)) : 0;
    public float JumpRange(float gravity) => CanJump ? moveSpeed * 2 * jumpForce / Mathf.Max(0.1f, gravity) : 0;
}
