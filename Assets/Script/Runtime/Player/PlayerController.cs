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
    [HideInInspector]
    public int damage = 1;
    [HideInInspector]
    public int energy;
    [HideInInspector]
    public TextMeshProUGUI damageText, energyText, healthText;
    public bool IsGrounded { get; private set; }
    public bool IsSliding { get; private set; }
    public LifeStageProfile Profile { get; private set; }
    public float CurrentSpeed => stopped || WaitingForBoss ? 0 : (sprinting ? EffectiveSprintSpeed : moveSpeed);
    public bool DebugAllSkillsUnlocked { get; private set; }
    public bool CanSprint => DebugAllSkillsUnlocked || Profile == null || Profile.canSprint;
    public bool CanDoubleJump => DebugAllSkillsUnlocked || Profile == null || Profile.canDoubleJump;
    public bool CanSlide => DebugAllSkillsUnlocked || Profile == null || Profile.canSlide;
    public bool CanJump => EffectiveJumpForce > 0;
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
    bool stopped, sprinting, canDoubleJump, protectedOnce;
    bool touchStop, touchSprint, touchSlide, touchJump, touchAttack;
    float groundedAt = -100, jumpRequestedAt = -100, readyAt, invulnerableUntil;
    bool jumpedSinceGrounded;
    [Header("双跑道（物理共享地面，视觉前后错层）")]
    [Min(0.5f)] public float laneSpacing = 1.25f;
    public int LaneIndex { get; private set; }
    public float LaneSpacing => laneSpacing;
    public float LaneOffsetY => LaneIndex * laneSpacing;
    public bool DebugInvulnerable { get; set; }
    Transform visualRoot;
    GameObject routeVisual;
    SpriteRenderer originalRenderer;
    Sprite originalSprite;
    SpriteRenderer animatedSource;
    bool routeAppearanceActive, useRouteAnimator;
    RuntimeAnimatorController originalAnimator;
    Vector3 originalSpriteScale;
    Vector3 visualBasePosition;
    Vector3 originalVisualPosition, originalSpritePosition;
    float nextLaneAt;
    LifeJourneySession Journey => LifeJourneySession.Instance;

    bool Active => Journey == null || !Journey.IsStageScene || Journey.IsPlaying;

    void Awake()
    {
        Instance = this;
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
    }

    public void SetDebugAllSkills(bool enabled)
    {
        DebugAllSkillsUnlocked = (Application.isEditor || Debug.isDebugBuild) && enabled;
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
            return;
        }

        stopped = touchStop || Input.GetKey(KeyCode.Z) || Time.time < readyAt;
        sprinting = CanSprint && !stopped && (touchSprint || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        if (Input.GetKeyDown(KeyCode.Space) || touchJump)
        {
            jumpRequestedAt = Time.time;
            touchJump = false;
        }

        if (Input.GetKeyDown(KeyCode.Tab)) ToggleLane();
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) SetLane(1);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) SetLane(0);
        bool crawl = !DebugAllSkillsUnlocked && Profile != null && Profile.stage == LifeStage.Infancy;
        SetSlide(crawl || (CanSlide && IsGrounded && (touchSlide || Input.GetKey(KeyCode.C))));
        if (animator != null)
            animator.SetBool("IsRun", !stopped && !crawl);
    }

    void FixedUpdate()
    {
        if (!Active)
            return;
        var filter = new ContactFilter2D();
        filter.SetLayerMask(groundLayer);
        filter.useTriggers = false;
        int hitCount = capsule.Cast(Vector2.down, filter, groundHits, 0.08f);
        IsGrounded = false;
        for (int i = 0; i < hitCount; i++)
            if (groundHits[i].normal.y > 0.5f)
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
            if (!jumpedSinceGrounded && Time.time - groundedAt <= coyoteTime)
            {
                SetSlide(false);
                body.velocity = new Vector2(CurrentSpeed, EffectiveJumpForce);
                jumpedSinceGrounded = true;
                groundedAt = -100;
                jumpRequestedAt = -100;
            }
            else if (!IsGrounded && canDoubleJump && EffectiveDoubleJumpForce > 0)
            {
                body.velocity = new Vector2(CurrentSpeed, EffectiveDoubleJumpForce);
                canDoubleJump = false;
                jumpRequestedAt = -100;
            }
        }

        if (Journey != null && Journey.Course != null && transform.position.y < Journey.Course.GroundTop - 7)
            HitHazard();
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
        if (!Active || DebugInvulnerable || Time.time < invulnerableUntil)
            return;
        if (Journey != null && Journey.Events.Routes.TryProtect())
        {
            invulnerableUntil = Time.time + 1.5f;
            return;
        }
        if (protectedOnce)
        {
            protectedOnce = false;
            invulnerableUntil = Time.time + 1.5f;
            if (healthText != null)
                healthText.text = "×1";
            return;
        }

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
        touchSlide = value;
    }

    public void SetTouchAttack(bool value)
    {
        touchAttack = value;
    }

    public void RequestJump()
    {
        if (Active)
            touchJump = true;
    }

    // Legacy button compatibility; the player no longer attacks.
    public void TryAttack() { }

    public void ClearInput()
    {
        touchStop = touchSprint = touchSlide = touchJump = touchAttack = false;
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

    public void ToggleLane() => SetLane(1 - LaneIndex);

    public void SetLane(int lane)
    {
        if (!Active || Time.time < nextLaneAt) return;
        LaneIndex = Mathf.Clamp(lane, 0, 1);
        nextLaneAt = Time.time + 0.18f;
    }

    void LateUpdate()
    {
        if (animatedSource != null && (!routeAppearanceActive || useRouteAnimator)) CopyAnimatedAppearance();
        if (visualRoot != null)
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, visualBasePosition + Vector3.up * LaneOffsetY, 1 - Mathf.Exp(-20 * Time.unscaledDeltaTime));
    }

    void CopyAnimatedAppearance()
    {
        if (originalRenderer == null || animatedSource == null) return;
        animatedSource.enabled = false;
        originalRenderer.sprite = animatedSource.sprite;
        originalRenderer.flipX = animatedSource.flipX;
        originalRenderer.flipY = animatedSource.flipY;
        originalRenderer.color = animatedSource.color;
        originalRenderer.transform.localPosition = transform.InverseTransformPoint(animatedSource.transform.position);
        originalRenderer.transform.rotation = animatedSource.transform.rotation;
        Vector3 sourceScale = animatedSource.transform.lossyScale, rootScale = transform.lossyScale;
        originalRenderer.transform.localScale = new Vector3(sourceScale.x / rootScale.x, sourceScale.y / rootScale.y, sourceScale.z / rootScale.z);
    }

    public void SetRouteAppearance(Sprite sprite, RuntimeAnimatorController controller, GameObject prefab)
    {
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
        }
        originalRenderer.sprite = sprite != null ? sprite : originalSprite;
        originalRenderer.transform.localScale = originalSpriteScale;
        if (sprite != null)
        {
            float height = standingSize.y * 1.35f;
            var scale = originalRenderer.transform.localScale;
            float targetScale = height / Mathf.Max(0.01f, sprite.bounds.size.y);
            originalRenderer.transform.localScale = new Vector3(Mathf.Sign(scale.x) * targetScale, targetScale, 1);
            var position = originalRenderer.transform.localPosition;
            position.y = standingOffset.y - standingSize.y * 0.5f - sprite.bounds.min.y * targetScale;
            originalRenderer.transform.localPosition = position;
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
}
