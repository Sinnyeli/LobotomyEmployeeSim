using System;
using UnityEngine;

// Which abnormality arrives on which day, and in which containment room.
// Default: one new abnormality on each of days 1 to 4, none on day 5 (all four are managed).
// Abnormalities arrive when their day is ready, so players can read about them before Begin Day.
public class AbnormalitySchedule : MonoBehaviour
{
    [Serializable]
    public class Arrival
    {
        [Min(1)] public int day = 1;
        [Tooltip("Index into the FacilityManager's rooms.")]
        [Min(0)] public int roomIndex;
        public AbnormalityData abnormality;
    }


    [SerializeField] private FacilityManager facilityManager;

    [SerializeField] private Arrival[] arrivals =
    {
        new Arrival { day = 1, roomIndex = 0 },
        new Arrival { day = 2, roomIndex = 1 },
        new Arrival { day = 3, roomIndex = 2 },
        new Arrival { day = 4, roomIndex = 3 }
    };


    private int lastPreparedDay;


    private void Start()
    {
        DayManager days = DayManager.Instance;

        if (days == null || facilityManager == null)
        {
            Debug.LogWarning("AbnormalitySchedule needs a DayManager in the scene and a FacilityManager reference.");

            return;
        }

        days.OnDayPrepared += PrepareDay;
        days.OnRunReset += ClearFacility;

        PrepareDay(days.CurrentDay);
    }


    private void OnDestroy()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnDayPrepared -= PrepareDay;
            DayManager.Instance.OnRunReset -= ClearFacility;
        }
    }


    private void PrepareDay(int day)
    {
        if (day == lastPreparedDay)
        {
            return;
        }

        lastPreparedDay = day;

        foreach (Arrival arrival in arrivals)
        {
            if (arrival == null || arrival.day != day)
            {
                continue;
            }

            if (arrival.abnormality == null)
            {
                Debug.LogWarning("Day " + day + " has an arrival with no abnormality set.");

                continue;
            }

            if (facilityManager.AssignAbnormality(arrival.roomIndex, arrival.abnormality))
            {
                Debug.Log(
                    "Day " + day + ": " + arrival.abnormality.abnormalityName +
                    " arrived in room " + arrival.roomIndex + "."
                );
            }
        }
    }


    private void ClearFacility()
    {
        lastPreparedDay = 0;

        foreach (Arrival arrival in arrivals)
        {
            if (arrival != null)
            {
                facilityManager.RemoveAbnormality(arrival.roomIndex);
            }
        }
    }
}
