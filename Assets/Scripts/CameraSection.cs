using UnityEngine;

// Trigger volume that hands the CameraRig a new angle for this stretch of the
// course. This is what stops the player ever running straight at the lens:
// each section picks a view that keeps the route ahead on screen.
public class CameraSection : MonoBehaviour
{
    [SerializeField] Vector3 offset = new Vector3(0f, 7f, -17f);
    [SerializeField] float fieldOfView = 55f;

    void Reset()
    {
        var box = GetComponent<BoxCollider>();
        if (box != null) box.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (CameraRig.Instance == null) return;

        CameraRig.Instance.SetTarget(offset, fieldOfView);
    }

    void OnDrawGizmosSelected()
    {
        var box = GetComponent<BoxCollider>();
        if (box == null) return;

        Gizmos.color = new Color(1f, 0.7f, 0f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.color = new Color(1f, 0.7f, 0f, 0.9f);
        Gizmos.DrawWireCube(box.center, box.size);
    }
}
