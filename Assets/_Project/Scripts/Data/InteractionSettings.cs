using UnityEngine;

// DATA ONLY: how far a player can reach things like the steering wheel.
[CreateAssetMenu(menuName = "PirateBay/Interaction Settings", fileName = "InteractionSettings")]
public class InteractionSettings : ScriptableObject
{
    [Tooltip("Max distance (metres) from the player to something they can interact with.")]
    public float interactRange = 2.5f;

    [Tooltip("How forgiving aiming is (metres). The look-ray is really a thin invisible tube this thick, so pointing " +
             "the crosshair NEAR an item (not exactly on it) still counts.")]
    public float aimAssistRadius = 0.2f;
}
