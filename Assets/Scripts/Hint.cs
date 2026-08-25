using UnityEngine;

// One-shot trigger that puts a line of text on screen. Used to teach the jump,
// the double jump and the dash in the stretch of level just before each one is
// actually required.
public class Hint : MonoBehaviour
{
    [SerializeField, TextArea] string message = "";
    [SerializeField] bool onlyOnce = true;

    bool shown;

    void Reset()
    {
        var box = GetComponent<BoxCollider>();
        if (box != null) box.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (onlyOnce && shown) return;

        shown = true;
        GameEvents.RaiseHint(message);
    }
}
