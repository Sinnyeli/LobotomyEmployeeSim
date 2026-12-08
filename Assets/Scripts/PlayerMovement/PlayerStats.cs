using System;
using UnityEngine;

// The four employee stats. Each starts at level 1 and rises from actions taken on abnormalities.
public enum EmployeeStat
{
    Fortitude,  // more damage dealt, less damage taken
    Prudence,   // more max health and max sanity
    Temperance, // chance for a Success action to fill two steps of the progress bar
    Justice     // faster attacks and movement
}


// Levels for one employee's stats. Put on the Player prefab next to PlayerVitals.
// Every action on an abnormality gives XP to the stat linked to that action's work type.
// Levels last for the whole run and are cleared when the run resets.
public class PlayerStats : MonoBehaviour
{
    public const int MinLevel = 1;


    [Header("Levelling")]
    [Tooltip("Total XP needed to reach level 2, 3, 4, 5... The length of this list sets the max level.")]
    [SerializeField] private int[] xpForLevel = { 10, 25, 45, 70 };

    [Tooltip("XP for each action, by its result.")]
    [SerializeField] private int xpOnSuccess = 1;
    [SerializeField] private int xpOnNeutral = 1;
    [SerializeField] private int xpOnFailure = 1;

    [Header("Which stat each work type trains")]
    [SerializeField] private EmployeeStat instinctTrains = EmployeeStat.Fortitude;
    [SerializeField] private EmployeeStat insightTrains = EmployeeStat.Prudence;
    [SerializeField] private EmployeeStat attachmentTrains = EmployeeStat.Temperance;
    [SerializeField] private EmployeeStat repressionTrains = EmployeeStat.Justice;

    [Header("Effect per level above 1")]
    [Tooltip("Fortitude: % more damage dealt per level.")]
    [SerializeField] private float damageDealtPercentPerLevel = 5f;
    [Tooltip("Fortitude: % less damage taken per level.")]
    [SerializeField] private float damageTakenReductionPercentPerLevel = 4f;

    [Tooltip("Prudence: extra max health per level.")]
    [SerializeField] private float maxHealthPerLevel = 15f;
    [Tooltip("Prudence: extra max sanity per level.")]
    [SerializeField] private float maxSanityPerLevel = 15f;

    [Tooltip("Temperance: chance (0-1) at level 1 that a Success fills two steps.")]
    [SerializeField] private float doubleProgressChanceAtLevel1 = 0.05f;
    [Tooltip("Temperance: extra chance per level above 1.")]
    [SerializeField] private float doubleProgressChancePerLevel = 0.05f;

    [Tooltip("Justice: % faster attacks per level.")]
    [SerializeField] private float attackSpeedPercentPerLevel = 5f;
    [Tooltip("Justice: % faster movement per level.")]
    [SerializeField] private float moveSpeedPercentPerLevel = 5f;

    [Header("Debug")]
    [SerializeField] private bool showDebugPanel = true;

    [Header("Current (read only)")]
    [SerializeField] private int[] levels = { 1, 1, 1, 1 };
    [SerializeField] private int[] xp = new int[4];


    public event Action<EmployeeStat, int> OnLevelUp; // stat, new level
    public event Action OnStatsChanged;


    public int MaxLevel => xpForLevel.Length + 1;


