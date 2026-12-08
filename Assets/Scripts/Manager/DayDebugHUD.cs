using UnityEngine;

// Temporary on-screen readout for testing the day loop.
// Replace with real UI later. F5 begins the day, F6 ends it, F7 resets after the run.
public class DayDebugHUD : MonoBehaviour
{
    [SerializeField] private bool enableDebugKeys = true;


    private void Update()
    {
        if (!enableDebugKeys || DayManager.Instance == null)
        {
            return;
        }

        var keyboard = UnityEngine.InputSystem.Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        if (keyboard.f5Key.wasPressedThisFrame)
        {
            DayManager.Instance.BeginDay();
        }

        if (keyboard.f6Key.wasPressedThisFrame)
        {
            DayManager.Instance.TryEndDay();
        }

        if (keyboard.f7Key.wasPressedThisFrame &&
            DayManager.Instance.CurrentPhase == DayManager.DayPhase.RunOver)
        {
            DayManager.Instance.ResetRun();
        }
    }


    private void OnGUI()
    {
        DayManager day = DayManager.Instance;

        if (day == null)
        {
            return;
        }

        GUILayout.BeginArea(new Rect(10, 10, 360, 160), GUI.skin.box);

        GUILayout.Label("Day " + day.CurrentDay + " / " + day.TotalDays + "   (" + day.CurrentPhase + ")");
        GUILayout.Label("Boxes: " + day.BoxesToday + " / " + day.CurrentQuota + (day.IsQuotaMet ? "   QUOTA MET" : ""));
        GUILayout.Label("Saved boxes (score): " + day.SavedBoxes);

        if (ResearchManager.Instance != null)
        {
            GUILayout.Label("Generic RP: " + ResearchManager.Instance.GenericPoints);
        }

        if (day.CurrentPhase == DayManager.DayPhase.Closing)
        {
            GUILayout.Label("LEAVE THE CONTAINMENT ROOMS: purge in " + Mathf.CeilToInt(day.ClosingTimeLeft) + " s");
        }

        if (day.CurrentPhase == DayManager.DayPhase.RunOver)
        {
            GUILayout.Label("Run over. Press F7 to reset the facility.");
        }

        GUILayout.EndArea();
    }
}
