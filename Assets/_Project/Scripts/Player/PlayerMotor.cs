using UnityEngine;

// JOB: move the player character (walk, run, jump, gravity) based on PlayerCommands.
// It never reads the keyboard itself, it only reads commands. That keeps it server-friendly.
[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    [SerializeField] PlayerMovementSettings settings;

    CharacterController controller;
    IPlayerCommandSource commandSource;

    Vector3 horizontalVelocity; // sideways movement, m/s
    float verticalVelocity;     // up/down movement, m/s

    void Awake()
    {
        // CharacterController = Unity's built-in component for walking characters.
        // It handles collisions, slopes and steps, but no gravity: we add that ourselves.
        controller = GetComponent<CharacterController>();
        commandSource = GetComponent<IPlayerCommandSource>();
    }

    void OnEnable()
    {
        // Start fresh, e.g. after leaving the steering wheel.
        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
    }

    void Update()
    {
        if (!controller.enabled)
            return;

        PlayerCommands cmd = commandSource.Current;
        float dt = Time.deltaTime;

        UpdateHorizontal(cmd, dt);
        UpdateFacing(cmd);
        UpdateVertical(cmd, dt);

        Vector3 motion = (horizontalVelocity + Vector3.up * verticalVelocity) * dt;
        controller.Move(motion);
    }

    void UpdateHorizontal(PlayerCommands cmd, float dt)
    {
        float targetSpeed = cmd.SprintHeld ? settings.runSpeed : settings.walkSpeed;
        Vector3 targetVelocity = cmd.MoveDirection * targetSpeed;

        // MoveTowards changes the velocity gradually instead of instantly, so movement feels smooth.
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, settings.acceleration * dt);
    }

    void UpdateFacing(PlayerCommands cmd)
    {
        // First person: the body always faces where the player looks (left/right only, never tilted).
        transform.rotation = Quaternion.Euler(0f, cmd.LookYaw, 0f);
    }

    void UpdateVertical(PlayerCommands cmd, float dt)
    {
        bool grounded = controller.isGrounded;

        if (grounded && verticalVelocity < 0f)
            verticalVelocity = settings.groundedStickVelocity;

        if (grounded && cmd.JumpPressed)
        {
            // Physics formula: speed needed to reach a given height = sqrt(2 * height * gravity)
            verticalVelocity = Mathf.Sqrt(2f * settings.jumpHeight * settings.gravity);
        }

        verticalVelocity -= settings.gravity * dt;
    }
}
