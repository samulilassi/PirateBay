using UnityEngine;

// JOB: the sailing "physics": sails push the boat, water slows it, the rudder turns it.
// It decides how the boat WANTS to move each frame and asks BoatHull to move it.
// It does not know about players or keys: the helmsman calls ChangeSail / SetRudder.
//
// Why it feels like a boat and not a car:
//  - Momentum: speed builds up slowly and the boat glides for a long time.
//  - Drift: the boat's velocity is kept in the world, so after turning it keeps sliding
//    the old way for a moment until the keel (lateralDrag) catches it.
//  - Rudder: it swings over gradually, only works when the boat moves, and turning keeps
//    going for a bit after you centre it (angularDrag).
[DefaultExecutionOrder(-200)] // the boat moves first, then everything standing on it
[RequireComponent(typeof(BoatHull))]
public class BoatMotor : MonoBehaviour
{
    [SerializeField] BoatStats stats;

    BoatHull hull;
    BoatHealth health; // optional

    int sailLevel;          // stays set even when nobody is at the wheel
    float rudderInput;      // where the helmsman pushes the rudder, -1..1
    float rudder;           // where the rudder actually is, -1..1 (follows rudderInput slowly)
    Vector3 velocity;       // m/s, flat on the water
    float yawRate;          // degrees per second

    public BoatStats Stats => stats;
    public int SailLevel => sailLevel;
    public float Rudder => rudder;
    public float YawRate => yawRate;
    public float ForwardSpeed => Vector3.Dot(velocity, FlatForward());

    // Fired when the boat hits something. The number is how fast it was going straight INTO the obstacle (m/s).
    // BoatHealth listens to this. (An "event" lets other scripts react without BoatMotor knowing about them.)
    public event System.Action<float> Collided;

    void Awake()
    {
        hull = GetComponent<BoatHull>();
        health = GetComponent<BoatHealth>();
    }

    // ---------- Helm controls (later the server calls these) ----------

    public void ChangeSail(int steps)
    {
        sailLevel = Mathf.Clamp(sailLevel + steps, stats.minSailLevel, stats.maxSailLevel);
    }

    public void SetRudder(float input)
    {
        rudderInput = Mathf.Clamp(input, -1f, 1f);
    }

    // Nobody at the wheel: the rudder drifts back to the middle. Sails stay as they were!
    public void ReleaseHelm()
    {
        rudderInput = 0f;
    }

    // ---------- Simulation ----------

    void Update()
    {
        float dt = Time.deltaTime;
        Vector3 forward = FlatForward();
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        // Split our velocity into "along the boat" and "sideways".
        float forwardSpeed = Vector3.Dot(velocity, forward);
        float sideSpeed = Vector3.Dot(velocity, right);

        // A wrecked boat has no sails and no steering left; it just drifts to a stop.
        bool wrecked = health != null && health.IsWrecked;
        if (wrecked)
        {
            sailLevel = 0;
            rudderInput = 0f;
        }

        // Sails push forward (or backward when backed).
        float throttle = (float)sailLevel / stats.maxSailLevel;
        forwardSpeed += throttle * stats.thrust * dt;

        // Water resistance. Exp() gives a smooth slowdown that works at any frame rate.
        forwardSpeed *= Mathf.Exp(-stats.forwardDrag * dt);
        sideSpeed *= Mathf.Exp(-stats.lateralDrag * dt);
        forwardSpeed = Mathf.Clamp(forwardSpeed, -stats.maxReverseSpeed, stats.maxForwardSpeed);

        // Rudder: swings gradually, and only turns the boat while water flows past it.
        rudder = Mathf.MoveTowards(rudder, rudderInput, stats.rudderSpeed * dt);
        yawRate += rudder * forwardSpeed * stats.turnStrength * dt;
        yawRate *= Mathf.Exp(-stats.angularDrag * dt);

        velocity = forward * forwardSpeed + right * sideSpeed;

        // Ask the hull to move us. If we hit something, lose speed and slide along it.
        BoatHull.MoveResult result = hull.Move(velocity * dt, yawRate * dt);
        if (result.Hit)
        {
            // How fast were we going straight into the obstacle? (Scraping along it sideways counts less.)
            float impactSpeed = Mathf.Max(0f, -Vector3.Dot(velocity, result.Normal));
            Collided?.Invoke(impactSpeed);

            float keep = 1f - stats.impactSpeedLoss;
            velocity = Vector3.ProjectOnPlane(velocity, result.Normal) * keep;
            yawRate *= keep;
        }
    }

    Vector3 FlatForward()
    {
        return Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
    }
}
