using UnityEngine;

// DATA ONLY: shared facts about the sea. Every script that needs sea level reads it from here,
// so the number 0 is written in exactly one place.
[CreateAssetMenu(menuName = "PirateBay/Water Settings", fileName = "WaterSettings")]
public class WaterSettings : ScriptableObject
{
    [Tooltip("World Y height of the water surface.")]
    public float seaLevel = 0f;

    [Tooltip("If a player sinks this many metres below sea level, they are respawned (temporary until we add swimming).")]
    public float respawnDepth = 5f;
}
