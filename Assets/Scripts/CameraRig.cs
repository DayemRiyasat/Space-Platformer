using UnityEngine;
using Unity.Cinemachine;

// Owns the Cinemachine follow offset so CameraSection volumes can swing the
// view around without fighting each other. Blends between angles rather than
// cutting, and shakes on impact.
[RequireComponent(typeof(CinemachineFollow))]
public class CameraRig : MonoBehaviour
{
    public static CameraRig Instance { get; private set; }

    [SerializeField] Vector3 defaultOffset = new Vector3(0f, 7f, -17f);
    [SerializeField] float defaultFov = 55f;
    [SerializeField] float blendSpeed = 2.2f;

    [Header("Shake")]
    [SerializeField] float shakeDamping = 6f;
    [SerializeField] float shakeFrequency = 28f;

    CinemachineCamera cam;
    CinemachineFollow follow;

    Vector3 targetOffset;
    float targetFov;
    float shake;
    float seed;

    void Awake()
    {
        Instance = this;
        cam = GetComponent<CinemachineCamera>();
        follow = GetComponent<CinemachineFollow>();
        targetOffset = defaultOffset;
        targetFov = defaultFov;
        follow.FollowOffset = defaultOffset;
        seed = 13.7f;
    }

    void OnEnable()
    {
        GameEvents.Landed += OnLanded;
        GameEvents.Died += OnDied;
    }

    void OnDisable()
    {
        GameEvents.Landed -= OnLanded;
        GameEvents.Died -= OnDied;
        if (Instance == this) Instance = null;
    }

    void OnLanded(Vector3 at, float impact)
    {
        if (impact > 14f) AddShake(Mathf.InverseLerp(14f, 28f, impact) * 0.35f);
    }

    void OnDied(Vector3 at)
    {
        AddShake(0.6f);
    }

    public void SetTarget(Vector3 offset, float fov)
    {
        targetOffset = offset;
        targetFov = fov > 1f ? fov : defaultFov;
    }

    public void ResetToDefault()
    {
        targetOffset = defaultOffset;
        targetFov = defaultFov;
    }

    public void AddShake(float amount)
    {
        shake = Mathf.Min(shake + amount, 1.2f);
    }

    void LateUpdate()
    {
        float t = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
        Vector3 offset = Vector3.Lerp(follow.FollowOffset, targetOffset, t);

        if (shake > 0.001f)
        {
            float time = Time.time * shakeFrequency;
            Vector3 jitter = new Vector3(
                Mathf.PerlinNoise(seed, time) - 0.5f,
                Mathf.PerlinNoise(seed + 5f, time) - 0.5f,
                Mathf.PerlinNoise(seed + 11f, time) - 0.5f);
            offset += jitter * shake * 2f;
            shake = Mathf.MoveTowards(shake, 0f, shakeDamping * Time.deltaTime * shake + Time.deltaTime);
        }

        follow.FollowOffset = offset;

        var lens = cam.Lens;
        lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, targetFov, t);
        cam.Lens = lens;
    }
}
