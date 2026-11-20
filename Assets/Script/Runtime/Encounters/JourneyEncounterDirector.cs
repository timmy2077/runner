using UnityEngine;

// Owns encounters independently of recycled chunks. Optional Boss data enables combat victory.
public class JourneyEncounterDirector : MonoBehaviour
{
    public JourneyEncounterState State { get; private set; }
    public JourneyDemonDefinition Definition { get; private set; }
    public JourneyBossController Actor { get; private set; }
    public bool IsResolved => State == JourneyEncounterState.Resolved;
    public bool IsPresent => State == JourneyEncounterState.Approaching || State == JourneyEncounterState.Active;
    public float MovementLimit => float.PositiveInfinity;
    LifeJourneySession journey;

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
        if (State == JourneyEncounterState.Dormant && journey.Course.Progress >= Definition.startProgress)
        {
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
            journey.UI.Notify("心魔 · " + Definition.title + "\n" + Definition.introduction, 6);
        }
        if (State == JourneyEncounterState.Approaching && Actor != null && Actor.Phase != JourneyDemonPhase.Arriving)
            State = JourneyEncounterState.Active;
        if (journey.Course.Progress >= Definition.arenaEndProgress) Resolve();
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
    }
    public void CancelAttacks() { if (Actor != null) Actor.CancelAttacks(); }

    // Called by the development course scrubber, never by the normal life flow.
    public void SynchronizeProgressForTesting()
    {
        if (journey == null || journey.Run == null) return;
        CancelAttacks();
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
