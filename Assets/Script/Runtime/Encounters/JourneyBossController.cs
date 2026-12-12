using System.Collections.Generic;
using UnityEngine;

// The ghost telegraphs a lane, sprays water or rushes across the screen, then yields the road.
[DefaultExecutionOrder(200)]
public class JourneyBossController : MonoBehaviour
{
    public JourneyDemonPhase Phase { get; private set; }
    public JourneyDemonDefinition Definition { get; private set; }
    public float ArrivalSeconds { get; private set; }
    public int ActiveAttackCount => attacks.Count;
    public string Status => Phase == JourneyDemonPhase.Arriving ? "心魔正在入场……"
        : Phase == JourneyDemonPhase.Telegraph ? (attacks.Exists(attack => attack != null && attack.IsSignSummon)
            ? "路牌召唤蓄力 · 两道先后长出" : "留意标记 · 换道或跳跃")
        : Phase == JourneyDemonPhase.Attacking ? (attacks.Exists(attack => attack != null && attack.IsProjectileAttack)
            ? (attacks.Exists(attack => attack != null && attack.IsPaperSpray)
                ? (attacks.Exists(attack => attack != null && attack.IsTurningPaperSpray)
                    ? "试卷转向连喷 · 注意两次换道" : "试卷连喷 · 换到另一跑道") : "两道水弹先后发射 · 注意间隔")
            : attacks.Exists(attack => attack != null && attack.IsSignSummon) ? "两道路牌先后长出 · 间隔1秒" : "躲避攻击 · 换到另一跑道")
        : Phase == JourneyDemonPhase.Departing ? "心魔已败 · 继续向前" : "安全间隙 · X 攻击";
    public BossActor Actor { get; private set; }
    public int Health => Actor != null ? Actor.Health : 0;
    public int MaxHealth => Actor != null ? Actor.MaxHealth : 0;
    public bool IsAlive => Actor != null && Actor.IsConfigured && !Actor.IsDefeated;
    public bool IsDefeated => Actor != null && Actor.IsDefeated;
    public bool CanTakeHit => journey != null && journey.IsPlaying && Actor != null && Actor.CanTakeDamage
        && Phase != JourneyDemonPhase.Arriving && Phase != JourneyDemonPhase.Departing;
    public Bounds DamageTargetBounds => shield != null && !shield.IsComplete
        ? shield.VisibleBounds : Actor.Presentation.VisibleBounds;
    public bool SecondPhase => Actor != null && Actor.FormIndex > 0;
    LifeJourneySession journey;
    JourneyEncounterDirector director;
    SpriteRenderer visual;
    BossPresentation presentation;
    float phaseTime, lifeTime, size, warningSeconds;
    int sequence;
    bool nextGiantAttackIsTrain;
    Vector3 defeatStart;
    float defeatCameraX, defeatLeftOffset;
    bool defeatFlyout;
    JourneyBossLaneDash laneDash;
    readonly List<JourneyDemonAttack> attacks = new List<JourneyDemonAttack>();
    readonly List<JourneyDemonAttack> flyingAttacks = new List<JourneyDemonAttack>();
    readonly List<JourneyTornadoAttack> tornadoes = new List<JourneyTornadoAttack>();
    JourneyTornadoAttack shield;
    bool largeSweepReleased;
    float attackSecondsOverride = -1;

