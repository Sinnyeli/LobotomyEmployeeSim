using UnityEngine;

// Base for what makes each abnormality different. Add one or more subclasses to the
// abnormality prefab next to its AbnormalityController, and override what you need.
public abstract class AbnormalityBehaviour : MonoBehaviour
{
    protected AbnormalityController Controller { get; private set; }

    // The room this abnormality was spawned into (it is parented under the room's spawn point).
    protected AbnormalityRoom Room => GetComponentInParent<AbnormalityRoom>();


    protected virtual void Awake()
    {
        Controller = GetComponent<AbnormalityController>();
    }


    // After every single action.
    public virtual void OnActionResolved(WorkType workType, WorkReaction reaction, bool gotBox)
    {
    }


    // When the progress bar fills, before the counter is changed.
    public virtual void OnWorkCompleted(WorkRating rating, int boxes, int actions)
    {
    }


    // When a player leaves before the progress bar is full (no boxes are given).
    public virtual void OnWorkAbandoned(WorkType workType, int actionsTaken)
    {
    }


    // When a finished session's boxes reach the quota, as the workers leave the cell.
    // quotaJustMet is true when these boxes are the ones that filled today's quota.
    public virtual void OnBoxesDelivered(int boxes, bool quotaJustMet)
    {
    }


    // When the counter drops to 0.
    public virtual void OnCounterReachedZero()
    {
    }
}
