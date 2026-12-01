using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// JOB: turn mouse / right-stick movement into looking around in first person.
// The camera is only ever on the player's own PC, so it's fine that this reads input directly.
public class CameraLookInput : MonoBehaviour
{
    [SerializeField] PlayerCameraSettings settings;
    [SerializeField] InputActionReference lookAction;

    // PanTilt = the Cinemachine part that rotates the camera: Pan = left/right, Tilt = up/down.
    [SerializeField] CinemachinePanTilt panTilt;

    [SerializeField] CinemachineCamera cinemachineCamera;

    [Tooltip("The player's PlatformRider. When the boat turns, the view turns with it.")]
    [SerializeField] PlatformRider platformRider;

    const float FullCircle = 360f;
    const float HalfCircle = 180f;

    void OnEnable()
    {
        lookAction.action.Enable();
    }

    void Start()
    {
        // Copy the numbers from the settings asset, so tweaking the asset changes the camera.
        panTilt.TiltAxis.Range = new Vector2(settings.minPitch, settings.maxPitch);
        cinemachineCamera.Lens.FieldOfView = settings.fieldOfView;
        cinemachineCamera.Lens.NearClipPlane = settings.nearClipPlane;
    }

    void Update()
    {
        // Turn with the boat we're standing on, so the bow stays in front of you while sailing.
        if (platformRider != null)
            panTilt.PanAxis.Value = WrapAngle(panTilt.PanAxis.Value + platformRider.CarriedYaw);

        // Don't turn the view with the mouse while it's free (after pressing Esc).
        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        Vector2 look = lookAction.action.ReadValue<Vector2>();

        // Mouse gives "pixels moved this frame"; a stick gives "how far it's pushed" (-1..1).
        bool isMouse = lookAction.action.activeControl?.device is Pointer;
        Vector2 degrees = isMouse
            ? look * settings.mouseSensitivity
            : look * settings.stickSpeed * Time.deltaTime;

        if (settings.invertY)
            degrees.y = -degrees.y;

        // Left/right.
        panTilt.PanAxis.Value = WrapAngle(panTilt.PanAxis.Value + degrees.x);

        // Up/down: mouse up = look up = smaller tilt.
        float tilt = panTilt.TiltAxis.Value - degrees.y;
        panTilt.TiltAxis.Value = Mathf.Clamp(tilt, settings.minPitch, settings.maxPitch);
    }

    // Keep an angle between -180 and 180.
    static float WrapAngle(float angle)
    {
        return Mathf.Repeat(angle + HalfCircle, FullCircle) - HalfCircle;
    }
}