    public void Initialize(LifeJourneySession session, JourneyEncounterDirector owner, JourneyDemonDefinition definition)
    {
        journey = session;
        director = owner;
        Definition = definition;
        // A catalogue may be only three chunks long. Keep the warning readable and
        // budget the entrance so the first spray can occur before the exit progress.
        float availableSeconds = session.Course != null
            ? session.Course.TotalDistance * Mathf.Max(0, definition.arenaEndProgress - session.Course.Progress) / Mathf.Max(0.1f, session.Profile.moveSpeed)
            : float.PositiveInfinity;
        float firstWarning = definition.warningSeconds + (session.Events != null ? session.Events.Routes.WarningBonusSeconds : 0);
        ArrivalSeconds = session.Course != null && session.Course.HasBossArena ? definition.arrivalSeconds
            : Mathf.Min(definition.arrivalSeconds, Mathf.Max(0.25f, availableSeconds - firstWarning - 1));
        var sprite = definition.sprite != null ? definition.sprite : Resources.Load<Sprite>("JourneyArt/BossGhost");
        Actor = GetComponent<BossActor>();
        if (Actor != null)
        {
            Actor.Initialize(definition.boss, sprite, definition.visualHeight);
            Actor.FormChanged += FormChanged;
            Actor.Defeated += Defeated;
            presentation = Actor.Presentation;
            visual = presentation.Renderer;
        }
        else { visual = gameObject.AddComponent<SpriteRenderer>(); visual.sprite = sprite; }
        visual.sortingLayerID = SortingLayer.NameToID("item");
        visual.sortingOrder = 9;
        size = visual.sprite != null ? definition.visualHeight / Mathf.Max(visual.sprite.bounds.size.y, 0.01f) : 1;
        Enter(JourneyDemonPhase.Arriving);
        Animate();
    }
    void Update()
    {
        if (Actor != null) Actor.SetPaused(journey != null && !journey.IsPlaying);
        if (journey == null || !journey.IsPlaying) return;
        phaseTime += Time.deltaTime;
        lifeTime += Time.deltaTime;
        if (Actor != null && Actor.IsTransforming) return;
        if (Phase == JourneyDemonPhase.Attacking && CurrentForm != null
            && CurrentForm.tornado != null && CurrentForm.tornado.role == BossTornadoRole.LargeShield && !largeSweepReleased
            && phaseTime >= Mathf.Max(0, CurrentForm.tornado.sweepDelay - CurrentForm.tornado.warningSeconds
                - (journey.Events != null ? journey.Events.Routes.WarningBonusSeconds : 0)))
        {
            largeSweepReleased = true;
            SpawnMovingTornadoes(CurrentForm.tornado, BossTornadoRole.LargeSweep);
        }
        if (Phase == JourneyDemonPhase.Departing)
        {
            if (phaseTime >= DepartureSeconds)
            {
                if (defeatFlyout) AnimateDefeatFlyout();
                Destroy(gameObject);
            }
            return;
        }
        if (Phase == JourneyDemonPhase.Arriving && phaseTime >= ArrivalSeconds)
        {
            PrepareAttack();
            Enter(JourneyDemonPhase.Telegraph);
        }
        else if (Phase == JourneyDemonPhase.Recovering && phaseTime >= RecoverySeconds)
        {
            PrepareAttack();
            Enter(JourneyDemonPhase.Telegraph);
        }
        else if (Phase == JourneyDemonPhase.Telegraph && phaseTime >= warningSeconds) Enter(JourneyDemonPhase.Attacking);
        else if (Phase == JourneyDemonPhase.Attacking && phaseTime >= AttackSeconds
            && !attacks.Exists(attack => attack != null && attack.HasPendingPaperEmission)
            && !tornadoes.Exists(skill => skill != null && !skill.IsComplete))
        {
            if (laneDash != null) laneDash.Tick(1, AttackSeconds, true);
            FinishAttackPhase();
            Enter(JourneyDemonPhase.Recovering);
        }
        attacks.RemoveAll(item => item == null);
        flyingAttacks.RemoveAll(item => item == null);
        tornadoes.RemoveAll(item => item == null || item.IsComplete);
    }
    void LateUpdate()
    {
        if (journey == null || !journey.IsPlaying) return;
        if (laneDash != null && (Phase == JourneyDemonPhase.Telegraph || Phase == JourneyDemonPhase.Attacking))
        {
            laneDash.Tick(phaseTime / Mathf.Max(.01f, warningSeconds), phaseTime, Phase == JourneyDemonPhase.Attacking);
            return;
        }
        Animate();
        bool attacking = Phase == JourneyDemonPhase.Attacking;
        float progress = phaseTime / Mathf.Max(.01f, AttackSeconds);
        if (attacking && presentation != null && CurrentForm != null
            && attacks.Exists(attack => attack != null && attack.IsTurningPaperSpray))
        {
            // Only stretch the open-mouth portion when Count grows. Windup stays fixed.
            float releaseTime = CurrentForm.attackSeconds * CurrentForm.projectileReleaseNormalized;
            float duration = Mathf.Max(.01f, CurrentForm.paperSpray.Duration);
            float pose = phaseTime < releaseTime
                ? Mathf.Lerp(0, CurrentForm.projectileReleaseNormalized, phaseTime / Mathf.Max(.01f, releaseTime))
                : phaseTime < releaseTime + duration
                    ? Mathf.Lerp(CurrentForm.projectileReleaseNormalized, .875f, (phaseTime - releaseTime) / duration)
                    : Mathf.Lerp(.875f, 1, (phaseTime - releaseTime - duration) / .15f);
            presentation.SampleAttackPose(pose);
        }
        if (presentation != null) progress = presentation.AttackProgress(progress);
        float release = CurrentForm != null ? CurrentForm.projectileReleaseNormalized : 0;
        foreach (var attack in attacks)
            if (attack != null) attack.SetBossPhase(phaseTime / Mathf.Max(.01f, warningSeconds),
                attacking, attacking && progress >= release, phaseTime);
    }
    void Animate()
    {
        if (defeatFlyout && Phase == JourneyDemonPhase.Departing)
        {
            AnimateDefeatFlyout();
            return;
        }
        var player = PlayerController.Instance;
        if (player == null || journey.Course == null) return;
        float arrival = Mathf.Clamp01(phaseTime / Mathf.Max(0.01f, ArrivalSeconds));
        float departure = Mathf.Clamp01(phaseTime / Mathf.Max(0.5f, DepartureSeconds));
        float scale = 1, alpha = 0.94f;
        var camera = Camera.main;
        float halfWidth = camera != null ? camera.orthographicSize * camera.aspect : 8;
        float rightMin = Mathf.Min(Definition.viewportMinX, Definition.viewportMaxX);
        float rightMax = Mathf.Max(Definition.viewportMinX, Definition.viewportMaxX);
        float viewportX = Mathf.Lerp(rightMin, rightMax, .5f + .5f*Mathf.Sin(lifeTime * Definition.horizontalSway));
        float visualHeight = presentation != null ? presentation.VisualHeight : Definition.visualHeight;
        Vector2 formOffset = CurrentForm != null ? CurrentForm.positionOffset : Vector2.zero;
        float y = player.GetLaneHeight(0) + visualHeight * .5f + Definition.verticalOffset + formOffset.y
            + Definition.verticalSway * Mathf.Sin(lifeTime * 2);
        if (Phase == JourneyDemonPhase.Departing)
        {
            alpha *= 1 - departure;
            scale = Mathf.Lerp(1, 0.08f, departure);
            y -= departure * visualHeight * 0.4f;
        }
        else if (Phase == JourneyDemonPhase.Telegraph && (CurrentForm == null || CurrentForm.tornado == null
            || CurrentForm.tornado.role == BossTornadoRole.None))
            scale = 1 + 0.04f * Mathf.Sin(phaseTime * 9);
        var tint = new Color(Definition.tint.r, Definition.tint.g, Definition.tint.b, alpha);
        if (presentation != null) presentation.SetDisplay(scale, tint);
        else { transform.localScale = Vector3.one * size * scale; visual.color = tint; }
        // Follow the viewport. Edge anchoring measures the current visible sprite, so
        // enlarging or mirroring it does not place half the Boss beyond the screen.
        float targetX = camera != null ? camera.transform.position.x + (viewportX-.5f)*halfWidth*2 : player.transform.position.x+6;
        if (camera != null && Definition.anchorToRightEdge)
        {
            float rightEdge = camera.transform.position.x + halfWidth - Mathf.Clamp(Definition.rightEdgeInset, 0, .45f)*halfWidth*2;
            var visibleBounds = presentation != null ? presentation.VisibleBounds : visual.bounds;
            targetX = rightEdge - (visibleBounds.max.x - transform.position.x);
        }
        targetX += formOffset.x;
        float x = targetX;
        if (Phase == JourneyDemonPhase.Arriving && !journey.Course.BossRevealInsideScreen)
        {
            float outsideX = camera != null ? camera.transform.position.x + halfWidth + visualHeight : targetX+10;
            x = Mathf.Lerp(outsideX, targetX, Mathf.SmoothStep(0, 1, arrival));
        }
        else if (Phase == JourneyDemonPhase.Departing) x += departure * 3;
        transform.position = new Vector3(x, y, 0);
    }
    void PrepareAttack()
    {
        FinishAttackPhase();
        attackSecondsOverride = -1;
        var player = PlayerController.Instance;
        if (player == null || journey.Course == null) return;
        var tornado = CurrentForm != null ? CurrentForm.tornado : null;
        if (tornado != null && tornado.role != BossTornadoRole.None)
        {
            PrepareTornadoAttack(tornado);
            return;
        }
        warningSeconds = (CurrentForm != null ? CurrentForm.warningSeconds : Definition.warningSeconds)
            + (journey.Events != null ? journey.Events.Routes.WarningBonusSeconds : 0);
        var strikes = JourneyDemonPatterns.Build(Definition.demon, sequence++, player.transform.position.x,
            journey.Profile.moveSpeed, warningSeconds, player.LaneIndex,
            CurrentForm != null && CurrentForm.paperSpray != null && CurrentForm.paperSpray.enabled,
            CurrentForm != null && CurrentForm.paperSpray != null && CurrentForm.paperSpray.turnTwice);
        // Keep the giant's two skills independent of generic pattern sequencing.
        // Lead with summon so entering or changing form cannot repeatedly show only train.
        bool train = CurrentForm != null && CurrentForm.trainCharge && nextGiantAttackIsTrain;
        bool signs = CurrentForm != null && CurrentForm.signSummon != null && CurrentForm.signSummon.enabled && !train;
        if (CurrentForm != null && CurrentForm.trainCharge)
        {
            if (!signs) train = true;
            nextGiantAttackIsTrain = !train;
        }
        if (train)
        {
            warningSeconds = CurrentForm.trainWarningSeconds / Mathf.Max(.1f, CurrentForm.trainTransformationSpeed)
                + (journey.Events != null ? journey.Events.Routes.WarningBonusSeconds : 0);
            strikes = new[] { new JourneyDemonStrike { lane = Random.Range(0, 2), laneDash = true,
                x = player.transform.position.x, width = CurrentForm.laneDash.hitboxWidth, height = CurrentForm.laneDash.hitboxHeight } };
        }
        else if (signs)
        {
            var config = CurrentForm.signSummon;
            int firstLane = Random.Range(0, 2);
            float runningSpeed = Mathf.Max(0, player.CurrentSpeed);
            strikes = new JourneyDemonStrike[Mathf.Max(1, config.count)];
            for (int i = 0; i < strikes.Length; i++)
                strikes[i] = new JourneyDemonStrike { x = player.transform.position.x
                    + runningSpeed * (warningSeconds + i * config.laneIntervalSeconds) + config.targetOffsetX,
                    lane = (firstLane + i) % 2, width = config.width, height = config.height, projectileOrder = i };
        }
        if (CurrentForm != null && CurrentForm.paperRain && CurrentForm.paperRainLaneInterval > 0
            && !System.Array.Exists(strikes, strike => strike.projectile || strike.laneDash))
        {
            var first = strikes[0]; first.lane = Random.Range(0, 2);
            var second = first; second.lane = 1 - first.lane; second.projectileOrder = 1;
            second.x += Mathf.Max(0, player.CurrentSpeed) * CurrentForm.paperRainLaneInterval;
            strikes = new[] { first, second };
        }
        if (presentation != null && CurrentForm != null)
        {
            bool spray = System.Array.Exists(strikes, strike => strike.paperSpray);
            bool rain = CurrentForm.paperRain && !spray;
            var animations = CurrentForm.animations;
            presentation.SetSkillAnimations(rain ? CurrentForm.summonAnimation : signs ? animations.idle : animations.attack,
                rain ? CurrentForm.summonAnimation : (spray || signs || train) ? animations.idle : animations.telegraph,
                rain ? CurrentForm.summonAnimationScale : spray ? CurrentForm.sprayAnimationScale : 1);
        }
        if (System.Array.Exists(strikes, strike => strike.laneDash))
            warningSeconds *= CurrentForm != null && CurrentForm.laneDash != null ? CurrentForm.laneDash.warningMultiplier : .5f;
        foreach (var plan in strikes)
        {
            var strike = plan;
            if (!strike.projectile && !strike.laneDash && CurrentForm != null && CurrentForm.paperRain)
                strike.height = 6;
            if (strike.laneDash && CurrentForm != null && CurrentForm.laneDash != null)
            {
                strike.width = CurrentForm.laneDash.hitboxWidth;
                strike.height = CurrentForm.laneDash.hitboxHeight;
            }
            var root = new GameObject("Telegraphed " + Definition.title + " lane " + strike.lane);
            root.transform.SetParent(director.transform, false);
            var attack = root.AddComponent<JourneyDemonAttack>();
            attack.Initialize(journey, Definition, strike, warningSeconds, AttackSeconds, true,
                strike.paperSpray ? CurrentForm.paperSpray : null,
                CurrentForm != null && CurrentForm.paperRain, CurrentForm != null ? CurrentForm.paperRainSeconds : 1,
                signs ? CurrentForm.signSummon : null, CurrentForm != null ? CurrentForm.rainPaperScale : 1,
                CurrentForm != null ? CurrentForm.paperRainLaneInterval : 0);
            attacks.Add(attack);
            if (strike.laneDash)
                laneDash = new JourneyBossLaneDash(this, attack, CurrentForm != null ? CurrentForm.laneDash : null, train);
        }
    }

