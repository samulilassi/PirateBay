using UnityEngine;

// DATA ONLY: how the player character moves.
// A ScriptableObject is a data file you create in the Project window
// (right-click > Create > PirateBay > ...). Scripts read numbers from it,
// so you can tweak values in the Inspector without touching code.
[CreateAssetMenu(menuName = "PirateBay/Player Movement Settings", fileName = "PlayerMovementSettings")]
public class PlayerMovementSettings : ScriptableObject
{
    [Header("Speed (metres per second)")]
    [Tooltip("Normal walking speed.")]
    public float walkSpeed = 4f;

    [Tooltip("Speed while holding Sprint.")]
    public float runSpeed = 7f;

    [Tooltip("How fast the player reaches the target speed (m/s per second). Higher = snappier.")]
    public float acceleration = 30f;

    [Header("Jumping and gravity")]
    [Tooltip("How high a jump goes, in metres.")]
    public float jumpHeight = 1.2f;

    [Tooltip("Downward acceleration (m/s²). Real Earth gravity is 9.81; games often use more so jumps feel less floaty.")]
    public float gravity = 20f;

    [Tooltip("Small downward speed used while standing, so the character stays glued to the ground and slopes.")]
    public float groundedStickVelocity = -2f;

    [Header("Character shape (used by the scene builder)")]
    public float characterHeight = 1.8f;
    public float characterRadius = 0.35f;

    [Tooltip("Height of the eyes above the feet (metres). The first-person camera sits here.")]
    public float eyeHeight = 1.65f;

    [Tooltip("Highest step the character can walk up without jumping (metres).")]
    public float stepOffset = 0.3f;

    [Tooltip("Steepest slope the character can walk up (degrees).")]
    public float slopeLimit = 45f;
}
