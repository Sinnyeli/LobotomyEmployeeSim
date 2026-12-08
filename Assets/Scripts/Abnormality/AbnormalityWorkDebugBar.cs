using UnityEngine;

// Temporary on-screen bar above the abnormality for testing work sessions.
// Shows progress, boxes, last reaction, rating and counter. Replace with real UI later.
[RequireComponent(typeof(AbnormalityController))]
public class AbnormalityWorkDebugBar : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3(0f, 2.5f, 0f);
    [SerializeField] private float maxDistance = 15f;

    private AbnormalityController controller;
    private string lastReaction = "";


    private void Awake()
    {
        controller = GetComponent<AbnormalityController>();
        controller.OnActionResolved += (type, reaction, box) => lastReaction = reaction + (box ? " +1" : "");
    }


    private void OnGUI()
    {
        Camera cam = Camera.main;

        if (cam == null || controller.Data == null)
        {
            return;
        }

        Vector3 world = transform.position + offset;

        if (Vector3.Distance(cam.transform.position, world) > maxDistance)
        {
            return;
        }

        Vector3 screen = cam.WorldToScreenPoint(world);

        if (screen.z < 0f)
        {
            return;
        }

        float width = 160f;
        float x = screen.x - width / 2f;
        float y = Screen.height - screen.y;

        GUI.Box(new Rect(x, y, width, 74f), "");
        GUI.Box(new Rect(x + 4, y + 4, (width - 8) * controller.Progress, 12f), "");

        string status = controller.WorkCompleted
            ? "Done: " + controller.LastRating
            : controller.SessionWorkType == WorkType.None ? "Idle" : controller.SessionWorkType.ToString();

        GUI.Label(new Rect(x + 6, y + 18, width, 20f), controller.ProgressSteps + "/" + controller.ActionsRequired + "  boxes " + controller.BoxesGained);
        GUI.Label(new Rect(x + 6, y + 34, width, 20f), status + "  " + lastReaction);

        if (controller.HasCounter)
        {
            GUI.Label(new Rect(x + 6, y + 50, width, 20f), "Counter " + controller.Counter + "/" + controller.Data.maxCounter);
        }
    }
}
