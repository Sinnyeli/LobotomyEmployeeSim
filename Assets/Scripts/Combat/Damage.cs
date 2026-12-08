using UnityEngine;

// The four damage types every item deals one of.
public enum DamageType
{
    Physical,   // takes health
    Soothing,   // mental: takes sanity from others, restores an ally's sanity
    Corrupting, // mental: takes sanity, allies included
    Percent     // takes a percentage of the target's max health
}


public struct DamageInfo
{
    public DamageType type;

    // Points of damage, or for Percent, the percentage of max health (10 = 10%).
    public float amount;

    // True when the attacker is on the target's side (another employee).
    public bool fromAlly;

    public GameObject source;

    public DamageInfo(DamageType type, float amount, bool fromAlly = false, GameObject source = null)
    {
        this.type = type;
        this.amount = amount;
        this.fromAlly = fromAlly;
        this.source = source;
    }
}


public interface IDamageable
{
    void TakeDamage(DamageInfo damage);
}
