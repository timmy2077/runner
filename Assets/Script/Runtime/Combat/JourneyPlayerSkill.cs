using UnityEngine;

// The actual rendered hand frame and release use one clock, independent of the locomotion Animator.
[DefaultExecutionOrder(400)]
public sealed class JourneyPlayerSkill : MonoBehaviour
{
    PlayerController player;
    LifeJourneySession session;
    JourneyBossController target;
    PlayerSkillDefinition skill;
    SpriteRenderer shot;
    float elapsed, flightElapsed;
    int damage, targetForm;
    bool released, hit;
    Vector3 origin;
    public bool IsCasting { get; private set; }
    public bool HasReleased => released;
    public bool HasHit => hit;
    public float Elapsed => elapsed;

    public bool Begin(PlayerController owner, LifeJourneySession journey, int amount)
    {
        if (IsCasting) return false;
        var settings = Resources.Load<PlayerSkillSettings>("Combat/PlayerSkills");
        var route = journey.Events != null ? journey.Events.Routes.CurrentRoute : null;
        var selected = settings != null && route != null ? settings.Find(route.routeId) : null;
        if (selected == null || selected.projectile == null || selected.frames == null || selected.frames.Length == 0)
            return false;
        player = owner; session = journey; target = journey.Boss; skill = selected;
        targetForm = target.Actor != null ? target.Actor.FormIndex : 0;
        damage = amount; elapsed = flightElapsed = 0; released = hit = false;
        IsCasting = true;
        return true;
    }

    bool ValidTarget => target != null && target.IsAlive && target.Actor != null
        && target.Actor.FormIndex == targetForm && !target.Actor.IsTransforming;

    void LateUpdate() => Advance(Time.deltaTime);

    public void Advance(float dt)
    {
        if (!IsCasting || dt < 0 || float.IsNaN(dt) || float.IsInfinity(dt)) return;
        if (session == null || !session.IsPlaying || session.IsStageExiting)
        {
            if (session == null || session.IsStageExiting || session.State == JourneyState.Dead || session.State == JourneyState.Dying) Cancel();
            if (IsCasting) ApplyPose();
            return;
        }
        if (!ValidTarget) { Cancel(); return; }
        float releaseAt = Mathf.Clamp(skill.releaseFrame, 0, skill.frames.Length - 1) * skill.frameSeconds;
        float previous = elapsed;
        elapsed += dt;
        var renderer = player.SkillRenderer;
        // Don't replace other route art: this component is selected by exact routeId.
        ApplyPose();
        var bounds = renderer != null ? renderer.bounds : new Bounds(player.transform.position, Vector3.one);
        Vector3 hand = new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, skill.handAnchor.x),
            Mathf.Lerp(bounds.min.y, bounds.max.y, skill.handAnchor.y), 0);
        if (!released && skill.flight == PlayerSkillFlight.Lob)
        {
            if (shot == null) CreateShot(renderer);
            shot.transform.position = hand;
            shot.transform.rotation = Quaternion.Euler(0, 0, -35);
        }
        if (!released && elapsed >= releaseAt)
        {
            released = true;
            origin = skill.flight == PlayerSkillFlight.Drop
                ? TargetPoint + Vector3.up * skill.dropHeight
                : hand;
            if (shot == null) CreateShot(renderer);
        }
        if (released && !hit)
        {
            // Carry fractional time across release; slow frames cannot delay or duplicate the shot.
            flightElapsed += elapsed - Mathf.Max(previous, releaseAt);
            float t = Mathf.Clamp01(flightElapsed / Mathf.Max(.05f, skill.flightSeconds));
            Vector3 end = TargetPoint;
            Vector3 position = Vector3.Lerp(origin, end, t);
            if (skill.flight == PlayerSkillFlight.Lob) position.y += 4 * skill.arcHeight * t * (1 - t);
            shot.transform.position = position;
            float angle = skill.flight == PlayerSkillFlight.Straight
                ? Mathf.Atan2(end.y-origin.y,end.x-origin.x)*Mathf.Rad2Deg : skill.spinDegrees * t;
            shot.transform.rotation = Quaternion.Euler(0, 0, angle);
            if (t >= 1)
            {
                hit = true;
                shot.gameObject.SetActive(false);
                Destroy(shot.gameObject); shot = null;
                target.TryTakeHit(damage);
            }
        }
        if (hit && elapsed >= skill.frames.Length * skill.frameSeconds) IsCasting = false;
    }

    void ApplyPose()
    {
        if (player != null && player.SkillRenderer != null && elapsed < skill.frames.Length * skill.frameSeconds)
            player.SkillRenderer.sprite = skill.frames[Mathf.Clamp((int)(elapsed / skill.frameSeconds), 0, skill.frames.Length - 1)];
    }

    void CreateShot(SpriteRenderer renderer)
    {
        shot = new GameObject("PlayerSkillProjectile_" + skill.routeId).AddComponent<SpriteRenderer>();
        shot.transform.SetParent(transform, true);
        shot.sprite = skill.projectile;
        shot.sortingLayerID = renderer != null ? renderer.sortingLayerID : SortingLayer.NameToID("item");
        shot.sortingOrder = 25;
        shot.transform.localScale = Vector3.one * (skill.projectileHeight / Mathf.Max(.01f, skill.projectile.bounds.size.y));
    }
    Vector3 TargetPoint
    {
        get
        {
            var bounds = target.DamageTargetBounds;
            return skill.flight == PlayerSkillFlight.Drop
                ? new Vector3(bounds.center.x, bounds.max.y - .15f, 0) : bounds.center;
        }
    }
    public void Cancel()
    {
        if (shot != null) { shot.gameObject.SetActive(false); Destroy(shot.gameObject); }
        shot = null; IsCasting = false;
    }
    void OnDisable() => Cancel();
}
