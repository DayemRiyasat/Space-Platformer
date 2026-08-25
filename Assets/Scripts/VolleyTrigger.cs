using UnityEngine;

// Re-armable version of TriggerProjectile. The assigned projectiles stay
// inactive as templates; entering the volume clones them so the ambush can
// fire again on a later attempt. TriggerProjectile.cs is left on disk.
public class VolleyTrigger : MonoBehaviour
{
    [SerializeField] GameObject[] projectiles;
    [SerializeField] float cooldown = 2.5f;
    [SerializeField] float projectileLifetime = 8f;

    float nextAllowedTime;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (Time.time < nextAllowedTime) return;

        nextAllowedTime = Time.time + cooldown;

        foreach (var projectile in projectiles)
        {
            if (projectile == null) continue;

            var shot = Instantiate(projectile, projectile.transform.position, projectile.transform.rotation);
            shot.name = projectile.name + " (shot)";
            shot.SetActive(true);
            Destroy(shot, projectileLifetime);
        }
    }
}
