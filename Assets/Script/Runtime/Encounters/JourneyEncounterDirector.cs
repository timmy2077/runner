using UnityEngine;

// Owns encounters independently of recycled chunks. Optional Boss data enables combat victory.
public class JourneyEncounterDirector : MonoBehaviour
{
    public JourneyEncounterState State { get; private set; }
    public JourneyDemonDefinition Definition { get; private set; }
    public JourneyBossController Actor { get; private set; }
    public bool IsResolved => State == JourneyEncounterState.Resolved;
    public bool IsPresent => State == JourneyEncounterState.Warning || State == JourneyEncounterState.Approaching || State == JourneyEncounterState.Active;
    public float MovementLimit => float.PositiveInfinity;
    LifeJourneySession journey;
    float warningElapsed;

    public void Initialize(LifeJourneySession session)
    {
        journey = session;
        bool hasChallenge = session.StageIndex >= 1 && session.StageIndex <= 4 && session.Profile.demon != MindDemon.None;
        Definition = hasChallenge ? session.Settings.demonSettings.Find(session.Profile.demon) : null;
        State = !hasChallenge || (session.Run.demonMask & (1 << session.StageIndex)) != 0
            ? JourneyEncounterState.Resolved : JourneyEncounterState.Dormant;
        if (hasChallenge && (Definition == null || !Definition.IsValid))
        {
            Debug.LogError("Missing or invalid mind demon challenge: " + session.Profile.demon);
            enabled = false;
        }
    }

    void Update()
    {
        if (journey == null || !journey.IsPlaying || journey.Course == null || Definition == null || IsResolved) return;
        if (journey.Events != null && journey.Events.TryOpenScheduledEvent()) return;
        bool entered = journey.Course.HasBossArena ? journey.Course.IsInBossArena : journey.Course.Progress >= Definition.startProgress;
        if (State == JourneyEncounterState.Dormant && entered)
        {
            warningElapsed = 0;
            State = JourneyEncounterState.Warning;
            journey.UI.ShowBossWarning(true);
        }
        if (State == JourneyEncounterState.Warning)
        {
            warningElapsed += Time.deltaTime;
            if (warningElapsed < journey.Course.BossWarningSeconds) return;
            journey.UI.ShowBossWarning(false);
            // Finish the warning independently; the actor is revealed at the authored arena distance.
            if (journey.Course.HasBossArena && !journey.Course.IsAtBossRevealPoint) return;
            var prefab = Resources.Load<JourneyBossController>("Boss/UniversalBoss");
            if (prefab != null) Actor = Instantiate(prefab, transform, false);
            else
            {
                if (Definition.boss != null)
                    throw new System.InvalidOperationException("Missing Resources/Boss/UniversalBoss prefab. Run 浮生六阶/Boss/生成通用预制体与示例.");
                var actor = new GameObject();
                actor.transform.SetParent(transform, false);
                Actor = actor.AddComponent<JourneyBossController>();
            }
            Actor.gameObject.name = "Mind Demon - " + Definition.title;
            State = JourneyEncounterState.Approaching;
            Actor.Initialize(journey, this, Definition);
        }
        if (State == JourneyEncounterState.Approaching && Actor != null && Actor.Phase != JourneyDemonPhase.Arriving)
            State = JourneyEncounterState.Active;
        if (Definition.boss == null && !journey.Course.HasBossArena && journey.Course.Progress >= Definition.arenaEndProgress) Resolve();
    }

    public void Resolve()
    {
        // Combat definitions require the final form to die; original route challenges require progress.
        if (IsResolved || journey == null || !journey.IsPlaying || Actor == null || Definition == null
            || journey.Course == null) return;
        if (Definition.boss != null ? !Actor.IsDefeated : journey.Course.Progress < Definition.arenaEndProgress) return;
        State = JourneyEncounterState.Resolved;
        Actor.Resolve();
        journey.RecordEncounterResolution(Definition.resolution);
        journey.BeginStageExit();
    }
    public void CancelAttacks() { if (Actor != null) Actor.CancelAttacks(); }

    // Called by the development course scrubber, never by the normal life flow.
    public void SynchronizeProgressForTesting()
    {
        if (journey == null || journey.Run == null) return;
        CancelAttacks();
        journey.UI.ShowBossWarning(false);
        journey.CancelStageExitForTesting();
        if (Actor != null)
        {
            Actor.gameObject.SetActive(false);
            Destroy(Actor.gameObject);
            Actor = null;
        }
        int bit = 1 << journey.StageIndex;
        journey.Run.demonMask &= ~bit;
        bool passed = Definition == null || (Definition.boss == null && journey.Course != null
            && journey.Course.Progress >= Definition.arenaEndProgress);
        State = passed ? JourneyEncounterState.Resolved : JourneyEncounterState.Dormant;
        if (passed && Definition != null) journey.Run.demonMask |= bit;
    }
}
