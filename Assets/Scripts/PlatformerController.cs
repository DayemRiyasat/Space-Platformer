using UnityEngine;
using UnityEngine.InputSystem;

// Camera-relative platformer movement on the new Input System (keyboard and
// gamepad). Coyote time, jump buffering, variable jump height, one air jump,
// a dash, and moving-platform carry.
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(BoxCollider))]
public class PlatformerController : MonoBehaviour
{
    [Header("Run")]
    [SerializeField] float moveSpeed = 9f;
    [SerializeField] float groundAcceleration = 90f;
    [SerializeField] float airAcceleration = 45f;

    [Header("Jump")]
    [SerializeField] float jumpVelocity = 11f;
    [SerializeField] float airJumpVelocity = 9.5f;
    [SerializeField] int airJumps = 1;
    [SerializeField] float riseGravity = 2.4f;
    [SerializeField] float fallGravity = 3.6f;
    [SerializeField] float lowJumpGravity = 5.5f;
    [SerializeField] float maxFallSpeed = 28f;
    [SerializeField] float coyoteTime = 0.12f;
    [SerializeField] float jumpBufferTime = 0.12f;
    [SerializeField] float jumpLockTime = 0.1f;

    [Header("Dash")]
    [SerializeField] float dashSpeed = 24f;
    [SerializeField] float dashDuration = 0.16f;
    [SerializeField] float dashCooldown = 0.6f;

    [Header("Respawn")]
    [SerializeField] float killHeight = -12f;

    public bool IsGrounded { get; private set; }
    public bool IsDashing { get; private set; }
    public Vector3 PlanarVelocity { get { var v = body.linearVelocity; return new Vector3(v.x, 0f, v.z); } }
    public float NormalisedSpeed { get { return Mathf.Clamp01(PlanarVelocity.magnitude / moveSpeed); } }
    public float VerticalVelocity { get { return body.linearVelocity.y; } }

    Rigidbody body;
    Transform view;
    Vector3 respawnPoint;

    bool groundedThisStep;
    MovingPlatform platformThisStep, groundPlatform;
    float lastGroundedAt = -99f;
    float lastJumpPressedAt = -99f;
    float jumpUnlockAt;
    int airJumpsLeft;

    float dashEndsAt = -99f;
    float dashReadyAt;
    Vector3 dashDirection;

