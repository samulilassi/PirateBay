// PrototypeSceneBuilder.Camera.cs
// JOB: build the first-person Cinemachine camera, its crosshair, and the drunk effect
// (a post-processing Volume with blur, lens distortion, colour fringing and a dark vignette).

using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class PrototypeSceneBuilder
{
    const string DrunkProfilePath = DataFolder + "/DrunkVolumeProfile.asset";

    // ---------- Drunk look at FULL drunkenness (the Volume fades it in with the drunk level) ----------
    const float DrunkBlurStart = 0f;     // metres: blur starts right in front of you...
    const float DrunkBlurEnd = 6f;       // ...and is at full strength from here on
    const float DrunkBlurRadius = 1.5f;  // the maximum blur URP allows
    const float DrunkLensDistortion = -0.35f;
    const float DrunkColourFringe = 0.7f;
    const float DrunkVignette = 0.35f;
    const float DrunkVolumePriority = 10f; // wins over any other global volume

    const string DrinkViewModelName = "DrinkViewModel";

    static void BuildCamera(GameObject player, PlayerCameraSettings settings, DrunkSettings drunk, Palette colours)
    {
        Transform head = player.transform.Find("Head");

        Camera mainCamera = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        if (mainCamera == null)
        {
            mainCamera = new GameObject("Main Camera").AddComponent<Camera>();
            mainCamera.tag = "MainCamera";
        }

        // The Brain lives on the real camera and copies the position of the active CinemachineCamera.
        if (mainCamera.GetComponent<CinemachineBrain>() == null)
            mainCamera.gameObject.AddComponent<CinemachineBrain>();

        // Post-processing (blur etc.) is switched off on a camera by default. Switch it on.
        mainCamera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        var cameraObject = new GameObject("PlayerCamera");
        var cmCamera = cameraObject.AddComponent<CinemachineCamera>();
        cmCamera.Target.TrackingTarget = head;
        cmCamera.Lens.FieldOfView = settings.fieldOfView;
        cmCamera.Lens.NearClipPlane = settings.nearClipPlane;

        // HardLockToTarget: the camera's POSITION is glued to the head.
        cameraObject.AddComponent<CinemachineHardLockToTarget>();

        // PanTilt: the camera's ROTATION comes from two angles we control with the mouse.
        var panTilt = cameraObject.AddComponent<CinemachinePanTilt>();
        panTilt.ReferenceFrame = CinemachinePanTilt.ReferenceFrames.World;
        panTilt.PanAxis.Value = PlayerSpawnYaw; // start looking the same way the player faces
        panTilt.TiltAxis.Range = new Vector2(settings.minPitch, settings.maxPitch);

        var look = cameraObject.AddComponent<CameraLookInput>();
        SetField(look, "settings", settings);
        SetField(look, "lookAction", FindAction("Look"));
        SetField(look, "panTilt", panTilt);
        SetField(look, "cinemachineCamera", cmCamera);
        SetField(look, "platformRider", player.GetComponent<PlatformRider>());

        cameraObject.AddComponent<CrosshairUI>();

        // ---- Drunk effect ----
        var volumeObject = new GameObject("DrunkEffectVolume");
        volumeObject.transform.SetParent(cameraObject.transform, false);
        var volume = volumeObject.AddComponent<Volume>();
        volume.isGlobal = true;        // affects the whole screen, wherever the camera is
        volume.priority = DrunkVolumePriority;
        volume.weight = 0f;            // sober at the start
        volume.sharedProfile = GetOrCreateDrunkProfile();

        var drunkEffect = cameraObject.AddComponent<DrunkCameraEffect>();
        SetField(drunkEffect, "settings", drunk);
        SetField(drunkEffect, "drunkenness", player.GetComponent<PlayerDrunkenness>());
        SetField(drunkEffect, "cinemachineCamera", cmCamera);
        SetField(drunkEffect, "panTilt", panTilt);
        SetField(drunkEffect, "drunkVolume", volume);

        BuildDrinkViewModel(mainCamera.transform, player, colours);
    }

    // The bottle you see at your mouth while drinking. It hangs under the real camera, so it follows your view.
    static void BuildDrinkViewModel(Transform mainCamera, GameObject player, Palette colours)
    {
        // The Main Camera isn't deleted on rebuild, so remove the old view model first.
        Transform old = mainCamera.Find(DrinkViewModelName);
        if (old != null)
            Object.DestroyImmediate(old.gameObject);

        Transform viewModel = MakePivot(DrinkViewModelName, mainCamera, Vector3.zero);

        // Pivot the bottle around its middle, so tipping it looks natural.
        float bottleMiddle = (BottleBodyHeight + BottleNeckHeight) / 2f;
        Transform bottle = MakeBottleModel(viewModel, Vector3.down * bottleMiddle, colours, castShadows: false);
        bottle.gameObject.SetActive(false);

        var drinkView = viewModel.gameObject.AddComponent<DrinkViewModel>();
        SetField(drinkView, "drinking", player.GetComponent<PlayerDrinking>());
        SetField(drinkView, "bottle", bottle.gameObject);
    }

    // A Volume Profile is a list of post-processing effects with their settings, saved as an asset.
    static VolumeProfile GetOrCreateDrunkProfile()
    {
        var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DrunkProfilePath);
        if (existing != null)
            return existing;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, DrunkProfilePath);

        // Blur: "Gaussian" depth of field blurs everything further away than DrunkBlurStart.
        var blur = profile.Add<DepthOfField>(true);
        blur.mode.Override(DepthOfFieldMode.Gaussian);
        blur.gaussianStart.Override(DrunkBlurStart);
        blur.gaussianEnd.Override(DrunkBlurEnd);
        blur.gaussianMaxRadius.Override(DrunkBlurRadius);
        blur.highQualitySampling.Override(true);

        profile.Add<LensDistortion>(true).intensity.Override(DrunkLensDistortion);       // wobbly fish-eye
        profile.Add<ChromaticAberration>(true).intensity.Override(DrunkColourFringe);    // colour fringes
        profile.Add<Vignette>(true).intensity.Override(DrunkVignette);                   // dark edges

        // The effects must be stored INSIDE the profile asset, or they're lost when Unity restarts.
        foreach (VolumeComponent component in profile.components)
            AssetDatabase.AddObjectToAsset(component, profile);

        EditorUtility.SetDirty(profile);
        return profile;
    }
}
