using System.Collections.Generic;
using UnityEngine;

// One lane warning followed by a Boss rush, a shadow obstacle, or a moving water projectile.
public class JourneyDemonAttack : MonoBehaviour
{
    public bool IsDangerous => dashDangerous || (hitbox != null && hitbox.enabled) || HasLiveProjectile;
    public int LaneIndex => strike.lane;
    public bool IsProjectileAttack => strike.projectile;
    public bool IsPaperSpray => strike.paperSpray;
    public bool IsPaperRain => paperRain;
    public bool IsSignSummon => signSummon != null && signSummon.enabled;
    public float SkillVisualOffsetY => SkillVisualOffsetForLane(strike.lane);
    public float SkillVisualOffsetForLane(int lane) => lane == 0 && definition != null ? definition.skillVisualOffsetY : 0;
    public bool IsTurningPaperSpray => strike.paperSpray && paperSpray != null && paperSpray.turnTwice;
    public int CurrentPaperLane => paperSpray != null ? paperSpray.LaneForShot(Mathf.Max(0, emittedPapers - 1), strike.lane) : strike.lane;
    public int CompletedPaperTurns => paperSpray != null ? paperSpray.SegmentForShot(Mathf.Max(0, emittedPapers - 1)) : 0;
    public bool IsLaneDash => strike.laneDash;
    public bool HasLiveProjectile => projectiles.Exists(projectile => projectile != null && projectile.IsDangerous)
        || papers.Exists(projectile => projectile != null && projectile.IsDangerous);
    public int EmittedPaperCount => emittedPapers;
    public bool HasPendingPaperEmission => strike.paperSpray && !finishingProjectile && paperSpray != null
        && paperSpray.projectilePrefab != null && emittedPapers < paperSpray.EmissionCount;
    public int WarningLaneIndex { get; private set; }
    public float WarningSeconds => warningSeconds;
    LifeJourneySession journey;
    JourneyDemonDefinition definition;
    JourneyDemonStrike strike;
    BoxCollider2D hitbox;
    SpriteRenderer visual;
    AnimationClip areaSkillAnimation;
    Transform body;
    Transform markerRoot;
    EnemySkillTelegraphView telegraph;
    readonly List<JourneyProjectile> projectiles = new List<JourneyProjectile>();
    readonly List<JourneyPaperProjectile> papers = new List<JourneyPaperProjectile>();
    BossPaperSpraySettings paperSpray;
    BossSignSummonSettings signSummon;
    bool paperRain;
    float rainSeconds;
    float rainScale = 1;
    float rainLaneDelay;
    readonly List<SpriteRenderer> rainSheets = new List<SpriteRenderer>();
    int emittedPapers;
    float bossAttackElapsed, projectileReleaseAt = -1;
    float elapsed, ground, warningSeconds, activeSeconds, markerOffsetX;
    bool fired, bossControlled, phaseActive, releaseReady;
    float warningProgress;
    bool dashDangerous, dashHitPlayer, finishingProjectile;
    readonly Collider2D[] dashHits = new Collider2D[32];

