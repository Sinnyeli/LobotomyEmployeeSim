using UnityEngine;

// Put on a button object with a collider. Players interact with it to
// begin the day, end the day, or restart after the run is over.
public class DayControlButton : MonoBehaviour, IInteractable
{
    public enum ButtonAction
    {
        BeginDay,
        EndDay,
        ResetRun
    }


    [SerializeField] private ButtonAction action = ButtonAction.BeginDay;


    public void Interact(HandType hand)
    {
        DayManager dayManager = DayManager.Instance;

        if (dayManager == null)
        {
            Debug.LogWarning("DayControlButton: no DayManager in the scene.");

            return;
        }

        switch (action)
        {
            case ButtonAction.BeginDay:
                dayManager.BeginDay();
                break;

            case ButtonAction.EndDay:
                dayManager.TryEndDay();
                break;

            case ButtonAction.ResetRun:
                if (dayManager.CurrentPhase == DayManager.DayPhase.RunOver)
                {
                    dayManager.ResetRun();
                }
                break;
        }
    }
}
