using UnityEngine;

// JOB: how the boat sits in the water: at sea level, bobbing gently on the swell,
// and leaning outward when it turns. It only changes height and tilt, never where the boat goes.
[DefaultExecutionOrder(-190)] // right after BoatMotor
[RequireComponent(typeof(BoatMotor))]
public class BoatFloat : MonoBehaviour
{
    [SerializeField] WaterSettings water;
    [SerializeField] BoatStats stats;

    const float FullCircleRadians = 2f * Mathf.PI;
    const float RockPeriodRatio = 1.3f; // rocking is a bit slower than bobbing, so it looks less robotic

    BoatMotor motor;
    BoatHealth health; // optional
    float heel;  // current lean in degrees
    float phase; // makes each boat bob at a different moment

    void Awake()
    {
        motor = GetComponent<BoatMotor>();
        health = GetComponent<BoatHealth>();
        phase = Random.value * stats.bobPeriod;
    }

    void Update()
    {
        float time = Time.time + phase;

        // Up and down on the swell.
        float bob = Mathf.Sin(time / stats.bobPeriod * FullCircleRadians) * stats.bobHeight;

        // Lean outward in turns: faster + sharper turn = more lean.
        float targetHeel = Mathf.Clamp(motor.YawRate * motor.ForwardSpeed * stats.heelFactor,
                                       -stats.maxHeel, stats.maxHeel);
        heel = Mathf.MoveTowards(heel, targetHeel, stats.heelResponse * Time.deltaTime);

        // Gentle rocking on top of the lean.
        float rock = Mathf.Sin(time / (stats.bobPeriod * RockPeriodRatio) * FullCircleRadians) * stats.rockAngle;

        // A damaged hull takes on water and sits lower; a wreck also lists to one side.
        float damage = health != null ? 1f - health.Fraction : 0f;
        float sink = damage * stats.maxSinkDepth;
        float list = health != null && health.IsWrecked ? stats.wreckedListAngle : 0f;

        Vector3 position = transform.position;
        position.y = water.seaLevel + stats.waterlineOffset + bob - sink;

        // Keep the heading (Y), replace the tilt (Z = side lean).
        Quaternion rotation = Quaternion.Euler(0f, transform.eulerAngles.y, heel + rock + list);

        transform.SetPositionAndRotation(position, rotation);
    }
}
