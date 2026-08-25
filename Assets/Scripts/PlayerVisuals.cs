using UnityEngine;

// All the droid's animation, done in code because there is no rig. Squash and
// stretch on the body, a lean into movement, and a ring that trails behind and
// spins faster the quicker you go.
public class PlayerVisuals : MonoBehaviour
{
    [Header("Parts")]
    [SerializeField] Transform body;
    [SerializeField] Transform ring;
    [SerializeField] Renderer visor;
    [SerializeField] Light rimLight;

    [Header("Squash and stretch")]
    [SerializeField] float stretchPerSpeed = 0.018f;
    [SerializeField] float maxStretch = 0.35f;
    [SerializeField] float landSquash = 0.45f;
    [SerializeField] float squashRecovery = 9f;
    [SerializeField] float shapeSmoothing = 14f;

    [Header("Lean")]
    [SerializeField] float leanPerSpeed = 2.2f;
    [SerializeField] float maxLean = 22f;
    [SerializeField] float turnSpeed = 12f;

    [Header("Pods")]
    [SerializeField] Transform[] pods;
    [SerializeField] float podFollowSpeed = 13f;
    [SerializeField] float podBob = 0.05f;
    [SerializeField] float podBobSpeed = 2.6f;

    [Header("Ring")]
    [SerializeField] float ringFollowSpeed = 9f;
    [SerializeField] float ringSpinIdle = 40f;
    [SerializeField] float ringSpinFast = 420f;
    [SerializeField] float ringTilt = 26f;

    [Header("Visor")]
    [SerializeField] Color visorColor = new Color(0f, 0.9f, 1f);
    [SerializeField] float visorIdle = 4f;
    [SerializeField] float visorDash = 22f;

    PlatformerController controller;
    MaterialPropertyBlock block;

    Vector3 bodyBaseScale;
    Vector3 ringLocalHome;
    Vector3 ringWorld;
    Vector3[] podHomes;
    Vector3[] podWorld;
    float squash;
    float ringSpin;
    float visorPulse;
    Quaternion facing = Quaternion.identity;

    void Awake()
    {
        controller = GetComponentInParent<PlatformerController>();
        block = new MaterialPropertyBlock();

        if (body != null) bodyBaseScale = body.localScale;
        if (ring != null)
        {
            ringLocalHome = ring.localPosition;
            ringWorld = ring.position;
        }

        if (pods != null)
        {
            podHomes = new Vector3[pods.Length];
            podWorld = new Vector3[pods.Length];
            for (int i = 0; i < pods.Length; i++)
            {
                if (pods[i] == null) continue;
                podHomes[i] = pods[i].localPosition;
                podWorld[i] = pods[i].position;
            }
        }
    }

    void OnEnable()
    {
        GameEvents.Landed += OnLanded;
        GameEvents.Jumped += OnJumped;
        GameEvents.DoubleJumped += OnJumped;
        GameEvents.Respawned += OnRespawned;
    }

    void OnDisable()
    {
        GameEvents.Landed -= OnLanded;
        GameEvents.Jumped -= OnJumped;
        GameEvents.DoubleJumped -= OnJumped;
        GameEvents.Respawned -= OnRespawned;
    }

    void OnLanded(Vector3 at, float impact)
    {
        squash = Mathf.Min(squash + Mathf.InverseLerp(2f, 22f, impact) * landSquash, landSquash);
    }

    void OnJumped(Vector3 at)
    {
        squash = -landSquash * 0.6f;   // negative squash reads as a stretch
    }

    void OnRespawned(Vector3 at)
    {
        if (ring != null) ringWorld = ring.parent.TransformPoint(ringLocalHome);
        if (pods != null)
            for (int i = 0; i < pods.Length; i++)
                if (pods[i] != null) podWorld[i] = pods[i].parent.TransformPoint(podHomes[i]);
        squash = 0f;
    }

    void LateUpdate()
    {
        if (controller == null) return;

        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 planar = controller.PlanarVelocity;
        float speed01 = controller.NormalisedSpeed;

        ShapeBody(dt, planar);
        FacePlanar(dt, planar);
        DriveRing(dt, speed01, planar);
        DrivePods(dt);
        DriveVisor(dt, speed01);
    }

