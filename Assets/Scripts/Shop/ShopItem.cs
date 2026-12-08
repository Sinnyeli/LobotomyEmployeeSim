using UnityEngine;

// Food sold by vending machines for saved boxes, during prep time or a shift.
[CreateAssetMenu(
    fileName = "New Shop Item",
    menuName = "Game/Shop Item"
)]
public class ShopItem : ScriptableObject
{
    public string displayName;

    [TextArea(2, 4)]
    public string description;

    [Min(0)] public int cost = 5;

    [Tooltip("Spawned at the console when bought. Usually has a FoodItem.")]
    public GameObject prefab;
}
