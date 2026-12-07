using System.Collections.Generic;
using UnityEngine;

// The ghost peeks in, telegraphs a lane, sprays water or stretches into a shadow, then yields the road.
[DefaultExecutionOrder(200)]
public class JourneyBossController : MonoBehaviour
{
    public JourneyDemonPhase Phase { get; private set; }
    public JourneyDemonDefinition Definition { get; private set; }
    public float ArrivalSeconds { get; private set; }
    public int ActiveAttackCount => attacks.Count;
    public string Status => Phase == JourneyDemonPhase.Arriving ? "心魔正在入场……"
        : Phase == JourneyDemonPhase.Telegraph ? "留意标记 · 换道或跳跃"
        : Phase == JourneyDemonPhase.Attacking ? "躲避攻击 · 另一跑道始终开放"
        : Phase == JourneyDemonPhase.Departing ? "心魔已败 · 继续向前" : "安全间隙 · X 攻击";
    public BossActor Actor { get; private set; }
    public int Health => Actor != null ? Actor.Health : 0;
    public int MaxHealth => Actor != null ? Actor.MaxHealth : 0;
    public bool IsAlive => Actor != null && Actor.IsConfigured && !Actor.IsDefeated;
    public bool IsDefeated => Actor != null && Actor.IsDefeated;
    public bool CanTakeHit => journey != null && journey.IsPlaying && Actor != null && Actor.CanTakeDamage
        && Phase != JourneyDemonPhase.Arriving && Phase != JourneyDemonPhase.Departing;
    public bool SecondPhase => Actor != null && Actor.FormIndex > 0;
    LifeJourneySession journey;
    JourneyEncounterDirector director;
    SpriteRenderer visual;
    BossPresentation presentation;
    float phaseTime, lifeTime, size, warningSeconds;
    int sequence;
    readonly List<JourneyDemonAttack> attacks = new List<JourneyDemonAttack>();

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
        if (sprite == null) sprite = session.Settings.bossSprite;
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
        if (Phase == JourneyDemonPhase.Departing)
        {
            if (phaseTime >= DepartureSeconds) Destroy(gameObject);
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
        else if (Phase == JourneyDemonPhase.Attacking && phaseTime >= AttackSeconds)
        {
            CancelAttacks();
            Enter(JourneyDemonPhase.Recovering);
        }
        attacks.RemoveAll(item => item == null);
    }
    void LateUpdate() { if (journey != null && journey.IsPlaying) Animate(); }
    void Animate()
    {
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
        float y = player.GetLaneHeight(0) + visualHeight * .5f + Definition.verticalOffset + 0.12f * Mathf.Sin(lifeTime * 2);
        if (Phase == JourneyDemonPhase.Departing)
        {
            alpha *= 1 - departure;
            scale = Mathf.Lerp(1, 0.08f, departure);
            y -= departure * visualHeight * 0.4f;
        }
        else if (Phase == JourneyDemonPhase.Telegraph) scale = 1 + 0.04f * Mathf.Sin(phaseTime * 9);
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
        CancelAttacks();
        var player = PlayerController.Instance;
        if (player == null || journey.Course == null) return;
        warningSeconds = (CurrentForm != null ? CurrentForm.warningSeconds : Definition.warningSeconds)
            + (journey.Events != null ? journey.Events.Routes.WarningBonusSeconds : 0);
        var strikes = JourneyDemonPatterns.Build(Definition.demon, sequence++, player.transform.position.x,
            journey.Profile.moveSpeed, warningSeconds, player.LaneIndex);
        foreach (var strike in strikes)
        {
            var root = new GameObject("Telegraphed " + Definition.title + " lane " + strike.lane);
            root.transform.SetParent(director.transform, false);
            var attack = root.AddComponent<JourneyDemonAttack>();
            attack.Initialize(journey, Definition, strike, warningSeconds, AttackSeconds);
            attacks.Add(attack);
        }
    }
    BossFormDefinition CurrentForm => Actor != null ? Actor.CurrentForm : null;
    float RecoverySeconds => CurrentForm != null ? CurrentForm.recoverySeconds : Definition.recoverySeconds;
    float AttackSeconds => CurrentForm != null ? CurrentForm.attackSeconds : Definition.activeSeconds;
    float DepartureSeconds => CurrentForm != null && CurrentForm.animations != null && CurrentForm.animations.death != null
        ? Mathf.Max(Definition.departureSeconds, CurrentForm.animations.death.length) : Definition.departureSeconds;
    void Enter(JourneyDemonPhase next)
    {
        if (next != JourneyDemonPhase.Telegraph) JourneyAudio.Stop("Attack_Warning", this);
        if (next == JourneyDemonPhase.Arriving) JourneyAudio.Play("Ghost_Enter");
        else if (next == JourneyDemonPhase.Telegraph) JourneyAudio.Play("Attack_Warning", this);
        // Reaching sunlight resolves the current survival challenge just like a combat victory.
        else if (next == JourneyDemonPhase.Departing) JourneyAudio.Play("Ghost_Defeat");
        Phase = next; phaseTime = 0;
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
        if (!CanTakeHit || !Actor.TakeDamage(amount)) return;
        if (!Actor.IsDefeated) JourneyAudio.Play(Actor.IsTransforming ? "Ghost_Transform" : "Ghost_Hit");
        if (Actor.IsTransforming || Actor.IsDefeated) CancelAttacks();
    }
    void FormChanged(BossActor value) { CancelAttacks(); Enter(JourneyDemonPhase.Recovering); }
    void Defeated(BossActor value) { CancelAttacks(); director.Resolve(); }
    public void Resolve() { CancelAttacks(); Enter(JourneyDemonPhase.Departing); }
    public void CancelAttacks()
    {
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
