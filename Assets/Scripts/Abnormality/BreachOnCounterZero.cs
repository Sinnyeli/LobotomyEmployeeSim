using UnityEngine;

// Example behaviour: when the counter hits 0, the abnormality's room breaches.
public class BreachOnCounterZero : AbnormalityBehaviour
{
    [Tooltip("Refill the counter after breaching, so it can happen again later.")]
    [SerializeField] private bool refillCounterAfterBreach = true;


    public override void OnCounterReachedZero()
    {
        AbnormalityRoom room = Room;

        if (room == null)
        {
            Debug.LogWarning(name + " has no AbnormalityRoom above it, so it cannot breach.");

            return;
        }

        room.ChangeState(AbnormalityRoom.RoomState.Breaching);

        if (refillCounterAfterBreach)
        {
            Controller.ResetCounter();
        }
    }
}