    float fallSpeedPeak;
    bool controlsLocked;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.constraints = RigidbodyConstraints.FreezeRotation;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.useGravity = true;
        respawnPoint = transform.position;
    }

    void Start()
    {
        var cam = Camera.main;
        view = cam != null ? cam.transform : null;
    }

    public void SetControlsLocked(bool locked)
    {
        controlsLocked = locked;
        if (locked)
        {
            body.linearVelocity = Vector3.zero;
            IsDashing = false;
        }
    }

    // ---------- input ----------

    Vector2 ReadMove()
    {
        Vector2 v = Vector2.zero;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
        }
        var pad = Gamepad.current;
        if (pad != null)
        {
            Vector2 stick = pad.leftStick.ReadValue();
            if (stick.sqrMagnitude > v.sqrMagnitude) v = stick;
        }
        return Vector2.ClampMagnitude(v, 1f);
    }

    bool JumpPressed()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame) return true;
        var pad = Gamepad.current;
        return pad != null && pad.buttonSouth.wasPressedThisFrame;
    }

    bool JumpHeld()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.isPressed) return true;
        var pad = Gamepad.current;
        return pad != null && pad.buttonSouth.isPressed;
    }

    bool DashPressed()
    {
        var kb = Keyboard.current;
        if (kb != null && (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame)) return true;
        var pad = Gamepad.current;
        return pad != null && (pad.buttonWest.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame);
    }

    // Input is interpreted relative to wherever the camera is looking, so the
    // controls stay consistent when a CameraSection swings the view around.
    Vector3 CameraRelative(Vector2 input)
    {
        if (view == null) return new Vector3(input.x, 0f, input.y);

        Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.ProjectOnPlane(view.up, Vector3.up);
        forward.Normalize();
        Vector3 right = new Vector3(forward.z, 0f, -forward.x);

        return right * input.x + forward * input.y;
    }

    // ---------- loop ----------

    void Update()
    {
        if (controlsLocked) return;

        if (JumpPressed()) lastJumpPressedAt = Time.time;
        if (DashPressed()) TryDash();
        if (transform.position.y < killHeight) Die();
    }

    void FixedUpdate()
    {
        bool wasGrounded = IsGrounded;
        IsGrounded = groundedThisStep && Time.time >= jumpUnlockAt;
        groundPlatform = platformThisStep;

        if (IsGrounded)
        {
            lastGroundedAt = Time.time;
            airJumpsLeft = airJumps;
            if (Time.time >= dashEndsAt) dashReadyAt = Mathf.Min(dashReadyAt, Time.time);

            if (!wasGrounded && fallSpeedPeak > 1f)
            {
                GameEvents.RaiseLanded(transform.position, fallSpeedPeak);
                fallSpeedPeak = 0f;
            }
        }
        else
        {
            fallSpeedPeak = Mathf.Max(fallSpeedPeak, -body.linearVelocity.y);
        }

        IsDashing = Time.time < dashEndsAt;

        if (!controlsLocked)
        {
            if (IsDashing) DriveDash();
            else { Run(); TryJump(); ApplyExtraGravity(); }
        }

        groundedThisStep = false;
        platformThisStep = null;
    }

    void Run()
    {
        Vector3 wish = CameraRelative(ReadMove());
        Vector3 carry = groundPlatform != null ? groundPlatform.Velocity : Vector3.zero;

        Vector3 velocity = body.linearVelocity;
        Vector3 planar = new Vector3(velocity.x, 0f, velocity.z);
        Vector3 target = wish * moveSpeed + new Vector3(carry.x, 0f, carry.z);

        float acceleration = IsGrounded ? groundAcceleration : airAcceleration;
        planar = Vector3.MoveTowards(planar, target, acceleration * Time.fixedDeltaTime);

        float vertical = velocity.y;
        // Ride a platform that is moving up or down rather than bouncing on it.
        if (IsGrounded && groundPlatform != null && vertical <= 0.01f) vertical = carry.y;
        if (vertical < -maxFallSpeed) vertical = -maxFallSpeed;

        body.linearVelocity = new Vector3(planar.x, vertical, planar.z);
    }

    void TryJump()
    {
        bool buffered = Time.time - lastJumpPressedAt <= jumpBufferTime;
        if (!buffered) return;

        bool coyote = Time.time - lastGroundedAt <= coyoteTime;
        if (!coyote && airJumpsLeft <= 0) return;

        Vector3 velocity = body.linearVelocity;
        if (coyote)
        {
            body.linearVelocity = new Vector3(velocity.x, jumpVelocity, velocity.z);
            GameEvents.RaiseJumped(transform.position);
        }
        else
        {
            airJumpsLeft--;
            body.linearVelocity = new Vector3(velocity.x, airJumpVelocity, velocity.z);
            GameEvents.RaiseDoubleJumped(transform.position);
        }

        lastJumpPressedAt = -99f;
        lastGroundedAt = -99f;
        IsGrounded = false;
        jumpUnlockAt = Time.time + jumpLockTime;
        fallSpeedPeak = 0f;
    }

    void ApplyExtraGravity()
    {
        float multiplier;
        if (body.linearVelocity.y < 0f) multiplier = fallGravity;
        else if (!JumpHeld()) multiplier = lowJumpGravity;
        else multiplier = riseGravity;

        body.AddForce(Physics.gravity * (multiplier - 1f), ForceMode.Acceleration);
    }

    void TryDash()
    {
        if (Time.time < dashReadyAt || IsDashing) return;

        Vector3 wish = CameraRelative(ReadMove());
        if (wish.sqrMagnitude < 0.01f)
        {
            wish = PlanarVelocity.sqrMagnitude > 0.01f ? PlanarVelocity.normalized : transform.forward;
        }

        dashDirection = wish.normalized;
        dashEndsAt = Time.time + dashDuration;
        dashReadyAt = Time.time + dashCooldown;
        GameEvents.RaiseDashed(transform.position);
    }

    void DriveDash()
    {
        body.linearVelocity = dashDirection * dashSpeed;   // flat, no gravity, full control surrendered
    }

    // ---------- ground detection ----------

    void OnCollisionEnter(Collision other) { EvaluateContacts(other); }
    void OnCollisionStay(Collision other) { EvaluateContacts(other); }

    void EvaluateContacts(Collision other)
    {
        for (int i = 0; i < other.contactCount; i++)
        {
            if (other.GetContact(i).normal.y <= 0.5f) continue;

            groundedThisStep = true;
            var platform = other.gameObject.GetComponentInParent<MovingPlatform>();
            if (platform != null) platformThisStep = platform;
            return;
        }
    }

    // ---------- checkpoints and death ----------

    public void SetCheckpoint(Vector3 point)
    {
        respawnPoint = point;
    }

    public void Die()
    {
        GameEvents.RaiseDied(transform.position);
        Respawn();
    }

    public void Respawn()
    {
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        transform.position = respawnPoint;

        dashEndsAt = -99f;
        dashReadyAt = Time.time;
        IsDashing = false;
        airJumpsLeft = airJumps;
        fallSpeedPeak = 0f;

        GameEvents.RaiseRespawned(respawnPoint);
    }
}
