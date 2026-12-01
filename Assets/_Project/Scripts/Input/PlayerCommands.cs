using UnityEngine;

// One frame of "what the player wants to do".
// Game logic ONLY ever reads this struct, never the keyboard directly.
// That is what makes multiplayer possible later: the client fills in a PlayerCommands,
// sends it to the server, and the server runs the same logic with it.
public struct PlayerCommands
{
    // Raw stick / WASD value: x = left/right, y = forward/back, each -1..1.
    public Vector2 MoveInput;

    // MoveInput turned into a world-space direction relative to the camera (y is always 0).
    public Vector3 MoveDirection;

    // Where the player is looking, in degrees. The server needs this too
    // (to know which way the player faces and what they're aiming at).
    public float LookYaw;   // left/right: 0 = world forward (+Z), 90 = right (+X)
    public float LookPitch; // up/down: negative = looking up, positive = looking down

    public bool SprintHeld;
    public bool CrouchHeld;
    public bool JumpPressed;     // true only on the frame the button went down
    public bool InteractPressed; // true only on the frame the button went down
}