    public void Initialize(LifeJourneySession session, JourneyDemonDefinition settings, JourneyDemonStrike plan, float warningOverride = -1, float activeOverride = -1, bool controlledByBoss = false, BossPaperSpraySettings spraySettings = null, bool usePaperRain = false, float paperRainSeconds = 1, BossSignSummonSettings signs = null, float paperScale = 1, float rainInterval = 0)
    {
        journey = session;
        bossControlled = controlledByBoss;
        definition = settings;
        paperSpray = spraySettings;
        signSummon = signs;
        paperRain = usePaperRain && !plan.projectile && !plan.laneDash;
        rainSeconds = Mathf.Max(.1f, paperRainSeconds);
        rainScale = Mathf.Max(.1f, paperScale);
        rainLaneDelay = Mathf.Max(0, rainInterval) * plan.projectileOrder;
        if (!plan.projectile && !plan.laneDash && !IsSignSummon) plan.width *= Mathf.Max(.1f, settings.shadowWidthMultiplier);
        strike = plan;
        WarningLaneIndex = plan.lane;
        warningSeconds = warningOverride > 0 ? warningOverride : settings.warningSeconds;
        activeSeconds = activeOverride > 0 ? activeOverride : settings.activeSeconds;
        ground = session.Course.GroundTop;
        transform.position = new Vector3(plan.x, ground, 0);
        float laneY = LaneY;
        var warningPrefab = settings.skillTelegraphPrefab != null ? settings.skillTelegraphPrefab
            : Resources.Load<EnemySkillTelegraphView>("Combat/EnemySkillTelegraphLane");
        float warningWidth = plan.width;
        var targetPlayer = PlayerController.Instance;
        if (plan.projectile && targetPlayer != null)
        {
            // Projectiles cross the lane: warn along the visible firing corridor,
            // rather than marking the future shadow-obstacle position offscreen.
            float left = targetPlayer.transform.position.x - .5f;
            float right = journey.Boss != null ? journey.Boss.transform.position.x : plan.x + 4;
            right = Mathf.Max(right, targetPlayer.transform.position.x + 3.5f);
            warningWidth = right - left;
            markerOffsetX = (left + right) * .5f - plan.x;
        }
        if (warningPrefab != null)
        {
            telegraph = Instantiate(warningPrefab, transform, false);
            markerRoot = telegraph.transform;
            markerRoot.name = "Warning footprint - lane " + plan.lane;
            telegraph.ConfigureFootprint(warningWidth);
        }
        else
        {
            Debug.LogError("缺少敌方技能预警预制体：Resources/Combat/EnemySkillTelegraphLane", this);
            markerRoot = new GameObject("Warning footprint - lane " + plan.lane).transform;
            markerRoot.SetParent(transform, false);
        }
        markerRoot.localPosition = new Vector3(markerOffsetX, laneY + 0.08f, 0);
        if (!plan.projectile && !plan.laneDash)
        {
            body = new GameObject("Shadow body").transform;
            body.SetParent(transform, false);
            body.localPosition = new Vector3(0, plan.height * 0.5f, 0);
            hitbox = body.gameObject.AddComponent<BoxCollider2D>();
            hitbox.size = new Vector2(plan.width, plan.height);
            hitbox.isTrigger = true;
            hitbox.enabled = false;
            body.gameObject.AddComponent<JourneyDemonHitbox>().Initialize(this);
            if (paperRain) CreatePaperRain();
            else
            {
            var art = new GameObject("Shadow visual");
            art.transform.SetParent(body, false);
            art.transform.localPosition = new Vector3(0, laneY, 0);
            visual = art.AddComponent<SpriteRenderer>();
            visual.sprite = IsSignSummon ? signSummon.sprite : session.Boss != null && session.Boss.Actor != null && session.Boss.Actor.CurrentForm != null
                ? session.Boss.Actor.CurrentForm.sprite : settings.sprite;
            var form = session.Boss != null && session.Boss.Actor != null ? session.Boss.Actor.CurrentForm : null;
            if (!IsSignSummon && form != null)
            {
                if (form.areaSkillSprite != null) visual.sprite = form.areaSkillSprite;
                areaSkillAnimation = form.areaSkillAnimation;
            }
            if (visual.sprite == null) visual.sprite = Resources.Load<Sprite>("JourneyArt/BossGhost");
            visual.sortingLayerID = SortingLayer.NameToID("item");
            visual.sortingOrder = LaneSortingOrder(strike.lane, 11, -1);
            Size(art.transform, visual.sprite, hitbox.size);
            }
        }
        RefreshLane();
        Apply();
    }

    float LaneY => LaneVisualOffset(strike.lane) + SkillVisualOffsetY;
    float LaneVisualOffset(int lane) => PlayerController.Instance != null ? PlayerController.Instance.GetLaneVisualOffset(lane) : lane * 1.25f;

