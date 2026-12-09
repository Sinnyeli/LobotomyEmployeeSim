using System;
using UnityEngine;

// How an abnormality reacts to one work type.
// Each action rolls Success / Neutral / Failure; whatever is left is Failure.
//
// If successByLevel has entries, the Success chance comes from the worker's level in the
// stat this work type trains (entry 0 = level 1, entry 4 = level 5), and Neutral takes
// neutralShareOfRest of what is left. Otherwise the flat successChance / neutralChance are used.
[Serializable]
public class AbnormalityWorkResponse
{
    public WorkType workType;

    [Tooltip("Success chance by the worker's stat level: element 0 is level 1. Leave empty to use the flat chances below.")]
    public float[] successByLevel;

    [Range(0f, 1f)]
    [Tooltip("With successByLevel: share of the non-Success chance that is Neutral instead of Failure.")]
    public float neutralShareOfRest = 0.5f;

    [Range(0f, 1f)]
    [Tooltip("Chance an action is a Success (always gives a box). Used when successByLevel is empty.")]
    public float successChance = 0.5f;

    [Range(0f, 1f)]
    [Tooltip("Chance an action is Neutral (50/50 for a box). Used when successByLevel is empty.")]
    public float neutralChance = 0.3f;

    [Tooltip("Older work-amount multiplier. Not used by the action system.")]
    public float multiplier = 1f;

    public float FailureChance => Mathf.Clamp01(1f - successChance - neutralChance);


    public bool UsesLevels => successByLevel != null && successByLevel.Length > 0;


    public float GetSuccessChance(int statLevel)
    {
        if (!UsesLevels)
        {
            return successChance;
        }

        int index = Mathf.Clamp(statLevel - 1, 0, successByLevel.Length - 1);

        return Mathf.Clamp01(successByLevel[index]);
    }


    public float GetNeutralChance(int statLevel)
    {
        if (!UsesLevels)
        {
            return neutralChance;
        }

        return (1f - GetSuccessChance(statLevel)) * neutralShareOfRest;
    }
}
