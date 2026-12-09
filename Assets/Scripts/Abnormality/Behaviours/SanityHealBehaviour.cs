using System.Collections.Generic;
using UnityEngine;

// A calming abnormality.
//  - A session rated Good heals the sanity of the employees working on it.
//  - If the boxes from a session here are the ones that fill today's quota,
//    every employee in this abnormality's wing has their sanity healed.
public class SanityHealBehaviour : AbnormalityBehaviour
{
    [Header("Good work")]
    [Tooltip("Sanity healed for each worker after a Good session, as a % of their max sanity.")]
    [SerializeField] private float goodWorkHealPercent = 30f;

    [Header("Quota filled here")]
    [Tooltip("Sanity healed for everyone in the wing when this abnormality's boxes fill the quota, as a % of max sanity.")]
    [SerializeField] private float wingHealPercent = 50f;

    [Tooltip("Optional. Leave empty to use the default facility layout to find wings.")]
    [SerializeField] private FacilityLayout layout;


    private FacilityLayout Layout => layout != null ? layout : FacilityLayout.Default;


    public override void OnWorkCompleted(WorkRating rating, int boxes, int actions)
    {
        if (rating != WorkRating.Good)
        {
            return;
        }

        AbnormalityRoom room = Room;

        if (room == null)
        {
            return;
        }

        foreach (Player player in room.PlayersInside)
        {
            Heal(player, goodWorkHealPercent);
        }

        Debug.Log(name + ": Good work soothes the workers (+" + goodWorkHealPercent + "% sanity).");
    }


    public override void OnBoxesDelivered(int boxes, bool quotaJustMet)
    {
        if (!quotaJustMet)
        {
            return;
        }

        string wing = Layout.FindWingAt(transform.position);

        if (string.IsNullOrEmpty(wing))
        {
            Debug.LogWarning(name + " is not inside any wing of the layout, so the wing heal was skipped.");

            return;
        }

        int healed = 0;

        foreach (Player player in FindObjectsOfType<Player>())
        {
            if (Layout.FindWingAt(player.transform.position) == wing && Heal(player, wingHealPercent))
            {
                healed++;
            }
        }

        Debug.Log(
            name + " filled the quota: " + healed + " employee(s) in the " + wing +
            " wing were soothed (+" + wingHealPercent + "% sanity)."
        );
    }


    private static bool Heal(Player player, float percent)
    {
        PlayerVitals vitals = player != null ? player.GetComponent<PlayerVitals>() : null;

        if (vitals == null || vitals.IsDead)
        {
            return false;
        }

        vitals.ChangeSanity(vitals.MaxSanity * percent / 100f);

        return true;
    }
}
