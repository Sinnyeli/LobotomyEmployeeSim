using System;
using UnityEngine;

// How an abnormality reacts to one work type.
// Each action rolls Success / Neutral / Failure with these odds; whatever is left is Failure.
[Serializable]
public class AbnormalityWorkResponse
{
    public WorkType workType;

    [Range(0f, 1f)]
    [Tooltip("Chance an action is a Success (always gives a box).")]
    public float successChance = 0.5f;

    [Range(0f, 1f)]
    [Tooltip("Chance an action is Neutral (50/50 for a box). Failure is the rest.")]
    public float neutralChance = 0.3f;

    [Tooltip("Older work-amount multiplier. Not used by the action system.")]
    public float multiplier = 1f;

    public float FailureChance => Mathf.Clamp01(1f - successChance - neutralChance);
}
