using UnityEngine;

// JOB: move the player character (walk, run, crouch-walk, jump, gravity) based on PlayerCommands.
// It never reads the keyboard itself, it only reads commands. That keeps it server-friendly.
[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    [SerializeField] PlayerMovementSettings settings;

    // Allowed extra slope (degrees) on top of the controller's slope limit, so a rocking deck
    // that briefly tilts a little past the limit doesn't stop you from jumping.
    const float SlopeTolerance = 5f;

    CharacterController controller;
    IPlayerCommandSource commandSource;
    PlayerCrouch crouch;         // optional
    PlatformRider platformRider; // optional
    PlayerDrunkenness drunkenness; // optional

    Vector3 horizontalVelocity; // your own walking movement, m/s
    Vector3 carriedMomentum;    // speed kept from a moving boat you jumped off, m/s
    float verticalVelocity;     // up/down movement, m/s

    bool grounded;
    Vector3 groundNormal;       // which way the surface under us faces (tilts with the deck)
    float lastGroundedTime = float.NegativeInfinity;
    float lastJumpPressedTime = float.NegativeInfinity;

    public bool IsGrounded => grounded;

    // How fast the player is walking/running by themselves (not counting the boat carrying them), m/s.
    public float WalkSpeed => horizontalVelocity.magnitude;
    public float RunSpeed => settings.runSpeed;
    public float VerticalSpeed => verticalVelocity;

    void Awake()
    {
        // CharacterController = Unity's built-in component for walking characters.
        // It handles collisions, slopes and steps, but no gravity: we add that ourselves.
        controller = GetComponent<CharacterController>();
        commandSource = GetComponent<IPlayerCommandSource>();
        crouch = GetComponent<PlayerCrouch>();
        platformRider = GetComponent<PlatformRider>();
        drunkenness = GetComponent<PlayerDrunkenness>();
    }

    void OnEnable()
    {
        // Start fresh, e.g. after leaving the steering wheel.
        horizontalVelocity = Vector3.zero;
        carriedMomentum = Vector3.zero;
        verticalVelocity = 0f;
    }

    void Update()
    {
        if (!controller.enabled)
            return;

        PlayerCommands cmd = commandSource.Current;
        float dt = Time.deltaTime;

        // Jumped off a moving boat? Keep its speed.
        if (platformRider != null)
            carriedMomentum += Flat(platformRider.TakeLeaveVelocity());

        UpdateHorizontal(cmd, dt);
        UpdateFacing(cmd);
        UpdateVertical(cmd, dt);

        Vector3 motion = (horizontalVelocity + carriedMomentum + Vector3.up * verticalVelocity) * dt;

        // We judge "grounded" from OUR OWN move, not from the boat carrying us
        // (that was the bug that stopped jumps on a moving deck).
        groundNormal = Vector3.zero; // "nothing touched yet"; OnControllerColliderHit fills it in
        CollisionFlags flags = controller.Move(motion);
        grounded = (flags & CollisionFlags.Below) != 0 && IsWalkable(groundNormal);

        if (grounded)
        {
            lastGroundedTime = Time.time;
            carriedMomentum = Vector3.zero; // landed: the borrowed speed is used up
        }
    }

    void UpdateHorizontal(PlayerCommands cmd, float dt)
    {
        bool crouching = crouch != null && crouch.IsCrouching;
        float targetSpeed = crouching ? settings.crouchSpeed
                          : cmd.SprintHeld ? settings.runSpeed
                          : settings.walkSpeed;
        Vector3 targetVelocity = cmd.MoveDirection * targetSpeed;

        // Drunk: you stumble sideways, even when standing still.
        if (drunkenness != null)
            targetVelocity += drunkenness.StaggerVelocity;

        // In the air you keep your momentum and can only steer a little.
        float control = grounded ? 1f : settings.airControl;

        // MoveTowards changes the velocity gradually instead of instantly, so movement feels smooth.
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, settings.acceleration * control * dt);
    }

    void UpdateFacing(PlayerCommands cmd)
    {
        // First person: the body always faces where the player looks (left/right only, never tilted).
        transform.rotation = Quaternion.Euler(0f, cmd.LookYaw, 0f);
    }

    void UpdateVertical(PlayerCommands cmd, float dt)
    {
        if (grounded && verticalVelocity < 0f)
            verticalVelocity = settings.groundedStickVelocity;

        if (cmd.JumpPressed)
            lastJumpPressedTime = Time.time;

        // Forgiving jump: pressed a moment before landing (buffer), or a moment after leaving the ground (coyote).
        bool jumpWanted = Time.time - lastJumpPressedTime <= settings.jumpBufferTime;
        bool canJump = Time.time - lastGroundedTime <= settings.coyoteTime;

        if (jumpWanted && canJump)
        {
            // Physics formula: speed needed to reach a given height = sqrt(2 * height * gravity)
            verticalVelocity = Mathf.Sqrt(2f * settings.jumpHeight * settings.gravity);
            lastJumpPressedTime = float.NegativeInfinity; // use up the button press
            lastGroundedTime = float.NegativeInfinity;    // no second jump in mid-air
            grounded = false;
        }

        // Fall faster than you rise: this is what makes a jump feel heavy instead of floaty.
        bool falling = verticalVelocity < 0f;
        float gravity = settings.gravity * (falling ? settings.fallGravityMultiplier : 1f);
        verticalVelocity = Mathf.Max(verticalVelocity - gravity * dt, -settings.maxFallSpeed);
    }

    // Called by Unity for each surface the CharacterController touches during Move().
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Remember the most "floor-like" surface we touched (the one facing most upward).
        // On the boat this tilts as the deck rocks.
        if (hit.normal.y > groundNormal.y)
            groundNormal = hit.normal;
    }

    // Is the surface flat enough to stand and jump on? A tilted deck counts, a cliff face doesn't.
    bool IsWalkable(Vector3 normal)
    {
        if (normal == Vector3.zero) // touched something below but got no surface info: trust it
            return true;
        return Vector3.Angle(normal, Vector3.up) <= controller.slopeLimit + SlopeTolerance;
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }
}
