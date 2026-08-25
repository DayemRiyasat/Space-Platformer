using UnityEngine;

// Floating shard the player can gather. Optional to the route, so they are the
// reason to take the risky line rather than the safe one.
public class Collectible : MonoBehaviour
{
    [SerializeField] float spinSpeed = 110f;
    [SerializeField] float bobHeight = 0.25f;
    [SerializeField] float bobSpeed = 2f;
    [SerializeField] Transform visual;

    public static int TotalInLevel { get; private set; }
    public static int Gathered { get; private set; }

    Collider trigger;
    Vector3 basePosition;
    bool taken;

    void Awake()
    {
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        trigger = GetComponent<Collider>();
        basePosition = transform.position;
        TotalInLevel++;
    }

    void Update()
    {
        if (taken || visual == null) return;

        visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
        float bob = Mathf.Sin((Time.time + basePosition.x) * bobSpeed) * bobHeight;
        visual.position = basePosition + Vector3.up * bob;
    }

    void OnTriggerEnter(Collider other)
    {
        if (taken || !other.CompareTag("Player")) return;

        taken = true;
        Gathered++;
        GameEvents.RaiseCollected(transform.position);

        if (visual != null) visual.gameObject.SetActive(false);
        if (trigger != null) trigger.enabled = false;
    }

    // Counters are static so the HUD can read them without a lookup; reset them
    // whenever a level starts so a reload does not keep counting up.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCounters()
    {
        TotalInLevel = 0;
        Gathered = 0;
    }
}
