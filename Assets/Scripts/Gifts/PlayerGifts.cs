using System;
using System.Collections.Generic;
using UnityEngine;

// The gifts a player is wearing. Put on the Player prefab.
public class PlayerGifts : MonoBehaviour
{
    [SerializeField] private List<GiftData> equipped = new List<GiftData>();


    public event Action OnGiftsChanged;

    public IReadOnlyList<GiftData> Equipped => equipped;


    private void Start()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnRunReset += Clear;
        }
    }


    private void OnDestroy()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnRunReset -= Clear;
        }
    }


    // Equips a gift, removing any equipped gift that shares a slot with it.
    public void Equip(GiftData gift)
    {
        if (gift == null)
        {
            return;
        }

        int removed = equipped.RemoveAll(g => g == gift || g.Overlaps(gift));

        equipped.Add(gift);

        Debug.Log(
            name + " received gift " + gift.giftName +
            (removed > 0 ? " (replaced " + removed + ")" : "") + "."
        );

        OnGiftsChanged?.Invoke();
    }


    public GiftData GetGiftInSlot(GiftSlot slot)
    {
        foreach (GiftData gift in equipped)
        {
            if (gift != null && Array.IndexOf(gift.slots, slot) >= 0)
            {
                return gift;
            }
        }

        return null;
    }


    public float GetBonus(GiftStat stat)
    {
        float total = 0f;

        foreach (GiftData gift in equipped)
        {
            if (gift == null || gift.bonuses == null)
            {
                continue;
            }

            foreach (GiftData.Bonus bonus in gift.bonuses)
            {
                if (bonus != null && bonus.stat == stat)
                {
                    total += bonus.amount;
                }
            }
        }

        return total;
    }


    // Gifts are lost when the run resets.
    public void Clear()
    {
        equipped.Clear();

        OnGiftsChanged?.Invoke();
    }
}