    // The pods hover beside the droid rather than being welded to it: each one
    // chases its slot and bobs on its own phase, so the whole thing keeps
    // moving even when the player is standing still.
    void DrivePods(float dt)
    {
        if (pods == null) return;

        for (int i = 0; i < pods.Length; i++)
        {
            var pod = pods[i];
            if (pod == null) continue;

            float bob = Mathf.Sin(Time.time * podBobSpeed + i * Mathf.PI * 0.65f) * podBob;
            Vector3 home = pod.parent.TransformPoint(podHomes[i] + Vector3.up * bob);
            podWorld[i] = Vector3.Lerp(podWorld[i], home, 1f - Mathf.Exp(-podFollowSpeed * dt));
            pod.position = podWorld[i];
        }
    }

    void ShapeBody(float dt, Vector3 planar)
    {
        if (body == null) return;

        // Vertical speed stretches the droid along Y and pinches it on X/Z.
        float vertical = Mathf.Clamp(controller.VerticalVelocity * stretchPerSpeed, -maxStretch, maxStretch);
        if (controller.IsGrounded) vertical = 0f;

        squash = Mathf.MoveTowards(squash, 0f, squashRecovery * dt);

        float y = 1f + vertical - squash;
        float xz = 1f / Mathf.Sqrt(Mathf.Max(y, 0.05f));   // keep roughly constant volume

        Vector3 target = new Vector3(bodyBaseScale.x * xz, bodyBaseScale.y * y, bodyBaseScale.z * xz);
        body.localScale = Vector3.Lerp(body.localScale, target, 1f - Mathf.Exp(-shapeSmoothing * dt));
    }

    void FacePlanar(float dt, Vector3 planar)
    {
        if (planar.sqrMagnitude > 0.25f)
        {
            Quaternion look = Quaternion.LookRotation(planar.normalized, Vector3.up);
            float lean = Mathf.Min(planar.magnitude * leanPerSpeed, maxLean);
            facing = look * Quaternion.Euler(lean, 0f, 0f);
        }
        else
        {
            facing = Quaternion.Slerp(facing, Quaternion.LookRotation(facing * Vector3.forward, Vector3.up), 0.5f);
        }

        transform.rotation = Quaternion.Slerp(transform.rotation, facing, 1f - Mathf.Exp(-turnSpeed * dt));
    }

    void DriveRing(float dt, float speed01, Vector3 planar)
    {
        if (ring == null) return;

        // The ring chases its home position instead of being locked to it, so
        // it swings out behind on acceleration and settles when you stop.
        Vector3 home = ring.parent.TransformPoint(ringLocalHome);
        ringWorld = Vector3.Lerp(ringWorld, home, 1f - Mathf.Exp(-ringFollowSpeed * dt));
        ring.position = ringWorld;

        ringSpin += Mathf.Lerp(ringSpinIdle, ringSpinFast, speed01) * dt;
        Vector3 lag = home - ringWorld;
        ring.rotation = Quaternion.Euler(
            Mathf.Clamp(-lag.z * ringTilt, -ringTilt, ringTilt),
            ringSpin,
            Mathf.Clamp(lag.x * ringTilt, -ringTilt, ringTilt));
    }

    void DriveVisor(float dt, float speed01)
    {
        float target = controller.IsDashing ? visorDash : Mathf.Lerp(visorIdle, visorIdle * 1.8f, speed01);
        visorPulse = Mathf.Lerp(visorPulse, target, 1f - Mathf.Exp(-10f * dt));

        // A slow breathing pulse on top so it never looks like a static light.
        float breathe = 1f + Mathf.Sin(Time.time * 2.2f) * 0.12f;
        float intensity = visorPulse * breathe;

        if (visor != null)
        {
            visor.GetPropertyBlock(block);
            block.SetColor("_EmissionColor", visorColor * intensity);
            visor.SetPropertyBlock(block);
        }

        if (rimLight != null) rimLight.intensity = Mathf.Clamp(intensity * 0.5f, 0.5f, 12f);
    }
}
