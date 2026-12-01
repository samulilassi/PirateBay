using UnityEngine;

// JOB: keep the boat at a fixed height on the water and perfectly upright.
// (Waves and rocking can be added here later without touching BoatMotor.)
[DefaultExecutionOrder(-190)] // right after BoatMotor
public class BoatFloat : MonoBehaviour
{
    [SerializeField] WaterSettings water;
    [SerializeField] BoatStats stats;

    void Update()
    {
        Vector3 position = transform.position;
        position.y = water.seaLevel + stats.waterlineOffset;

        // Keep only the left/right heading; no tilting.
        Quaternion upright = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        transform.SetPositionAndRotation(position, upright);
    }
}