    private void Start()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnRunReset += ResetStats;
        }
    }


    private void OnDestroy()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnRunReset -= ResetStats;
        }
    }


    // --------------------------------------------------
    // LEVELS
    // --------------------------------------------------

    public int GetLevel(EmployeeStat stat) => levels[(int)stat];

    public int GetXp(EmployeeStat stat) => xp[(int)stat];

    // Total XP needed for the next level, or -1 at max level.
    public int GetXpForNextLevel(EmployeeStat stat)
    {
        int level = GetLevel(stat);

        return level < MaxLevel ? xpForLevel[level - 1] : -1;
    }


    public EmployeeStat GetTrainedStat(WorkType workType)
    {
        switch (workType)
        {
            case WorkType.Insight: return insightTrains;
            case WorkType.Attachment: return attachmentTrains;
            case WorkType.Repression: return repressionTrains;
            default: return instinctTrains;
        }
    }


    // Called by AbnormalityController after each action this player takes.
    public void RecordAction(WorkType workType, WorkReaction reaction)
    {
        if (workType == WorkType.None)
        {
            return;
        }

        int gain =
            reaction == WorkReaction.Success ? xpOnSuccess :
            reaction == WorkReaction.Neutral ? xpOnNeutral :
            xpOnFailure;

        AddXp(GetTrainedStat(workType), gain);
    }


    public void AddXp(EmployeeStat stat, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        int i = (int)stat;

        xp[i] += amount;

        while (levels[i] < MaxLevel && xp[i] >= xpForLevel[levels[i] - 1])
        {
            SetLevel(stat, levels[i] + 1);
        }

        OnStatsChanged?.Invoke();
    }


    private void SetLevel(EmployeeStat stat, int level)
    {
        PlayerVitals vitals = GetComponent<PlayerVitals>();

        float oldMaxHealth = vitals != null ? vitals.MaxHealth : 0f;
        float oldMaxSanity = vitals != null ? vitals.MaxSanity : 0f;

        levels[(int)stat] = Mathf.Clamp(level, MinLevel, MaxLevel);

        // Raising max health or sanity also tops up the current value by the same amount.
        if (vitals != null && stat == EmployeeStat.Prudence)
        {
            vitals.ChangeHealth(vitals.MaxHealth - oldMaxHealth);
            vitals.ChangeSanity(vitals.MaxSanity - oldMaxSanity);
        }

        Debug.Log(name + "'s " + stat + " rose to level " + levels[(int)stat] + ".");

        OnLevelUp?.Invoke(stat, levels[(int)stat]);
    }


    public void ResetStats()
    {
        for (int i = 0; i < levels.Length; i++)
        {
            levels[i] = MinLevel;
            xp[i] = 0;
        }

        OnStatsChanged?.Invoke();
    }


    // --------------------------------------------------
    // EFFECTS
    // --------------------------------------------------

    private int LevelsAbove1(EmployeeStat stat) => GetLevel(stat) - MinLevel;

    // Fortitude
    public float DamageDealtMultiplier =>
        1f + LevelsAbove1(EmployeeStat.Fortitude) * damageDealtPercentPerLevel / 100f;

    public float DamageTakenMultiplier =>
        Mathf.Clamp01(1f - LevelsAbove1(EmployeeStat.Fortitude) * damageTakenReductionPercentPerLevel / 100f);

    // Prudence
    public float BonusMaxHealth => LevelsAbove1(EmployeeStat.Prudence) * maxHealthPerLevel;

    public float BonusMaxSanity => LevelsAbove1(EmployeeStat.Prudence) * maxSanityPerLevel;

    // Temperance
    public float DoubleProgressChance =>
        Mathf.Clamp01(doubleProgressChanceAtLevel1 + LevelsAbove1(EmployeeStat.Temperance) * doubleProgressChancePerLevel);

    // Justice
    public float AttackSpeedMultiplier =>
        1f + LevelsAbove1(EmployeeStat.Justice) * attackSpeedPercentPerLevel / 100f;

    public float MoveSpeedMultiplier =>
        1f + LevelsAbove1(EmployeeStat.Justice) * moveSpeedPercentPerLevel / 100f;


    // --------------------------------------------------
    // DEBUG
    // --------------------------------------------------

    private void OnGUI()
    {
        if (!showDebugPanel)
        {
            return;
        }

        GUILayout.BeginArea(new Rect(Screen.width - 230, 10, 220, 110), GUI.skin.box);

        foreach (EmployeeStat stat in Enum.GetValues(typeof(EmployeeStat)))
        {
            int next = GetXpForNextLevel(stat);

            GUILayout.Label(
                stat + "  Lv " + GetLevel(stat) +
                (next > 0 ? "  (" + GetXp(stat) + "/" + next + " xp)" : "  (max)")
            );
        }

        GUILayout.EndArea();
    }
}
