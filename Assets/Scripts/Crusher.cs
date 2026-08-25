using UnityEngine;

// A repeating version of Dropper: hangs where the player can see it, flashes a
// warning, drops under gravity, then returns to its perch so the course stays
// runnable after a respawn. Dropper.cs is left on disk, just not used.
[RequireComponent(typeof(Rigidbody))]
public class Crusher : MonoBehaviour
{
    [SerializeField] float hangTime = 1.8f;
    [SerializeField] float resetDelay = 1.3f;
    [SerializeField] float startDelay = 0f;
    [SerializeField] float warningTime = 0.6f;
    [SerializeField] Color idleEmission = new Color(1f, 0.18f, 0.58f);
    [SerializeField] float idleIntensity = 2f;
    [SerializeField] float warningIntensity = 12f;

    Rigidbody body;
    Renderer shell;
    MaterialPropertyBlock block;
    Vector3 restPosition;
    float timer;
    bool falling;

    void Start()
    {
        body = GetComponent<Rigidbody>();
        shell = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
        restPosition = transform.position;
        ReturnToRest();
        timer = -startDelay;
    }

    void FixedUpdate()
    {
        timer += Time.fixedDeltaTime;

        if (!falling)
        {
            if (timer >= hangTime) StartFall();
            return;
        }

        if (timer >= resetDelay) ReturnToRest();
    }

    void Update()
    {
        if (shell == null) return;

        // Pulse harder and faster as the drop approaches.
        float intensity = idleIntensity;
        if (!falling && warningTime > 0f)
        {
            float remaining = hangTime - timer;
            if (remaining <= warningTime)
            {
                float urgency = 1f - Mathf.Clamp01(remaining / warningTime);
                float blink = Mathf.Abs(Mathf.Sin(Time.time * Mathf.Lerp(6f, 28f, urgency)));
                intensity = Mathf.Lerp(idleIntensity, warningIntensity, urgency * blink);
            }
        }

        shell.GetPropertyBlock(block);
        block.SetColor("_EmissionColor", idleEmission * intensity);
        shell.SetPropertyBlock(block);
    }

    void StartFall()
    {
        falling = true;
        timer = 0f;
        body.isKinematic = false;
        body.useGravity = true;
    }

    void ReturnToRest()
    {
        falling = false;
        timer = 0f;
        // Velocity must be cleared while the body is still dynamic; a kinematic
        // body rejects the assignment and logs a warning.
        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        body.useGravity = false;
        body.isKinematic = true;
        transform.position = restPosition;
        transform.rotation = Quaternion.identity;
    }
}
