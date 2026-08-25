using UnityEngine;

// Kinematic platform that slides between its start position and start+travel.
// Exposes Velocity so PlatformerController can carry the player along.
[RequireComponent(typeof(Rigidbody))]
public class MovingPlatform : MonoBehaviour
{
    [SerializeField] Vector3 travel = new Vector3(8f, 0f, 0f);
    [SerializeField] float period = 4f;
    [SerializeField] float phase = 0f;
    [SerializeField] bool easeAtEnds = true;

    public Vector3 Velocity { get; private set; }

    Rigidbody body;
    Vector3 origin;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        origin = transform.position;
    }

    void FixedUpdate()
    {
        if (period <= 0.01f) return;

        float wave = Mathf.PingPong(Time.time / period + phase, 1f);
        if (easeAtEnds) wave = Mathf.SmoothStep(0f, 1f, wave);

        Vector3 target = origin + travel * wave;
        Velocity = (target - body.position) / Time.fixedDeltaTime;
        body.MovePosition(target);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 from = Application.isPlaying ? origin : transform.position;
        Gizmos.color = new Color(0f, 0.9f, 1f, 0.8f);
        Gizmos.DrawLine(from, from + travel);
        Gizmos.DrawWireCube(from + travel, transform.localScale);
    }
}