    void PrepareTornadoAttack(BossTornadoSettings config)
    {
        warningSeconds = config.warningSeconds + (journey.Events != null ? journey.Events.Routes.WarningBonusSeconds : 0);
        if (config.role == BossTornadoRole.LargeShield)
        {
            attackSecondsOverride = config.activeSeconds;
            largeSweepReleased = false;
            return;
        }
        SpawnMovingTornadoes(config, config.role);
    }

    void SpawnMovingTornadoes(BossTornadoSettings config, BossTornadoRole role)
    {
        int count = role == BossTornadoRole.MediumSummoner || role == BossTornadoRole.LargeSweep ? 2 : 1;
        int movementPasses = role == BossTornadoRole.LargeSweep ? Mathf.Max(1, config.roundTrips) * 2 : Mathf.Max(1, config.passes);
        for (int i = 0; i < count; i++)
        {
            var root = new GameObject("TornadoSkill_" + i);
            root.transform.SetParent(director.transform, false);
            var skill = root.AddComponent<JourneyTornadoAttack>();
            int lane = role == BossTornadoRole.SmallMover ? Random.Range(0, 2) : i;
            float laneWarning = config.warningSeconds + i + (journey.Events != null ? journey.Events.Routes.WarningBonusSeconds : 0);
            bool medium = role == BossTornadoRole.LargeSweep && i == 1;
            var sprite = medium ? config.secondarySummonSprite : config.summonSprite;
            if (sprite == null) sprite = Actor.Definition.forms[0].sprite;
            skill.Initialize(journey, this, lane, sprite, movementPasses, laneWarning,
                config.travelSeconds, config.hiddenSeconds, medium ? config.secondaryWidth : config.width,
                medium ? config.secondaryHeight : config.height, false, config.movementSpeed,
                role == BossTornadoRole.SmallMover, !medium,
                medium ? config.secondarySummonAnimation : config.summonAnimation,
                medium ? config.secondaryVisualScale : config.visualScale, config.groundOffsetY);
            tornadoes.Add(skill);
        }
    }
    BossFormDefinition CurrentForm => Actor != null ? Actor.CurrentForm : null;
    float RecoverySeconds => CurrentForm != null ? CurrentForm.recoverySeconds : Definition.recoverySeconds;
    float AttackSeconds
    {
        get
        {
            if (attackSecondsOverride > 0) return attackSecondsOverride;
            if (laneDash != null) return laneDash.Duration;
            if (CurrentForm != null && CurrentForm.signSummon != null && CurrentForm.signSummon.enabled
                && attacks.Exists(attack => attack != null && attack.IsSignSummon))
                return (Mathf.Max(1, CurrentForm.signSummon.count) - 1) * CurrentForm.signSummon.laneIntervalSeconds
                    + CurrentForm.signSummon.activeSeconds;
            float seconds = CurrentForm != null ? CurrentForm.attackSeconds : Definition.activeSeconds;
            if (CurrentForm != null && CurrentForm.paperRain && attacks.Exists(attack => attack != null && attack.IsPaperRain))
                return CurrentForm.paperRainSeconds + Mathf.Max(0, CurrentForm.paperRainLaneInterval);
            if (CurrentForm != null && CurrentForm.paperSpray != null && CurrentForm.paperSpray.enabled
                && attacks.Exists(attack => attack != null && attack.IsPaperSpray))
                seconds = Mathf.Max(seconds, CurrentForm.paperSpray.turnTwice
                    ? CurrentForm.attackSeconds * CurrentForm.projectileReleaseNormalized + CurrentForm.paperSpray.Duration + .15f
                    : (CurrentForm.paperSpray.Duration + .15f) / Mathf.Max(.05f, 1 - CurrentForm.projectileReleaseNormalized));
            return seconds;
        }
    }
    void AnimateDefeatFlyout()
    {
        float t = Mathf.Clamp01(phaseTime / Mathf.Max(.1f, DepartureSeconds));
        float travel = 1 - (1 - t) * (1 - t);
        var camera = Camera.main;
        float cameraX = camera != null ? camera.transform.position.x : defeatCameraX;
        float right = cameraX + (camera != null ? camera.orthographicSize * camera.aspect : 8);
        float startX = defeatStart.x + cameraX - defeatCameraX;
        float outsideX = Mathf.Max(startX + 1, right + .5f - defeatLeftOffset);
        float rise = Actor != null && Actor.Definition != null ? Actor.Definition.defeatFlyoutRise : .6f;
        transform.position = new Vector3(Mathf.Lerp(startX, outsideX, travel), defeatStart.y + rise * travel, defeatStart.z);
    }

