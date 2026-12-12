using UnityEngine;

// Moves the real Boss, reusing the authored pounce poses instead of spawning a ghost copy.
public sealed class JourneyBossLaneDash
{
    readonly JourneyBossController boss;
    readonly JourneyDemonAttack attack;
    readonly BossPresentation presentation;
    readonly BossLaneDashSettings settings;
    readonly int originalOrder;
    readonly bool originalEnabled;
    readonly float homeViewportX, homeBottom;
    readonly bool trainRoundTrip, originalFlipX;
    readonly int outboundLane;
    float previousReturnX;
    bool returnStarted;
    float recoilX, previousRushX, lastAttackTime = -1;
    bool prepared, sweptToLeft;
    int completedRoundTrips;

    float RoundTripSeconds => settings.rushSeconds + settings.hiddenSeconds + settings.returnSeconds;
    public float Duration => RoundTripSeconds * (trainRoundTrip ? Mathf.Max(1, settings.roundTrips) : 1);

    public JourneyBossLaneDash(JourneyBossController owner, JourneyDemonAttack skill, BossLaneDashSettings configuration, bool train = false)
    {
        boss = owner;
        attack = skill;
        presentation = owner.Actor != null ? owner.Actor.Presentation : null;
        settings = configuration ?? new BossLaneDashSettings();
        trainRoundTrip = train;
        outboundLane = skill.LaneIndex;
        var bounds = Bounds;
        homeViewportX = bounds.center.x - CameraX;
        homeBottom = bounds.min.y;
        var renderer = presentation != null ? presentation.Renderer : boss.GetComponent<SpriteRenderer>();
        originalOrder = renderer != null ? renderer.sortingOrder : 9;
        originalEnabled = renderer != null && renderer.enabled;
        originalFlipX = renderer != null && renderer.flipX;
    }

    float CameraX => Camera.main != null ? Camera.main.transform.position.x : 0;
    float HalfWidth => Camera.main != null ? Camera.main.orthographicSize * Camera.main.aspect : 8;
    Bounds Bounds => presentation != null ? presentation.VisibleBounds : boss.GetComponent<SpriteRenderer>().bounds;

    void Pose(float normalized)
    {
        if (presentation != null)
        {
            presentation.SampleAttackPose(normalized);
            presentation.SetDisplay(1, new Color(boss.Definition.tint.r, boss.Definition.tint.g, boss.Definition.tint.b, .94f));
        }
    }

    void Display(bool visible)
    {
        var renderer = presentation != null ? presentation.Renderer : boss.GetComponent<SpriteRenderer>();
        if (renderer == null) return;
        renderer.enabled = visible && originalEnabled;
        renderer.sortingOrder = JourneyDemonAttack.LaneSortingOrder(attack.LaneIndex, originalOrder, -1);
    }

    void Place(float centerX, float bottomY)
    {
        var bounds = Bounds;
        boss.transform.position += new Vector3(centerX - bounds.center.x, bottomY - bounds.min.y, 0);
    }

    public void Tick(float warningProgress, float attackTime, bool attacking)
    {
        if (!attacking || !trainRoundTrip) { TickRoundTrip(warningProgress, attackTime, attacking); return; }
        int roundTrip = Mathf.Min(Mathf.FloorToInt(attackTime / RoundTripSeconds), Mathf.Max(1, settings.roundTrips) - 1);
        while (completedRoundTrips < roundTrip)
        {
            TickRoundTrip(1, RoundTripSeconds, true);
            if (attack == null || !attack.isActiveAndEnabled) return;
            completedRoundTrips++;
            sweptToLeft = returnStarted = false;
            lastAttackTime = -1;
            attack.SetDashLane(outboundLane);
            var renderer = presentation != null ? presentation.Renderer : boss.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.flipX = originalFlipX;
        }
        TickRoundTrip(warningProgress, attackTime - completedRoundTrips * RoundTripSeconds, true);
    }

