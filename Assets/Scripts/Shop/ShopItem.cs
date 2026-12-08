using UnityEngine;

public enum ShopCategory
{
    Weapon,
    Armor,
    Toy,
    Food
}


// Something the hub consoles sell for saved boxes.
[CreateAssetMenu(
    fileName = "New Shop Item",
    menuName = "Game/Shop Item"
)]
public class ShopItem : ScriptableObject
{
    public string displayName;

    [TextArea(2, 4)]
    public string description;

    public ShopCategory category;

    [Min(0)] public int cost = 5;

    [Tooltip("Spawned at the console when bought.")]
    public GameObject prefab;

    [Header("Unlock (optional)")]
    [Tooltip("If set, this item is only for sale once the research below is unlocked for this abnormality.")]
    public AbnormalityData requiredAbnormality;
    public ResearchUnlock requiredUnlock = ResearchUnlock.Weapon;


    // Weapons and armor are prep-time only; toys and food can be bought during a shift too.
    public bool PrepOnly => category == ShopCategory.Weapon || category == ShopCategory.Armor;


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
