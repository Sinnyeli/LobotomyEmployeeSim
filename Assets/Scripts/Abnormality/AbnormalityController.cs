using System;
using UnityEngine;

// Runs work sessions on one abnormality.
//
// Each action (one use of a tool or bare hand) rolls a reaction for its work type:
//   Success -> 1 box, Neutral -> 50/50 for a box, Failure -> nothing.
// Each action fills the progress bar by one step (a Success can fill two, from the worker's
// Temperance). When it is full (Data.actionsRequired), the session is rated by boxes / actions: 66%+ Good, 33%-66% Neutral, 33% or lower Bad.
// The rating may lower the abnormality's counter; at 0, its AbnormalityBehaviours react.
public class AbnormalityController : MonoBehaviour
{
    private const float GoodThreshold = 0.66f;
    private const float BadThreshold = 0.33f;


    [Header("Session (read only)")]
    [SerializeField] private WorkType sessionWorkType = WorkType.None;
    [SerializeField] private int actionsTaken;
    [SerializeField] private int progressSteps;
    [SerializeField] private int boxesGained;
    [SerializeField] private bool workCompleted;
    [SerializeField] private WorkRating lastRating = WorkRating.Neutral;

    [Header("Counter (read only)")]
    [SerializeField] private int counter;


    private Abnormality abnormality;
    private AbnormalityBehaviour[] behaviours;


    // Fired after every action: work type, reaction, whether a box was gained.
    public event Action<WorkType, WorkReaction, bool> OnActionResolved;

    // Fired when the progress bar fills: rating, boxes, actions.
    public event Action<WorkRating, int, int> OnWorkCompleted;

    // Fired when the counter changes: new value, max.
    public event Action<int, int> OnCounterChanged;

    public event Action OnCounterReachedZero;


    // --------------------------------------------------
    // PROPERTIES
    // --------------------------------------------------

    public AbnormalityData Data => abnormality != null ? abnormality.Data : null;
    public bool WorkCompleted => workCompleted;
    public WorkType SessionWorkType => sessionWorkType;
    public int ActionsTaken => actionsTaken;
    public int ActionsRequired => Data != null ? Mathf.Max(1, Data.actionsRequired) : 1;
    public int BoxesGained => boxesGained;
    public int ProgressSteps => progressSteps;
    public float Progress => Mathf.Clamp01((float)progressSteps / ActionsRequired);
    public WorkRating LastRating => lastRating;
    public int Counter => counter;
    public bool HasCounter => Data != null && Data.maxCounter > 0;


    // --------------------------------------------------
    // LIFECYCLE
    // --------------------------------------------------

    private void Awake()
    {
        abnormality = GetComponent<Abnormality>();
        behaviours = GetComponents<AbnormalityBehaviour>();

        ResetCounter();
    }


