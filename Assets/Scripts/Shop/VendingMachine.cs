using UnityEngine;

// Sells food for saved boxes, during prep time or a shift. Interact to open it.
public class VendingMachine : MonoBehaviour, IInteractable
{
    [SerializeField] private ShopItem[] catalog;

    [Tooltip("Where bought food drops out.")]
    [SerializeField] private Transform dispensePoint;


    private bool open;
    private string message = "";
    private Vector2 scroll;


    public void Interact(HandType hand)
    {
        SetOpen(!open);
    }


    private void SetOpen(bool value)
    {
        open = value;
        message = "";

        PlayerLook.SetMenuOpen(value);
    }


    public bool TryBuy(ShopItem item)
    {
        DayManager days = DayManager.Instance;

        if (item == null || days == null)
        {
            return false;
        }

        if (!days.IsPrepTime && !days.IsShiftActive)
        {
            message = "Out of service right now.";
            return false;
        }

        if (!days.TrySpendSavedBoxes(item.cost))
        {
            message = "Not enough saved boxes for " + item.displayName + ".";
            return false;
        }

        if (item.prefab != null)
        {
            Vector3 at = dispensePoint != null ? dispensePoint.position : transform.position + transform.forward;

            Instantiate(item.prefab, at, Quaternion.identity);
        }

        message = "Bought " + item.displayName + ".";

        return true;
    }


    // Temporary menu.
    private void OnGUI()
    {
        if (!open)
        {
            return;
        }

        DayManager days = DayManager.Instance;

        GUILayout.BeginArea(new Rect(Screen.width / 2f - 200f, Screen.height / 2f - 170f, 400f, 340f), GUI.skin.window);

        GUILayout.Label("Vending machine   ·   Saved boxes: " + (days != null ? days.SavedBoxes : 0));

        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(220f));

        if (catalog == null || catalog.Length == 0)
        {
            GUILayout.Label("Sold out.");
        }
        else
        {
            foreach (ShopItem item in catalog)
            {
                if (item == null)
                {
                    continue;
                }

                GUILayout.BeginHorizontal();
                GUILayout.Label(item.displayName, GUILayout.Width(230f));

                if (GUILayout.Button("Buy  " + item.cost))
                {
                    TryBuy(item);
                }

                GUILayout.EndHorizontal();
            }
        }

        GUILayout.EndScrollView();

        GUILayout.Label(message);

        if (GUILayout.Button("Close"))
        {
            SetOpen(false);
        }

        GUILayout.EndArea();
    }


    private void OnDisable()
    {
        if (open)
        {
            SetOpen(false);
        }
    }
}
