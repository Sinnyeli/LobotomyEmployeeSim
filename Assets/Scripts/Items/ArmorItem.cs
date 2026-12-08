using UnityEngine;

// Worn when used: replaces the holder's armor. Values are damage multipliers per type
// (1 = normal, 0.5 = half damage, 1.5 = weak to it).
public class ArmorItem : HoldableItems
{
    [Header("Damage taken multipliers")]
    [SerializeField] private float physical = 0.8f;
    [SerializeField] private float soothing = 1f;
    [SerializeField] private float corrupting = 1f;
    [SerializeField] private float percent = 1.2f;


    public override void Use()
    {
        PlayerVitals vitals = GetComponentInParent<PlayerVitals>();

        if (vitals != null)
        {
            vitals.EquipArmor(this);
        }
    }


    public float GetMultiplier(GiftStat resistStat)
    {
        switch (resistStat)
        {
            case GiftStat.PhysicalResistPercent: return physical;
            case GiftStat.SoothingResistPercent: return soothing;
            case GiftStat.CorruptingResistPercent: return corrupting;
            case GiftStat.PercentResistPercent: return percent;
            default: return 1f;
        }
    }
}
