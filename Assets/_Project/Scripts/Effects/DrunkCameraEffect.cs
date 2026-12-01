using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;

// JOB: make the screen LOOK drunk: blur and lens wobble (a post-processing Volume),
// a tilting horizon and a slowly drifting view. Purely visual, client-side only.
// How drunk you are comes from PlayerDrunkenness.
[DefaultExecutionOrder(10)] // after CameraLookInput, so our drift sits on top of the mouse look
public class DrunkCameraEffect : MonoBehaviour
{
    [SerializeField] DrunkSettings settings;
    [SerializeField] PlayerDrunkenness drunkenness;
    [SerializeField] CinemachineCamera cinemachineCamera;
    [SerializeField] CinemachinePanTilt panTilt;

    [Tooltip("A Volume with blur, lens distortion etc. Its weight follows the drunk level (0 = no effect).")]
    [SerializeField] Volume drunkVolume;

    const float FullCircleRadians = 2f * Mathf.PI;
    const float YawSwayRatio = 0.7f;  // different speeds per axis, so the motion never repeats neatly
    const float PitchSwayRatio = 1.3f;

    Vector2 appliedDrift; // the drift we added last frame, so we can swap it for this frame's

    void Update()
    {
        float level = drunkenness != null ? drunkenness.Level : 0f;

        // Blur etc. fade in with the drunk level.
        drunkVolume.weight = level;

        float t = Time.time * settings.swayFrequency * FullCircleRadians;

        // Tilt the horizon side to side (Dutch angle = camera roll).
        cinemachineCamera.Lens.Dutch = Mathf.Sin(t) * settings.maxRoll * level;

        // Drift the view a little. We remove last frame's drift and add the new one,
        // so the player's own mouse aiming is never lost.
        Vector2 drift = new Vector2(
            Mathf.Sin(t * YawSwayRatio) * settings.maxYawSway,
            Mathf.Sin(t * PitchSwayRatio) * settings.maxPitchSway) * level;

        Vector2 change = drift - appliedDrift;
        panTilt.PanAxis.Value += change.x;
        panTilt.TiltAxis.Value = Mathf.Clamp(panTilt.TiltAxis.Value + change.y,
                                             panTilt.TiltAxis.Range.x, panTilt.TiltAxis.Range.y);
        appliedDrift = drift;
    }
}
