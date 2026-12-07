using UnityEngine;

public enum JourneyTutorialAction { None, SwipeUp, SwipeDown, Jump, Slide }

// One life's unlocks live in JourneyRunState, independent of HUD visibility/scenes.
public static class JourneyControlTutorial
{
    // Debug override never writes tutorial progress or grants stage-specific skills.
    public static bool DebugBypassActive
    {
        get
        {
            var session = LifeJourneySession.Instance;
            if (session == null) return false;
            var tools = session.GetComponent<JourneyDebugTools>();
            return tools != null ? tools.SkipControlTutorials : session.IsTestRun;
        }
    }

    public static int Bit(JourneyTutorialAction action) => action >= JourneyTutorialAction.SwipeUp
        && action <= JourneyTutorialAction.Slide ? 1 << ((int)action - 1) : 0;

    public static bool IsUnlocked(JourneyTutorialAction action)
    {
        var run = LifeJourneySession.Instance != null ? LifeJourneySession.Instance.Run : null;
        return run == null || (run.tutorialUnlockMask & Bit(action)) != 0;
    }

    public static bool Allows(JourneyTutorialAction action)
    {
        var session = LifeJourneySession.Instance;
        if (session == null || session.Run == null) return true; // Legacy standalone scenes.
        if (DebugBypassActive) return true;
        var tutorial = session.UI != null ? session.UI.ControlTutorial : null;
        if (tutorial != null && tutorial.CurrentStep != JourneyTutorialAction.None)
            return tutorial.CurrentStep == action;
        return IsUnlocked(action);
    }

    public static void ReportPerformed(JourneyTutorialAction action)
    {
        var session = LifeJourneySession.Instance;
        if (session != null && session.UI != null) session.UI.ControlTutorial?.Complete(action);
    }
}
