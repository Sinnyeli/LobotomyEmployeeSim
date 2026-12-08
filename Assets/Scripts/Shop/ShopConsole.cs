using System.Collections.Generic;
using UnityEngine;

// Console for the main and side hubs. Interact to open it.
// Sells equipment for saved boxes. Weapons, armor and revives are prep time only;
// toys and food can also be bought during a shift.
public class ShopConsole : MonoBehaviour, IInteractable
{
    [SerializeField] private ShopItem[] catalog;

    [Tooltip("Where bought items appear and revived employees stand.")]
    [SerializeField] private Transform spawnPoint;

    [SerializeField] private int reviveCost = 10;


    private bool open;
    private ShopCategory tab = ShopCategory.Weapon;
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


    private Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position + transform.forward;


    // --------------------------------------------------
    // ACTIONS
    // --------------------------------------------------

    public bool TryBuy(ShopItem item)
    {
        DayManager days = DayManager.Instance;

        if (item == null || days == null)
        {
            return false;
        }

        bool canBuyNow = days.IsPrepTime || (!item.PrepOnly && days.IsShiftActive);

        if (!canBuyNow)
        {
            message = item.PrepOnly
                ? item.displayName + " can only be bought during prep time."
                : "The shop is closed right now.";
            return false;
        }

        if (!item.IsUnlocked())
        {
            message = item.displayName + " needs more research first.";
            return false;
        }

        if (!days.TrySpendSavedBoxes(item.cost))
        {
            message = "Not enough saved boxes for " + item.displayName + ".";
            return false;
        }

        if (item.prefab != null)
        {
            Instantiate(item.prefab, SpawnPosition, Quaternion.identity);
        }

        message = "Bought " + item.displayName + ".";

        return true;
    }


    public bool TryRevive(PlayerVitals target)
    {
        DayManager days = DayManager.Instance;

        if (target == null || !target.IsDead || days == null)
        {
            return false;
        }

        if (!days.IsPrepTime)
        {
            message = "Revives are only possible during prep time.";
            return false;
        }

        if (!days.TrySpendSavedBoxes(reviveCost))
        {
            message = "Not enough saved boxes to revive " + target.name + ".";
            return false;
        }

        // Move the CharacterController out of the way while teleporting.
        CharacterController body = target.GetComponent<CharacterController>();

        if (body != null)
        {
            body.enabled = false;
        }

        target.transform.position = SpawnPosition;

        if (body != null)
        {
            body.enabled = true;
        }

        target.Revive();

        message = "Revived " + target.name + ".";

        return true;
    }


    // --------------------------------------------------
    // TEMPORARY MENU
    // --------------------------------------------------

    private void OnGUI()
    {
        if (!open)
        {
            return;
        }

        DayManager days = DayManager.Instance;

        Rect area = new Rect(Screen.width / 2f - 230f, Screen.height / 2f - 220f, 460f, 440f);

        GUILayout.BeginArea(area, GUI.skin.window);

        GUILayout.Label("Console   ·   Saved boxes: " + (days != null ? days.SavedBoxes : 0));

        GUILayout.BeginHorizontal();
        foreach (ShopCategory c in System.Enum.GetValues(typeof(ShopCategory)))
        {
            if (GUILayout.Toggle(tab == c, c.ToString(), GUI.skin.button))
            {
                tab = c;
            }
        }
        GUILayout.EndHorizontal();

        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(220f));

        if (catalog != null)
        {
            foreach (ShopItem item in catalog)
            {
                if (item == null || item.category != tab)
                {
                    continue;
                }

                GUILayout.BeginHorizontal();
                GUILayout.Label(item.displayName + (item.IsUnlocked() ? "" : "  (locked)"), GUILayout.Width(260f));

                GUI.enabled = item.IsUnlocked();
                if (GUILayout.Button("Buy  " + item.cost))
                {
                    TryBuy(item);
                }
                GUI.enabled = true;

                GUILayout.EndHorizontal();
            }
        }

        GUILayout.EndScrollView();

        GUILayout.Label("Revive (" + reviveCost + " boxes, prep time only)");

        List<PlayerVitals> dead = new List<PlayerVitals>();

        foreach (PlayerVitals vitals in FindObjectsOfType<PlayerVitals>())
        {
            if (vitals.IsDead)
            {
                dead.Add(vitals);
            }
        }

        if (dead.Count == 0)
        {
            GUILayout.Label("  Everyone is alive.");
        }

        foreach (PlayerVitals vitals in dead)
        {
            if (GUILayout.Button("Revive " + vitals.name))
            {
                TryRevive(vitals);
            }
        }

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
