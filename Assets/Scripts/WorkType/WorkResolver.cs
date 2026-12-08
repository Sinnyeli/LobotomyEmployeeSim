using UnityEngine;

public class WorkResolver : MonoBehaviour
{
    // Tool -> Action -> Work Resolver -> Abnormality Controller
    public void ResolveWork(
        WorkAction workAction,
        AbnormalityController abnormality,
        PlayerStats worker = null)
    {
        if (workAction == null || abnormality == null)
        {
            return;
        }

        if (workAction.contributions == null)
        {
            return;
        }

        // No work outside a shift. Scenes without a DayManager still allow work for testing.
        if (DayManager.Instance != null &&
            !DayManager.Instance.IsShiftActive)
        {
            Debug.Log("Work refused: the day has not begun.");

            return;
        }

        Debug.Log(
            "Resolving Work: " +
            workAction.actionName
        );

        // One use of a tool is one action, of its main work type
        // (the contribution with the largest amount).
        WorkContribution main = null;

        foreach (WorkContribution contribution in workAction.contributions)
        {
            if (contribution == null || contribution.workType == WorkType.None)
            {
                continue;
            }

            if (main == null || contribution.amount > main.amount)
            {
                main = contribution;
            }
        }

        if (main != null)
        {
            abnormality.ReceiveWork(main, worker);
        }
    }
}