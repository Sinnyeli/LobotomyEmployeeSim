using System.Collections.Generic;
using UnityEngine;

// Console for the main and side hubs. Interact to open it.
// Revive: brings back dead employees with saved boxes, prep time only.
// Locker: the user's personal locker, the same one from every hub.
// Food is sold separately by VendingMachine.
public class ShopConsole : MonoBehaviour, IInteractable
{
    [Tooltip("Where revived employees stand.")]
    [SerializeField] private Transform spawnPoint;

    [SerializeField] private int reviveCost = 10;


    private bool open;
    private enum Tab { Revive, Locker }

    private Tab tab = Tab.Revive;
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
        foreach (Tab t in System.Enum.GetValues(typeof(Tab)))
        {
            if (GUILayout.Toggle(tab == t, t.ToString(), GUI.skin.button))
            {
                tab = t;
            }
        }
        GUILayout.EndHorizontal();

        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(270f));

        if (tab == Tab.Revive)
        {
            DrawRevive();
        }
        else
        {
            DrawLocker();
        }

        GUILayout.EndScrollView();

        GUILayout.Label(message);

        if (GUILayout.Button("Close"))
        {
            SetOpen(false);
        }

        GUILayout.EndArea();
    }


    private void DrawRevive()
    {
        GUILayout.Label("Revive costs " + reviveCost + " saved boxes, prep time only.");

        bool anyone = false;

        foreach (PlayerVitals vitals in FindObjectsOfType<PlayerVitals>())
        {
            if (!vitals.IsDead)
            {
                continue;
            }

            anyone = true;

            if (GUILayout.Button("Revive " + vitals.name))
            {
                TryRevive(vitals);
            }
        }

        if (!anyone)
        {
            GUILayout.Label("Everyone is alive.");
        }
    }


    // The locker of the player using this console (the nearest one).
    private void DrawLocker()
    {
        Player user = FindUser();
        PlayerLocker locker = user != null ? user.GetComponent<PlayerLocker>() : null;
        PlayerHands hands = user != null ? user.GetComponent<PlayerHands>() : null;

        if (locker == null || hands == null)
        {
            GUILayout.Label("No locker found for this player.");
            return;
        }

        GUILayout.Label(user.name + "'s locker  (" + locker.Stored.Count + "/" + locker.Capacity + ")");

        foreach (HandType hand in new[] { HandType.Left, HandType.Right })
        {
            HoldableItems held = hands.GetItem(hand);

            GUILayout.BeginHorizontal();
            GUILayout.Label(hand + " hand: " + (held != null ? held.name : "empty"), GUILayout.Width(260f));

            GUI.enabled = held != null && !locker.IsFull;
            if (GUILayout.Button("Put in"))
            {
                message = locker.Store(hands, hand) ? "Stored " + held.name + "." : "Could not store that.";
            }
            GUI.enabled = true;

            GUILayout.EndHorizontal();
        }

        GUILayout.Space(6f);

        if (locker.Stored.Count == 0)
        {
            GUILayout.Label("The locker is empty.");
        }

        foreach (HoldableItems item in new List<HoldableItems>(locker.Stored))
        {
            if (item == null)
            {
                continue;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label(item.name, GUILayout.Width(200f));

            GUI.enabled = hands.GetItem(HandType.Left) == null;
            if (GUILayout.Button("Take (L)"))
            {
                locker.Take(hands, HandType.Left, item);
            }

            GUI.enabled = hands.GetItem(HandType.Right) == null;
            if (GUILayout.Button("Take (R)"))
            {
                locker.Take(hands, HandType.Right, item);
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }
    }


    // Single-player for now: the living player closest to this console.
    private Player FindUser()
    {
        Player best = null;
        float bestDistance = float.MaxValue;

        foreach (Player player in FindObjectsOfType<Player>())
        {
            float d = Vector3.Distance(player.transform.position, transform.position);

            if (d < bestDistance)
            {
                best = player;
                bestDistance = d;
            }
        }

        return best;
    }


    private void OnDisable()
    {
        if (open)
        {
            SetOpen(false);
        }
    }
}