    // The player currently uses item / order 0. More distant attacks go below
    // that actor while same-lane and foreground attacks retain their own order.
    internal static int LaneSortingOrder(int attackLane, int foregroundOrder, int behindOrder)
    {
        var player = PlayerController.Instance;
        return player != null && attackLane > player.LaneIndex ? behindOrder : foregroundOrder;
    }

    void LateUpdate() => RefreshLane();

    // A live Boss supplies one authoritative phase clock. Independent uses retain
    // the original timer, including editor tools that instantiate attacks alone.
    public void SetBossPhase(float progress, bool attacking, bool canRelease, float attackElapsed = 0)
    {
        if (!bossControlled || finishingProjectile || journey == null || !journey.IsPlaying) return;
        warningProgress = attacking ? 1 : Mathf.Clamp01(progress);
        phaseActive = attacking;
        releaseReady = canRelease;
        bossAttackElapsed = attackElapsed;
        RefreshLane();
        Apply();
    }

    float ProjectileSpawnX
    {
        get
        {
            float x = journey != null && journey.Boss != null ? journey.Boss.transform.position.x : strike.x + 4;
            var player = PlayerController.Instance;
            return player != null ? Mathf.Max(x, player.transform.position.x + 3.5f) : x;
        }
    }

    void RefreshLane()
    {
        if (telegraph != null && (strike.projectile || strike.laneDash) && PlayerController.Instance != null)
        {
            // Warn across the entire visible target lane; the target stays locked.
            var camera = Camera.main;
            float halfWidth = camera != null ? camera.orthographicSize * camera.aspect : 8;
            float cameraX = camera != null ? camera.transform.position.x : PlayerController.Instance.transform.position.x;
            float left = cameraX - halfWidth;
            float right = cameraX + halfWidth;
            markerOffsetX = (left + right) * .5f - transform.position.x;
            telegraph.ConfigureFootprint(right - left);
        }
        if (markerRoot != null)
        {
            Vector2 offset = telegraph != null ? telegraph.GroundOffset(WarningLaneIndex) : new Vector2(0, .08f);
            markerRoot.localPosition = new Vector3(markerOffsetX + offset.x, LaneVisualOffset(WarningLaneIndex) + offset.y + SkillVisualOffsetForLane(WarningLaneIndex), 0);
        }
        if (visual != null)
        {
            float growthOffset = IsSignSummon && hitbox != null ? hitbox.offset.y : 0;
            visual.transform.localPosition = new Vector3(0, LaneY + growthOffset, 0);
            visual.sortingOrder = LaneSortingOrder(strike.lane, 11, -1);
        }
        if (telegraph != null) telegraph.RefreshLaneSorting(WarningLaneIndex);
    }

    // Let an emitted shot finish crossing after the Boss starts recovering.
    // Keep its owner alive for lane/hit filtering and for explicit cancellation.
    public void FinishProjectilePhase()
    {
        finishingProjectile = true;
        if (markerRoot != null) markerRoot.gameObject.SetActive(false);
    }

