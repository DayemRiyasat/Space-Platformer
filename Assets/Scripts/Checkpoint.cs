using UnityEngine;

// Trigger volume that moves the player's respawn point forward and lights its
// own marker so you can see which ones you have banked.
public class Checkpoint : MonoBehaviour
{
    [SerializeField] string label = "Checkpoint";
    [SerializeField] Transform spawnPoint;
    [SerializeField] Renderer[] litWhenActive;
    [SerializeField] Color activeColor = new Color(0f, 0.9f, 1f);
    [SerializeField] float activeEmission = 6f;
    [SerializeField] Light glow;

    bool activated;

    void Awake()
    {
        if (glow != null) glow.enabled = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (activated || !other.CompareTag("Player")) return;

        var controller = other.GetComponent<PlatformerController>();
        if (controller == null) return;

        activated = true;
        controller.SetCheckpoint(spawnPoint != null ? spawnPoint.position : transform.position);

        var block = new MaterialPropertyBlock();
        foreach (var renderer in litWhenActive)
        {
            if (renderer == null) continue;
            renderer.GetPropertyBlock(block);
            block.SetColor("_EmissionColor", activeColor * activeEmission);
            block.SetColor("_BaseColor", activeColor * 0.4f);
            renderer.SetPropertyBlock(block);
        }

        if (glow != null) glow.enabled = true;

        GameEvents.RaiseCheckpointReached(label, transform.position);
    }
}
