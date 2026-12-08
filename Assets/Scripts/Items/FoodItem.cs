using UnityEngine;

// Eaten when used: restores the holder's health and sanity, then is gone.
public class FoodItem : HoldableItems
{
    [SerializeField] private float healthRestored = 20f;
    [SerializeField] private float sanityRestored = 10f;


    public override void Use()
    {
        PlayerVitals vitals = GetComponentInParent<PlayerVitals>();

        if (vitals == null || vitals.IsDead)
        {
            return;
        }

        vitals.ChangeHealth(healthRestored);
        vitals.ChangeSanity(sanityRestored);

        Debug.Log(vitals.name + " ate " + name + ".");

        Destroy(gameObject);
    }
}
