using System;

// Invoked by JourneyLogicTests; exercises the domain transaction rather than mirroring the UI.
public static class LifeEventLogicTests
{
    public static int Run()
    {
        int assertions = 0;
        Action<bool, string> check = (condition, message) =>
        {
            assertions++;
            if (!condition) throw new Exception("Life events: " + message);
        };
        var definition = new LifeEventDefinition
        {
            eventId = "Y02", stage = LifeStage.YoungAdult, kind = LifeChoiceKind.Direction, title = "生活走向", prompt = "你会如何选择？",
            options = new[]
            {
                new LifeEventOption { optionId = "Y02_A", answer = "医生", traitName = "接住不安", plannedEffect = "医生闪卡", routeId = "Y_doctor", narrativeFlag = "Doctor" },
                new LifeEventOption { optionId = "Y02_B", answer = "教师", traitName = "课堂里的光", plannedEffect = "教师闪卡", routeId = "Y_teacher", narrativeFlag = "Teacher" },
                new LifeEventOption { optionId = "Y02_C", answer = "创作", traitName = "自己的节奏", plannedEffect = "创作闪卡", routeId = "Y_creator", narrativeFlag = "Creator" }
            }
        };
        string error;
        check(definition.IsValid(out error), "three complete options must be legal");
        foreach (int selected in new[] { 0, 1, 2 })
        {
            var data = new LifeEventState { pending = new LifeEventPending { snapshot = definition, stageIndex = 3 } };
            check(data.IsValid, "unselected pending event must be valid");
            check(!data.Commit(-1) && !data.Commit(3) && data.choices.Count == 0, "invalid choices cannot mutate data");
            check(data.Commit(selected), "every answer must be selectable");
            check(data.choices.Count == 1 && data.pending.committed && data.pending.selectedIndex == selected, "commit must be atomic");
            check(data.choices[0].optionId == definition.options[selected].optionId, "selected answer must be preserved");
            check(data.choices[0].narrativeFlag == definition.options[selected].narrativeFlag, "narrative markers must be preserved");
            check(data.choices[0].routeId == definition.options[selected].routeId && data.choices[0].kind == LifeChoiceKind.Direction,
                "selected direction must remain identifiable in the life recap");
            for (int i = 0; i < 10; i++) check(!data.Commit(selected), "repeated callback cannot duplicate rewards");
            check(data.IsValid && data.HasChoice("Y02"), "committed result must remain serializable");
            data.pending = null;
            check(data.IsValid && data.HasChoice("Y02"), "closing result cannot clear history");
            data.pending = new LifeEventPending { snapshot = definition, stageIndex = 3 };
            check(!data.IsValid && !data.Commit(selected), "duplicate trigger cannot bypass one-per-life rule");
        }
        var invalid = new LifeEventState { pending = new LifeEventPending { snapshot = definition, stageIndex = 2 } };
        check(!invalid.IsValid, "pending stage mismatch must be rejected");
        invalid.pending.stageIndex = 3;
        invalid.pending.x = float.NaN;
        check(!invalid.IsValid, "invalid restore position must be rejected");
        invalid.pending.x = 0;
        invalid.pending.committed = true;
        check(!invalid.IsValid, "result without matching history must be rejected");
        definition.options[2].optionId = "Y02_A";
        check(!definition.IsValid(out error), "duplicate option IDs must be rejected");
        definition.options = new LifeEventOption[2];
        check(!definition.IsValid(out error), "two-card event must be rejected");
        check(new LifeEventState().IsValid, "a fresh event state must be valid");
        var collection = new JourneyFlashcardData();
        check(!collection.Unlock("") && !collection.Unlock(null), "missing IDs cannot enter the collection");
        check(collection.Unlock("Y_doctor") && collection.Unlock("T_football"), "different life directions can be collected across lives");
        check(!collection.Unlock("Y_doctor") && collection.unlocked.Count == 2, "repeated direction cannot duplicate a card or grant a stacking reward");
        var freshLife = new LifeEventState();
        check(freshLife.choices.Count == 0 && collection.Contains("Y_doctor"), "rebirth clears life choices while the separate collection remains");
        // Fixed milestone scheduling must survive obsolete percentages, array
        // reordering, preloaded arenas and repeat visits to a looping Boss chunk.
        for (int stage = 0; stage < 6; stage++)
        {
            var midpoint = new LifeEventDefinition { eventId = "mid", stage = (LifeStage)stage,
                kind = LifeChoiceKind.StageBenefit, triggerProgress = .15f };
            var direction = new LifeEventDefinition { eventId = "route", stage = (LifeStage)stage,
                kind = LifeChoiceKind.Direction, triggerProgress = .35f };
            var retired = new LifeEventDefinition { eventId = "old-third", stage = (LifeStage)stage,
                kind = LifeChoiceKind.DemonBenefit, triggerProgress = .58f };
            var events = new[] { direction, retired, midpoint };
            var history = new LifeEventState();
            bool active = stage >= 1 && stage <= 4;
            check(LifeEventSettings.NextScheduled(events, stage, history, .4999f, false) == null, "no early midpoint or route");
            check(LifeEventSettings.NextScheduled(events, stage, history, .5f, false) == (active ? midpoint : null), "ordinary running midpoint boundary inclusive only in four stages");
            history.pending = new LifeEventPending();
            check(LifeEventSettings.NextScheduled(events, stage, history, 1, true) == null, "pending event blocks another popup");
            history.pending = null;
            history.choices.Add(new LifeEventChoiceRecord { eventId = "mid" });
            check(LifeEventSettings.NextScheduled(events, stage, history, .99f, false) == null, "progress alone cannot open route before arena entry");
            check(LifeEventSettings.NextScheduled(events, stage, history, 1, true) == (active ? direction : null), "entering Boss chunk opens direction");
            history.choices.Add(new LifeEventChoiceRecord { eventId = "route" });
            check(LifeEventSettings.NextScheduled(events, stage, history, 1, true) == null, "looping Boss chunk cannot duplicate route or open retired event");
            history.choices.Clear();
            check(LifeEventSettings.NextScheduled(events, stage, history, .9f, true) == (active ? midpoint : null), "jump across both milestones retains midpoint first");
        }
        return assertions;
    }
}
