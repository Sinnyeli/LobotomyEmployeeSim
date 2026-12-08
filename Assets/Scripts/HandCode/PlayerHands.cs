using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class PlayerHands : MonoBehaviour
{
    public HoldableItems leftHandItem;
    public HoldableItems rightHandItem;

    [Header("Where held items sit (optional)")]
    [SerializeField] private Transform leftHandAnchor;
    [SerializeField] private Transform rightHandAnchor;


    public HoldableItems GetItem(HandType hand)
    {
        if (hand == HandType.Left)
        {
            return leftHandItem;
        }

        return rightHandItem;
    }


    // Puts an item in a hand. Fails if that hand is already full.
    public bool Hold(HandType hand, HoldableItems item)
    {
        if (item == null || GetItem(hand) != null)
        {
            return false;
        }

        if (hand == HandType.Left)
        {
            leftHandItem = item;
        }
        else
        {
            rightHandItem = item;
        }

        Transform anchor = hand == HandType.Left ? leftHandAnchor : rightHandAnchor;

        item.transform.SetParent(anchor != null ? anchor : transform, false);
        item.transform.localPosition = Vector3.zero;
        item.transform.localRotation = Quaternion.identity;

        SetPhysics(item, false);

        item.gameObject.SetActive(true);

        return true;
    }


    // Empties a hand and returns what was in it (still parented to the player).
    public HoldableItems Release(HandType hand)
    {
        HoldableItems item = GetItem(hand);

        if (hand == HandType.Left)
        {
            leftHandItem = null;
        }
        else
        {
            rightHandItem = null;
        }

        return item;
    }


    private static void SetPhysics(HoldableItems item, bool on)
    {
        Rigidbody body = item.GetComponent<Rigidbody>();

        if (body != null)
        {
            body.isKinematic = !on;
        }

        foreach (Collider c in item.GetComponentsInChildren<Collider>())
        {
            c.enabled = on;
        }
    }
}
