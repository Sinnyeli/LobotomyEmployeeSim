using System;
using UnityEngine;

// A small accessory an abnormality can give after a finished work session.
[CreateAssetMenu(
    fileName = "New Gift",
    menuName = "Game/Gift"
)]
public class GiftData : ScriptableObject
{
    [Serializable]
    public class Bonus
    {
        public GiftStat stat;
        public float amount;
    }


    public string giftName;

    [TextArea(2, 4)]
    public string description;

    [Tooltip("Slots this gift takes. A newer gift replaces any equipped gift that shares a slot with it.")]
    public GiftSlot[] slots = { GiftSlot.Head1 };

    public Bonus[] bonuses;

    [Tooltip("Optional model shown on the player.")]
    public GameObject visualPrefab;


    public bool Overlaps(GiftData other)
    {
        if (other == null || slots == null || other.slots == null)
        {
            return false;
        }

        foreach (GiftSlot mine in slots)
        {
            foreach (GiftSlot theirs in other.slots)
            {
                if (mine == theirs)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
