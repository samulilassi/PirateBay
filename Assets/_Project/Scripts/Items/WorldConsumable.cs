using UnityEngine;

// JOB: an item lying in the world (like a bottle of rum) that a player can use with E.
// Using it hides it; it reappears after a while (temporary, until we have real loot spawning).
// Which item it is (name, how strong) comes from a ConsumableData asset.
public class WorldConsumable : MonoBehaviour, IInteractable
{
    [SerializeField] ConsumableData data;

    [Tooltip("The visible model. Hidden while the item is 'used up'.")]
    [SerializeField] GameObject visual;

    Collider[] colliders;
    float respawnTime;
    bool used;

    void Awake()
    {
        colliders = GetComponentsInChildren<Collider>();
    }

    public string GetPrompt(GameObject interactor)
    {
        return $"Press E to {data.useVerb} {data.displayName}";
    }

    public bool CanInteract(GameObject interactor)
    {
        // Not while it's gone, and not while you're already busy drinking something.
        PlayerDrinking drinker = interactor.GetComponent<PlayerDrinking>();
        return !used && drinker != null && !drinker.IsDrinking;
    }

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor))
            return;

        // You pick the bottle up (it disappears from the world) and start drinking it.
        interactor.GetComponent<PlayerDrinking>().Begin(data);
        SetAvailable(false);
        respawnTime = Time.time + data.respawnSeconds;
    }

    void Update()
    {
        if (used && Time.time >= respawnTime)
            SetAvailable(true);
    }

    void SetAvailable(bool available)
    {
        used = !available;
        visual.SetActive(available);
        foreach (Collider c in colliders)
            c.enabled = available;
    }
}