    float DepartureSeconds => defeatFlyout && Actor != null && Actor.Definition != null
        ? Actor.Definition.defeatFlyoutSeconds
        : CurrentForm != null && CurrentForm.animations != null && CurrentForm.animations.death != null
        ? Mathf.Max(Definition.departureSeconds, CurrentForm.animations.death.length) : Definition.departureSeconds;
    void Enter(JourneyDemonPhase next)
    {
        if (next != JourneyDemonPhase.Telegraph) JourneyAudio.Stop("Attack_Warning", this);
        if (next == JourneyDemonPhase.Arriving) JourneyAudio.Play("Ghost_Enter");
        else if (next == JourneyDemonPhase.Telegraph) JourneyAudio.Play("Attack_Warning", this);
        // Reaching sunlight resolves the current survival challenge just like a combat victory.
        else if (next == JourneyDemonPhase.Departing) JourneyAudio.Play("Ghost_Defeat");
        Phase = next; phaseTime = 0;
        if (next == JourneyDemonPhase.Attacking && CurrentForm != null
            && CurrentForm.tornado != null && CurrentForm.tornado.role == BossTornadoRole.LargeShield)
        {
            var root = new GameObject("TornadoShield");
            root.transform.SetParent(director.transform, false);
            shield = root.AddComponent<JourneyTornadoAttack>();
            shield.InitializeShield(journey, this, CurrentForm.areaSkillSprite,
                CurrentForm.areaSkillAnimation, CurrentForm.tornado.activeSeconds, CurrentForm.visualHeight);
            tornadoes.Add(shield);
        }
        if (next == JourneyDemonPhase.Departing && IsDefeated)
        {
            defeatFlyout = true;
            if (presentation != null) presentation.FreezeDefeatedPose();
            // A defeated dash may have hidden the renderer immediately before cancellation.
            if (visual != null) { visual.enabled = true; visual.color = new Color(Definition.tint.r, Definition.tint.g, Definition.tint.b, .94f); }
            defeatStart = transform.position;
            defeatCameraX = Camera.main != null ? Camera.main.transform.position.x : defeatStart.x;
            var bounds = presentation != null ? presentation.VisibleBounds : visual.bounds;
            defeatLeftOffset = bounds.min.x - defeatStart.x;
            return;
        }
        if (Actor == null) return;
        var state = next == JourneyDemonPhase.Arriving ? BossAnimationState.Appear
            : next == JourneyDemonPhase.Telegraph ? BossAnimationState.Telegraph
            : next == JourneyDemonPhase.Attacking ? BossAnimationState.Attack
            : next == JourneyDemonPhase.Departing ? BossAnimationState.Death : BossAnimationState.Recover;
        float duration = next == JourneyDemonPhase.Arriving ? ArrivalSeconds
            : next == JourneyDemonPhase.Telegraph ? warningSeconds
            : next == JourneyDemonPhase.Attacking ? AttackSeconds
            : next == JourneyDemonPhase.Departing ? DepartureSeconds : RecoverySeconds;
        Actor.SetAnimation(state, duration);
    }
    public void TakeHit(int amount)
    {
        TryTakeHit(amount);
    }

