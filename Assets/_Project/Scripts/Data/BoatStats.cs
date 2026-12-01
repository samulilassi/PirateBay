using UnityEngine;

// DATA ONLY: the stats of one boat tier (Sloop, Brigantine, Frigate, Galleon).
// Later each tier gets its own asset with different numbers.
[CreateAssetMenu(menuName = "PirateBay/Boat Stats", fileName = "BoatStats")]
public class BoatStats : ScriptableObject
{
    [Tooltip("Name shown to players, e.g. Sloop.")]
    public string displayName = "Sloop";

    [Header("Sails")]
    [Tooltip("Highest sail setting. With 2: 0 = sails down, 1 = half sail, 2 = full sail.")]
    public int maxSailLevel = 2;

    [Tooltip("Lowest sail setting. -1 = sails backed (slowly drift backwards).")]
    public int minSailLevel = -1;

    [Tooltip("Push from full sails (m/s²). Top speed ≈ thrust / forwardDrag.")]
    public float thrust = 1.6f;

    [Header("Speed limits (m/s)")]
    public float maxForwardSpeed = 8f;
    public float maxReverseSpeed = 2f;

    [Header("Water resistance (per second)")]
    [Tooltip("How quickly the boat loses forward speed by itself. Low = long glide.")]
    public float forwardDrag = 0.2f;

    [Tooltip("How strongly the keel stops sideways sliding. Lower = more drift in turns.")]
    public float lateralDrag = 1.5f;

    [Header("Steering")]
    [Tooltip("How fast the rudder swings to where the helmsman pushes it (full range per second).")]
    public float rudderSpeed = 1.2f;

    [Tooltip("Turning push per m/s of speed at full rudder (degrees/s²). A boat that isn't moving can't turn.")]
    public float turnStrength = 3f;

    [Tooltip("How quickly turning dies down after the rudder is centred (per second). Low = keeps swinging.")]
    public float angularDrag = 1.2f;

    [Header("Collisions")]
    [Tooltip("Fraction of speed lost when hitting something (0 = none, 1 = full stop).")]
    [Range(0f, 1f)] public float impactSpeedLoss = 0.7f;

    [Header("Hull health")]
    [Tooltip("How much damage the hull can take before the boat is wrecked.")]
    public float maxHealth = 100f;

    [Tooltip("Hitting something slower than this (m/s, straight into it) does no damage. Gentle bumps at the dock are free.")]
    public float minDamageSpeed = 1.5f;

    [Tooltip("Damage per m/s of impact speed above the minimum. Full speed head-on (8 m/s) ≈ (8 - 1.5) × 8 = 52.")]
    public float damagePerImpactSpeed = 8f;

    [Tooltip("After taking damage, ignore new hits for this long (seconds), so grinding along a rock isn't instant death.")]
    public float damageCooldown = 0.5f;

    [Tooltip("How much deeper the boat sits when the hull is at 0 health (metres). It takes on water as it gets damaged.")]
    public float maxSinkDepth = 0.5f;

    [Tooltip("How far a wrecked boat lists (leans) to one side (degrees).")]
    public float wreckedListAngle = 12f;

    [Header("Floating")]
    [Tooltip("How far above sea level the boat's pivot (centre of the hull) sits.")]
    public float waterlineOffset = 0.3f;

    [Tooltip("How high the boat bobs up and down on the swell (metres).")]
    public float bobHeight = 0.06f;

    [Tooltip("Seconds for one full bob up and down.")]
    public float bobPeriod = 3.5f;

    [Tooltip("Gentle side-to-side rocking (degrees).")]
    public float rockAngle = 1.5f;

    [Tooltip("How much the boat leans outward in a turn: degrees of lean per (degrees/s of turning × m/s of speed).")]
    public float heelFactor = 0.04f;

    [Tooltip("Maximum lean in a turn (degrees).")]
    public float maxHeel = 8f;

    [Tooltip("How quickly the lean follows the turn (degrees per second).")]
    public float heelResponse = 6f;
}
