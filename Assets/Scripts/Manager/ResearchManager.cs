using System;
using System.Collections.Generic;
using UnityEngine;

public enum ResearchUnlock
{
    BasicFile,
    InstinctRate,
    InsightRate,
    AttachmentRate,
    RepressionRate,
    ContainmentNotes,
    Weapon,
    Suit
}


// Tracks research points (RP) per abnormality and what each one has unlocked.
// RP earned from an abnormality whose track is fully unlocked spills into Generic RP,
// which buys extra copies of gear that has already been unlocked.
public class ResearchManager : MonoBehaviour
{
    [Serializable]
    public class UnlockCost
    {
        public ResearchUnlock unlock;
        public int cost;
    }


    private class AbnormalityResearch
    {
        public int points;
        public HashSet<ResearchUnlock> unlocked = new HashSet<ResearchUnlock>();
    }


    public static ResearchManager Instance { get; private set; }


    [Header("Costs (abnormality RP)")]
    [SerializeField] private UnlockCost[] unlockCosts =
    {
        new UnlockCost { unlock = ResearchUnlock.BasicFile, cost = 4 },
        new UnlockCost { unlock = ResearchUnlock.InstinctRate, cost = 6 },
        new UnlockCost { unlock = ResearchUnlock.InsightRate, cost = 6 },
        new UnlockCost { unlock = ResearchUnlock.AttachmentRate, cost = 6 },
        new UnlockCost { unlock = ResearchUnlock.RepressionRate, cost = 6 },
        new UnlockCost { unlock = ResearchUnlock.ContainmentNotes, cost = 8 },
        new UnlockCost { unlock = ResearchUnlock.Weapon, cost = 12 },
        new UnlockCost { unlock = ResearchUnlock.Suit, cost = 12 }
    };

    [Header("Generic RP")]
    [Tooltip("RP gained per box of work.")]
    [SerializeField] private int researchPerBox = 1;
    [SerializeField] private int extraGearCopyCost = 10;
    [SerializeField] private int genericPoints;


    private readonly Dictionary<AbnormalityData, AbnormalityResearch> research =
        new Dictionary<AbnormalityData, AbnormalityResearch>();


    public event Action OnResearchChanged;


    public int GenericPoints => genericPoints;
    public int ExtraGearCopyCost => extraGearCopyCost;


    // --------------------------------------------------
    // LIFECYCLE
    // --------------------------------------------------

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);

            return;
        }

        Instance = this;
    }


    private void Start()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnRunReset += ResetResearch;
        }
    }


    private void OnDestroy()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnRunReset -= ResetResearch;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }


    // --------------------------------------------------
    // EARNING
    // --------------------------------------------------

    public void AddResearchFromBoxes(AbnormalityData abnormality, int boxes)
    {
        AddResearch(abnormality, boxes * researchPerBox);
    }


    public void AddResearch(AbnormalityData abnormality, int amount)
    {
        if (abnormality == null || amount <= 0)
        {
            return;
        }

        if (IsFullyResearched(abnormality))
        {
            genericPoints += amount;
        }
        else
        {
            GetOrCreate(abnormality).points += amount;
        }

        OnResearchChanged?.Invoke();
    }


    // --------------------------------------------------
    // SPENDING
    // --------------------------------------------------

    public bool TryUnlock(AbnormalityData abnormality, ResearchUnlock unlock)
    {
        if (abnormality == null)
        {
            return false;
        }

        AbnormalityResearch entry = GetOrCreate(abnormality);

        if (entry.unlocked.Contains(unlock))
        {
            return false;
        }

        int cost = GetCost(unlock);

        if (entry.points < cost)
        {
            Debug.Log(
                "Not enough research on " + abnormality.abnormalityName +
                " for " + unlock + " (" + entry.points + " / " + cost + ")."
            );

            return false;
        }

        entry.points -= cost;
        entry.unlocked.Add(unlock);

        Debug.Log("Unlocked " + unlock + " for " + abnormality.abnormalityName + ".");

        // Once everything is unlocked, leftover points move to the generic pool.
        if (IsFullyResearched(abnormality) && entry.points > 0)
        {
            genericPoints += entry.points;
            entry.points = 0;
        }

        OnResearchChanged?.Invoke();

        return true;
    }


    // Buys an extra copy of an abnormality's weapon or suit for another player.
    public bool TryBuyGearCopy(AbnormalityData abnormality, ResearchUnlock gear)
    {
        if (gear != ResearchUnlock.Weapon && gear != ResearchUnlock.Suit)
        {
            return false;
        }

        if (!IsUnlocked(abnormality, gear))
        {
            return false;
        }

        if (genericPoints < extraGearCopyCost)
        {
            return false;
        }

        genericPoints -= extraGearCopyCost;

        OnResearchChanged?.Invoke();

        return true;
    }


    // --------------------------------------------------
    // QUERIES
    // --------------------------------------------------

    public int GetPoints(AbnormalityData abnormality)
    {
        if (abnormality != null && research.TryGetValue(abnormality, out AbnormalityResearch entry))
        {
            return entry.points;
        }

        return 0;
    }


    public bool IsUnlocked(AbnormalityData abnormality, ResearchUnlock unlock)
    {
        return abnormality != null &&
               research.TryGetValue(abnormality, out AbnormalityResearch entry) &&
               entry.unlocked.Contains(unlock);
    }


    public bool IsFullyResearched(AbnormalityData abnormality)
    {
        if (abnormality == null || !research.TryGetValue(abnormality, out AbnormalityResearch entry))
        {
            return false;
        }

        return entry.unlocked.Count >= Enum.GetValues(typeof(ResearchUnlock)).Length;
    }


    public int GetCost(ResearchUnlock unlock)
    {
        foreach (UnlockCost entry in unlockCosts)
        {
            if (entry != null && entry.unlock == unlock)
            {
                return entry.cost;
            }
        }

        return 0;
    }


    // --------------------------------------------------
    // HELPERS
    // --------------------------------------------------

    private AbnormalityResearch GetOrCreate(AbnormalityData abnormality)
    {
        if (!research.TryGetValue(abnormality, out AbnormalityResearch entry))
        {
            entry = new AbnormalityResearch();
            research.Add(abnormality, entry);
        }

        return entry;
    }


    private void ResetResearch()
    {
        research.Clear();
        genericPoints = 0;

        OnResearchChanged?.Invoke();
    }
}
