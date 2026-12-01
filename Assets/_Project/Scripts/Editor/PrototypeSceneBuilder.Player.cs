// PrototypeSceneBuilder.Player.cs
// JOB: build the Player: movement/input scripts, and a blocky, Roblox-style pirate body
// with real joints (shoulders, elbows, hips, knees) that BlockyCharacterAnimator bends.

using UnityEngine;
using UnityEngine.Rendering;

public static partial class PrototypeSceneBuilder
{
    // ---------- Pirate body measurements (metres) ----------
    // Each limb hangs DOWN from its joint, so rotating the joint swings the limb.
    const float ThighLength = 0.42f;
    const float ShinLength  = 0.42f;
    const float LegWidth    = 0.2f;
    const float HipSpacing  = 0.13f;   // distance of each hip joint from the middle

    static readonly Vector3 TorsoSize = new Vector3(0.5f, 0.62f, 0.28f);
    const float ShoulderSpacing = 0.33f;
    const float ShoulderDrop    = 0.06f; // shoulders sit a little below the top of the torso
    const float UpperArmLength  = 0.3f;
    const float LowerArmLength  = 0.26f;
    const float ArmWidth        = 0.16f;
    const float HandSize        = 0.13f;

    const float HeadSize = 0.3f;

    static GameObject BuildPlayer(Palette colours, PlayerMovementSettings movement,
                                  InteractionSettings interaction, WaterSettings water, DrunkSettings drunk)
    {
        var player = new GameObject("Player");
        player.transform.SetPositionAndRotation(PlayerSpawn + Vector3.up * water.seaLevel,
                                                Quaternion.Euler(0f, PlayerSpawnYaw, 0f));

        // The player's pivot is at the FEET, so the controller's centre sits half a body higher.
        var controller = player.AddComponent<CharacterController>();
        controller.height = movement.characterHeight;
        controller.radius = movement.characterRadius;
        controller.center = new Vector3(0f, movement.characterHeight / 2f, 0f);
        controller.stepOffset = movement.stepOffset;
        controller.slopeLimit = movement.slopeLimit;

        // Input (reads devices) ...
        var input = player.AddComponent<PlayerInputReader>();
        SetField(input, "moveAction", FindAction("Move"));
        SetField(input, "sprintAction", FindAction("Sprint"));
        SetField(input, "jumpAction", FindAction("Jump"));
        SetField(input, "crouchAction", FindAction("Crouch"));
        SetField(input, "interactAction", FindAction("Interact"));

        // ... and logic (reads commands).
        SetField(player.AddComponent<PlayerMotor>(), "settings", movement);
        player.AddComponent<PlatformRider>();
        var crouch = player.AddComponent<PlayerCrouch>();
        SetField(crouch, "settings", movement);
        var interactor = player.AddComponent<PlayerInteractor>();
        SetField(interactor, "settings", interaction);
        player.AddComponent<PlayerHelm>();
        SetField(player.AddComponent<PlayerRespawn>(), "water", water);
        SetField(player.AddComponent<PlayerDrunkenness>(), "settings", drunk);
        player.AddComponent<PlayerDrinking>();
        SetField(player.AddComponent<InteractionPromptUI>(), "interactor", interactor);
        SetField(player.AddComponent<BoatHelmHUD>(), "helm", player.GetComponent<PlayerHelm>());

        // The eyes: the camera sits here, and the interaction ray starts here.
        // A little in front of the body's centre, so your own chest and shoulders stay out of view.
        Transform head = MakePivot("Head", player.transform, new Vector3(0f, movement.eyeHeight, movement.eyeForwardOffset));
        SetField(interactor, "head", head);
        SetField(crouch, "head", head);

        BuildPirateBody(player, colours);

        SaveAsPrefab(player, "Player");
        return player;
    }

