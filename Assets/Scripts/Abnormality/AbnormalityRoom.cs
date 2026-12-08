using UnityEngine;
using System.Collections.Generic;

public class AbnormalityRoom : MonoBehaviour
{
    public enum RoomState
    {
        Inactive,
        Closed,
        Entering,
        Reviewing,
        Extraction,
        Exiting,
        Breaching
    }


    [Header("Abnormality")]
    [SerializeField] private Transform abnormalitySpawnPoint;

    private AbnormalityData assignedAbnormality;
    private GameObject abnormalityInstance;


    [Header("Doors")]
    [SerializeField] private DoorController outerDoor;
    [SerializeField] private DoorController abnormalityDoor;


    [Header("Room State")]
    [SerializeField] private RoomState currentState =
        RoomState.Inactive;


    [Header("Players")]
    [SerializeField] private List<Player> playersInside = new List<Player>();


    // --------------------------------------------------
    // PROPERTIES
    // --------------------------------------------------

    public RoomState CurrentState
    {
        get
        {
            return currentState;
        }
    }


    public AbnormalityData AssignedAbnormality
    {
        get
        {
            return assignedAbnormality;
        }
    }


    // --------------------------------------------------
    // START
    // --------------------------------------------------

    private void Start()
    {
        if (outerDoor != null)
        {
            outerDoor.OnDoorClosed += OnOuterDoorClosed;
        }


        if (assignedAbnormality == null)
        {
            ChangeState(RoomState.Inactive);
        }
        else
        {
            SpawnAbnormality();

            ChangeState(RoomState.Closed);
        }
    }


    private void OnDestroy()
    {
        if (outerDoor != null)
        {
            outerDoor.OnDoorClosed -= OnOuterDoorClosed;
        }
    }


    // --------------------------------------------------
    // ASSIGN ABNORMALITY
    // --------------------------------------------------

    public void AssignAbnormality(
        AbnormalityData abnormality)
    {
        if (abnormality == null)
        {
            Debug.LogWarning(
                "Cannot assign a null abnormality."
            );

            return;
        }


        if (abnormalityInstance != null)
        {
            Destroy(abnormalityInstance);

            abnormalityInstance = null;
        }


        assignedAbnormality = abnormality;


        SpawnAbnormality();


        ChangeState(RoomState.Closed);
    }


    // --------------------------------------------------
    // REMOVE ABNORMALITY
    // --------------------------------------------------

    public void RemoveAbnormality()
    {
        if (abnormalityInstance != null)
        {
            Destroy(abnormalityInstance);

            abnormalityInstance = null;
        }


        assignedAbnormality = null;
        playersInside.Clear();


        ChangeState(RoomState.Inactive);
    }


    // --------------------------------------------------
    // SPAWN ABNORMALITY
    // --------------------------------------------------

    private void SpawnAbnormality()
    {
        if (assignedAbnormality == null)
        {
            return;
        }


        if (assignedAbnormality.abnormalityPrefab == null)
        {
            Debug.LogWarning(
                "Abnormality prefab is missing for " +
                assignedAbnormality.abnormalityName
            );

            return;
        }


        if (abnormalitySpawnPoint == null)
        {
            Debug.LogWarning(
                "Abnormality spawn point is missing."
            );

            return;
        }


        abnormalityInstance = Instantiate(
            assignedAbnormality.abnormalityPrefab,
            abnormalitySpawnPoint.position,
            abnormalitySpawnPoint.rotation
        );


        abnormalityInstance.transform.SetParent(
            abnormalitySpawnPoint
        );
    }


    // --------------------------------------------------
    // PLAYER TRACKING
    // --------------------------------------------------

  public void PlayerEntered(Player player)
{
    if (player == null)
    {
        return;
    }

    if (!playersInside.Contains(player))
    {
        playersInside.Add(player);
    }


    if (currentState == RoomState.Entering)
    {
        ChangeState(RoomState.Reviewing);
    }
}


public void PlayerExited(Player player)
{
    if (player == null)
    {
        return;
    }

    playersInside.Remove(player);


    if (
        playersInside.Count == 0 &&
        currentState == RoomState.Exiting)
    {
        ChangeState(RoomState.Closed);
    }
}

    public bool HasPlayersInside()
    {
       return playersInside.Count > 0;
    }


    public int GetPlayerCount()
    {
        return playersInside.Count;
    }


    // --------------------------------------------------
    // ABNORMALITY CHECK
    // --------------------------------------------------

    public bool HasAbnormality()
    {
        if (assignedAbnormality == null)
        {
            return false;
        }

        return true;
    }


    // --------------------------------------------------
    // STATE CHANGE
    // --------------------------------------------------

    public void ChangeState(RoomState newState)
    {
        if (currentState == newState)
        {
            return;
        }


        ExitState(currentState);


        currentState = newState;


        EnterState(currentState);
    }


    // --------------------------------------------------
    // ENTER STATE
    // --------------------------------------------------

    private void EnterState(RoomState state)
    {
        if (state == RoomState.Inactive)
        {
            EnterInactiveState();
        }


        if (state == RoomState.Closed)
        {
            EnterClosedState();
        }


        if (state == RoomState.Entering)
        {
            EnterEnteringState();
        }


        if (state == RoomState.Reviewing)
        {
            EnterReviewingState();
        }


        if (state == RoomState.Extraction)
        {
            EnterExtractionState();
        }


        if (state == RoomState.Exiting)
        {
            EnterExitingState();
        }


        if (state == RoomState.Breaching)
        {
            EnterBreachingState();
        }
    }


    // --------------------------------------------------
    // EXIT STATE
    // --------------------------------------------------

