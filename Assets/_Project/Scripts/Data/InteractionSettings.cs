using UnityEngine;

// DATA ONLY: how far a player can reach things like the steering wheel.
[CreateAssetMenu(menuName = "PirateBay/Interaction Settings", fileName = "InteractionSettings")]
public class InteractionSettings : ScriptableObject
{
    [Tooltip("Max distance (metres) from the player to something they can interact with.")]
    public float interactRange = 2f;
}
