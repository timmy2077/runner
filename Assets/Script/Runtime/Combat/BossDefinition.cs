using System;
using UnityEngine;

public enum BossAnimationState { Idle, Appear, Telegraph, Attack, Recover, Hurt, Transform, Death }
public enum BossTornadoRole { None, SmallMover, MediumSummoner, LargeShield, LargeSweep }

[Serializable]
public sealed class BossTornadoSettings
{
    public BossTornadoRole role;
    [Min(1)] public int passes = 10;
    [Min(1)] public int roundTrips = 3;
    [Min(.05f)] public float travelSeconds = .45f;
    [Min(0), Tooltip("世界单位/秒。大于0时按此速度移动；0兼容旧的单段用时。")]
    public float movementSpeed;
    [Min(0)] public float hiddenSeconds = .08f;
    [Min(.1f)] public float warningSeconds = 3;
    [Min(.1f)] public float activeSeconds = 10;
    [Min(.1f)] public float width = 1.2f;
    [Min(.1f)] public float height = 2f;
    [Tooltip("召唤的小龙卷素材。留空时使用第一形态图片。")]
    public Sprite summonSprite;
    public AnimationClip summonAnimation;
    [Min(.1f), Tooltip("小龙卷外观等比倍率；伤害宽高独立保留。")]
    public float visualScale = 1;
    public Sprite secondarySummonSprite;
    public AnimationClip secondarySummonAnimation;
    [Min(.1f)] public float secondaryVisualScale = 1;
    [Tooltip("移动龙卷相对跑道脚底线的显示偏移，负数下移；预警同步下移。")]
    public float groundOffsetY;
    [Min(.1f)] public float secondaryWidth = 2.2f;
    [Min(.1f)] public float secondaryHeight = 2.6f;
    [Min(0), Tooltip("护盾出现后多久释放第一个龙卷。预警会提前开始，另一个龙卷晚1秒。")]
    public float sweepDelay = 2;
    public bool IsValid => role == BossTornadoRole.None || (passes >= 1 && roundTrips >= 1
        && Valid(travelSeconds, .05f) && hiddenSeconds >= 0 && Valid(warningSeconds, .1f)
        && Valid(activeSeconds, .1f) && Valid(width, .1f) && Valid(height, .1f)
        && Valid(movementSpeed, 0) && Valid(secondaryWidth, .1f) && Valid(secondaryHeight, .1f) && Valid(sweepDelay, 0)
        && Valid(visualScale, .1f) && Valid(secondaryVisualScale, .1f)
        && !float.IsNaN(groundOffsetY) && !float.IsInfinity(groundOffsetY));
    static bool Valid(float value, float min) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= min;
}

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
public sealed class BossLaneDashSettings
{
    [Range(.1f, 1), Tooltip("突袭预警/后退前摇相对基础Warning Seconds的倍率，0.5=缩短一半；不影响水弹。")]
    public float warningMultiplier = .5f;
    [Min(.05f), Tooltip("冲出左边缘所用秒数，越小越快；不包括预警前摇。")]
    public float rushSeconds = .22f;
    [Min(0), Tooltip("完全冲出左侧后，到右侧重新出现的间隔。")]
    public float hiddenSeconds = .08f;
    [Min(.05f), Tooltip("从右侧屏外回到原位的秒数，返回不造成伤害。")]
    public float returnSeconds = .35f;
    [Min(1), Tooltip("列车完整来回次数；普通突袭仍执行一次。")]
    public int roundTrips = 1;
    [Min(0), Tooltip("冲出画面后额外留出的距离，世界单位。")]
    public float edgePadding = .3f;
    [Tooltip("突袭时图片底部相对目标跑道的高度，世界单位。")]
    public float groundClearance = .05f;
    [Min(.1f), Tooltip("突袭伤害宽度，世界单位；高速扫掠会覆盖前后两帧之间的完整路程。")]
    public float hitboxWidth = 1.4f;
    [Min(.1f), Tooltip("突袭伤害从地面向上的高度，世界单位；只对锁定跑道生效。")]
    public float hitboxHeight = 2.6f;
    [Range(0, 1), Tooltip("原扑袭动画后退蓄力结束点，0.62 / 1.45。预警期间只播放这段前摇。")]
    public float windupEndNormalized = .4275862f;
    [Range(0, 1), Tooltip("原扑袭动画前扑结束点，0.92 / 1.45。突袭期间快速播放前扑段。")]
    public float rushEndNormalized = .6344828f;
    [Range(0, 1), Tooltip("原扑袭动画恢复段起点，1.12 / 1.45。返回时播放到动画末尾。")]
    public float returnStartNormalized = .7724138f;

