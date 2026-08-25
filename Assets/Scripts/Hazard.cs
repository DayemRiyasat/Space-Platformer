using UnityEngine;

// Anything the player must not touch: spinner arms, crushers, projectiles.
// Sends the player back to their last checkpoint on contact.
public class Hazard : MonoBehaviour
{
    void OnCollisionEnter(Collision other) { Punish(other.gameObject); }
    void OnTriggerEnter(Collider other) { Punish(other.gameObject); }

    void Punish(GameObject other)
    {
        if (!other.CompareTag("Player")) return;

        var controller = other.GetComponent<PlatformerController>();
        if (controller == null) return;

        controller.Die();
    }
}
