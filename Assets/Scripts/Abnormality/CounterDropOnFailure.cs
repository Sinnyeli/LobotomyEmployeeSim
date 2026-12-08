using UnityEngine;

// Example behaviour: each Failure action has a chance to lower the counter on the spot,
// on top of the drop from the session's rating.
public class CounterDropOnFailure : AbnormalityBehaviour
{
    [Range(0f, 1f)]
    [SerializeField] private float chance = 0.3f;


    public override void OnActionResolved(WorkType workType, WorkReaction reaction, bool gotBox)
    {
        if (reaction == WorkReaction.Failure && Random.value < chance)
        {
            Controller.ReduceCounter(1);
        }
    }
}