    public bool IsValid => Finite(warningMultiplier) && warningMultiplier >= .1f && warningMultiplier <= 1
        && Finite(rushSeconds) && rushSeconds >= .05f
        && Finite(hiddenSeconds) && hiddenSeconds >= 0 && Finite(returnSeconds) && returnSeconds >= .05f && roundTrips >= 1
        && Finite(edgePadding) && edgePadding >= 0 && Finite(groundClearance)
        && Finite(hitboxWidth) && hitboxWidth >= .1f && Finite(hitboxHeight) && hitboxHeight >= .1f
        && Finite(windupEndNormalized) && windupEndNormalized >= 0
        && Finite(rushEndNormalized) && rushEndNormalized > windupEndNormalized
        && Finite(returnStartNormalized) && returnStartNormalized >= rushEndNormalized && returnStartNormalized <= 1;
    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}

[Serializable]
public sealed class BossPaperSpraySettings
{
    public bool enabled;
    [Tooltip("实际试卷弹预制体；图片、大小、碰撞框与飘动在该预制体中编辑。")]
    public JourneyPaperProjectile projectilePrefab;
    [Min(1), Tooltip("一整轮的试卷总数。数量越多、喷射越久；两次拐弯模式至少3张，不增加拐弯次数。")]
    public int count = 28;
    [Tooltip("随机首发跑道，将整轮试卷均分三段：首发道→另一道→首发道。固定只拐两次。")]
    public bool turnTwice;
    [Min(.1f), Tooltip("每次切到另一道前的地面预警秒数；不暂停连续喷射。")]
    public float turnWarningSeconds = .75f;
    [Min(.03f), Tooltip("连续两张试卷的间隔，游戏秒；暂停时停止。")]
    public float intervalSeconds = .06f;
    [Min(0), Tooltip("三段连喷之间的停喷时间；仅 Turn Twice 开启时生效。")]
    public float burstPauseSeconds;
    [Min(1)] public float speed = 8;
    [Tooltip("喷口在当前可见龙身包围框中的比例，左下为(0,0)，右上为(1,1)。")]
    public Vector2 mouthAnchor = new Vector2(.08f, .55f);
    [Tooltip("喷口额外世界坐标偏移。")]
    public Vector2 mouthOffset;
    [Min(.1f), Tooltip("试卷进入目标跑道后，中心离共享物理地面的高度。")]
    public float laneHeight = .75f;
    [Tooltip("仅近道试卷显示高度微调；远道不受影响，正数向上。" )]
    public float nearLaneArtworkOffsetY;
    [Min(.1f), Tooltip("从喷口飞向跑道的水平距离，之后沿跑道直飞。")]
    public float settleDistance = 2.5f;
    public int EmissionCount => Mathf.Max(turnTwice ? 3 : 1, count);
    public float ShotTime(int index) => index * Mathf.Max(.03f, intervalSeconds)
        + SegmentForShot(index) * Mathf.Max(0, burstPauseSeconds);
    public float Duration => ShotTime(EmissionCount - 1);
    public int SegmentForShot(int index) => turnTwice
        ? (int)((long)Mathf.Clamp(index, 0, EmissionCount - 1) * 3 / EmissionCount) : 0;
    public int LaneForShot(int index, int firstLane) => Mathf.Clamp(firstLane, 0, 1) ^ (SegmentForShot(index) % 2);
    public int FirstShotOfSegment(int segment) => (int)(((long)EmissionCount * Mathf.Clamp(segment, 0, 2) + 2) / 3);
    public bool IsValid => !enabled || (projectilePrefab != null && count >= (turnTwice ? 3 : 1)
        && Finite(intervalSeconds) && intervalSeconds >= .03f && Finite(speed) && speed >= 1
        && Finite(burstPauseSeconds) && burstPauseSeconds >= 0
        && Finite(turnWarningSeconds) && turnWarningSeconds >= .1f
        && Finite(mouthAnchor.x) && Finite(mouthAnchor.y) && Finite(mouthOffset.x) && Finite(mouthOffset.y)
        && Finite(laneHeight) && laneHeight >= .1f && Finite(settleDistance) && settleDistance >= .1f);
    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}

