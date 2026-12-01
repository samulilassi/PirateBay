using UnityEngine;

// JOB: the act of drinking: it takes a moment, and the effect kicks in at the gulp.
// This is game logic (later the server runs it). The animations only READ Progress:
//  - DrinkViewModel shows the bottle at your mouth in first person,
//  - BlockyCharacterAnimator raises the pirate's arm (what other players and your shadow show).
public class PlayerDrinking : MonoBehaviour
{
    PlayerDrunkenness drunkenness;
    ConsumableData current;
    float startTime;
    bool effectApplied;

    public bool IsDrinking => current != null;

    // 0 at the start of drinking, 1 at the end (0 when not drinking).
    public float Progress => IsDrinking ? Mathf.Clamp01((Time.time - startTime) / current.useDuration) : 0f;

    void Awake()
    {
        drunkenness = GetComponent<PlayerDrunkenness>();
    }

    // Returns false if we're already drinking something.
    public bool Begin(ConsumableData item)
    {
        if (IsDrinking)
            return false;

        current = item;
        startTime = Time.time;
        effectApplied = false;
        return true;
    }

    void Update()
    {
        if (!IsDrinking)
            return;

        if (!effectApplied && Progress >= current.effectMoment)
        {
            if (drunkenness != null)
                drunkenness.Drink(current.drunkAmount);
            effectApplied = true;
        }

        if (Progress >= 1f)
            current = null; // finished
    }
}
