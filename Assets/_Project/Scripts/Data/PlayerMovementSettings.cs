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

    [Tooltip("Speed while crouching (you can't sprint while crouched).")]
    public float crouchSpeed = 2f;

    [Tooltip("How fast the player reaches the target speed (m/s per second). Higher = snappier.")]
    public float acceleration = 30f;

    [Header("Jumping and gravity")]
    [Tooltip("How high a jump goes, in metres.")]
    public float jumpHeight = 1.2f;

    [Tooltip("Downward acceleration (m/s²). Real Earth gravity is 9.81; games use more so jumps feel less floaty.")]
    public float gravity = 28f;

    [Tooltip("Extra gravity while falling (1 = same as rising). Falling faster than you rise makes jumps feel heavy, not floaty.")]
    public float fallGravityMultiplier = 1.6f;

    [Tooltip("Fastest you can fall (m/s).")]
    public float maxFallSpeed = 40f;

    [Tooltip("How much you can change direction in mid-air (0 = none, 1 = same as on the ground).")]
    [Range(0f, 1f)] public float airControl = 0.25f;

    [Tooltip("Small downward speed used while standing, so the character stays glued to the ground and slopes.")]
    public float groundedStickVelocity = -2f;

    [Tooltip("You can still jump this many seconds after your feet left the ground (\"coyote time\"). Makes jumping off edges and bobbing decks forgiving.")]
    public float coyoteTime = 0.15f;

    [Tooltip("If you press jump this many seconds BEFORE landing, the jump still happens when you land.")]
    public float jumpBufferTime = 0.12f;

    [Header("Character shape (used by the scene builder)")]
    public float characterHeight = 1.8f;
    public float characterRadius = 0.35f;

    [Tooltip("Height of the eyes above the feet (metres). The first-person camera sits here.")]
    public float eyeHeight = 1.65f;

    [Tooltip("How far in front of the body's centre the eyes sit (metres). Keeps your own chest and shoulders out of view.")]
    public float eyeForwardOffset = 0.15f;

    [Header("Crouching")]
    [Tooltip("Body height while crouched (metres).")]
    public float crouchHeight = 1.1f;

    [Tooltip("Eye height while crouched (metres).")]
    public float crouchEyeHeight = 1.1f;

    [Tooltip("How fast you crouch down and stand up (metres of height per second). 0.7 m of height / 2.5 = about 0.3 s.")]
    public float crouchTransitionSpeed = 2.5f;

    [Tooltip("Highest step the character can walk up without jumping (metres).")]
    public float stepOffset = 0.3f;

    [Tooltip("Steepest slope the character can walk up (degrees).")]
    public float slopeLimit = 45f;
}