    public bool TryTakeHit(int amount)
    {
        if (!CanTakeHit || amount <= 0) return false;
        if (shield != null && !shield.IsComplete)
        {
            JourneyAudio.Play("Ghost_Hit");
            return true;
        }
        if (!Actor.TakeDamage(amount)) return false;
        if (!Actor.IsDefeated) JourneyAudio.Play(Actor.IsTransforming ? "Ghost_Transform" : "Ghost_Hit");
        if (Actor.IsTransforming || Actor.IsDefeated) CancelAttacks();
        return true;
    }
    void FormChanged(BossActor value) { CancelAttacks(); Enter(JourneyDemonPhase.Recovering); }
    void Defeated(BossActor value) { CancelAttacks(); director.Resolve(); }
    public void Resolve() { CancelAttacks(); Enter(JourneyDemonPhase.Departing); }
    void FinishAttackPhase()
    {
        if (laneDash != null) { laneDash.Cancel(); laneDash = null; }
        JourneyAudio.Stop("Attack_Warning", this);
        foreach (var attack in attacks)
        {
            if (attack == null) continue;
            if (attack.IsProjectileAttack && attack.HasLiveProjectile)
            {
                attack.FinishProjectilePhase();
                flyingAttacks.Add(attack);
            }
            else { attack.gameObject.SetActive(false); Destroy(attack.gameObject); }
        }
        attacks.Clear();
    }

    public void CancelAttacks()
    {
        shield = null;
        largeSweepReleased = true;
        attackSecondsOverride = -1;
        foreach (var skill in tornadoes)
            if (skill != null) { skill.gameObject.SetActive(false); Destroy(skill.gameObject); }
        tornadoes.Clear();
        foreach (var attack in flyingAttacks)
            if (attack != null) { attack.gameObject.SetActive(false); Destroy(attack.gameObject); }
        flyingAttacks.Clear();
        if (laneDash != null) { laneDash.Cancel(); laneDash = null; }
        JourneyAudio.Stop("Attack_Warning", this);
        foreach (var attack in attacks)
            if (attack != null) { attack.gameObject.SetActive(false); Destroy(attack.gameObject); }
        attacks.Clear();
    }
    void OnDestroy()
    {
        if (Actor != null) { Actor.FormChanged -= FormChanged; Actor.Defeated -= Defeated; }
        CancelAttacks();
    }
}
