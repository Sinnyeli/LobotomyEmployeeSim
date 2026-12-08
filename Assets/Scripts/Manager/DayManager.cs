using System;
using System.Collections;
using UnityEngine;

// Runs the day loop for one run of the facility.
// PreDay  -> players prep, anyone can Begin Day.
// Shift   -> work produces boxes; End Day unlocks once the quota is met.
// Closing -> End Day was pressed: a short warning, then every containment room is purged.
// RunOver -> after the last day, show results, then ResetRun() starts again at day 1.
public class DayManager : MonoBehaviour
{
    public enum DayPhase
    {
        PreDay,
        Shift,
        Closing,
        RunOver
    }


    public static DayManager Instance { get; private set; }


    [Header("Run")]
    [Tooltip("Box quota for each day. The run length is the number of entries.")]
    [SerializeField] private int[] quotaPerDay = { 20, 28, 36, 46, 56 };

    [Tooltip("Seconds between pressing End Day and the containment rooms being purged.")]
    [SerializeField] private float closingDelay = 10f;


    [Header("State (read only)")]
    [SerializeField] private DayPhase currentPhase = DayPhase.PreDay;
    [SerializeField] private int currentDay = 1;
    [SerializeField] private int boxesToday;
    [SerializeField] private int savedBoxes;


    // Fired after the phase changes. Rooms, UI and research listen to these.
    public event Action<int> OnDayPrepared;       // day number, fired when a day is ready to begin
    public event Action<int> OnDayBegan;          // day number
    public event Action<float> OnDayClosing;      // seconds until the purge
    public event Action OnFacilityPurge;          // containment rooms wipe everything but the abnormality
    public event Action<int, int> OnDayEnded;     // day number, excess boxes
    public event Action<int> OnRunFinished;       // final score
    public event Action OnRunReset;
    public event Action<int, int> OnBoxesChanged; // boxes today, quota
    public event Action<int> OnSavedBoxesChanged; // spendable saved boxes


    // --------------------------------------------------
    // PROPERTIES
    // --------------------------------------------------

    public DayPhase CurrentPhase => currentPhase;
    public int CurrentDay => currentDay;
    public int TotalDays => quotaPerDay.Length;
    public int BoxesToday => boxesToday;
    // Excess boxes from finished days. Spent on revives and equipment; what is left is the final score.
    public int SavedBoxes => savedBoxes;
    public int RunScore => savedBoxes;
    public bool IsPrepTime => currentPhase == DayPhase.PreDay;
    public bool IsShiftActive => currentPhase == DayPhase.Shift;
    public float ClosingTimeLeft { get; private set; }
    public int CurrentQuota => GetQuota(currentDay);
    public bool IsQuotaMet => boxesToday >= CurrentQuota;


    // --------------------------------------------------
    // LIFECYCLE
    // --------------------------------------------------

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                "More than one DayManager in the scene. " +
                "Destroying the extra one."
            );

            Destroy(gameObject);

            return;
        }

        Instance = this;
    }


    private void Start()
    {
        // Other managers subscribe in their Awake or OnEnable, so day 1 is announced here.
        OnDayPrepared?.Invoke(currentDay);
    }


    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }


    // --------------------------------------------------
    // DAY CONTROL
    // --------------------------------------------------

    public bool BeginDay()
    {
        if (currentPhase != DayPhase.PreDay)
        {
            Debug.Log("Cannot begin day: a day is already running or the run is over.");

            return false;
        }

        boxesToday = 0;
        currentPhase = DayPhase.Shift;

        Debug.Log("Day " + currentDay + " began. Quota: " + CurrentQuota);

        OnDayBegan?.Invoke(currentDay);
        OnBoxesChanged?.Invoke(boxesToday, CurrentQuota);

        return true;
    }


    public bool TryEndDay()
    {
        if (currentPhase != DayPhase.Shift)
        {
            Debug.Log("Cannot end day: no day is running.");

            return false;
        }

        if (!IsQuotaMet)
        {
            Debug.Log(
                "Cannot end day: quota not met (" +
                boxesToday + " / " + CurrentQuota + ")."
            );

            return false;
        }

        StartCoroutine(CloseDay());

        return true;
    }


    // Warn everyone, wait, purge the containment rooms, then finish the day.
    private IEnumerator CloseDay()
    {
        currentPhase = DayPhase.Closing;
        ClosingTimeLeft = closingDelay;

        Debug.Log("Day ending. Leave the containment rooms within " + closingDelay + " seconds.");

        OnDayClosing?.Invoke(closingDelay);

        while (ClosingTimeLeft > 0f)
        {
            ClosingTimeLeft -= Time.deltaTime;

            yield return null;
        }

        ClosingTimeLeft = 0f;

        OnFacilityPurge?.Invoke();

        FinishDay();
    }


    private void FinishDay()
    {
        // Excess boxes are saved for revives and equipment. Today's count does not carry over.
        int excess = Mathf.Max(0, boxesToday - CurrentQuota);

        savedBoxes += excess;

        OnSavedBoxesChanged?.Invoke(savedBoxes);

        int endedDay = currentDay;

        Debug.Log("Day " + endedDay + " ended. Excess boxes: " + excess);

        OnDayEnded?.Invoke(endedDay, excess);

        if (endedDay >= TotalDays)
        {
            currentPhase = DayPhase.RunOver;

            Debug.Log("Run finished. Final score: " + savedBoxes);

            OnRunFinished?.Invoke(savedBoxes);

            return;
        }

        currentDay++;
        boxesToday = 0;
        currentPhase = DayPhase.PreDay;

        OnBoxesChanged?.Invoke(boxesToday, CurrentQuota);
        OnDayPrepared?.Invoke(currentDay);
    }


    // Starts the facility over at day 1. Research is wiped by ResearchManager
    // listening to OnRunReset.
    public void ResetRun()
    {
        currentDay = 1;
        boxesToday = 0;
        savedBoxes = 0;
        OnSavedBoxesChanged?.Invoke(savedBoxes);
        currentPhase = DayPhase.PreDay;

        Debug.Log("Facility reset to day 1.");

        OnRunReset?.Invoke();
        OnBoxesChanged?.Invoke(boxesToday, CurrentQuota);
        OnDayPrepared?.Invoke(currentDay);
    }


    // --------------------------------------------------
    // BOXES
    // --------------------------------------------------

    public void AddBoxes(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        if (currentPhase != DayPhase.Shift && currentPhase != DayPhase.Closing)
        {
            Debug.LogWarning("Boxes produced outside a shift were ignored.");

            return;
        }

        boxesToday += amount;

        OnBoxesChanged?.Invoke(boxesToday, CurrentQuota);
    }


    public bool TrySpendSavedBoxes(int amount)
    {
        if (amount < 0 || savedBoxes < amount)
        {
            return false;
        }

        savedBoxes -= amount;

        OnSavedBoxesChanged?.Invoke(savedBoxes);

        return true;
    }


    public int GetQuota(int day)
    {
        if (quotaPerDay == null || quotaPerDay.Length == 0)
        {
            return 0;
        }

        int index = Mathf.Clamp(day - 1, 0, quotaPerDay.Length - 1);

        return quotaPerDay[index];
    }
}
