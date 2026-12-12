using System;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
[RequireComponent(typeof(BossPresentation))]
[DefaultExecutionOrder(100)]
public sealed class BossActor : MonoBehaviour
{
    [SerializeField] BossDefinition definition;
    [SerializeField] BossPresentation presentation;
    [SerializeField] UnityEvent onFormChanged = new UnityEvent();
    [SerializeField] UnityEvent onDamaged = new UnityEvent();
    [SerializeField] UnityEvent onDefeated = new UnityEvent();
    public event Action<BossActor> HealthChanged;
    public event Action<BossActor> FormChanged;
    public event Action<BossActor> Defeated;
    public BossDefinition Definition => definition;
    public BossFormDefinition CurrentForm => health != null ? definition.forms[health.FormIndex] : null;
    public int FormIndex => health != null ? health.FormIndex : 0;
    public int FormCount => health != null ? health.FormCount : 0;
    public int Health => health != null ? health.Health : 0;
    public int MaxHealth => health != null ? health.MaxHealth : 0;
    public bool IsConfigured => health != null;
    public bool IsTransforming => health != null && health.IsTransforming;
    public bool IsDefeated => health != null && health.IsDefeated;
    public bool CanTakeDamage => !paused && health != null && health.CanTakeDamage;
    public BossPresentation Presentation => presentation;
    BossHealthState health;
    Sprite fallback;
    float fallbackHeight, remaining, hurtRemaining, requestedDuration;
    bool initialized, paused;
    BossAnimationState requestedState = BossAnimationState.Idle;

    void Start() { if (!initialized) Initialize(definition); }

    public void SetDefinition(BossDefinition value) { definition = value; }

    public void Initialize(BossDefinition value, Sprite fallbackSprite = null, float height = 2.2f)
    {
        if (value != null && !value.Validate(out string error))
            throw new ArgumentException(error, nameof(value));
        if (presentation == null) presentation = GetComponent<BossPresentation>();
        definition = value;
        initialized = true;
        fallback = fallbackSprite;
        fallbackHeight = height;
        remaining = hurtRemaining = 0;
        paused = false;
        presentation.SetPaused(false);
        requestedState = BossAnimationState.Idle;
        requestedDuration = 0;
        health = null;
        if (value != null)
        {
            var maximums = new int[value.forms.Length];
            for (int i = 0; i < maximums.Length; i++) maximums[i] = value.forms[i].maxHealth;
            health = new BossHealthState(maximums);
        }
        ApplyForm();
    }

    void ApplyForm()
    {
        presentation.Configure(CurrentForm, fallback, fallbackHeight);
        presentation.Play(requestedState, requestedDuration);
        HealthChanged?.Invoke(this);
        FormChanged?.Invoke(this);
        onFormChanged.Invoke();
    }

    public bool TakeDamage(int amount)
    {
        if (!CanTakeDamage || !health.TakeDamage(amount)) return false;
        presentation.FlashHit();
        if (health.IsTransforming)
        {
            hurtRemaining = 0;
            remaining = CurrentForm.transformationSeconds;
            presentation.Play(BossAnimationState.Transform, remaining);
        }
        else if (health.IsDefeated)
        {
            hurtRemaining = 0;
            presentation.FreezeDefeatedPose();
        }
        else if (CurrentForm.animations != null && CurrentForm.animations.hurt != null)
        {
            hurtRemaining = Mathf.Max(0.01f, CurrentForm.animations.hurt.length);
            presentation.Play(BossAnimationState.Hurt);
        }
        HealthChanged?.Invoke(this);
        onDamaged.Invoke();
        if (health.IsDefeated) { Defeated?.Invoke(this); onDefeated.Invoke(); }
        return true;
    }

    void Update() { Advance(Time.deltaTime); }

    // Also allows deterministic editor validation of transitions without waiting in real time.
    public void Advance(float seconds)
    {
        if (!initialized || paused || seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
        if (IsTransforming)
        {
            remaining -= seconds;
            if (remaining <= 0 && health.CompleteTransformation()) ApplyForm();
        }
        else if (hurtRemaining > 0)
        {
            hurtRemaining -= seconds;
            if (hurtRemaining <= 0) presentation.Play(requestedState, requestedDuration);
        }
    }

    public void SetAnimation(BossAnimationState state, float duration = 0)
    {
        requestedState = state;
        requestedDuration = duration;
        if (!IsTransforming && !IsDefeated && hurtRemaining <= 0) presentation.Play(state, duration);
    }

    public void SetPaused(bool value) { paused = value; presentation.SetPaused(value); }
    public void PlayAttack() { SetAnimation(BossAnimationState.Attack); }
}
