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
        // Don't turn the view while the mouse is free (after pressing Esc).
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

        // Left/right: wrap around so the angle stays between -180 and 180.
        float pan = panTilt.PanAxis.Value + degrees.x;
        panTilt.PanAxis.Value = Mathf.Repeat(pan + HalfCircle, FullCircle) - HalfCircle;

        // Up/down: mouse up = look up = smaller tilt.
        float tilt = panTilt.TiltAxis.Value - degrees.y;
        panTilt.TiltAxis.Value = Mathf.Clamp(tilt, settings.minPitch, settings.maxPitch);
    }
}
