using UnityEngine;

// JOB: if the player stands on a MovingPlatform (like the boat deck), carry the player along with it.
// Runs BEFORE PlayerMotor, so the player first moves with the boat, then walks on top of that.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(CharacterController))]
public class PlatformRider : MonoBehaviour
{
    [Tooltip("How far below the feet we look for a platform (metres).")]
    [SerializeField] float groundProbeDistance = 0.3f;

    [Tooltip("The probe starts this far above the feet, so it begins inside the character.")]
    [SerializeField] float probeStartHeight = 0.1f;

    CharacterController controller;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        if (!controller.enabled)
            return;

        MovingPlatform platform = FindPlatformBelow();
        if (platform == null)
            return;

        // Move by exactly as much as the deck under our feet moved this frame...
        Vector3 displacement = platform.GetPointDisplacement(transform.position);
        controller.Move(displacement);

        // ...and turn with the boat too.
        transform.Rotate(0f, platform.YawDelta, 0f, Space.World);
    }

    MovingPlatform FindPlatformBelow()
    {
        Vector3 origin = transform.position + Vector3.up * probeStartHeight;
        float distance = probeStartHeight + groundProbeDistance;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
            return hit.collider.GetComponentInParent<MovingPlatform>();

        return null;
    }
}
