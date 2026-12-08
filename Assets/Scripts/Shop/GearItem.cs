using UnityEngine;

public enum GearCategory
{
    Weapon,
    Armor
}


// A weapon or armor sold at the hub consoles for saved boxes, prep time only.
[CreateAssetMenu(
    fileName = "New Gear",
    menuName = "Game/Gear Item"
)]
public class GearItem : ScriptableObject
{
    public string displayName;

    [TextArea(2, 4)]
    public string description;

    public GearCategory category;

    [Min(0)] public int cost = 10;

    [Tooltip("Spawned at the console when bought (a weapon item, or an ArmorItem).")]
    public GameObject prefab;

    [Header("Unlock (optional)")]
    [Tooltip("If set, this gear is only for sale once this research is unlocked for the abnormality.")]
    public AbnormalityData requiredAbnormality;
    public ResearchUnlock requiredUnlock = ResearchUnlock.Weapon;


    public bool IsUnlocked()
    {
        if (requiredAbnormality == null)
        {
            return true;
        }

        return ResearchManager.Instance != null &&
               ResearchManager.Instance.IsUnlocked(requiredAbnormality, requiredUnlock);
    }
}