[Serializable]
public sealed class BossSignSummonSettings
{
    public bool enabled;
    [Min(1), Tooltip("一轮召唤的路牌总数，按近远两道交替出现。")]
    public int count = 2;
    [Tooltip("从地面长出的路牌素材。")]
    public Sprite sprite;
    [Min(.1f)] public float laneIntervalSeconds = 1;
    [Min(.05f)] public float riseSeconds = .35f;
    [Min(.1f)] public float activeSeconds = 1.6f;
    [Min(.1f)] public float width = 1.5f;
    [Min(.1f)] public float height = 2.6f;
    public float targetOffsetX = .6f;
    public bool IsValid => !enabled || (sprite != null && count >= 1 && Valid(laneIntervalSeconds, .1f)
        && Valid(riseSeconds, .05f) && Valid(activeSeconds, .1f)
        && Valid(width, .1f) && Valid(height, .1f)
        && !float.IsNaN(targetOffsetX) && !float.IsInfinity(targetOffsetX));
    static bool Valid(float value, float minimum) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= minimum;
}

[Serializable]
public sealed class BossFormDefinition
{
    public string title = "第一形态";
    [Min(1)] public int maxHealth = 100;
    public Sprite sprite;
    [Tooltip("血量框专用头像；每个形态单独配置，不影响战斗全身图。")]
    public Sprite hudPortrait;
    [Tooltip("血量框头像相对预制体原位置的偏移（UI像素），正Y向上。")]
    public Vector2 hudPortraitOffset;
    [Min(.1f), Tooltip("血量框头像相对预制体原尺寸的比例，1为原尺寸。")]
    public float hudPortraitScale = 1;
    [Min(0.1f)] public float visualHeight = 2.2f;
    [Tooltip("本形态额外位置偏移，世界单位。X 正数向右、Y 正数向上；叠加在 JourneyDemonSettings 的整体位置上。运行中不要直接拖 Boss 根节点，阶段定位会覆盖它。")]
    public Vector2 positionOffset;
    [Tooltip("水平镜像本形态的图片与动作。原图朝右、Boss 在角色右侧时开启，让它面向左侧角色。")]
    public bool flipX;
    [Tooltip("本形态血量归零后播放变身动画的时长。期间不接受伤害。")]
    [Min(0)] public float transformationSeconds = 0.8f;
    [Min(1)] public float warningSeconds = 2;
    [Min(0.1f)] public float attackSeconds = 1.6f;
    [Min(0.1f)] public float recoverySeconds = 3;
    [Range(0, .95f), Tooltip("水弹或试卷连喷在攻击动画中的发射进度。0=起手立即发射，0.2=动作播放20%时发射；不影响阴影。")]
    public float projectileReleaseNormalized = .2f;
    [Tooltip("仅童年黑影怪的跑道突袭使用。前摇时长=Warning Seconds与走向加成之和×Warning Multiplier，水弹不受影响。")]
    public BossLaneDashSettings laneDash = new BossLaneDashSettings();
    [Tooltip("开启后本形态交替使用试卷连喷与原有技能；默认单道，Turn Twice 开启后随机首发并固定拐两次，不追踪玩家换道。")]
    public BossPaperSpraySettings paperSpray = new BossPaperSpraySettings();
    [Tooltip("把本形态的阴影范围攻击替换为从天而降的试卷雨；保留地面预警和跑道判定。")]
    public bool paperRain;
    [Min(.1f), Tooltip("试卷雨持续秒数，不影响另一招试卷连喷。")]
    public float paperRainSeconds = 1;
    [Min(0), Tooltip("大于0时试卷阵法随机先手道，再间隔这些秒数召唤另一道；0为原单道。")]
    public float paperRainLaneInterval;
    [Min(.1f), Tooltip("阵法里每张试卷的大小倍率。")]
    public float rainPaperScale = 1;
    [Tooltip("试卷阵法专用吼叫动画；喷射沿用 Animations / Attack。")]
    public AnimationClip summonAnimation;
    [Min(.1f), Tooltip("喷射动画尺寸相对待机的校准倍率。")]
    public float sprayAnimationScale = 1;
    [Min(.1f), Tooltip("召唤吼叫动画尺寸相对待机的校准倍率。")]
    public float summonAnimationScale = 1;
    [Tooltip("开启后交替使用列车突袭与路牌召唤。列车使用 Lane Dash 配置和 Attack 动画。")]
    public bool trainCharge;
    [Min(1), Tooltip("列车技能独立的长预警时间。")]
    public float trainWarningSeconds = 4;
    [Min(.1f), Tooltip("列车变形播放速度倍率，1.6表示加快60%；列车预警基础时间同步除以此倍率，开车速度不变。")]
    public float trainTransformationSpeed = 1;
    [Tooltip("召唤范围攻击的独立素材，留空才复用Boss主体；不影响待机。")]
    public Sprite areaSkillSprite;
    [Tooltip("召唤范围攻击自身的循环动画，使用SpriteRenderer帧动画。")]
    public AnimationClip areaSkillAnimation;
    public BossSignSummonSettings signSummon = new BossSignSummonSettings();
    public BossFormAnimations animations = new BossFormAnimations();
    public BossTornadoSettings tornado = new BossTornadoSettings();
}