    private void ExitState(RoomState state)
    {
        if (state == RoomState.Inactive)
        {
            ExitInactiveState();
        }


        if (state == RoomState.Closed)
        {
            ExitClosedState();
        }


        if (state == RoomState.Entering)
        {
            ExitEnteringState();
        }


        if (state == RoomState.Reviewing)
        {
            ExitReviewingState();
        }


        if (state == RoomState.Extraction)
        {
            ExitExtractionState();
        }


        if (state == RoomState.Exiting)
        {
            ExitExitingState();
        }


        if (state == RoomState.Breaching)
        {
            ExitBreachingState();
        }
    }


    // --------------------------------------------------
    // INACTIVE
    // --------------------------------------------------

    private void EnterInactiveState()
    {
        CloseOuterDoor();
        CloseAbnormalityDoor();
    }


    private void ExitInactiveState()
    {
    }


    // --------------------------------------------------
    // CLOSED
    // --------------------------------------------------

    private void EnterClosedState()
    {
        CloseOuterDoor();
        CloseAbnormalityDoor();
        
        // A work session ends when the room
        // completely returns to Closed.
        ResetAbnormalityWork();
    }


    private void ExitClosedState()
    {
    }


    // --------------------------------------------------
    // ENTERING
    // --------------------------------------------------

    private void EnterEnteringState()
    {
        OpenOuterDoor();
        CloseAbnormalityDoor();
    }


    private void ExitEnteringState()
    {
    }


    // --------------------------------------------------
    // REVIEWING
    // --------------------------------------------------

    private void EnterReviewingState()
    {
        CloseOuterDoor();
        CloseAbnormalityDoor();
    }


    private void ExitReviewingState()
    {
    }


    // --------------------------------------------------
    // EXTRACTION
    // --------------------------------------------------

    private void EnterExtractionState()
    {
        CloseOuterDoor();
        OpenAbnormalityDoor();
    }


    private void ExitExtractionState()
    {
    }


    // --------------------------------------------------
    // EXITING
    // --------------------------------------------------

    private void EnterExitingState()
    {
        DistributeReward();
        CloseAbnormalityDoor();
        OpenOuterDoor();
    }


    private void ExitExitingState()
    {
    }


    // --------------------------------------------------
    // BREACHING
    // --------------------------------------------------

    private void EnterBreachingState()
    {
        OpenOuterDoor();
        OpenAbnormalityDoor();
    }


    private void ExitBreachingState()
    {
    }


    // --------------------------------------------------
    // RESET WORK
    // --------------------------------------------------

    private void ResetAbnormalityWork()
    {
        if (abnormalityInstance == null)
        {
            return;
        }


        AbnormalityController controller =
            abnormalityInstance.GetComponent<
                AbnormalityController
            >();


        if (controller == null)
        {
            Debug.LogWarning(
                "Abnormality instance has no " +
                "AbnormalityController."
            );

            return;
        }


        controller.ResetWork();


        Debug.Log(
            "Abnormality work session reset."
        );
    }


    // --------------------------------------------------
    // OUTER DOOR CALLBACK
    // --------------------------------------------------

    private void OnOuterDoorClosed()
    {
        if (currentState == RoomState.Inactive)
        {
            return;
        }


        if (currentState == RoomState.Entering)
        {
            if (HasPlayersInside())
            {
                ChangeState(
                    RoomState.Reviewing
                );
            }
            else
            {
                ChangeState(
                    RoomState.Closed
                );
            }

            return;
        }


        if (currentState == RoomState.Exiting)
        {
            if (HasPlayersInside())
            {
                ChangeState(
                    RoomState.Reviewing
                );
            }
            else
            {
                ChangeState(
                    RoomState.Closed
                );
            }

            return;
        }
    }


    // --------------------------------------------------
    // DOORS
    // --------------------------------------------------

    private void OpenOuterDoor()
    {
        if (outerDoor == null)
        {
            return;
        }


        outerDoor.OpenDoor();
    }


    private void CloseOuterDoor()
    {
        if (outerDoor == null)
        {
            return;
        }


        outerDoor.CloseDoor();
    }


    private void OpenAbnormalityDoor()
    {
        if (abnormalityDoor == null)
        {
            return;
        }


        abnormalityDoor.OpenDoor();
    }


    private void CloseAbnormalityDoor()
    {
        if (abnormalityDoor == null)
        {
            return;
        }


        abnormalityDoor.CloseDoor();
    }
private void DistributeReward()
{
    if (abnormalityInstance == null)
    {
        return;
    }


    if (playersInside.Count == 0)
    {
        Debug.LogWarning(
            "Cannot distribute reward. " +
            "There are no players inside the room."
        );

        return;
    }


    AbnormalityController controller =
        abnormalityInstance.GetComponent<
            AbnormalityController
        >();


    if (controller == null)
    {
        Debug.LogWarning(
            "Cannot distribute reward. " +
            "AbnormalityController is missing."
        );

        return;
    }


    int totalBoxes =
        controller.GetWorkReward();


    if (totalBoxes <= 0)
    {
        return;
    }


    // Count the boxes toward today's quota and research on this abnormality.
    if (DayManager.Instance != null)
    {
        DayManager.Instance.AddBoxes(totalBoxes);
    }

    if (ResearchManager.Instance != null)
    {
        ResearchManager.Instance.AddResearchFromBoxes(
            assignedAbnormality,
            totalBoxes
        );
    }


    int boxesPerPlayer =
        Mathf.CeilToInt(
            (float)totalBoxes /
            playersInside.Count
        );


    Debug.Log(
        "Distributing " +
        totalBoxes +
        " Boxes among " +
        playersInside.Count +
        " players. " +
        "Each player receives " +
        boxesPerPlayer +
        " Boxes."
    );


    foreach (Player player in playersInside)
    {
        player.ReceiveBoxes(
            boxesPerPlayer
        );
    }
}


}