    private void Start()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnDayBegan += HandleDayBegan;
        }
    }


    private void OnDestroy()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnDayBegan -= HandleDayBegan;
        }
    }


    private void HandleDayBegan(int day)
    {
        if (Data != null && Data.resetCounterEachDay)
        {
            ResetCounter();
        }
    }


    // --------------------------------------------------
    // WORK
    // --------------------------------------------------

    // Called by WorkResolver. One call is one action.
    public void ReceiveWork(WorkContribution contribution, PlayerStats worker = null)
    {
        if (contribution == null)
        {
            return;
        }

        PerformAction(contribution.workType, worker);
    }


    // worker is the player taking the action: they gain stat XP, and their Temperance
    // may let a Success fill two steps. Null (tests) means one step and no XP.
    public void PerformAction(WorkType workType, PlayerStats worker = null)
    {
        if (workCompleted || workType == WorkType.None)
        {
            return;
        }

        if (Data == null)
        {
            Debug.LogWarning("AbnormalityData is missing.");

            return;
        }

        // In a containment unit, work only counts once the abnormality door is open (Extraction).
        AbnormalityRoom room = GetComponentInParent<AbnormalityRoom>();

        if (room != null && room.CurrentState != AbnormalityRoom.RoomState.Extraction)
        {
            Debug.Log("Work refused: open the abnormality door first (room is " + room.CurrentState + ").");

            return;
        }

        // A session sticks to the work type of its first action.
        if (sessionWorkType == WorkType.None)
        {
            sessionWorkType = workType;
        }
        else if (workType != sessionWorkType)
        {
            Debug.Log(
                "This session is " + sessionWorkType + " work. " +
                workType + " actions are ignored until it ends."
            );

            return;
        }

        WorkReaction reaction = RollReaction(workType, worker);

        bool gotBox =
            reaction == WorkReaction.Success ||
            (reaction == WorkReaction.Neutral && UnityEngine.Random.value < 0.5f);

        actionsTaken++;

        int steps = 1;

        if (reaction == WorkReaction.Success &&
            worker != null &&
            UnityEngine.Random.value < worker.DoubleProgressChance)
        {
            steps = 2;
        }

        progressSteps = Mathf.Min(progressSteps + steps, ActionsRequired);

        if (worker != null)
        {
            worker.RecordAction(workType, reaction);
        }

        if (gotBox)
        {
            boxesGained++;
        }

        Debug.Log(
            Data.abnormalityName + " " + workType + " action " +
            progressSteps + "/" + ActionsRequired + ": " + reaction +
            (steps > 1 ? " (Temperance: double step)" : "") +
            (gotBox ? " (+1 box)" : "") + ". Boxes: " + boxesGained
        );

        OnActionResolved?.Invoke(workType, reaction, gotBox);

        foreach (AbnormalityBehaviour behaviour in behaviours)
        {
            behaviour.OnActionResolved(workType, reaction, gotBox);
        }

        if (progressSteps >= ActionsRequired)
        {
            CompleteWork();
        }
    }


    // Odds can depend on the worker's level in the stat this work type trains (level 1 without a worker).
    private WorkReaction RollReaction(WorkType workType, PlayerStats worker)
    {
        AbnormalityWorkResponse response = Data.GetResponse(workType);

        int level = worker != null ? worker.GetLevel(worker.GetTrainedStat(workType)) : PlayerStats.MinLevel;

        float success = response != null ? response.GetSuccessChance(level) : 0.5f;
        float neutral = response != null ? response.GetNeutralChance(level) : 0.3f;

        float roll = UnityEngine.Random.value;

        if (roll < success)
        {
            return WorkReaction.Success;
        }

        if (roll < success + neutral)
        {
            return WorkReaction.Neutral;
        }

        return WorkReaction.Failure;
    }


    private void CompleteWork()
    {
        workCompleted = true;

        lastRating = RateSession(boxesGained, actionsTaken);

        Debug.Log(
            "WORK COMPLETE on " + Data.abnormalityName + ": " +
            boxesGained + "/" + actionsTaken + " boxes, rated " + lastRating + "."
        );

        OnWorkCompleted?.Invoke(lastRating, boxesGained, actionsTaken);

        foreach (AbnormalityBehaviour behaviour in behaviours)
        {
            behaviour.OnWorkCompleted(lastRating, boxesGained, actionsTaken);
        }

        int drop = Data.GetCounterDrop(lastRating);

        if (drop > 0)
        {
            ReduceCounter(drop);
        }
    }


    public static WorkRating RateSession(int boxes, int actions)
    {
        if (actions <= 0)
        {
            return WorkRating.Bad;
        }

        float ratio = (float)boxes / actions;

        if (ratio >= GoodThreshold)
        {
            return WorkRating.Good;
        }

        if (ratio <= BadThreshold)
        {
            return WorkRating.Bad;
        }

        return WorkRating.Neutral;
    }


    // Ends the session so the next one can start fresh. Called when the room closes again.
    public void ResetWork()
    {
        // Leaving before the bar is full gives no boxes, and some abnormalities react to it.
        if (!workCompleted && actionsTaken > 0 && Data != null)
        {
            Debug.Log(Data.abnormalityName + " work abandoned after " + actionsTaken + " actions.");

            foreach (AbnormalityBehaviour behaviour in behaviours)
            {
                behaviour.OnWorkAbandoned(sessionWorkType, actionsTaken);
            }

            ReduceCounter(Data.counterDropOnAbandon);
        }

        sessionWorkType = WorkType.None;
        actionsTaken = 0;
        progressSteps = 0;
        boxesGained = 0;
        workCompleted = false;

        Debug.Log("Work session reset.");
    }


    // Called by the room once a finished session's boxes are counted toward the quota.
    public void NotifyBoxesDelivered(int boxes, bool quotaJustMet)
    {
        foreach (AbnormalityBehaviour behaviour in behaviours)
        {
            behaviour.OnBoxesDelivered(boxes, quotaJustMet);
        }
    }


    // Boxes from the finished session. 0 while the session is still running.
    public int GetWorkReward()
    {
        return workCompleted ? boxesGained : 0;
    }


    // --------------------------------------------------
    // COUNTER
    // --------------------------------------------------

    public void ReduceCounter(int amount)
    {
        if (!HasCounter || counter <= 0 || amount <= 0)
        {
            return;
        }

        SetCounter(counter - amount);

        if (counter == 0)
        {
            Debug.Log(Data.abnormalityName + "'s counter reached 0.");

            OnCounterReachedZero?.Invoke();

            foreach (AbnormalityBehaviour behaviour in behaviours)
            {
                behaviour.OnCounterReachedZero();
            }
        }
    }


    public void RestoreCounter(int amount)
    {
        if (!HasCounter || amount <= 0)
        {
            return;
        }

        SetCounter(counter + amount);
    }


    public void ResetCounter()
    {
        SetCounter(Data != null ? Data.maxCounter : 0);
    }


    private void SetCounter(int value)
    {
        int max = Data != null ? Data.maxCounter : 0;

        counter = Mathf.Clamp(value, 0, max);

        OnCounterChanged?.Invoke(counter, max);
    }
}
