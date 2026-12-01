using UnityEngine;

// JOB: move and turn the boat across the water, based on helm input (throttle + rudder).
// It does not know about players or keys: someone calls SetHelmInput, and that's it.
[DefaultExecutionOrder(-200)] // the boat moves first, then everything standing on it
public class BoatMotor : MonoBehaviour
{
    [SerializeField] BoatStats stats;

    float throttle;      // -1 (full reverse) .. 1 (full ahead)
    float rudder;        // -1 (left) .. 1 (right)
    float currentSpeed;  // m/s, negative = reversing

    public BoatStats Stats => stats;
    public float CurrentSpeed => currentSpeed;

    // Called by whoever is at the wheel. Later the server calls this instead.
    public void SetHelmInput(float newThrottle, float newRudder)
    {
        throttle = Mathf.Clamp(newThrottle, -1f, 1f);
        rudder = Mathf.Clamp(newRudder, -1f, 1f);
    }

    public void ClearHelmInput()
    {
        throttle = 0f;
        rudder = 0f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        UpdateSpeed(dt);
        UpdateHeading(dt);

        // Move forward along the boat's facing direction, flat on the water (Y is BoatFloat's job).
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        transform.position += forward * currentSpeed * dt;
    }

    void UpdateSpeed(float dt)
    {
        float maxSpeed = throttle >= 0f ? stats.maxForwardSpeed : stats.maxReverseSpeed;
        float targetSpeed = throttle * maxSpeed;

        // Speeding up uses acceleration; easing off uses (slower) deceleration, so the boat drifts.
        bool speedingUp = Mathf.Abs(targetSpeed) > Mathf.Abs(currentSpeed);
        float rate = speedingUp ? stats.acceleration : stats.deceleration;

        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * dt);
    }

    void UpdateHeading(float dt)
    {
        // A real boat steers better the faster it goes.
        float speedFraction = Mathf.Abs(currentSpeed) / stats.maxForwardSpeed;
        float turnFactor = Mathf.Lerp(stats.minTurnFactor, 1f, speedFraction);

        float yawChange = rudder * stats.turnRate * turnFactor * dt;
        transform.Rotate(0f, yawChange, 0f, Space.World);
    }
}
