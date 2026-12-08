using System.Collections;
using UnityEngine;
// Scriptable Object for Abnormality Data (assigned here because it is associated with room.)

[CreateAssetMenu(
    fileName = "New Abnormality",
    menuName = "Game/Abnormality Data"
)]
public class AbnormalityData : ScriptableObject
{
    [Header("Basic Information")]
    public string abnormalityName;

    [TextArea(3, 6)]
    public string description;

    [Header("Classification")]
    public string abnormalityCode;

    [Header("Prefab")]
    public GameObject abnormalityPrefab;

    [Header("Work Response")]
    public AbnormalityWorkResponse[] workResponses;

    [Header("Work Session")]
    [Tooltip("Length of the progress bar: actions needed to finish one work session. " +
             "Safer abnormalities need fewer, dangerous ones need more.")]
    [Min(1)] public int actionsRequired = 10;

    [Tooltip("Not used by the action system: boxes now come from each action's reaction.")]
    public int baseRewardBoxes = 4;

    [Header("Counter")]
    [Tooltip("Starting value of the abnormality's counter. 0 means it has no counter.")]
    [Min(0)] public int maxCounter = 3;

    [Tooltip("How much the counter drops after a session with each rating.")]
    [Min(0)] public int counterDropOnBad = 1;
    [Min(0)] public int counterDropOnNeutral = 0;
    [Min(0)] public int counterDropOnGood = 0;

    [Tooltip("Restore the counter to full when a new day begins.")]
    public bool resetCounterEachDay = true;


    // Returns how this abnormality reacts to a work type, or null if it has no entry for it.
    public AbnormalityWorkResponse GetResponse(WorkType workType)
    {
        if (workResponses == null)
        {
            return null;
        }

        foreach (AbnormalityWorkResponse response in workResponses)
        {
            if (response != null && response.workType == workType)
            {
                return response;
            }
        }

        return null;
    }


    public int GetCounterDrop(WorkRating rating)
    {
        switch (rating)
        {
            case WorkRating.Good: return counterDropOnGood;
            case WorkRating.Neutral: return counterDropOnNeutral;
            default: return counterDropOnBad;
        }
    }


    public float GetWorkMultiplier(WorkType workType)
    {
        AbnormalityWorkResponse response = GetResponse(workType);

        return response != null ? response.multiplier : 1f;
    }
}