    void TickRoundTrip(float warningProgress, float attackTime, bool attacking)
    {
        var player = PlayerController.Instance;
        if (player == null || attack == null) return;
        if (!prepared)
        {
            Pose(settings.windupEndNormalized);
            recoilX = presentation != null ? presentation.AttackTranslationWorld.x : .5f;
            prepared = true;
        }
        float homeX = CameraX + homeViewportX;
        float laneBottom = player.GetLaneHeight(attack.LaneIndex) + settings.groundClearance;
        if (!attacking)
        {
            Pose(settings.windupEndNormalized * Mathf.Clamp01(warningProgress));
            float backwards = presentation != null ? presentation.AttackTranslationWorld.x : recoilX * warningProgress;
            Place(homeX + backwards, Mathf.Lerp(homeBottom, laneBottom, Mathf.SmoothStep(0, 1, warningProgress * 3)));
            Display(true);
            attack.SetBossPhase(warningProgress, false, false);
            return;
        }

        var sample = BossLaneDashTimeline.Sample(attackTime, settings.rushSeconds, settings.hiddenSeconds, settings.returnSeconds);
        // Complete the outbound sweep even if one slow frame skips over the entire rush.
        // The following right-edge teleport and return are deliberately excluded.
        if (!sweptToLeft)
        {
            Pose(Mathf.Lerp(settings.windupEndNormalized, settings.rushEndNormalized, sample.rushProgress));
            float left = CameraX - HalfWidth - Bounds.extents.x - settings.edgePadding;
            float start = homeX + recoilX;
            float current = Mathf.Lerp(start, left, sample.rushProgress);
            if (lastAttackTime < 0) previousRushX = start;
            Place(current, laneBottom);
            attack.SetBossPhase(1, true, false);
            attack.SweepLaneDash(previousRushX, current);
            // A hit may end the run and synchronously cancel this skill.
            if (attack == null || !attack.isActiveAndEnabled) return;
            previousRushX = current;
            sweptToLeft = sample.rushProgress >= 1;
        }
        if (sample.phase != BossLaneDashPhase.Rush) attack.EndLaneDashDanger();

        if (trainRoundTrip && (sample.phase == BossLaneDashPhase.Return || sample.phase == BossLaneDashPhase.Complete))
        {
            attack.SetDashLane(1 - outboundLane);
            Pose(Mathf.Lerp(settings.returnStartNormalized, 1, sample.returnProgress));
            var renderer = presentation != null ? presentation.Renderer : boss.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.flipX = !originalFlipX;
            float left = CameraX - HalfWidth - Bounds.extents.x - settings.edgePadding;
            float xReturn = Mathf.Lerp(left, homeX, sample.returnProgress);
            if (!returnStarted) { previousReturnX = left; returnStarted = true; }
            Place(xReturn, player.GetLaneHeight(1 - outboundLane) + settings.groundClearance);
            Display(true);
            attack.SetBossPhase(1, true, false);
            attack.SweepLaneDash(previousReturnX, xReturn);
            previousReturnX = xReturn;
            if (sample.phase == BossLaneDashPhase.Complete) attack.EndLaneDashDanger();
            lastAttackTime = attackTime;
            return;
        }

        if (sample.phase == BossLaneDashPhase.Return || sample.phase == BossLaneDashPhase.Complete)
            Pose(Mathf.Lerp(settings.returnStartNormalized, 1, sample.returnProgress));
        float outsideLeft = CameraX - HalfWidth - Bounds.extents.x - settings.edgePadding;
        float outsideRight = CameraX + HalfWidth + Bounds.extents.x + settings.edgePadding;
        float x = BossLaneDashTimeline.CenterX(sample, homeX + recoilX, outsideLeft, outsideRight, homeX);
        float bottom = sample.phase == BossLaneDashPhase.Return || sample.phase == BossLaneDashPhase.Complete
            ? Mathf.Lerp(laneBottom, homeBottom, Mathf.SmoothStep(0, 1, sample.returnProgress)) : laneBottom;
        Place(x, bottom);
        Display(sample.phase != BossLaneDashPhase.Hidden);
        attack.SetBossPhase(1, true, false);
        lastAttackTime = attackTime;
    }

    public void Cancel()
    {
        if (attack != null) attack.EndLaneDashDanger();
        if (presentation != null) presentation.EndManualAttackPose();
        var renderer = presentation != null ? presentation.Renderer : boss.GetComponent<SpriteRenderer>();
        if (renderer != null) { renderer.enabled = originalEnabled; renderer.sortingOrder = originalOrder; renderer.flipX = originalFlipX; }
    }
}
