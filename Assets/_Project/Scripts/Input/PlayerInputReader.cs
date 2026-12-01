using UnityEngine;
using UnityEngine.InputSystem;

// JOB: read the keyboard/mouse/gamepad (new Input System) and turn it into PlayerCommands.
// It does NOT move anything. Movement scripts read Current.
[DefaultExecutionOrder(-300)] // run before every other script this frame
public class PlayerInputReader : MonoBehaviour, IPlayerCommandSource
{
    // InputActionReference = a link to one action inside InputSystem_Actions.inputactions.
    // The scene builder fills these in; you can also drag them in the Inspector.
    [SerializeField] InputActionReference moveAction;
    [SerializeField] InputActionReference sprintAction;
    [SerializeField] InputActionReference jumpAction;
    [SerializeField] InputActionReference crouchAction;
    [SerializeField] InputActionReference interactAction;

    [Tooltip("Camera used to make movement camera-relative. Empty = use the Main Camera.")]
    [SerializeField] Transform cameraTransform;

    public PlayerCommands Current { get; private set; }

    void OnEnable()
    {
        // Actions must be enabled before they report any input.
        moveAction.action.Enable();
        sprintAction.action.Enable();
        jumpAction.action.Enable();
        crouchAction.action.Enable();
        interactAction.action.Enable();
    }

    void Update()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        Vector2 move = moveAction.action.ReadValue<Vector2>();

        Current = new PlayerCommands
        {
            MoveInput       = move,
            MoveDirection   = CameraRelative(move),
            LookYaw         = cameraTransform != null ? cameraTransform.eulerAngles.y : transform.eulerAngles.y,
            LookPitch       = cameraTransform != null ? SignedAngle(cameraTransform.eulerAngles.x) : 0f,
            SprintHeld      = sprintAction.action.IsPressed(),
            CrouchHeld      = crouchAction.action.IsPressed(),
            JumpPressed     = jumpAction.action.WasPressedThisFrame(),
            InteractPressed = interactAction.action.WasPressedThisFrame(),
        };
    }

    // Unity reports angles as 0..360. Turn e.g. 350 into -10 so "looking up" is negative.
    static float SignedAngle(float angle)
    {
        return Mathf.DeltaAngle(0f, angle);
    }

    // "Forward" on the stick should mean "away from the camera", not "world north".
    Vector3 CameraRelative(Vector2 move)
    {
        if (cameraTransform == null)
            return new Vector3(move.x, 0f, move.y);

        // Flatten the camera's forward/right onto the ground plane.
        Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        Vector3 right   = Vector3.ProjectOnPlane(cameraTransform.right,   Vector3.up).normalized;

        Vector3 direction = forward * move.y + right * move.x;
        return Vector3.ClampMagnitude(direction, 1f); // diagonal is not faster than straight
    }
}
