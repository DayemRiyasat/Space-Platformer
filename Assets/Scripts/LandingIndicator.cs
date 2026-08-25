using UnityEngine;

// Projects a soft disc onto whatever is below the player. Judging depth is the
// hardest part of a 3D platformer, and this fixes more missed jumps than any
// amount of movement tuning.
public class LandingIndicator : MonoBehaviour
{
    [SerializeField] Transform player;
    [SerializeField] Renderer disc;
    [SerializeField] float maxDistance = 30f;
    [SerializeField] float surfaceOffset = 0.03f;
    [SerializeField] float nearScale = 1.15f;
    [SerializeField] float farScale = 2.4f;
    [SerializeField] float nearAlpha = 0.65f;
    [SerializeField] float farAlpha = 0.12f;
    [SerializeField] LayerMask groundMask = ~0;

    MaterialPropertyBlock block;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (player == null && transform.parent != null) player = transform.parent;
    }

    void LateUpdate()
    {
        if (player == null || disc == null) return;

        RaycastHit hit;
        bool found = Physics.Raycast(player.position, Vector3.down, out hit,
            maxDistance, groundMask, QueryTriggerInteraction.Ignore);

        if (!found)
        {
            disc.enabled = false;
            return;
        }

        disc.enabled = true;
        transform.position = hit.point + hit.normal * surfaceOffset;
        transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);

        // Further away reads as bigger and fainter, like a real soft shadow.
        float t = Mathf.Clamp01(hit.distance / maxDistance);
        float scale = Mathf.Lerp(nearScale, farScale, t);
        transform.localScale = new Vector3(scale, 1f, scale);

        disc.GetPropertyBlock(block);
        block.SetColor("_BaseColor", new Color(0f, 0.85f, 1f, Mathf.Lerp(nearAlpha, farAlpha, t)));
        disc.SetPropertyBlock(block);
    }
}