    // The visible body. Nothing here has a collider (the CharacterController is the collider).
    static void BuildPirateBody(GameObject player, Palette colours)
    {
        Transform avatar = MakePivot("PirateBody", player.transform, Vector3.zero);
        float hipHeight = ThighLength + ShinLength;

        // Hips: the root of the body. Everything else hangs off this.
        Transform hips = MakePivot("Hips", avatar, new Vector3(0f, hipHeight, 0f));

        // ---- Torso (pivot at the hips, box goes up) ----
        Transform torso = MakePivot("Torso", hips, Vector3.zero);
        Part("Coat", torso, new Vector3(0f, TorsoSize.y / 2f, 0f), TorsoSize, colours.Coat);
        Part("Shirt", torso, new Vector3(0f, TorsoSize.y * 0.62f, TorsoSize.z / 2f), new Vector3(0.18f, TorsoSize.y * 0.7f, 0.02f), colours.Shirt);
        Part("Sash", torso, new Vector3(0f, 0.07f, 0f), new Vector3(TorsoSize.x + 0.02f, 0.09f, TorsoSize.z + 0.02f), colours.Sash);
        Part("Buckle", torso, new Vector3(0f, 0.07f, TorsoSize.z / 2f + 0.015f), new Vector3(0.08f, 0.07f, 0.02f), colours.Gold);
        Part("CoatTails", torso, new Vector3(0f, -0.15f, -TorsoSize.z / 2f + 0.03f), new Vector3(TorsoSize.x, 0.34f, 0.05f), colours.Coat);

        // ---- Head (you can't see your own head in first person, but it casts a shadow) ----
        Transform neck = MakePivot("Neck", torso, new Vector3(0f, TorsoSize.y, 0f));
        Part("Face", neck, new Vector3(0f, HeadSize / 2f, 0f), Vector3.one * HeadSize, colours.Skin, shadowOnly: true);
        Part("Beard", neck, new Vector3(0f, 0.05f, HeadSize / 2f), new Vector3(0.26f, 0.12f, 0.06f), colours.Beard, shadowOnly: true);
        Part("HatBrim", neck, new Vector3(0f, HeadSize + 0.02f, 0f), new Vector3(0.5f, 0.05f, 0.45f), colours.Hat, shadowOnly: true);
        Part("HatTop", neck, new Vector3(0f, HeadSize + 0.12f, 0f), new Vector3(0.32f, 0.16f, 0.3f), colours.Hat, shadowOnly: true);
        GameObject feather = Part("Feather", neck, new Vector3(0.12f, HeadSize + 0.22f, -0.05f), new Vector3(0.04f, 0.24f, 0.04f), colours.Feather, shadowOnly: true);
        feather.transform.localRotation = Quaternion.Euler(0f, 0f, -30f);

        // ---- Arms (shoulder joint -> upper arm -> elbow joint -> lower arm + hand) ----
        // Shadow only: in first person, swinging arms would get in front of the camera.
        // (Other players will see them once we have multiplayer.)
        Transform[] shoulders = new Transform[2];
        Transform[] elbows = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f; // left, right
            string n = i == 0 ? "L" : "R";
            shoulders[i] = MakePivot("Shoulder" + n, torso, new Vector3(side * ShoulderSpacing, TorsoSize.y - ShoulderDrop, 0f));
            Part("UpperArm" + n, shoulders[i], new Vector3(0f, -UpperArmLength / 2f, 0f), new Vector3(ArmWidth, UpperArmLength, ArmWidth), colours.Coat, shadowOnly: true);

            elbows[i] = MakePivot("Elbow" + n, shoulders[i], new Vector3(0f, -UpperArmLength, 0f));
            Part("LowerArm" + n, elbows[i], new Vector3(0f, -LowerArmLength / 2f, 0f), new Vector3(ArmWidth * 0.95f, LowerArmLength, ArmWidth * 0.95f), colours.Coat, shadowOnly: true);
            Part("Cuff" + n, elbows[i], new Vector3(0f, -LowerArmLength + 0.03f, 0f), new Vector3(ArmWidth * 1.05f, 0.06f, ArmWidth * 1.05f), colours.Gold, shadowOnly: true);
            Part("Hand" + n, elbows[i], new Vector3(0f, -LowerArmLength - HandSize / 2f, 0f), Vector3.one * HandSize, colours.Skin, shadowOnly: true);
        }

        // ---- Legs (hip joint -> thigh -> knee joint -> boot) ----
        Transform[] hipJoints = new Transform[2];
        Transform[] knees = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            string n = i == 0 ? "L" : "R";
            hipJoints[i] = MakePivot("Hip" + n, hips, new Vector3(side * HipSpacing, 0f, 0f));
            Part("Thigh" + n, hipJoints[i], new Vector3(0f, -ThighLength / 2f, 0f), new Vector3(LegWidth, ThighLength, LegWidth * 1.1f), colours.Pants);

            knees[i] = MakePivot("Knee" + n, hipJoints[i], new Vector3(0f, -ThighLength, 0f));
            Part("Boot" + n, knees[i], new Vector3(0f, -ShinLength / 2f, 0f), new Vector3(LegWidth * 1.1f, ShinLength, LegWidth * 1.2f), colours.Boots);
            Part("BootCuff" + n, knees[i], new Vector3(0f, -0.04f, 0f), new Vector3(LegWidth * 1.25f, 0.08f, LegWidth * 1.35f), colours.Boots);
            Part("Toe" + n, knees[i], new Vector3(0f, -ShinLength + 0.05f, LegWidth * 0.6f), new Vector3(LegWidth * 1.1f, 0.1f, 0.12f), colours.Boots);
        }

        // ---- The animator gets every joint ----
        var animator = player.AddComponent<BlockyCharacterAnimator>();
        SetField(animator, "hips", hips);
        SetField(animator, "torso", torso);
        SetField(animator, "leftHip", hipJoints[0]);
        SetField(animator, "rightHip", hipJoints[1]);
        SetField(animator, "leftKnee", knees[0]);
        SetField(animator, "rightKnee", knees[1]);
        SetField(animator, "leftShoulder", shoulders[0]);
        SetField(animator, "rightShoulder", shoulders[1]);
        SetField(animator, "leftElbow", elbows[0]);
        SetField(animator, "rightElbow", elbows[1]);
        SetFloat(animator, "thighLength", ThighLength);
        SetFloat(animator, "shinLength", ShinLength);
    }

    // One box of the body. shadowOnly = invisible to the camera but still casts a shadow.
    static GameObject Part(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material, bool shadowOnly = false)
    {
        GameObject part = MakeCube(name, parent, localPosition, size, material, keepCollider: false);
        if (shadowOnly)
            part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        return part;
    }

    // Like SetField, but for a number.
    static void SetFloat(Object component, string fieldName, float value)
    {
        var serialized = new UnityEditor.SerializedObject(component);
        UnityEditor.SerializedProperty property = serialized.FindProperty(fieldName);
        if (property == null)
        {
            Debug.LogError("No field '" + fieldName + "' on " + component.GetType().Name);
            return;
        }
        property.floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
