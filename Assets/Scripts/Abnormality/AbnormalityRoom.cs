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


    public IReadOnlyList<Player> PlayersInside => playersInside;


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


        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnFacilityPurge += PurgeRoom;
        }


        if (assignedAbnormality == null)
        {
            ChangeState(RoomState.Inactive);
        }
        else if (abnormalityInstance == null)
        {
            // Skip if something (like the day schedule) already assigned and spawned it.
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

        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnFacilityPurge -= PurgeRoom;
        }
    }


    // --------------------------------------------------
    // END-OF-DAY PURGE
    // --------------------------------------------------

    // Hard reset at the end of the day: everyone still inside dies, loose items inside
    // are destroyed, and the room returns to Closed. Only the abnormality is left.
    public void PurgeRoom()
    {
        if (currentState == RoomState.Inactive)
        {
            return;
        }

        foreach (Player player in new List<Player>(playersInside))
        {
            if (player == null)
            {
                continue;
            }

            PlayerVitals vitals = player.GetComponent<PlayerVitals>();

            if (vitals != null)
            {
                vitals.Kill();
            }
            else
            {
                player.SetStatus(PlayerStatus.Dead);
            }

            Debug.Log(player.name + " was still inside when the room was purged.");
        }

        playersInside.Clear();

        DestroyLooseItemsInside();

        ChangeState(RoomState.Closed);

        // Closed already resets work when the state changes; make sure it also happens
        // when the room was already Closed.
        ResetAbnormalityWork();
    }


    private void DestroyLooseItemsInside()
    {
        AbnormalityEmployeeZone[] zones = GetComponentsInChildren<AbnormalityEmployeeZone>();

        if (zones.Length == 0)
        {
            return;
        }

        foreach (HoldableItems item in FindObjectsOfType<HoldableItems>())
        {
            // Items in someone's hands leave with them.
            if (item.GetComponentInParent<Player>() != null)
            {
                continue;
            }

            foreach (AbnormalityEmployeeZone zone in zones)
            {
                Collider area = zone.GetComponent<Collider>();

                if (area != null && area.bounds.Contains(item.transform.position))
                {
                    Destroy(item.gameObject);

                    break;
                }
            }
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
    bool quotaJustMet = false;

    if (DayManager.Instance != null)
    {
        bool wasMet = DayManager.Instance.IsQuotaMet;

        DayManager.Instance.AddBoxes(totalBoxes);

        quotaJustMet = !wasMet && DayManager.Instance.IsQuotaMet;
    }

    controller.NotifyBoxesDelivered(totalBoxes, quotaJustMet);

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


    TryGiveGift();
}


// A finished session has a chance to give one player inside the abnormality's gift.
private void TryGiveGift()
{
    if (assignedAbnormality == null ||
        assignedAbnormality.gift == null ||
        playersInside.Count == 0)
    {
        return;
    }

    if (Random.value >= assignedAbnormality.giftChance)
    {
        return;
    }

    Player lucky = playersInside[Random.Range(0, playersInside.Count)];
    PlayerGifts gifts = lucky != null ? lucky.GetComponent<PlayerGifts>() : null;

    if (gifts != null)
    {
        gifts.Equip(assignedAbnormality.gift);
    }
}


}