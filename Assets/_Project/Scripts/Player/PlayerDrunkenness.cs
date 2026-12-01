using UnityEngine;

// JOB: track how drunk this player is, sober them up over time, and work out the stumble.
// This is GAME STATE (it changes how you move), so later the server owns it.
// The visual side (blur, swaying view) is DrunkCameraEffect's job.
public class PlayerDrunkenness : MonoBehaviour
{
    [SerializeField] DrunkSettings settings;

    // Perlin noise gives smooth, natural-looking "random" wobble. Different offsets = independent wobbles.
    const float NoiseRow = 7.3f;

    float noiseSeed;

    // 0 = sober, 1 = fully drunk.
    public float Level { get; private set; }

    // Sideways push to add to walking (m/s, world space). Zero when sober.
    public Vector3 StaggerVelocity { get; private set; }

    void Awake()
    {
        noiseSeed = Random.value * 100f; // each player stumbles differently
    }

    public void Drink(float amount)
    {
        Level = Mathf.Clamp01(Level + amount);
    }

    void Update()
    {
        Level = Mathf.Max(0f, Level - settings.soberPerSecond * Time.deltaTime);

        if (Level <= 0f)
        {
            StaggerVelocity = Vector3.zero;
            return;
        }

        // Smooth wobble between -1 and 1, pushing you left or right of where you face.
        float t = Time.time * settings.staggerFrequency + noiseSeed;
        float wobble = Mathf.PerlinNoise(t, NoiseRow) * 2f - 1f;
        Vector3 right = transform.right;
        right.y = 0f;
        StaggerVelocity = right.normalized * wobble * settings.staggerSpeed * Level;
    }
}
