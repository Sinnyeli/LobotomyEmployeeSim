using UnityEngine;

public class HoldableItems: MonoBehaviour, IUsable
{
    [Header("Damage")]
    [Tooltip("Every item deals one damage type.")]
    [SerializeField] protected DamageType damageType = DamageType.Physical;
    [SerializeField] protected float damageAmount = 10f;

    public DamageType DamageType => damageType;


    public virtual void Use()
    {
        Debug.Log(gameObject.name + " used.");
    }


    // Damage this item deals to a target. fromAlly matters for the mental types.
    // The holder's Fortitude raises it.
    public DamageInfo MakeDamage(bool targetIsAlly)
    {
        PlayerStats stats = HolderStats;
        float amount = damageAmount * (stats != null ? stats.DamageDealtMultiplier : 1f);

        return new DamageInfo(damageType, amount, targetIsAlly, gameObject);
    }


    // Stats of the player holding this item, or null when it is on the ground.
    protected PlayerStats HolderStats => GetComponentInParent<PlayerStats>();


    // Cooldown between uses, shortened by the holder's Justice.
    protected float ScaleCooldown(float seconds)
    {
        PlayerStats stats = HolderStats;

        return stats != null ? seconds / stats.AttackSpeedMultiplier : seconds;
    }
}
