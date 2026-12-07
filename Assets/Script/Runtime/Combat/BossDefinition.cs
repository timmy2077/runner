using System;
using UnityEngine;

public enum BossAnimationState { Idle, Appear, Telegraph, Attack, Recover, Hurt, Transform, Death }

[Serializable]
public sealed class BossFormAnimations
{
    public AnimationClip idle, appear, telegraph, attack, recover, hurt, transform, death;

    public AnimationClip Get(BossAnimationState state)
    {
        switch (state)
        {
            case BossAnimationState.Appear: return appear;
            case BossAnimationState.Telegraph: return telegraph;
            case BossAnimationState.Attack: return attack;
            case BossAnimationState.Recover: return recover;
            case BossAnimationState.Hurt: return hurt;
            case BossAnimationState.Transform: return transform;
            case BossAnimationState.Death: return death;
            default: return idle;
        }
    }
}

[Serializable]
public sealed class BossFormDefinition
{
    public string title = "第一形态";
    [Min(1)] public int maxHealth = 100;
    public Sprite sprite;
    [Min(0.1f)] public float visualHeight = 2.2f;
    [Tooltip("水平镜像本形态的图片与动作。原图朝右、Boss 在角色右侧时开启，让它面向左侧角色。")]
    public bool flipX;
    [Tooltip("本形态血量归零后播放变身动画的时长。期间不接受伤害。")]
    [Min(0)] public float transformationSeconds = 0.8f;
    [Min(1)] public float warningSeconds = 2;
    [Min(0.1f)] public float attackSeconds = 1.6f;
    [Min(0.1f)] public float recoverySeconds = 3;
    public BossFormAnimations animations = new BossFormAnimations();
}

[CreateAssetMenu(menuName = "Life Journey/Boss Definition", fileName = "NewBoss")]
public sealed class BossDefinition : ScriptableObject
{
    public string title = "新 Boss";
    [Tooltip("按顺序配置形态。一个元素就是单形态，三个元素就是三形态。")]
    public BossFormDefinition[] forms = { new BossFormDefinition() };

    public bool Validate(out string error)
    {
        if (forms == null || forms.Length == 0) { error = "至少需要一个形态。"; return false; }
        for (int i = 0; i < forms.Length; i++)
        {
            var form = forms[i];
            if (form == null || form.maxHealth <= 0 || !Positive(form.visualHeight)
                || !Finite(form.transformationSeconds) || form.transformationSeconds < 0
                || !Positive(form.warningSeconds) || form.warningSeconds < 1
                || !Positive(form.attackSeconds) || !Positive(form.recoverySeconds))
            { error = "形态 " + (i + 1) + " 的血量、尺寸或时间无效。"; return false; }
        }
        error = null;
        return true;
    }
    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    static bool Positive(float value) => Finite(value) && value > 0;
}
