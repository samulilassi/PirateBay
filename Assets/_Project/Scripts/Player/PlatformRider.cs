using UnityEngine;

// JOB: if the player is on a MovingPlatform (like the boat deck), carry the player along with it,
// including its rocking and bobbing, and remember how much it turned so the camera can turn too.
//
// You keep riding while you JUMP above the deck, so the boat doesn't sail away underneath you.
// If you leave the platform (jump over the side), its speed is handed to PlayerMotor as momentum.
// Runs BEFORE PlayerMotor, so the player first moves with the boat, then walks/jumps on top of that.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(CharacterController))]
public class PlatformRider : MonoBehaviour
{
    [Tooltip("How far below the feet we look for a platform to step onto (metres).")]
    [SerializeField] float groundProbeDistance = 0.3f;

    [Tooltip("While in the air above the platform we're riding, keep riding it up to this height (metres).")]
    [SerializeField] float airborneProbeDistance = 4f;

    [Tooltip("The probe starts this far above the feet, so it begins inside the character.")]
    [SerializeField] float probeStartHeight = 0.1f;

    CharacterController controller;
    MovingPlatform currentPlatform;
    Vector3 lastPlatformVelocity; // how fast the deck under our feet was moving (m/s)
    Vector3 pendingLeaveVelocity;

    // Degrees the platform under us turned this frame (0 when not on a platform). The camera reads this.
    public float CarriedYaw { get; private set; }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    // PlayerMotor calls this every frame. Returns the deck's speed once, on the frame we left it.
    public Vector3 TakeLeaveVelocity()
    {
        Vector3 velocity = pendingLeaveVelocity;
        pendingLeaveVelocity = Vector3.zero;
        return velocity;
    }

    void Update()
    {
        CarriedYaw = 0f;

        MovingPlatform platform = FindPlatformToRide();
        if (platform != currentPlatform)
        {
            // Leaving a platform (or switching to another): keep its speed as momentum.
            if (currentPlatform != null)
                pendingLeaveVelocity = lastPlatformVelocity;
            currentPlatform = platform;
        }

        if (currentPlatform == null)
            return;

        Vector3 displacement = currentPlatform.GetPointDisplacement(transform.position);
        CarriedYaw = currentPlatform.YawDelta;
        if (Time.deltaTime > 0f)
            lastPlatformVelocity = displacement / Time.deltaTime;

        // While steering, the controller is off and PlayerHelm places us at the wheel instead.
        if (controller.enabled)
            controller.Move(displacement);
    }

    MovingPlatform FindPlatformToRide()
    {
        // Look further down if we're already riding something (we might be mid-jump above it).
        float reach = currentPlatform != null ? airborneProbeDistance : groundProbeDistance;
        Vector3 origin = transform.position + Vector3.up * probeStartHeight;

        if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, probeStartHeight + reach,
                             ~0, QueryTriggerInteraction.Ignore))
            return null;

        MovingPlatform platform = hit.collider.GetComponentInParent<MovingPlatform>();
        float heightAboveSurface = hit.distance - probeStartHeight;

        // Keep riding the same platform from the air; a NEW platform only counts once we're standing on it.
        if (platform != null && (platform == currentPlatform || heightAboveSurface <= groundProbeDistance))
            return platform;

        return null;
    }
}