    void Update()
    {
        projectiles.RemoveAll(projectile => projectile == null);
        papers.RemoveAll(projectile => projectile == null);
        if (finishingProjectile)
        {
            if (!HasLiveProjectile) { gameObject.SetActive(false); Destroy(gameObject); }
            return;
        }
        if (journey == null || !journey.IsPlaying || bossControlled) return;
        elapsed += Time.deltaTime;
        if (elapsed >= warningSeconds + activeSeconds)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }
        Apply();
    }

    void Apply()
    {
        bool phaseStarted = bossControlled ? phaseActive : elapsed >= warningSeconds;
        float projectileTime = bossControlled ? bossAttackElapsed : elapsed - warningSeconds;
        if (strike.projectile && phaseStarted && projectileReleaseAt < 0 && (!bossControlled || releaseReady))
            projectileReleaseAt = projectileTime;
        bool shotReady = projectileReleaseAt >= 0 && projectileTime >= projectileReleaseAt
            + strike.projectileOrder * Mathf.Max(.1f, definition.projectileIntervalSeconds);
        bool active = strike.laneDash ? dashDangerous
            : phaseStarted && (!strike.projectile || fired || shotReady);
        float signTime = projectileTime - (IsSignSummon ? strike.projectileOrder * signSummon.laneIntervalSeconds : 0);
        if (IsSignSummon) active = phaseStarted && signTime >= 0 && signTime < signSummon.activeSeconds;
        float rainTime = projectileTime - rainLaneDelay;
        if (paperRain) active = active && rainTime >= 0 && rainTime < rainSeconds;
        if (hitbox != null) hitbox.enabled = active;
        if (paperRain) UpdatePaperRain(rainTime, active);
        if (visual != null && areaSkillAnimation != null)
        {
            areaSkillAnimation.SampleAnimation(visual.gameObject,
                active ? Mathf.Repeat(Mathf.Max(0, projectileTime), Mathf.Max(.01f, areaSkillAnimation.length)) : 0);
            Size(visual.transform, visual.sprite, new Vector2(strike.width, strike.height));
        }
        if (visual != null)
            visual.color = new Color(definition.tint.r, definition.tint.g, definition.tint.b, active ? 0.92f : 0.15f);
        if (IsSignSummon && visual != null)
        {
            visual.enabled = active;
            float growth = active ? Mathf.SmoothStep(0, 1, signTime / signSummon.riseSeconds) : 0;
            Size(visual.transform, visual.sprite, new Vector2(strike.width, strike.height * growth));
            visual.transform.localPosition = new Vector3(0, LaneY - strike.height * (1 - growth) * .5f, 0);
            hitbox.size = new Vector2(strike.width, strike.height * growth);
            hitbox.offset = new Vector2(0, -strike.height * (1 - growth) * .5f);
            hitbox.enabled = active && growth > .1f;
        }
        // Each lane gets the same warning lead; the second lane starts one shot interval later.
        float warningElapsed = bossControlled ? (phaseActive ? warningSeconds + bossAttackElapsed
            : warningProgress * warningSeconds) : elapsed;
        float laneWarningElapsed = warningElapsed - (strike.projectile
            ? strike.projectileOrder * Mathf.Max(.1f, definition.projectileIntervalSeconds)
            : IsSignSummon ? strike.projectileOrder * signSummon.laneIntervalSeconds : paperRain ? rainLaneDelay : 0);
        bool showWarning = !strike.projectile || (laneWarningElapsed > 0 && !active);
        if (IsSignSummon) showWarning = laneWarningElapsed >= 0 && (!phaseStarted || signTime < 0);
        if (paperRain) showWarning = laneWarningElapsed >= 0 && (!phaseStarted || rainTime < 0);
        if (markerRoot != null) markerRoot.gameObject.SetActive(showWarning);
        if (telegraph != null) telegraph.SetWarning(laneWarningElapsed / Mathf.Max(.01f, warningSeconds), active);
        if (active && !strike.projectile && !strike.laneDash && !fired)
        {
            fired = true;
            JourneyAudio.Play("Shadow_Stretch");
        }
        if (active && strike.paperSpray && paperSpray != null && paperSpray.projectilePrefab != null)
        {
            if (!fired) { fired = true; JourneyAudio.Play("Shadow_Stretch"); }
            // Use the phase clock, not render frames. Slow frames catch up; pause cannot advance it.
            while (emittedPapers < paperSpray.EmissionCount
                && projectileTime - projectileReleaseAt >= paperSpray.ShotTime(emittedPapers))
            {
                var boss = journey.Boss;
                Bounds bounds = boss != null && boss.Actor != null && boss.Actor.Presentation != null
                    ? boss.Actor.Presentation.VisibleBounds : new Bounds(new Vector3(ProjectileSpawnX, ground + 2, 0), Vector3.one);
                var mouth = new Vector2(Mathf.LerpUnclamped(bounds.min.x, bounds.max.x, paperSpray.mouthAnchor.x),
                    Mathf.LerpUnclamped(bounds.min.y, bounds.max.y, paperSpray.mouthAnchor.y)) + paperSpray.mouthOffset;
                var paper = Instantiate(paperSpray.projectilePrefab, transform);
                int lane = paperSpray.LaneForShot(emittedPapers, strike.lane);
                paper.name = "ExamPaper_" + emittedPapers + "_Lane" + lane;
                paper.Initialize(journey, this, lane, mouth, paperSpray, emittedPapers++);
                papers.Add(paper);
            }
        }
        if (IsTurningPaperSpray && active)
        {
            // Announce only the next of the two count-based boundaries. Emitted paper
            // keeps its own lane; switching the nozzle never retargets old projectiles.
            showWarning = false;
            float sinceRelease = projectileTime - projectileReleaseAt;
            for (int segment = 1; segment <= 2; segment++)
            {
                int boundary = paperSpray.FirstShotOfSegment(segment);
                if (emittedPapers > boundary) continue;
                float remaining = paperSpray.ShotTime(boundary) - sinceRelease;
                if (remaining >= 0 && remaining <= paperSpray.turnWarningSeconds)
                {
                    WarningLaneIndex = paperSpray.LaneForShot(boundary, strike.lane);
                    showWarning = true;
                    if (telegraph != null) telegraph.SetWarning(1 - remaining / paperSpray.turnWarningSeconds, false);
                }
                break;
            }
            if (markerRoot != null) markerRoot.gameObject.SetActive(showWarning);
            RefreshLane();
        }
        if (active && strike.projectile && !strike.paperSpray && !fired)
        {
            fired = true;
            var shot = new GameObject("Boss water projectile - lane " + strike.lane);
            shot.transform.SetParent(transform, false);
            shot.transform.position = new Vector3(ProjectileSpawnX, ground + 0.65f, 0);
            var projectile = shot.AddComponent<JourneyProjectile>();
            var sprite = definition.projectileSprite != null ? definition.projectileSprite : Resources.Load<Sprite>("JourneyArt/BossWater");
            projectile.Initialize(journey, this, sprite, strike.lane, strike.projectileSpeed, strike.height);
            projectiles.Add(projectile);
        }
        if (journey != null && journey.UI != null && (showWarning || active))
        {
            string lane = (strike.paperSpray ? CurrentPaperLane : strike.lane) == 0 ? "近道" : "远道";
            if (strike.laneDash)
            {
                journey.UI.SetHazardHint(lane + (dashDangerous ? "突袭中 · 换道躲避"
                    : fired ? "突袭结束 · 安全返回" : "突袭前摇 · 换道躲避"), .3f);
                return;
            }
            if (strike.paperSpray)
            {
                journey.UI.SetHazardHint(IsTurningPaperSpray && active
                    ? (showWarning ? (WarningLaneIndex == 0 ? "即将转向近道" : "即将转向远道")
                        : lane + "试卷连喷 · 已转向" + CompletedPaperTurns + "/2次")
                    : lane + (active ? "试卷连喷 · 换道躲避" : "试卷蓄力中 · 离开标记跑道"), .3f);
                return;
            }
            if (IsSignSummon)
            {
                journey.UI.SetHazardHint(lane + (active ? "路牌长出 · 换道或跳跃" : "路牌召唤预警 · 两道间隔1秒"), .3f);
                return;
            }
            journey.UI.SetHazardHint(strike.projectile
                ? (active ? lane + "水弹 · 跳跃或换道躲避" : lane + "水弹蓄力中 · 两道先后发射")
                : lane + (active ? (paperRain ? "试卷雨 · 换道避开落点" : "有阴影 · 换到另一跑道") : "红色范围蓄力中 · 换道避开"), 0.3f);
        }
    }

    void CreatePaperRain()
    {
        var prefab = Resources.Load<JourneyPaperProjectile>("Combat/ExamPaperProjectile");
        var source = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
        if (source == null || source.sprite == null)
            Debug.LogError("试卷雨缺少 ExamPaperProjectile 的试卷图片。", this);
        for (int i = 0; i < 32; i++)
        {
            var sheet = new GameObject("RainPaper_" + i).AddComponent<SpriteRenderer>();
            sheet.transform.SetParent(transform, false);
            sheet.sprite = source != null ? source.sprite : null;
            sheet.sortingLayerID = SortingLayer.NameToID("item");
            float height = (.28f + (i % 4) * .035f) * rainScale;
            float scale = sheet.sprite != null ? height / sheet.sprite.bounds.size.y : 1;
            sheet.transform.localScale = Vector3.one * scale;
            sheet.enabled = false;
            rainSheets.Add(sheet);
        }
    }

    void UpdatePaperRain(float time, bool active)
    {
        // One shared phase clock: sheets and damage stop together; pause freezes both.
        // Pre-spaced streams fill the entire warned column from the first active frame.
        for (int i = 0; i < rainSheets.Count; i++)
        {
            var sheet = rainSheets[i];
            sheet.enabled = active;
            if (!active) continue;
            float seed = i * 2.399963f;
            float fall = Mathf.Repeat(time * 1.8f + i / (float)rainSheets.Count, 1);
            float x = Mathf.Sin(seed) * (strike.width * .5f - .2f);
            sheet.transform.localPosition = new Vector3(x, LaneY + strike.height * (1 - fall), 0);
            sheet.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 9 + seed) * 55);
            sheet.sortingOrder = LaneSortingOrder(strike.lane, 13, -1);
        }
    }

    // Query the entire interval travelled this rendered frame, on the shared
    // physics ground plane. This catches the player even when a fast rush skips
    // over them between physics ticks. Lane filtering remains authoritative.
    public void SweepLaneDash(float previousX, float currentX)
    {
        if (!strike.laneDash || journey == null || !journey.IsPlaying) return;
        dashDangerous = true;
        if (!fired) { fired = true; JourneyAudio.Play("Shadow_Stretch"); }
        var player = PlayerController.Instance;
        if (dashHitPlayer || player == null || player.LaneIndex != strike.lane) return;
        Vector2 center = new Vector2((previousX + currentX) * .5f, ground + strike.height * .5f);
        Vector2 size = new Vector2(Mathf.Abs(currentX - previousX) + strike.width, strike.height);
        int count = Physics2D.OverlapBoxNonAlloc(center, size, 0, dashHits, 1 << player.gameObject.layer);
        for (int i = 0; i < count; i++)
        {
            if (dashHits[i] == null || dashHits[i].GetComponentInParent<PlayerController>() != player) continue;
            dashHitPlayer = true;
            Touch(dashHits[i]);
            break;
        }
    }

    public void EndLaneDashDanger() { dashDangerous = false; }

    public void SetDashLane(int lane)
    {
        lane = Mathf.Clamp(lane, 0, 1);
        if (strike.lane != lane) dashHitPlayer = false;
        strike.lane = lane;
        WarningLaneIndex = lane;
        RefreshLane();
    }

    public void Touch(Collider2D other) => TouchProjectile(other, strike.lane);

    public void TouchProjectile(Collider2D other, int projectileLane)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (IsDangerous && journey != null && journey.IsPlaying && player != null && player.LaneIndex == projectileLane)
            player.HitHazard();
    }
    void OnDisable()
    {
        dashDangerous = false;
        if (hitbox != null) hitbox.enabled = false;
        foreach (var projectile in projectiles)
            if (projectile != null) projectile.gameObject.SetActive(false);
        foreach (var paper in papers)
            if (paper != null) paper.gameObject.SetActive(false);
    }
    static void Size(Transform target, Sprite sprite, Vector2 dimensions)
    {
        if (sprite != null)
            target.localScale = new Vector3(dimensions.x / Mathf.Max(0.01f, sprite.bounds.size.x), dimensions.y / Mathf.Max(0.01f, sprite.bounds.size.y), 1);
    }
}
