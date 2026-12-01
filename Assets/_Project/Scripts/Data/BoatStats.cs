using UnityEngine;

// DATA ONLY: the stats of one boat tier (Sloop, Brigantine, Frigate, Galleon).
// Later each tier gets its own asset with different numbers.
[CreateAssetMenu(menuName = "PirateBay/Boat Stats", fileName = "BoatStats")]
public class BoatStats : ScriptableObject
{
    [Tooltip("Name shown to players, e.g. Sloop.")]
    public string displayName = "Sloop";

    [Header("Speed (metres per second)")]
    public float maxForwardSpeed = 8f;
    public float maxReverseSpeed = 2f;

    [Tooltip("How fast the boat speeds up (m/s per second).")]
    public float acceleration = 2f;

    [Tooltip("How fast the boat slows down when nobody pushes the throttle (m/s per second).")]
    public float deceleration = 1f;

    [Header("Steering")]
    [Tooltip("Turn rate at full speed (degrees per second).")]
    public float turnRate = 25f;

    [Tooltip("Fraction of the turn rate still available when the boat is standing still (0 = cannot turn, 1 = full).")]
    [Range(0f, 1f)] public float minTurnFactor = 0.2f;

    [Header("Floating")]
    [Tooltip("How far above sea level the boat's pivot (centre of the hull) sits.")]
    public float waterlineOffset = 0.3f;
}
