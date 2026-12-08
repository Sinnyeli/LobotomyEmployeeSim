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
    public DamageInfo MakeDamage(bool targetIsAlly)
    {
        return new DamageInfo(damageType, damageAmount, targetIsAlly, gameObject);
    }
}
