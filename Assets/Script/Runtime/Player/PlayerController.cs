using System.Collections.Generic;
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
    [HideInInspector] public float doubleJumpSpeed; // Legacy serialized field; double jump is retired.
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
    public TextMeshProUGUI healthText;
    public bool IsGrounded { get; private set; }
    public JourneyStrollerTrack GroundedStrollerTrack { get; private set; }
    public bool IsFallingFromStrollerTrack { get; private set; }
    JourneyStrollerTrack crawlingStrollerTrack;
    Vector2 strollerGroundNormal = Vector2.up;
    bool strollerLaneSupportChanged;
    float crawlingTrackElevation, strollerFallElapsed;
    // Expose the existing one-hit life and optional legacy protection without changing damage rules.
    public int CurrentHealth => defeated || (Journey != null && (Journey.State == JourneyState.Dying || Journey.State == JourneyState.Dead)) ? 0 : 1 + (protectedOnce ? 1 : 0);
    public int MaxHealth => maximumHealth;
    int maximumHealth = 1;
    bool defeated;
    [Header("受击闪烁反馈")]
    [Min(.1f), Tooltip("护盾消耗或测试免伤期间命中后的闪烁秒数，默认1.5秒。")]
    public float shieldBreakBlinkSeconds = 1.5f;
    [Min(.02f), Tooltip("明暗切换间隔；0.1秒对应每秒5次完整闪烁。")]
    public float shieldBreakBlinkInterval = .1f;
    [Range(0, 1), Tooltip("闪烁暗帧的透明度。")]
    public float shieldBreakDimAlpha = .2f;
    float shieldBlinkRemaining, shieldBlinkElapsed;
    readonly List<SpriteRenderer> shieldBlinkRenderers = new List<SpriteRenderer>();
    readonly Dictionary<SpriteRenderer, float> shieldBlinkOriginalAlpha = new Dictionary<SpriteRenderer, float>();
    public bool IsSliding { get; private set; }
    public LifeStageProfile Profile { get; private set; }
    public float CurrentSpeed => Journey != null && Journey.IsStageExiting ? moveSpeed : stopped || WaitingForBoss ? 0
        : MountedStroller != null ? MountedStroller.MovementSpeed : (sprinting ? EffectiveSprintSpeed : moveSpeed);
    public JourneyStrollerRide MountedStroller { get; private set; }
    public Transform LaneVisualRoot => visualRoot != null ? visualRoot : transform;
    public float FootLocalY => standingOffset.y - standingSize.y * .5f;
    public bool CanSprint => Profile == null || Profile.canSprint;
    public bool IsSprinting => sprinting;
    public float SprintCooldownRemaining => Mathf.Max(0, sprintReadyAt - Time.time);
    public bool CanDoubleJump => false;
    public bool HasSlideAbility => MountedStroller == null && (Profile == null || Profile.canSlide);
    public bool CanSlide => HasSlideAbility && JourneyControlTutorial.Allows(JourneyTutorialAction.Slide);
    public bool CanJump => MountedStroller == null && EffectiveJumpForce > 0 && JourneyControlTutorial.Allows(JourneyTutorialAction.Jump);
    public float EffectiveJumpForce => jumpForce;
    public float EffectiveSprintSpeed => sprintSpeed;

    bool WaitingForBoss => Journey != null && Journey.Encounter != null && transform.position.x >= Journey.Encounter.MovementLimit;
    public float Gravity => Mathf.Abs(Physics2D.gravity.y * body.gravityScale);

    Rigidbody2D body;
    CapsuleCollider2D capsule;
    Animator animator;
    Vector2 standingSize, standingOffset;
    readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
    readonly Collider2D[] headroomHits = new Collider2D[32];
    bool stopped, sprinting, sprintPressConsumed, protectedOnce;
    float sprintReadyAt;
    bool touchStop, touchSprint, touchSlide, touchJump, touchAttack;
    public bool DebugInvulnerable { get; set; }
    public bool DebugObstacleNoclip { get; private set; }
    bool originalObstacleExcluded;

    public void SetDebugObstacleNoclip(bool enabled)
    {
        if (DebugObstacleNoclip == enabled) return;
        var box = GetComponent<CapsuleCollider2D>();
        if (box != null)
        {
            if (enabled) originalObstacleExcluded = (box.excludeLayers.value & (1 << 8)) != 0;
            int mask = box.excludeLayers.value;
            box.excludeLayers = enabled || originalObstacleExcluded ? mask | (1 << 8) : mask & ~(1 << 8);
        }
        DebugObstacleNoclip = enabled;
        JourneyLaneHazard.RefreshPlayerCollisions(this);
    }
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
    Transform visualRoot;
    GameObject routeVisual;
    SpriteRenderer originalRenderer;
    Sprite originalSprite;
    SpriteRenderer animatedSource;
    bool routeAppearanceActive, useRouteAnimator, useArtworkAnimator;
    float routeReferenceHeight;
    RuntimeAnimatorController originalAnimator;
    Vector3 originalSpriteScale;
    Vector3 visualBasePosition;
    Vector3 originalVisualPosition, originalSpritePosition;
    int laneFrom, laneTo, queuedLane = -1;
    float laneElapsed, laneDuration, slideElapsed = -1, activeSlideDuration;
    float slideRequestedAt = -100;
    bool touchSlidePressed;
    float nextAttackAt;
    public SpriteRenderer SkillRenderer => originalRenderer;
    bool exitRun, beforeExitTrigger;
    bool farewellActive, farewellWalking, beforeFarewellSimulation;
    AnimatorUpdateMode beforeFarewellAnimatorMode;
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
            readyAt = Time.time;
        }
        else
            readyAt = Time.time + DelayTimeBeforeMove;
        if (groundLayer.value == 0)
            groundLayer = 1 << 9;
        hasStarted = true;
    }



    void OnDisable()
    {
        RestoreShieldBlink();
        shieldBlinkRemaining = 0;
        ClearInput();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (farewellActive)
        {
            if (animator != null) animator.SetBool("IsRun", farewellWalking);
            return;
        }
        if (!Active)
        {
            ClearInput();
            if (useArtworkAnimator && animator != null)
                animator.SetBool("IsRun", false);
            return;
        }

        if (Journey != null && Journey.IsStageExiting)
        {
            stopped = false;
            StopSprint();
            if (animator != null) animator.SetBool("IsRun", true);
            return;
        }
        stopped = touchStop || Input.GetKey(KeyCode.Z) || Time.time < readyAt;
        if (Input.GetKeyDown(KeyCode.X) || touchAttack) { touchAttack = false; TryAttack(); }
        UpdateSprint();
        if (Input.GetKeyDown(KeyCode.Space)) RequestJump();
        if (touchJump)
        {
            jumpRequestedAt = Time.time;
            touchJump = false;
        }

        if (Input.GetKeyDown(KeyCode.Tab)) ToggleLane();
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) SetLane(1);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) SetLane(0);
        bool crawl = MountedStroller == null && Profile != null && Profile.stage == LifeStage.Infancy;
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
        if (strollerLaneSupportChanged)
        {
            strollerLaneSupportChanged = false;
            ClearInfantRampEntryOverlap(filter);
        }
        int hitCount = capsule.Cast(Vector2.down, filter, groundHits, 0.08f);
        IsGrounded = false;
        GroundedStrollerTrack = null;
        float strollerGroundDistance = float.PositiveInfinity;
        for (int i = 0; i < hitCount; i++)
            if (groundHits[i].normal.y > 0.5f && IsSupportingGround(groundHits[i].collider))
            {
                IsGrounded = true;
                var strollerTrack = groundHits[i].collider.GetComponentInParent<JourneyStrollerTrack>();
                if (strollerTrack != null && groundHits[i].distance < strollerGroundDistance)
                {
                    GroundedStrollerTrack = strollerTrack;
                    strollerGroundNormal = groundHits[i].normal;
                    strollerGroundDistance = groundHits[i].distance;
                }
            }

        if (IsGrounded && body.velocity.y <= 0.1f)
        {
            groundedAt = Time.time;
            jumpedSinceGrounded = false;
        }

        UpdateCrawlingTrackFall();
        if (!Active) return;
        if (GroundedStrollerTrack != null && !IsFallingFromStrollerTrack
            && (MountedStroller == null || !MountedStroller.HasCrashed))
        {
            // Preserve authored horizontal speed on the physical ramp. Setting only X
            // makes the collision solver project it down to a fraction of that speed.
            float slope = -strollerGroundNormal.x / Mathf.Max(.1f, strollerGroundNormal.y);
            body.velocity = new Vector2(CurrentSpeed, CurrentSpeed * slope
                - Physics2D.gravity.y * body.gravityScale * Time.fixedDeltaTime);
        }
        else body.velocity = new Vector2(CurrentSpeed, body.velocity.y);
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
        }

        UpdateArtworkJump();

        if (Journey != null && Journey.Course != null && transform.position.y < Journey.Course.GroundTop - 7)
            HitHazard();
    }

    void UpdateCrawlingTrackFall()
    {
        if (MountedStroller != null || Profile == null || Profile.stage != LifeStage.Infancy
            || Journey == null || Journey.Course == null)
        {
            crawlingStrollerTrack = null;
            IsFallingFromStrollerTrack = false;
            strollerFallElapsed = 0;
            return;
        }
        float elevation = transform.position.y + FootLocalY - Journey.Course.GroundTop;
        if (!IsFallingFromStrollerTrack && GroundedStrollerTrack != null)
        {
            crawlingStrollerTrack = GroundedStrollerTrack;
            crawlingTrackElevation = Mathf.Max(0, elevation);
        }
        if (crawlingStrollerTrack == null) return;
        float x = crawlingStrollerTrack.LocalX(transform.position);
        if (!IsFallingFromStrollerTrack)
        {
            if (x > crawlingStrollerTrack.exitX || x < crawlingStrollerTrack.entryX - .5f)
            { crawlingStrollerTrack = null; return; }
            if (crawlingTrackElevation > .3f
                && (!crawlingStrollerTrack.SupportsLane(x, LaneIndex)
                    || (IsGrounded && GroundedStrollerTrack == null && elevation < .3f)))
            {
                IsFallingFromStrollerTrack = true;
                strollerFallElapsed = 0;
            }
        }
        if (!IsFallingFromStrollerTrack) return;
        strollerFallElapsed += Time.fixedDeltaTime;
        bool landed = strollerFallElapsed > .1f && IsGrounded && GroundedStrollerTrack != crawlingStrollerTrack;
        if (!landed && strollerFallElapsed < .65f) return;
        HitHazard();
        if (CurrentHealth > 0)
        {
            crawlingStrollerTrack = null;
            IsFallingFromStrollerTrack = false;
        }
    }

    void BeginArtworkJump()
    {
        if (!supportsArtworkJump) return;
        artworkAirborne = true;
        artworkJumpAt = Time.time;
        artworkLandedAt = -100;
        animator.SetInteger(JumpPhaseId, 1);
        // Restart takeoff when a buffered jump interrupts landing.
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
        if (Active && CanSlide && !IsSlideActionActive)
        {
            Journey?.UI?.ControlTutorial?.AcceptButtonInput(JourneyTutorialAction.Slide);
            slideRequestedAt = Time.time;
        }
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
                strollerLaneSupportChanged = laneFrom == 1 && laneTo == 0 && MountedStroller == null
                    && Profile != null && Profile.stage == LifeStage.Infancy;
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
        // Check the additional upper half, including lethal overhead triggers.
        // A slide must not recover into a beam just because its collider is a trigger.
        var filter = new ContactFilter2D();
        filter.SetLayerMask(groundLayer.value | (1 << 8));
        filter.useTriggers = true;
        Vector2 center = transform.TransformPoint(standingOffset + Vector2.up * standingSize.y * 0.25f);
        Vector2 scale = transform.lossyScale;
        Vector2 size = new Vector2(standingSize.x * Mathf.Abs(scale.x) * 0.95f, standingSize.y * Mathf.Abs(scale.y) * 0.48f);
        int count = Physics2D.OverlapBox(center, size, transform.eulerAngles.z, filter, headroomHits);
        if (count == headroomHits.Length) return false;
        for (int i = 0; i < count; i++)
        {
            var other = headroomHits[i];
            if (other == null || other.attachedRigidbody == body) continue;
            if (DebugObstacleNoclip && (other.gameObject.layer == 8 || other.GetComponentInParent<JourneyLaneHazard>() != null)) continue;
            var strollerTrack = other.GetComponentInParent<JourneyStrollerTrack>();
            if (strollerTrack != null && strollerTrack.IgnoresCollisionWith(this)) continue;
            var hazard = other.GetComponentInParent<JourneyLaneHazard>();
            if (hazard != null && hazard.OwnsCollider(other))
            {
                if (!hazard.isActiveAndEnabled || hazard.IsSuppressed || !hazard.AffectsLane(LaneIndex)) continue;
            }
            else if (other.isTrigger) continue; // Pickups and event volumes never hold a crouch.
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
        var strollerTrack = other.GetComponentInParent<JourneyStrollerTrack>();
        if (strollerTrack != null && strollerTrack.IgnoresCollisionWith(this)) return false;
        var obstacle = other.GetComponentInParent<JourneyLaneHazard>();
        if (DebugObstacleNoclip && (obstacle != null || other.gameObject.layer == 8)) return false;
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
        if (!Active || DebugObstacleNoclip || Time.time < invulnerableUntil)
            return;
        if (DebugInvulnerable)
        {
            // Continuous contact must not restart the first blink frame every update.
            if (shieldBlinkRemaining <= 0) BeginShieldBreakBlink();
            return;
        }
        if (Journey != null && Journey.Events.Routes.TryProtect())
        {
            JourneyAudio.Play("Player_Hit");
            invulnerableUntil = Time.time + 1.5f;
            BeginShieldBreakBlink();
            return;
        }
        if (protectedOnce)
        {
            JourneyAudio.Play("Player_Hit");
            protectedOnce = false;
            invulnerableUntil = Time.time + 1.5f;
            BeginShieldBreakBlink();
            if (healthText != null)
                healthText.text = "×1";
            return;
        }

        defeated = true;
        if (Journey != null && Journey.IsStageScene)
            Journey.Die();
    }

    public void SetTouchStop(bool value)
    {
        touchStop = value;
    }

    public void SetTouchSprint(bool value)
    {
        touchSprint = value;
    }

    void UpdateSprint()
    {
        bool held = touchSprint || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (sprinting && (!held || stopped || !CanSprint)) StopSprint();
        if (!held) sprintPressConsumed = false;
        else if (!sprintPressConsumed)
        {
            sprintPressConsumed = true;
            if (CanSprint && !stopped && SprintCooldownRemaining <= 0) sprinting = true;
        }
    }

    void StopSprint()
    {
        if (!sprinting) return;
        sprinting = false;
        sprintReadyAt = Time.time + Mathf.Max(0, Profile != null ? Profile.sprintCooldownSeconds : 0);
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
        {
            Journey?.UI?.ControlTutorial?.AcceptButtonInput(JourneyTutorialAction.Jump);
            touchJump = true;
        }
    }

    public void TryAttack()
    {
        var tutorial = Journey != null && Journey.UI != null ? Journey.UI.ControlTutorial : null;
        if (tutorial != null && tutorial.CurrentStep != JourneyTutorialAction.None) return;
        if (Profile != null && Profile.stage == LifeStage.Childhood && !JourneyControlTutorial.Allows(JourneyTutorialAction.Skill)) return;
        TryAttackBoss();
    }

    public bool CanAttackBoss => Active && Journey != null && !Journey.IsStageExiting
        && Journey.Boss != null && Journey.Boss.CanTakeHit && Time.time >= nextAttackAt;

    public bool TryAttackBoss()
    {
        if (!CanAttackBoss) return false;
        var skill = GetComponent<JourneyPlayerSkill>();
        if (skill == null) skill = gameObject.AddComponent<JourneyPlayerSkill>();
        if (skill.IsCasting) return false;
        var debugTools = Journey.GetComponent<JourneyDebugTools>();
        int attackDamage = debugTools != null && debugTools.DamageCheatEnabled ? 20 : Mathf.Max(1, damage);
        if (!skill.Begin(this, Journey, attackDamage)
            && !Journey.Boss.TryTakeHit(attackDamage)) return false;
        nextAttackAt = Time.time + Mathf.Max(.1f, Journey.Settings.attackCooldown);
        return true;
    }

    public void BeginStageExitRun()
    {
        if (exitRun) return;
        ClearInput();
        slideElapsed = -1;
        SetSlide(false);
        IsChangingLane = false;
        queuedLane = -1;
        artworkAirborne = false;
        artworkJumpAt = artworkLandedAt = -100;
        GetComponent<JourneyPlayerSkill>()?.Cancel();
        if (animator != null && animator.enabled)
        {
            if (supportsArtworkJump) animator.SetInteger(JumpPhaseId, 0);
            UpdateActionAnimator();
            animator.SetBool("IsRun", true);
            if (animator.HasState(0, Animator.StringToHash("Base Layer.Run")))
                animator.Play("Base Layer.Run", 0, 0);
        }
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

    // The farewell freezes world time but keeps the authored character animation and foot layout.
    public void BeginFarewellWalk()
    {
        if (farewellActive) return;
        BeginStageExitRun();
        FreezeBody();
        farewellActive = farewellWalking = true;
        beforeFarewellSimulation = body.simulated;
        body.simulated = false;
        if (animator != null)
        {
            beforeFarewellAnimatorMode = animator.updateMode;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.SetBool("IsRun", true);
        }
    }

    public void StopFarewellWalk() => farewellWalking = false;

    public void EndFarewellWalk()
    {
        if (!farewellActive) return;
        farewellActive = farewellWalking = false;
        body.simulated = beforeFarewellSimulation;
        if (animator != null) animator.updateMode = beforeFarewellAnimatorMode;
        CancelStageExitRun();
        FreezeBody();
    }

    public void ClearInput()
    {
        StopSprint();
        touchStop = touchSprint = touchSlide = touchJump = touchAttack = false;
        touchSlidePressed = false;
        slideRequestedAt = -100;
        stopped = true;
        sprintPressConsumed = true;
        jumpRequestedAt = -100;
    }

    public void FreezeBody()
    {
        ClearInput();
        body.velocity = Vector2.zero;
    }



    public void SetProtected(bool value)
    {
        protectedOnce = value;
        maximumHealth = value ? 2 : 1;
        if (healthText != null)
            healthText.text = value ? "×2" : "×1";
    }





    public void ToggleLane() => SetLane(1 - (queuedLane >= 0 ? queuedLane : TargetLane));

    public void SetLane(int lane)
    {
        if (!Active) return;
        lane = Mathf.Clamp(lane, 0, 1);
        var lesson = lane == 1 ? JourneyTutorialAction.SwipeUp : JourneyTutorialAction.SwipeDown;
        if (!JourneyControlTutorial.Allows(lesson)) return;
        if (IsChangingLane || IsSlideActionActive) { queuedLane = lane; return; }
        Journey?.UI?.ControlTutorial?.AcceptLaneInput(lesson);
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
        RestoreShieldBlink();
        if (animatedSource != null && (!routeAppearanceActive || useRouteAnimator)) CopyAnimatedAppearance();
        if (visualRoot != null)
        {
            // First/last two frames are anticipation/recovery. The middle eight move between the rays.
            float progress = IsChangingLane ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1f / 6, 5f / 6, laneElapsed / laneDuration)) : 1;
            float height = IsChangingLane ? Mathf.Lerp(GetLaneVisualOffset(laneFrom), GetLaneVisualOffset(laneTo), progress) : LaneOffsetY;
            // Crawl and occupied-car art share the same overhead lane projection.
            // Only compensate while actually supported by an authored stroller ramp.
            if (MountedStroller == null && crawlingStrollerTrack != null)
            {
                // The Rigidbody interpolates its Transform between physics steps.
                // Cancel that rendered height here, rather than subtracting the
                // older FixedUpdate sample and exposing a repeating vertical jump.
                if (!IsFallingFromStrollerTrack && Journey != null && Journey.Course != null)
                    crawlingTrackElevation = Mathf.Max(0, transform.position.y + FootLocalY - Journey.Course.GroundTop);
                height -= crawlingTrackElevation;
            }
            visualRoot.localPosition = visualBasePosition + Vector3.up * height;
        }
        if (MountedStroller != null && originalRenderer != null) originalRenderer.enabled = false;
        ApplyShieldBlink();
    }

    void BeginShieldBreakBlink()
    {
        shieldBlinkRemaining = shieldBreakBlinkSeconds;
        shieldBlinkElapsed = 0;
    }

    void RestoreShieldBlink()
    {
        foreach (var entry in shieldBlinkOriginalAlpha)
        {
            if (entry.Key == null) continue;
            var color = entry.Key.color;
            color.a = entry.Value;
            entry.Key.color = color;
        }
        shieldBlinkOriginalAlpha.Clear();
    }

    void ApplyShieldBlink()
    {
        if (shieldBlinkRemaining <= 0) return;
        if (Active)
        {
            shieldBlinkRemaining -= Time.deltaTime;
            shieldBlinkElapsed += Time.deltaTime;
        }
        if (shieldBlinkRemaining <= 0 || defeated) return;
        if (Mathf.FloorToInt(shieldBlinkElapsed / Mathf.Max(.02f, shieldBreakBlinkInterval)) % 2 != 0) return;
        LaneVisualRoot.GetComponentsInChildren(false, shieldBlinkRenderers);
        foreach (var renderer in shieldBlinkRenderers)
        {
            if (renderer == null || !renderer.enabled) continue;
            var color = renderer.color;
            shieldBlinkOriginalAlpha[renderer] = color.a;
            color.a *= shieldBreakDimAlpha;
            renderer.color = color;
        }
    }

    public bool BeginStrollerRide(JourneyStrollerRide ride)
    {
        if (ride == null || MountedStroller != null || IsFallingFromStrollerTrack || !Active || Profile == null || Profile.stage != LifeStage.Infancy) return false;
        ClearInput();
        stopped = false;
        slideElapsed = -1;
        SetSlide(false);
        capsule.size = ride.colliderSize;
        capsule.offset = new Vector2(standingOffset.x, FootLocalY + ride.colliderSize.y * .5f);
        MountedStroller = ride;
        JourneyLaneHazard.RefreshPlayerCollisions(this);
        AlignBoardedStrollerToTrack(ride.Track);
        ClearStrollerSupportOverlap(ride.Track != null ? ride.Track : GroundedStrollerTrack, float.PositiveInfinity);
        if (originalRenderer != null) originalRenderer.enabled = false;
        if (routeVisual != null) routeVisual.SetActive(false);
        Journey?.UI?.ControlTutorial?.RefreshPresentation();
        return true;
    }

    void AlignBoardedStrollerToTrack(JourneyStrollerTrack track)
    {
        if (track == null) return;
        // Boarding can now happen underneath a deck: use its real top surface,
        // rather than letting the solver eject a newly enabled capsule sideways.
        var supports = track.GetComponentsInChildren<Collider2D>();
        float top = float.NegativeInfinity, bottom = float.PositiveInfinity;
        Physics2D.SyncTransforms();
        foreach (var support in supports)
            if (support.enabled && !support.isTrigger && IsSupportingGround(support))
            { top = Mathf.Max(top, support.bounds.max.y); bottom = Mathf.Min(bottom, support.bounds.min.y); }
        if (float.IsNegativeInfinity(top)) return;
        var origin = new Vector2(body.position.x, top + 1);
        foreach (var hit in Physics2D.RaycastAll(origin, Vector2.down, top - bottom + 2, 1 << 8))
        {
            if (hit.collider.GetComponentInParent<JourneyStrollerTrack>() != track
                || hit.normal.y <= .5f || !IsSupportingGround(hit.collider)) continue;
            float lift = hit.point.y + .015f - (body.position.y + FootLocalY);
            if (lift > 0) body.position += Vector2.up * lift;
            Physics2D.SyncTransforms();
            break;
        }
    }

    void ClearInfantRampEntryOverlap(ContactFilter2D filter)
    {
        if (IsFallingFromStrollerTrack || MountedStroller != null || GroundedStrollerTrack != null || crawlingStrollerTrack != null) return;
        var course = Journey != null ? Journey.Course : null;
        if (course == null || Mathf.Abs(body.position.y + FootLocalY - course.GroundTop) > .1f) return;
        int count = capsule.OverlapCollider(filter, headroomHits);
        for (int i = 0; i < count; i++)
        {
            var support = headroomHits[i];
            var track = support.GetComponentInParent<JourneyStrollerTrack>();
            if (track == null || !IsSupportingGround(support)) continue;
            float entryX = track.transform.TransformPoint(new Vector3(track.entryX, 0, 0)).x;
            // A lane switch can enable the ramp while the baby is already a
            // fraction into its toe. Only step onto that short entrance region;
            // this must never lift a baby from underneath the elevated deck.
            if (body.position.x < entryX || body.position.x > entryX + capsule.bounds.size.x) continue;
            float maxLift = capsule.bounds.size.y + capsule.bounds.extents.x;
            ClearStrollerSupportOverlap(track, maxLift);
            break;
        }
    }

    void ClearStrollerSupportOverlap(JourneyStrollerTrack track, float maxLift)
    {
        if (track == null) return;
        var supports = track.GetComponentsInChildren<Collider2D>();
        // A wider capsule reaches farther into an uphill surface even with the
        // same feet height. Clear that overlap vertically before the solver can
        // push the newly boarded car backwards. The overhead art cancels height.
        for (int pass = 0; pass < 3; pass++)
        {
            bool lifted = false;
            foreach (var support in supports)
            {
                if (!support.enabled || support.isTrigger || !IsSupportingGround(support)) continue;
                var distance = capsule.Distance(support);
                float normalY = Mathf.Abs(distance.normal.y);
                if (!distance.isValid || !distance.isOverlapped || normalY <= .5f) continue;
                float lift = (-distance.distance + .002f) / normalY;
                if (lift > maxLift) continue;
                body.position += Vector2.up * lift;
                maxLift -= lift;
                lifted = true;
            }
            if (!lifted) break;
        }
    }

    public void EndStrollerRide(JourneyStrollerRide ride)
    {
        if (MountedStroller != ride) return;
        MountedStroller = null;
        JourneyLaneHazard.RefreshPlayerCollisions(this);
        capsule.size = standingSize;
        capsule.offset = standingOffset;
        if (Profile != null && Profile.stage == LifeStage.Infancy) SetSlide(true);
        if (originalRenderer != null) originalRenderer.enabled = routeVisual == null;
        if (routeVisual != null) routeVisual.SetActive(true);
        Journey?.UI?.ControlTutorial?.RefreshPresentation();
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

    public void SetRouteAppearance(Sprite sprite, RuntimeAnimatorController controller, GameObject prefab, float referenceHeight = 0)
    {
        routeReferenceHeight = Mathf.Max(0, referenceHeight);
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
            // Dedicated form controllers use the same fixed-canvas action protocol as the
            // base artwork. Drive their jump/lane/slide states and preserve foot anchoring.
            if (!useArtworkAnimator && sprite != null && controller != null && prefab == null)
            {
                bool hasJump = false, hasAction = false;
                foreach (var parameter in animator.parameters)
                {
                    hasJump |= parameter.nameHash == JumpPhaseId && parameter.type == AnimatorControllerParameterType.Int;
                    hasAction |= parameter.nameHash == ActionPhaseId && parameter.type == AnimatorControllerParameterType.Int;
                }
                useArtworkAnimator = hasJump && hasAction;
            }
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
        float formReferenceHeight = routeReferenceHeight > 0 ? routeReferenceHeight : artworkReferenceHeight;
        if (useArtworkAnimator && (formReferenceHeight > 0 || sprite.name.StartsWith("BoyJump_", System.StringComparison.Ordinal)
            || sprite.name.StartsWith("BoyLaneNear_", System.StringComparison.Ordinal)
            || sprite.name.StartsWith("BoyLaneFar_", System.StringComparison.Ordinal)
            || sprite.name.StartsWith("BoySlide_", System.StringComparison.Ordinal)))
        {
            // Action frames share a fixed PPU and a foot-level pivot. Scale from the
            // standing reference, never from a crouched or tucked pose's bounds.
            float referenceHeight = formReferenceHeight > 0 ? formReferenceHeight : defaultArtwork != null ? defaultArtwork.bounds.size.y : 2.64f;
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
