using UnityEngine;

// DATA ONLY: something a player can drink or eat. Rum is the first one; later food, medicine...
[CreateAssetMenu(menuName = "PirateBay/Consumable", fileName = "Consumable")]
public class ConsumableData : ScriptableObject
{
    [Tooltip("Name shown in the 'Press E to ...' prompt.")]
    public string displayName = "Rum";

    [Tooltip("Verb shown in the prompt, e.g. drink / eat.")]
    public string useVerb = "drink";

    [Tooltip("How long drinking takes (seconds). The drinking animation lasts this long.")]
    public float useDuration = 1.6f;

    [Tooltip("When during drinking the effect kicks in (0..1 of the way through) - the big gulp.")]
    [Range(0f, 1f)] public float effectMoment = 0.6f;

    [Tooltip("How much drunker one use makes you (0..1; 1 = fully drunk).")]
    [Range(0f, 1f)] public float drunkAmount = 0.35f;

    [Tooltip("Seconds until a used world item appears again. (Temporary, until we have real loot spawning.)")]
    public float respawnSeconds = 20f;
}
