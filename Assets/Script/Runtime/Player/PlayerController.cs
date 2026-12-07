using TMPro;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    [Header("基础移动（人生旅程中由阶段配置覆盖）")]
    public float WaitTime = 3;
    public float moveSpeed = 3;
    public float sprintSpeed = 10;
    public float jumpForce = 9;
    public float doubleJumpSpeed = 8;
    public float DelayTimeBeforeMove = 1;
    public LayerMask groundLayer;
    [Header("输入宽容")]
    public float coyoteTime = 0.12f;
    public float jumpBufferTime = 0.12f;
    [Header("换道与滑铲动作")]
    [Tooltip("一次换道的完整时间：前段起势，中段移动，后段收势。")]
    [Min(0.2f)] public float laneChangeSeconds = 0.6f;
    [Tooltip("一次按键播放完整滑铲；动作期间不需要一直按住。")]
    [Min(0.3f)] public float slideDuration = 0.72f;
    public bool IsChangingLane { get; private set; }
    public bool IsSlideActionActive => slideElapsed >= 0;
    public int TargetLane => IsChangingLane ? laneTo : LaneIndex;
    [HideInInspector]
    public int damage = 1;
    [HideInInspector]
    public int energy;
    [HideInInspector]
    public TextMeshProUGUI damageText, energyText, healthText;
    public bool IsGrounded { get; private set; }
    // Expose the existing one-hit life and optional legacy protection without changing damage rules.
    public int CurrentHealth => defeated || (Journey != null && (Journey.State == JourneyState.Dying || Journey.State == JourneyState.Dead)) ? 0 : 1 + (protectedOnce ? 1 : 0);
    public int MaxHealth => maximumHealth;
    int maximumHealth = 1;
    bool defeated;
    public bool IsSliding { get; private set; }
    public LifeStageProfile Profile { get; private set; }
    public float CurrentSpeed => Journey != null && Journey.IsStageExiting ? moveSpeed : stopped || WaitingForBoss ? 0 : (sprinting ? EffectiveSprintSpeed : moveSpeed);
    public bool DebugAllSkillsUnlocked { get; private set; }
    public bool CanSprint => DebugAllSkillsUnlocked || Profile == null || Profile.canSprint;
    public bool CanDoubleJump => DebugAllSkillsUnlocked || Profile == null || Profile.canDoubleJump;
    public bool HasSlideAbility => DebugAllSkillsUnlocked || Profile == null || Profile.canSlide;
    public bool CanSlide => HasSlideAbility && JourneyControlTutorial.Allows(JourneyTutorialAction.Slide);
    public bool CanJump => EffectiveJumpForce > 0 && JourneyControlTutorial.Allows(JourneyTutorialAction.Jump);
    public float EffectiveJumpForce => DebugAllSkillsUnlocked ? Mathf.Max(8, jumpForce) : jumpForce;
    public float EffectiveSprintSpeed => DebugAllSkillsUnlocked ? Mathf.Max(10, sprintSpeed, moveSpeed * 1.6f) : sprintSpeed;
    float EffectiveDoubleJumpForce => DebugAllSkillsUnlocked ? Mathf.Max(8, doubleJumpSpeed) : doubleJumpSpeed;

    bool WaitingForBoss => Journey != null && Journey.Encounter != null && transform.position.x >= Journey.Encounter.MovementLimit;
    public float Gravity => Mathf.Abs(Physics2D.gravity.y * body.gravityScale);

    Rigidbody2D body;
    CapsuleCollider2D capsule;
    Animator animator;
    Vector2 standingSize, standingOffset;
    readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
    readonly Collider2D[] headroomHits = new Collider2D[32];
    bool stopped, sprinting, canDoubleJump, protectedOnce;
    bool touchStop, touchSprint, touchSlide, touchJump, touchAttack;
    float groundedAt = -100, jumpRequestedAt = -100, readyAt, invulnerableUntil;
    bool jumpedSinceGrounded;
    // Fallback for legacy scenes without scene-owned lane rays.
    [HideInInspector, Min(0.5f)] public float laneSpacing = 1.25f;
    [Header("插画角色显示")]
    [Tooltip("关卡开场使用的静态角色图片；为空时使用原动画外观。")]
    public Sprite defaultArtwork;
    [Tooltip("默认立绘对应的待机/跑步动画；开始移动时通过 IsRun 切换。")]
    public RuntimeAnimatorController defaultArtworkAnimator;
    [Tooltip("统一画布动画的参考人物高度（世界单位，未乘显示缩放）。0 沿用原少年布局；新阶段固定为 396 / 150 = 2.64。")]
    [Min(0)] public float artworkReferenceHeight;
    [Header("角色跳跃动画")]
    [Tooltip("蓄力与蹬地两帧的播放时间；不延迟物理起跳。")]
    [Min(0.02f)] public float jumpTakeoffSeconds = 0.08f;
    [Tooltip("触地、缓冲、恢复三帧的播放时间；再次起跳可立即打断。")]
    [Min(0.02f)] public float jumpLandingSeconds = 0.2f;
    [Tooltip("竖直速度绝对值低于此值时显示最高点姿势。")]
    [Min(0.01f)] public float jumpApexSpeed = 1.2f;
    [Tooltip("单张走向立绘的显示高度；相机 Size 为 5 时，2.4 占画面高度的 24%。只调整外观。")]
    [Min(0.1f)] public float routeArtworkHeight = 2.4f;
    public int LaneIndex { get; private set; }
    public float LaneSpacing => GetLaneVisualOffset(1) - GetLaneVisualOffset(0);
    public float LaneOffsetY => GetLaneVisualOffset(LaneIndex);
    public JourneyLaneRails LaneRays
    {
        get
        {
            var rails = JourneyLaneRails.Instance;
            return rails != null && rails.gameObject.scene == gameObject.scene && rails.IsConfigured ? rails : null;
        }
    }
    public float GetLaneVisualOffset(int lane)
    {
        var rays = LaneRays;
        var course = Journey != null ? Journey.Course : null;
        return rays != null && course != null ? rays.Height(lane) - course.GroundTop : lane * laneSpacing;
    }
    public float GetLaneHeight(int lane)
    {
        var rays = LaneRays;
        if (rays != null) return rays.Height(lane);
        return (Journey != null && Journey.Course != null ? Journey.Course.GroundTop : 0) + lane * laneSpacing;
    }
    public bool DebugInvulnerable { get; set; }
    Transform visualRoot;
    GameObject routeVisual;
    SpriteRenderer originalRenderer;
    Sprite originalSprite;
    SpriteRenderer animatedSource;
    bool routeAppearanceActive, useRouteAnimator, useArtworkAnimator;
    RuntimeAnimatorController originalAnimator;
    Vector3 originalSpriteScale;
    Vector3 visualBasePosition;
    Vector3 originalVisualPosition, originalSpritePosition;
    int laneFrom, laneTo, queuedLane = -1;
    float laneElapsed, laneDuration, slideElapsed = -1, activeSlideDuration;
    float slideRequestedAt = -100;
    bool touchSlidePressed;
    float nextAttackAt;
    bool exitRun, beforeExitTrigger;
    float beforeExitGravity;
    static readonly int ActionPhaseId = Animator.StringToHash("ActionPhase");
    static readonly int ActionProgressId = Animator.StringToHash("ActionProgress");
    bool supportsArtworkActions, supportsArtworkSlide;
    static readonly int JumpPhaseId = Animator.StringToHash("JumpPhase");
    static readonly int JumpStartId = Animator.StringToHash("Base Layer.JumpStart");
    bool supportsArtworkJump, artworkAirborne, hasStarted;
    float artworkJumpAt = -100, artworkLandedAt = -100;
    LifeJourneySession Journey => LifeJourneySession.Instance;

    bool Active => Journey == null || !Journey.IsStageScene || Journey.IsPlaying;

    void Awake()
    {
        Instance = this;
        if (GetComponent<JourneyPlayerFoley>() == null) gameObject.AddComponent<JourneyPlayerFoley>();
        body = GetComponent<Rigidbody2D>();
        capsule = GetComponent<CapsuleCollider2D>();
        animator = GetComponentInChildren<Animator>();
        animatedSource = GetComponentInChildren<SpriteRenderer>();
        if (animatedSource != null)
        {
            originalSprite = animatedSource.sprite;
            visualRoot = new GameObject("Lane Visual").transform;
            visualRoot.SetParent(transform, false);
            originalRenderer = new GameObject("Character Artwork").AddComponent<SpriteRenderer>();
            originalRenderer.transform.SetParent(visualRoot, false);
            originalRenderer.sharedMaterial = animatedSource.sharedMaterial;
            originalRenderer.sortingLayerID = animatedSource.sortingLayerID;
            originalRenderer.sortingOrder = animatedSource.sortingOrder;
            animatedSource.enabled = false;
            CopyAnimatedAppearance();
            originalSpriteScale = originalRenderer.transform.localScale;
            originalSpritePosition = originalRenderer.transform.localPosition;
            visualBasePosition = originalVisualPosition = Vector3.zero;
        }
        originalAnimator = animator != null ? animator.runtimeAnimatorController : null;
        standingSize = capsule.size;
        standingOffset = capsule.offset;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        if (defaultArtwork != null)
            SetRouteAppearance(defaultArtwork, null, null);
    }

    void Start()
    {
        Profile = Journey != null && Journey.IsStageScene ? Journey.Profile : null;
        if (Profile != null)
        {
            moveSpeed = Profile.moveSpeed;
            sprintSpeed = Profile.canSprint ? Profile.sprintSpeed : Profile.moveSpeed;
            jumpForce = Profile.jumpForce;
            doubleJumpSpeed = Profile.canDoubleJump ? Profile.doubleJumpForce : 0;
            readyAt = Time.time;
        }
        else
            readyAt = Time.time + DelayTimeBeforeMove;
        if (groundLayer.value == 0)
            groundLayer = 1 << 9;
        SetDebugAllSkills(Journey != null && Journey.GetComponent<JourneyDebugTools>() != null
            && Journey.GetComponent<JourneyDebugTools>().AllSkillsUnlocked);
        hasStarted = true;
    }

    public void SetDebugAllSkills(bool enabled)
    {
        DebugAllSkillsUnlocked = JourneyDebugTools.Available && enabled;
        canDoubleJump = CanDoubleJump && (IsGrounded || DebugAllSkillsUnlocked);
    }

    void OnDisable() => ClearInput();

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (!Active)
        {
            ClearInput();
            if (useArtworkAnimator && animator != null)
                animator.SetBool("IsRun", false);
            return;
        }

        if (Journey != null && Journey.IsStageExiting)
        {
            stopped = sprinting = false;
            if (animator != null) animator.SetBool("IsRun", true);
            return;
        }
        stopped = touchStop || Input.GetKey(KeyCode.Z) || Time.time < readyAt;
        if (Input.GetKeyDown(KeyCode.X) || touchAttack) { touchAttack = false; TryAttack(); }
        sprinting = CanSprint && !stopped && (touchSprint || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        if (Input.GetKeyDown(KeyCode.Space)) RequestJump();
        if (touchJump)
        {
            jumpRequestedAt = Time.time;
            touchJump = false;
        }

        if (Input.GetKeyDown(KeyCode.Tab)) ToggleLane();
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) SetLane(1);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) SetLane(0);
        bool crawl = !DebugAllSkillsUnlocked && Profile != null && Profile.stage == LifeStage.Infancy;
        if (Input.GetKeyDown(KeyCode.C) || touchSlidePressed) RequestSlide();
        touchSlidePressed = false;
        UpdateActions(crawl);
        if (animator != null)
            animator.SetBool("IsRun", !stopped && (!crawl || artworkReferenceHeight > 0)
                && (!useArtworkAnimator || (!WaitingForBoss && (!IsSliding || crawl) && !IsSlideActionActive)));
    }

    void FixedUpdate()
    {
        if (!Active)
            return;
        if (Journey != null && Journey.IsStageExiting) { body.velocity = new Vector2(moveSpeed, 0); return; }
        JourneyLaneHazard.RefreshPlayerCollisions(this);
        var filter = new ContactFilter2D();
        filter.SetLayerMask(groundLayer.value | (1 << 8));
        filter.useTriggers = false;
        int hitCount = capsule.Cast(Vector2.down, filter, groundHits, 0.08f);
        IsGrounded = false;
        for (int i = 0; i < hitCount; i++)
            if (groundHits[i].normal.y > 0.5f && IsSupportingGround(groundHits[i].collider))
            {
                IsGrounded = true;
                break;
            }

        if (IsGrounded && body.velocity.y <= 0.1f)
        {
            groundedAt = Time.time;
            jumpedSinceGrounded = false;
            canDoubleJump = CanDoubleJump;
        }

        body.velocity = new Vector2(CurrentSpeed, body.velocity.y);
        if (CanJump && Time.time - jumpRequestedAt <= jumpBufferTime)
        {
            if (!jumpedSinceGrounded && Time.time - groundedAt <= coyoteTime && (!IsSliding || CanStandUp()))
            {
                slideElapsed = -1;
                SetSlide(false);
                UpdateActionAnimator();
                body.velocity = new Vector2(CurrentSpeed, EffectiveJumpForce);
                JourneyAudio.Play("Jump");
                JourneyControlTutorial.ReportPerformed(JourneyTutorialAction.Jump);
                jumpedSinceGrounded = true;
                groundedAt = -100;
                jumpRequestedAt = -100;
                BeginArtworkJump();
            }
            else if (!IsGrounded && canDoubleJump && EffectiveDoubleJumpForce > 0 && (!IsSliding || CanStandUp()))
            {
                slideElapsed = -1;
                SetSlide(false);
                UpdateActionAnimator();
                body.velocity = new Vector2(CurrentSpeed, EffectiveDoubleJumpForce);
                JourneyAudio.Play("DoubleJump");
                JourneyControlTutorial.ReportPerformed(JourneyTutorialAction.Jump);
                canDoubleJump = false;
                jumpRequestedAt = -100;
                BeginArtworkJump();
            }
        }

        UpdateArtworkJump();

        if (Journey != null && Journey.Course != null && transform.position.y < Journey.Course.GroundTop - 7)
            HitHazard();
    }

    void BeginArtworkJump()
    {
        if (!supportsArtworkJump) return;
        artworkAirborne = true;
        artworkJumpAt = Time.time;
        artworkLandedAt = -100;
        animator.SetInteger(JumpPhaseId, 1);
        // Also restart takeoff on a double jump or a buffered jump during landing.
        animator.Play(JumpStartId, 0, 0);
    }

    void UpdateArtworkJump()
    {
        if (!supportsArtworkJump || animator == null || !animator.enabled) return;
        bool onGround = IsGrounded && body.velocity.y <= 0.1f;
        int phase = 0;
        if (!onGround)
        {
            artworkAirborne = true;
            artworkLandedAt = -100;
            phase = Time.time - artworkJumpAt < jumpTakeoffSeconds ? 1
                : Mathf.Abs(body.velocity.y) <= jumpApexSpeed ? 3
                : body.velocity.y > 0 ? 2 : 4;
        }
        else
        {
            if (artworkAirborne)
            {
                artworkAirborne = false;
                artworkLandedAt = Time.time;
            }
            if (!IsSliding && Time.time - artworkLandedAt < jumpLandingSeconds) phase = 5;
        }
        animator.SetInteger(JumpPhaseId, phase);
        // The clips retain all landing/takeoff frames when designers tune their duration.
        animator.SetFloat("JumpTakeoffRate", 0.08f / Mathf.Max(0.02f, jumpTakeoffSeconds));
        animator.SetFloat("JumpLandingRate", 0.2f / Mathf.Max(0.02f, jumpLandingSeconds));
        UpdateActionAnimator();
    }

    public void RequestSlide()
    {
        if (Active && CanSlide && !IsSlideActionActive) slideRequestedAt = Time.time;
    }

    void UpdateActions(bool crawl)
    {
        if (!IsSlideActionActive && !IsChangingLane && !crawl && CanSlide && IsGrounded && body.velocity.y <= 0.1f
            && Time.time - slideRequestedAt <= 0.8f)
        {
            slideRequestedAt = -100;
            slideElapsed = 0;
            activeSlideDuration = Mathf.Max(0.3f, slideDuration);
            JourneyAudio.Play("Slide");
            JourneyControlTutorial.ReportPerformed(JourneyTutorialAction.Slide);
            artworkLandedAt = -100;
        }
        if (IsSlideActionActive)
        {
            float next = slideElapsed + Time.deltaTime;
            // Hold the last low pose under a ceiling. Recovery never expands into a solid.
            float recoverAt = activeSlideDuration * (8f / 12);
            if (next >= recoverAt && !CanStandUp()) next = recoverAt - 0.0001f;
            slideElapsed = next;
            if (slideElapsed >= activeSlideDuration) slideElapsed = -1;
        }
        float slideProgress = IsSlideActionActive ? slideElapsed / activeSlideDuration : 0;
        SetSlide(crawl || (IsSlideActionActive && slideProgress >= 2f / 12 && slideProgress < 9f / 12));

        if (IsChangingLane)
        {
            laneElapsed = Mathf.Min(laneDuration, laneElapsed + Time.deltaTime);
            if (laneElapsed >= laneDuration * 0.5f && LaneIndex != laneTo)
            {
                LaneIndex = laneTo;
                JourneyControlTutorial.ReportPerformed(laneTo == 1 ? JourneyTutorialAction.SwipeUp : JourneyTutorialAction.SwipeDown);
                JourneyLaneHazard.RefreshPlayerCollisions(this);
            }
            if (laneElapsed >= laneDuration) IsChangingLane = false;
        }
        if (!IsChangingLane && !IsSlideActionActive && queuedLane >= 0)
        {
            int requested = queuedLane;
            queuedLane = -1;
            SetLane(requested);
        }
        UpdateActionAnimator();
    }

    bool CanStandUp()
    {
        // Check the additional upper half only; triggers and other-lane platforms do not block recovery.
        var filter = new ContactFilter2D();
        filter.SetLayerMask(groundLayer.value | (1 << 8));
        filter.useTriggers = false;
        Vector2 center = transform.TransformPoint(standingOffset + Vector2.up * standingSize.y * 0.25f);
        Vector2 scale = transform.lossyScale;
        Vector2 size = new Vector2(standingSize.x * Mathf.Abs(scale.x) * 0.95f, standingSize.y * Mathf.Abs(scale.y) * 0.48f);
        int count = Physics2D.OverlapBox(center, size, transform.eulerAngles.z, filter, headroomHits);
        if (count == headroomHits.Length) return false;
        for (int i = 0; i < count; i++)
        {
            var other = headroomHits[i];
            if (other == null || other.attachedRigidbody == body) continue;
            var hazard = other.GetComponentInParent<JourneyLaneHazard>();
            if (hazard != null && hazard.OwnsCollider(other) && !hazard.CanSupport(LaneIndex)) continue;
            return false;
        }
        return true;
    }

    void UpdateActionAnimator()
    {
        if (!supportsArtworkActions || animator == null || !animator.enabled) return;
        // Airborne poses have priority; lane motion still completes during a jump.
        bool airborne = supportsArtworkJump && animator.GetInteger(JumpPhaseId) >= 1 && animator.GetInteger(JumpPhaseId) <= 4;
        int phase = IsSlideActionActive && supportsArtworkSlide ? 3 : IsChangingLane && !airborne ? (laneTo == 0 ? 1 : 2) : 0;
        animator.SetInteger(ActionPhaseId, phase);
        animator.SetFloat(ActionProgressId, phase == 3 ? Mathf.Clamp01(slideElapsed / activeSlideDuration)
            : IsChangingLane ? Mathf.Clamp01(laneElapsed / laneDuration) : 0);
    }

    bool IsSupportingGround(Collider2D other)
    {
        if (other == null) return false;
        var obstacle = other.GetComponentInParent<JourneyLaneHazard>();
        return obstacle != null && obstacle.OwnsCollider(other)
            ? obstacle.CanSupport(LaneIndex)
            : (groundLayer.value & (1 << other.gameObject.layer)) != 0;
    }

    void SetSlide(bool slide)
    {
        if (slide == IsSliding)
            return;
        IsSliding = slide;
        capsule.size = slide ? new Vector2(standingSize.x, standingSize.y * 0.5f) : standingSize;
        capsule.offset = slide ? standingOffset + Vector2.down * standingSize.y * 0.25f : standingOffset;
        if (animator != null)
            animator.SetBool("IsSlide", slide);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.GetComponentInParent<JourneyLaneHazard>() != null) return;
        if (collision.gameObject.CompareTag("Obstacle") || collision.gameObject.CompareTag("Hole"))
            HitHazard();
    }

    public void HitHazard()
    {
        if (Journey != null && Journey.IsStageExiting) return;
        if (!Active || DebugInvulnerable || Time.time < invulnerableUntil)
            return;
        if (Journey != null && Journey.Events.Routes.TryProtect())
        {
            JourneyAudio.Play("Player_Hit");
            invulnerableUntil = Time.time + 1.5f;
            return;
        }
        if (protectedOnce)
        {
            JourneyAudio.Play("Player_Hit");
            protectedOnce = false;
            invulnerableUntil = Time.time + 1.5f;
            if (healthText != null)
                healthText.text = "×1";
            return;
        }

        defeated = true;
        if (Journey != null && Journey.IsStageScene)
            Journey.Die();
        else if (GameOverUI.Instance != null)
            GameOverUI.Instance.GameOver();
    }

    public void SetTouchStop(bool value)
    {
        touchStop = value;
    }

    public void SetTouchSprint(bool value)
    {
        touchSprint = value;
    }

    public void SetTouchSlide(bool value)
    {
        if (value && !CanSlide) return;
        if (value && !touchSlide) touchSlidePressed = true;
        touchSlide = value;
    }

    public void SetTouchAttack(bool value)
    {
        touchAttack = value;
    }

    public void RequestJump()
    {
        if (Active && CanJump)
            touchJump = true;
    }

    public void TryAttack()
    {
        var boss = Journey != null ? Journey.Boss : null;
        if (!Active || Journey == null || Journey.IsStageExiting || boss == null || !boss.CanTakeHit || Time.time < nextAttackAt) return;
        nextAttackAt = Time.time + Mathf.Max(.1f, Journey.Settings.attackCooldown);
        boss.TakeHit(Mathf.Max(1, damage));
    }

    public void BeginStageExitRun()
    {
        if (exitRun) return;
        ClearInput();
        slideElapsed = -1;
        SetSlide(false);
        IsChangingLane = false;
        exitRun = true;
        beforeExitGravity = body.gravityScale;
        beforeExitTrigger = capsule.isTrigger;
        float feet = transform.position.y-capsule.bounds.min.y;
        if (Journey != null && Journey.Course != null)
            transform.position = new Vector3(transform.position.x, Journey.Course.GroundTop+feet+.02f, transform.position.z);
        capsule.isTrigger = true;
        body.gravityScale = 0;
        body.velocity = new Vector2(moveSpeed, 0);
    }

    public void CancelStageExitRun()
    {
        if (!exitRun) return;
        exitRun = false;
        capsule.isTrigger = beforeExitTrigger;
        body.gravityScale = beforeExitGravity;
    }

    public void ClearInput()
    {
        touchStop = touchSprint = touchSlide = touchJump = touchAttack = false;
        touchSlidePressed = false;
        slideRequestedAt = -100;
        stopped = true;
        sprinting = false;
        jumpRequestedAt = -100;
    }

    public void FreezeBody()
    {
        ClearInput();
        body.velocity = Vector2.zero;
    }

    public void UpdateSpeed(float amount)
    {
        // Pickups cannot undo aging or the six-stage speed curve.
        if (Profile == null)
            moveSpeed = Mathf.Max(0.1f, moveSpeed + amount);
    }

    public void SetProtected(bool value)
    {
        protectedOnce = value;
        maximumHealth = value ? 2 : 1;
        if (healthText != null)
            healthText.text = value ? "×2" : "×1";
    }

    public void UpdateDamage(int amount)
    {
        if (Profile == null)
            damage += amount;
    }

    public void UpdateEnergy(int amount)
    {
        energy += amount;
        if (energyText != null)
            energyText.text = "×" + energy;
    }

    public void ToggleLane() => SetLane(1 - (queuedLane >= 0 ? queuedLane : TargetLane));

    public void SetLane(int lane)
    {
        if (!Active) return;
        lane = Mathf.Clamp(lane, 0, 1);
        var lesson = lane == 1 ? JourneyTutorialAction.SwipeUp : JourneyTutorialAction.SwipeDown;
        if (!JourneyControlTutorial.Allows(lesson)) return;
        if (IsChangingLane || IsSlideActionActive) { queuedLane = lane; return; }
        if (lane == LaneIndex) { JourneyControlTutorial.ReportPerformed(lesson); return; }
        laneFrom = LaneIndex;
        laneTo = lane;
        laneElapsed = 0;
        laneDuration = Mathf.Max(0.2f, laneChangeSeconds);
        IsChangingLane = true;
        JourneyAudio.Play(lane == 0 ? "Lane_Near" : "Lane_Far");
        UpdateActionAnimator();
    }

    void LateUpdate()
    {
        if (animatedSource != null && (!routeAppearanceActive || useRouteAnimator)) CopyAnimatedAppearance();
        if (visualRoot != null)
        {
            // First/last two frames are anticipation/recovery. The middle eight move between the rays.
            float progress = IsChangingLane ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1f / 6, 5f / 6, laneElapsed / laneDuration)) : 1;
            float height = IsChangingLane ? Mathf.Lerp(GetLaneVisualOffset(laneFrom), GetLaneVisualOffset(laneTo), progress) : LaneOffsetY;
            visualRoot.localPosition = visualBasePosition + Vector3.up * height;
        }
    }

    void CopyAnimatedAppearance()
    {
        if (originalRenderer == null || animatedSource == null) return;
        animatedSource.enabled = false;
        originalRenderer.sprite = animatedSource.sprite;
        originalRenderer.flipX = animatedSource.flipX;
        originalRenderer.flipY = animatedSource.flipY;
        originalRenderer.color = animatedSource.color;
        if (useArtworkAnimator)
        {
            ApplyArtworkLayout(originalRenderer.sprite);
            return;
        }
        originalRenderer.transform.localPosition = transform.InverseTransformPoint(animatedSource.transform.position);
        originalRenderer.transform.rotation = animatedSource.transform.rotation;
        Vector3 sourceScale = animatedSource.transform.lossyScale, rootScale = transform.lossyScale;
        originalRenderer.transform.localScale = new Vector3(sourceScale.x / rootScale.x, sourceScale.y / rootScale.y, sourceScale.z / rootScale.z);
    }

    public void SetRouteAppearance(Sprite sprite, RuntimeAnimatorController controller, GameObject prefab)
    {
        if (sprite == null && controller == null && prefab == null)
            sprite = defaultArtwork;
        useArtworkAnimator = sprite != null && sprite == defaultArtwork && controller == null && prefab == null;
        if (useArtworkAnimator)
        {
            if (defaultArtworkAnimator == null)
                defaultArtworkAnimator = Resources.Load<RuntimeAnimatorController>("JourneyArt/BoyLocomotion");
            controller = defaultArtworkAnimator;
            useArtworkAnimator = controller != null;
        }
        if (routeVisual != null) { routeVisual.SetActive(false); Destroy(routeVisual); }
        if (originalRenderer == null) return;
        routeAppearanceActive = sprite != null || controller != null || prefab != null;
        useRouteAnimator = controller != null && prefab == null;
        originalRenderer.transform.localPosition = originalSpritePosition;
        visualBasePosition = originalVisualPosition;
        originalRenderer.enabled = prefab == null;
        if (animator != null)
        {
            animator.runtimeAnimatorController = controller != null ? controller : originalAnimator;
            animator.enabled = prefab == null && (sprite == null || controller != null);
            if (useArtworkAnimator && animatedSource != null)
                animatedSource.sprite = sprite;
        }
        supportsArtworkJump = false;
        supportsArtworkActions = false;
        supportsArtworkSlide = false;
        if (useArtworkAnimator && animator != null && animator.runtimeAnimatorController != null)
            foreach (var parameter in animator.parameters)
            {
                if (parameter.nameHash == JumpPhaseId && parameter.type == AnimatorControllerParameterType.Int)
                    supportsArtworkJump = animator.HasState(0, JumpStartId);
                if (parameter.nameHash == ActionPhaseId && parameter.type == AnimatorControllerParameterType.Int)
                {
                    supportsArtworkActions = true;
                    supportsArtworkSlide = animator.HasState(0, Animator.StringToHash("Base Layer.Slide"));
                }
            }
        artworkAirborne = false;
        artworkJumpAt = artworkLandedAt = -100;
        if (supportsArtworkJump)
        {
            animator.SetInteger(JumpPhaseId, 0);
            // If an appearance is reapplied in midair, retain its physical jump phase.
            if (hasStarted && Active) UpdateArtworkJump();
        }
        UpdateActionAnimator();
        originalRenderer.sprite = sprite != null ? sprite : originalSprite;
        originalRenderer.transform.localScale = originalSpriteScale;
        if (sprite != null && prefab == null && (controller == null || useArtworkAnimator))
        {
            ApplyArtworkLayout(sprite);
        }
        if (prefab != null)
        {
            routeVisual = Instantiate(prefab, visualRoot, false);
            // Appearance prefabs are visual only. They cannot add a second player or physical body.
            foreach (var component in routeVisual.GetComponentsInChildren<Collider2D>(true)) component.enabled = false;
            foreach (var component in routeVisual.GetComponentsInChildren<Rigidbody2D>(true)) component.simulated = false;
            foreach (var component in routeVisual.GetComponentsInChildren<MonoBehaviour>(true)) component.enabled = false;
        }
    }

    void ApplyArtworkLayout(Sprite sprite)
    {
        if (sprite == null) return;
        if (useArtworkAnimator && (artworkReferenceHeight > 0 || sprite.name.StartsWith("BoyJump_", System.StringComparison.Ordinal)
            || sprite.name.StartsWith("BoyLaneNear_", System.StringComparison.Ordinal)
            || sprite.name.StartsWith("BoyLaneFar_", System.StringComparison.Ordinal)
            || sprite.name.StartsWith("BoySlide_", System.StringComparison.Ordinal)))
        {
            // Action frames share a fixed PPU and a foot-level pivot. Scale from the
            // standing reference, never from a crouched or tucked pose's bounds.
            float referenceHeight = artworkReferenceHeight > 0 ? artworkReferenceHeight : defaultArtwork != null ? defaultArtwork.bounds.size.y : 2.64f;
            float jumpScale = Mathf.Max(0.1f, routeArtworkHeight) / Mathf.Max(0.01f, referenceHeight);
            originalRenderer.transform.localScale = new Vector3(Mathf.Sign(originalSpriteScale.x) * jumpScale, jumpScale, 1);
            var jumpPosition = originalSpritePosition;
            jumpPosition.y = standingOffset.y - standingSize.y * 0.5f;
            originalRenderer.transform.localPosition = jumpPosition;
            return;
        }
        // Use the same height and ground anchor for the illustration and every run frame.
        float height = Mathf.Max(0.1f, routeArtworkHeight);
        float targetScale = height / Mathf.Max(0.01f, sprite.bounds.size.y);
        originalRenderer.transform.localScale = new Vector3(Mathf.Sign(originalSpriteScale.x) * targetScale, targetScale, 1);
        var position = originalSpritePosition;
        position.y = standingOffset.y - standingSize.y * 0.5f - sprite.bounds.min.y * targetScale;
        originalRenderer.transform.localPosition = position;
    }
}
