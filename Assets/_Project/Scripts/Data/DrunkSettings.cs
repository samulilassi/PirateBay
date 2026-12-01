using UnityEngine;

// DATA ONLY: how being drunk feels. All effects scale with the drunk level (0 = sober, 1 = fully drunk).
[CreateAssetMenu(menuName = "PirateBay/Drunk Settings", fileName = "DrunkSettings")]
public class DrunkSettings : ScriptableObject
{
    [Header("Sobering up")]
    [Tooltip("How much the drunk level drops per second. 0.02 = about 50 seconds from fully drunk to sober.")]
    public float soberPerSecond = 0.02f;

    [Header("Stumbling (affects movement)")]
    [Tooltip("Sideways stumble speed at full drunkenness (m/s).")]
    public float staggerSpeed = 1.6f;

    [Tooltip("How quickly the stumbling changes direction (higher = more jittery).")]
    public float staggerFrequency = 0.35f;

    [Header("Swaying view (camera only)")]
    [Tooltip("Side-to-side head tilt at full drunkenness (degrees).")]
    public float maxRoll = 8f;

    [Tooltip("Left/right view drift at full drunkenness (degrees).")]
    public float maxYawSway = 5f;

    [Tooltip("Up/down view drift at full drunkenness (degrees).")]
    public float maxPitchSway = 3f;

    [Tooltip("Sways per second.")]
    public float swayFrequency = 0.25f;
}
