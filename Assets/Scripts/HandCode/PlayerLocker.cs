using System;
using System.Collections.Generic;
using UnityEngine;

// A player's personal locker. Reached from the console in any hub.
// Items put in are kept safe (hidden, never purged) until taken out again.
// Put on the Player prefab.
public class PlayerLocker : MonoBehaviour
{
    [SerializeField] private int capacity = 8;

    private readonly List<HoldableItems> stored = new List<HoldableItems>();
    private Transform storage;


    public event Action OnLockerChanged;

    public IReadOnlyList<HoldableItems> Stored => stored;
    public int Capacity => capacity;
    public bool IsFull => stored.Count >= capacity;


    private void Awake()
    {
        // Hidden holder outside the player, so stored items are not seen, hit or purged.
        storage = new GameObject(name + " Locker").transform;
        storage.gameObject.SetActive(false);
    }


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

        if (storage != null)
        {
            Destroy(storage.gameObject);
        }
    }


    // Moves the item from a hand into the locker.
    public bool Store(PlayerHands hands, HandType hand)
    {
        if (hands == null || IsFull)
        {
            return false;
        }

        HoldableItems item = hands.Release(hand);

        if (item == null)
        {
            return false;
        }

        item.transform.SetParent(storage, false);
        stored.Add(item);

        OnLockerChanged?.Invoke();

        return true;
    }


    // Moves a stored item into an empty hand.
    public bool Take(PlayerHands hands, HandType hand, HoldableItems item)
    {
        if (hands == null || item == null || !stored.Contains(item) || hands.GetItem(hand) != null)
        {
            return false;
        }

        if (!hands.Hold(hand, item))
        {
            return false;
        }

        stored.Remove(item);

        OnLockerChanged?.Invoke();

        return true;
    }


    // Lockers are emptied when the facility resets after day 5.
    public void Clear()
    {
        foreach (HoldableItems item in stored)
        {
            if (item != null)
            {
                Destroy(item.gameObject);
            }
        }

        stored.Clear();

        OnLockerChanged?.Invoke();
    }
}
