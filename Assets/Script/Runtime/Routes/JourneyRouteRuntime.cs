using System;
using UnityEngine;

// Stage-local benefits and appearance are separated from the permanent flashcard collection.
public class JourneyRouteRuntime : MonoBehaviour
{
    public JourneyRouteSettings Settings { get; private set; }
    public JourneyRouteDefinition CurrentRoute { get; private set; }
    public int ProtectionCharges { get; private set; }
    public float WarningBonusSeconds { get; private set; }
    public float RecoveryGraceSeconds { get; private set; }
    public bool LastCardWasNew { get; private set; }
    LifeJourneySession journey;
    JourneyFlashcardPanel collection;
    public bool IsCollectionOpen => collection != null && collection.IsShowing;
    PlayerController lastPlayer;
    float protectedUntil;

    void Awake()
    {
        journey = GetComponent<LifeJourneySession>();
        Settings = JourneyRouteSettings.Load();
        collection = gameObject.AddComponent<JourneyFlashcardPanel>();
        collection.Initialize(this);
    }

    public void ResetForStage()
    {
        CurrentRoute = null;
        ProtectionCharges = 0;
        WarningBonusSeconds = 0;
        RecoveryGraceSeconds = 0;
        protectedUntil = 0;
        lastPlayer = null;
        collection.Hide();
    }

    void LateUpdate()
    {
        // The stage callback can run before PlayerController.Start. Apply only after it exists.
        if (PlayerController.Instance == null || PlayerController.Instance == lastPlayer) return;
        lastPlayer = PlayerController.Instance;
        if (CurrentRoute != null) ApplyAppearance(CurrentRoute);
    }

    public bool Apply(LifeEventOption option, LifeStage stage)
    {
        LastCardWasNew = false;
        if (option == null) return false;
        if (!string.IsNullOrWhiteSpace(option.routeId))
        {
            var route = Settings != null ? Settings.Find(option.routeId) : null;
            if (route == null || route.stage != stage)
            {
                Debug.LogError("人生走向不存在或阶段不匹配：" + option.routeId);
                return false;
            }
            CurrentRoute = route;
            JourneyAudio.Play("Route_Decided");
            ApplyAppearance(route);
            LastCardWasNew = JourneyFlashcardCollection.Unlock(route.routeId);
            if (LastCardWasNew) JourneyAudio.Play("Flashcard_New");
            return true;
        }
        float amount = Mathf.Max(0, option.benefitAmount);
        switch (option.benefit)
        {
            case LifeBenefit.Protection: ProtectionCharges += Mathf.Clamp(Mathf.RoundToInt(amount), 0, 3); break;
            case LifeBenefit.EarlierWarning: WarningBonusSeconds = Mathf.Min(1.5f, WarningBonusSeconds + amount); break;
            case LifeBenefit.RecoveryGrace: RecoveryGraceSeconds = Mathf.Min(4, RecoveryGraceSeconds + amount); break;
        }
        return true;
    }

    void ApplyAppearance(JourneyRouteDefinition route)
    {
        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.SetRouteAppearance(route.characterSprite, route.characterAnimator, route.characterVisualPrefab, route.characterReferenceHeight);
            JourneyAudio.Play("Character_Change");
        }
    }

    public void GrantRecoveryGrace(float minimumSeconds = 1.2f)
    {
        protectedUntil = Time.time + Mathf.Max(minimumSeconds, RecoveryGraceSeconds);
    }

    public bool TryProtect()
    {
        if (Time.time < protectedUntil) return true;
        if (ProtectionCharges <= 0) return false;
        ProtectionCharges--;
        protectedUntil = Time.time + 1.2f;
        journey.UI.Notify("有人接住了你。守护剩余 " + ProtectionCharges + " 次", 3);
        return true;
    }

    public void ShowCollection(Action onClose) => collection.Show(onClose);
}
