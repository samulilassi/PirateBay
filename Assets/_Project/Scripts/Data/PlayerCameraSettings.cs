using UnityEngine;

// DATA ONLY: how the first-person camera feels.
[CreateAssetMenu(menuName = "PirateBay/Camera Settings", fileName = "PlayerCameraSettings")]
public class PlayerCameraSettings : ScriptableObject
{
    [Header("Look sensitivity")]
    [Tooltip("Degrees the view turns per pixel of mouse movement.")]
    public float mouseSensitivity = 0.12f;

    [Tooltip("Degrees per second the view turns with a gamepad stick fully pushed.")]
    public float stickSpeed = 180f;

    [Tooltip("Flip up/down looking.")]
    public bool invertY = false;

    [Header("Looking up and down (degrees)")]
    [Tooltip("How far you can look UP. Negative, because in Unity a negative tilt points the camera up.")]
    public float minPitch = -80f;

    [Tooltip("How far you can look DOWN.")]
    public float maxPitch = 80f;

    [Header("Lens")]
    [Tooltip("Vertical field of view in degrees. Bigger = wider view.")]
    public float fieldOfView = 75f;

    [Tooltip("Closest distance the camera can see (metres). Small, so things right in front of your face don't get cut off.")]
    public float nearClipPlane = 0.05f;
}