[CreateAssetMenu(menuName = "Life Journey/Boss Definition", fileName = "NewBoss")]
public sealed class BossDefinition : ScriptableObject
{
    public string title = "新 Boss";
    [Min(.1f), Tooltip("最后形态死亡后被击飞出右边缘的秒数。越小越快，不缩小、不渐隐。")]
    public float defeatFlyoutSeconds = .65f;
    [Min(0), Tooltip("死亡击飞过程中向上抬升的世界距离。")]
    public float defeatFlyoutRise = .6f;
    [Tooltip("按顺序配置形态。一个元素就是单形态，三个元素就是三形态。")]
    public BossFormDefinition[] forms = { new BossFormDefinition() };

    public bool Validate(out string error)
    {
        if (!Positive(defeatFlyoutSeconds) || defeatFlyoutSeconds < .1f
            || !Finite(defeatFlyoutRise) || defeatFlyoutRise < 0)
        { error = "死亡击飞时间或抬升距离无效。"; return false; }
        if (forms == null || forms.Length == 0) { error = "至少需要一个形态。"; return false; }
        for (int i = 0; i < forms.Length; i++)
        {
            var form = forms[i];
            if (form == null || form.maxHealth <= 0 || !Positive(form.visualHeight)
                || !Finite(form.positionOffset.x) || !Finite(form.positionOffset.y)
                || !Finite(form.transformationSeconds) || form.transformationSeconds < 0
                || !Positive(form.warningSeconds) || form.warningSeconds < 1
                || !Positive(form.attackSeconds) || !Positive(form.recoverySeconds)
                || !Finite(form.projectileReleaseNormalized) || form.projectileReleaseNormalized < 0
                || form.projectileReleaseNormalized > .95f)
            { error = "形态 " + (i + 1) + " 的血量、尺寸或时间无效。"; return false; }
            if (form.laneDash != null && !form.laneDash.IsValid)
            { error = "形态 " + (i + 1) + " 的突袭时间或动画分段无效。"; return false; }
            if (form.paperSpray != null && !form.paperSpray.IsValid)
            { error = "形态 " + (i + 1) + " 的试卷连喷配置无效。"; return false; }
            if (form.paperRain && (!Positive(form.paperRainSeconds) || form.paperRainSeconds < .1f))
            { error = "试卷雨持续时间无效。"; return false; }
            if (!Positive(form.sprayAnimationScale) || !Positive(form.summonAnimationScale) || !Positive(form.rainPaperScale)
                || (form.trainCharge && (!Positive(form.trainWarningSeconds) || form.trainWarningSeconds < 1
                    || !Positive(form.trainTransformationSpeed) || form.trainTransformationSpeed < .1f))
                || (form.signSummon != null && !form.signSummon.IsValid))
            { error = "技能尺寸、列车预警或路牌召唤配置无效。"; return false; }
            if (form.tornado != null && !form.tornado.IsValid)
            { error = "龙卷技能配置无效。"; return false; }
        }
        error = null;
        return true;
    }
    static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    static bool Positive(float value) => Finite(value) && value > 0;
}
