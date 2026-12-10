using UnityEngine;

// Name text floating over a placeholder abnormality. Shows the abnormality's current name
// and always faces the camera.
[RequireComponent(typeof(TextMesh))]
public class FloatingLabel : MonoBehaviour
{
    private void Start()
    {
        Abnormality abnormality = GetComponentInParent<Abnormality>();

        if (abnormality != null && abnormality.Data != null && !string.IsNullOrEmpty(abnormality.Data.abnormalityName))
        {
            GetComponent<TextMesh>().text = abnormality.Data.abnormalityName;
        }
    }


    private void LateUpdate()
    {
        Camera cam = Camera.main;

        if (cam != null)
        {
            // TextMesh reads correctly when it faces the same way as the camera.
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}
