// PrototypeSceneBuilder.cs
// Adds the menu item:  Tools > PirateBay > Build Prototype (Island, Player, Boat)
// It fills TestScene with:
//   - a grey-box island made with ProBuilder (ground, hill, two jump crates, a dock)
//   - a first-person Player (saved as a prefab) with a Cinemachine camera in its head
//   - a Sloop (saved as a prefab) that floats at sea level, with a steering wheel
//   - the ScriptableObject data assets all of these read their numbers from
// Running it again asks whether to rebuild (it deletes and recreates these objects).
// This is an EDITOR script (it's in an "Editor" folder), so it is never part of the game itself.

using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.ProBuilder;

public static class PrototypeSceneBuilder
{
    // ---------- Where things are saved ----------
    const string ScenePath        = "Assets/_Project/Scenes/TestScene.unity";
    const string DataFolder       = "Assets/_Project/ScriptableObjects";
    const string PrefabFolder     = "Assets/_Project/Prefabs";
    const string MaterialFolder   = "Assets/_Project/Art/Materials";
    const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

    // Names of the root objects this builder owns (used for "rebuild").
    static readonly string[] BuiltRoots = { "Island", "Boat", "Player", "PlayerCamera", "GameSystems" };

    // ---------- Island layout (metres) ----------
    const int   IslandSides     = 24;    // how round the cylinders are
    const float IslandRadius    = 30f;
    const float IslandThickness = 4f;
    const float IslandTopHeight = 1.2f;  // height of the walkable ground above sea level

    const float HillRadius = 10f;
    const float HillHeight = 3f;
    static readonly Vector2 HillCentreXZ = new Vector2(-8f, -5f);

    static readonly Vector3 SmallCrateSize = new Vector3(1.5f, 1f, 1.5f);
    static readonly Vector3 TallCrateSize  = new Vector3(1.5f, 2f, 1.5f);
    const float SmallCrateX = 4.2f;
    const float TallCrateX  = 2.5f;

    const float DockStartX       = 26f;  // starts a few metres inside the island's edge...
    const float DockPastShore    = 12f;  // ...and reaches this far out over the water
    const float DockWidth     = 3f;
    const float DockThickness = 0.4f;

    // ---------- Boat layout (metres, relative to the boat's centre) ----------
    static readonly Vector3 HullSize = new Vector3(4f, 1.6f, 10f);
    const float RailHeight    = 0.5f;
    const float RailThickness = 0.15f;
    const float BoardingGap   = 3f;    // opening in the left rail where you step on from the dock
    const float MastHeight    = 8f;
    const float MastThickness = 0.3f;
    const float MastZ         = 1f;
    const float WheelZ        = -3.5f;
    const float WheelHeight   = 1f;    // centre of the wheel above the deck
    const float WheelDiameter = 1f;
    const float HelmStandZ    = -4.4f; // where the steering player stands

    // ---------- Player ----------
    static readonly Vector3 PlayerSpawn = new Vector3(15f, IslandTopHeight, 0f);
    const float PlayerSpawnYaw = 90f; // facing the dock (+X)

    // ---------- Colours ----------
    static readonly Color GreyboxColor = new Color(0.55f, 0.55f, 0.55f);
    static readonly Color WoodColor    = new Color(0.45f, 0.30f, 0.18f);
    static readonly Color PlayerColor  = new Color(0.90f, 0.55f, 0.20f);

    [MenuItem("Tools/PirateBay/Build Prototype (Island, Player, Boat)")]
    public static void Build()
    {
        if (!OpenTestScene())
            return;

        if (!ClearPreviousBuild())
            return;

        // 1. Data assets (ScriptableObjects). Existing ones are reused, so your tweaks are kept.
        var water       = GetOrCreateData<WaterSettings>("WaterSettings");
        var movement    = GetOrCreateData<PlayerMovementSettings>("PlayerMovementSettings");
        var cameraData  = GetOrCreateData<PlayerCameraSettings>("PlayerCameraSettings");
        var interaction = GetOrCreateData<InteractionSettings>("InteractionSettings");
        var sloop       = GetOrCreateData<BoatStats>("BoatStats_Sloop");

        // 2. Materials
        var grey   = GetOrCreateMaterial("M_Greybox", GreyboxColor);
        var wood   = GetOrCreateMaterial("M_Wood", WoodColor);
        var orange = GetOrCreateMaterial("M_Player", PlayerColor);

        // 3. Scene content
        float deckTop = water.seaLevel + sloop.waterlineOffset + HullSize.y / 2f;
        float dockEndX = BuildIsland(grey, wood, water.seaLevel, deckTop);

        // The boat is moored with its left side touching the end of the dock.
        BuildBoat(wood, water, sloop, new Vector3(dockEndX + HullSize.x / 2f, water.seaLevel + sloop.waterlineOffset, 0f));
        GameObject player = BuildPlayer(orange, movement, interaction, water);
        BuildCamera(player.transform.Find("Head"), cameraData);

        var systems = new GameObject("GameSystems");
        systems.AddComponent<CursorLockController>();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Selection.activeGameObject = player;
        Debug.Log("Prototype built! Press Play. WASD move, Shift run, Space jump, E use the wheel, Esc frees the mouse.");
    }

    // ================= Scene helpers =================

    static bool OpenTestScene()
    {
        if (EditorSceneManager.GetActiveScene().path == ScenePath)
            return true;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            EditorUtility.DisplayDialog("TestScene missing",
                "Run Tools > PirateBay > Create Test Scene (Step 3A) first.", "OK");
            return false;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return false;

        EditorSceneManager.OpenScene(ScenePath);
        return true;
    }

    static bool ClearPreviousBuild()
    {
        var existing = BuiltRoots.Select(GameObject.Find).Where(go => go != null).ToList();
        if (existing.Count == 0)
            return true;

        bool rebuild = EditorUtility.DisplayDialog("Rebuild prototype?",
            "The scene already has: " + string.Join(", ", existing.Select(go => go.name)) +
            "\n\nDelete them and build again? (Data assets in ScriptableObjects are kept.)",
            "Rebuild", "Cancel");

        if (!rebuild)
            return false;

        foreach (var go in existing)
            Object.DestroyImmediate(go);
        return true;
    }

    // ================= Island (ProBuilder) =================

    // Returns the X position where the dock ends (the boat moors there).
    static float BuildIsland(Material grey, Material wood, float seaLevel, float deckTop)
    {
        var island = new GameObject("Island").transform;
        float ground = seaLevel + IslandTopHeight;

        // Main island: a wide, flat cylinder whose top is the walkable ground.
        MakeCylinder("Ground", island, IslandRadius, IslandThickness,
                     new Vector3(0f, ground - IslandThickness / 2f, 0f), grey);

        // A hill to climb.
        MakeCylinder("Hill", island, HillRadius, HillHeight,
                     new Vector3(HillCentreXZ.x, ground + HillHeight / 2f, HillCentreXZ.y), grey);

        // Two crates as jump steps up the hill: small (1 m) then tall (2 m), then the hill (3 m).
        MakeBlock("Crate_Small", island, SmallCrateSize,
                  new Vector3(SmallCrateX, ground + SmallCrateSize.y / 2f, HillCentreXZ.y), wood);
        MakeBlock("Crate_Tall", island, TallCrateSize,
                  new Vector3(TallCrateX, ground + TallCrateSize.y / 2f, HillCentreXZ.y), wood);

        // Dock: from the island out over the water, its top level with the boat's deck.
        float dockEndX = IslandRadius + DockPastShore;
        float dockLength = dockEndX - DockStartX;
        MakeBlock("Dock", island, new Vector3(dockLength, DockThickness, DockWidth),
                  new Vector3(DockStartX + dockLength / 2f, deckTop - DockThickness / 2f, 0f), wood);

        return dockEndX;
    }

    static GameObject MakeCylinder(string name, Transform parent, float radius, float height, Vector3 centre, Material material)
    {
        ProBuilderMesh mesh = ShapeGenerator.GenerateCylinder(PivotLocation.Center, IslandSides, radius, height, 0);
        return FinishProBuilderObject(mesh, name, parent, centre, material);
    }

    static GameObject MakeBlock(string name, Transform parent, Vector3 size, Vector3 centre, Material material)
    {
        ProBuilderMesh mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        return FinishProBuilderObject(mesh, name, parent, centre, material);
    }

    static GameObject FinishProBuilderObject(ProBuilderMesh mesh, string name, Transform parent, Vector3 centre, Material material)
    {
        GameObject go = mesh.gameObject;
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = centre;

        mesh.GetComponent<MeshRenderer>().sharedMaterial = material;
        mesh.ToMesh();   // turn ProBuilder's editable shape into a Unity mesh
        mesh.Refresh();  // recalculate normals, UVs etc.

        go.AddComponent<MeshCollider>(); // make it solid, using the same mesh
        return go;
    }

    // ================= Boat =================

    static void BuildBoat(Material wood, WaterSettings water, BoatStats stats, Vector3 position)
    {
        var boat = new GameObject("Boat");
        boat.transform.position = position;

        // A kinematic Rigidbody = "I move by script, not by physics forces",
        // which lets the character controller collide with the moving deck properly.
        var body = boat.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        var motor = boat.AddComponent<BoatMotor>();
        SetField(motor, "stats", stats);

        var floater = boat.AddComponent<BoatFloat>();
        SetField(floater, "water", water);
        SetField(floater, "stats", stats);

        boat.AddComponent<MovingPlatform>();

        Transform t = boat.transform;
        float deck = HullSize.y / 2f;            // deck surface, relative to the boat centre
        float halfWidth = HullSize.x / 2f;
        float halfLength = HullSize.z / 2f;
        float railY = deck + RailHeight / 2f;
        float railX = halfWidth - RailThickness / 2f;

        MakeCube("Hull", t, Vector3.zero, HullSize, wood);

        // Right rail: full length. Left rail: two pieces with a boarding gap in the middle.
        MakeCube("Rail_Right", t, new Vector3(railX, railY, 0f),
                 new Vector3(RailThickness, RailHeight, HullSize.z), wood);

        float pieceLength = halfLength - BoardingGap / 2f;
        float pieceZ = BoardingGap / 2f + pieceLength / 2f;
        MakeCube("Rail_Left_Front", t, new Vector3(-railX, railY, pieceZ),
                 new Vector3(RailThickness, RailHeight, pieceLength), wood);
        MakeCube("Rail_Left_Back", t, new Vector3(-railX, railY, -pieceZ),
                 new Vector3(RailThickness, RailHeight, pieceLength), wood);

        // Mast (a Unity cylinder is 2 m tall at scale 1, so scale.y = height / 2).
        MakeShape(PrimitiveType.Cylinder, "Mast", t, new Vector3(0f, deck + MastHeight / 2f, MastZ),
                  new Vector3(MastThickness, MastHeight / 2f, MastThickness), wood);

        // Steering wheel: a thin cylinder turned to face the back of the boat.
        GameObject wheel = MakeShape(PrimitiveType.Cylinder, "SteeringWheel", t,
                  new Vector3(0f, deck + WheelHeight, WheelZ),
                  new Vector3(WheelDiameter, RailThickness / 2f, WheelDiameter), wood);
        wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        var helmPoint = new GameObject("HelmPoint").transform;
        helmPoint.SetParent(t, false);
        helmPoint.localPosition = new Vector3(0f, deck, HelmStandZ);

        var steering = wheel.AddComponent<SteeringWheel>();
        SetField(steering, "boat", motor);
        SetField(steering, "helmPoint", helmPoint);

        SaveAsPrefab(boat, "Boat_Sloop");
    }

    // ================= Player =================

    static GameObject BuildPlayer(Material bodyMaterial, PlayerMovementSettings movement,
                                  InteractionSettings interaction, WaterSettings water)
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
        SetField(input, "interactAction", FindAction("Interact"));

        // ... and logic (reads commands).
        SetField(player.AddComponent<PlayerMotor>(), "settings", movement);
        player.AddComponent<PlatformRider>();
        var interactor = player.AddComponent<PlayerInteractor>();
        SetField(interactor, "settings", interaction);
        // (its "head" field is filled in below, once the Head object exists)
        player.AddComponent<PlayerHelm>();
        SetField(player.AddComponent<PlayerRespawn>(), "water", water);
        SetField(player.AddComponent<InteractionPromptUI>(), "interactor", interactor);

        // Visuals only: no collider (the CharacterController is the collider).
        // In first person you'd only see the inside of your own body, so it draws ONLY its shadow.
        float height = movement.characterHeight;
        float width = movement.characterRadius * 2f;
        GameObject bodyVisual = MakeShape(PrimitiveType.Capsule, "Body", player.transform,
                  new Vector3(0f, height / 2f, 0f), new Vector3(width, height / 2f, width), bodyMaterial);
        Object.DestroyImmediate(bodyVisual.GetComponent<Collider>());
        bodyVisual.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;

        // The eyes: the camera sits here, and the interaction ray starts here.
        var head = new GameObject("Head").transform;
        head.SetParent(player.transform, false);
        head.localPosition = new Vector3(0f, movement.eyeHeight, 0f);
        SetField(interactor, "head", head);

        SaveAsPrefab(player, "Player");
        return player;
    }

    // ================= Camera (Cinemachine, first person) =================

    static void BuildCamera(Transform head, PlayerCameraSettings settings)
    {
        Camera mainCamera = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        if (mainCamera == null)
        {
            mainCamera = new GameObject("Main Camera").AddComponent<Camera>();
            mainCamera.tag = "MainCamera";
        }

        // The Brain lives on the real camera and copies the position of the active CinemachineCamera.
        if (mainCamera.GetComponent<CinemachineBrain>() == null)
            mainCamera.gameObject.AddComponent<CinemachineBrain>();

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

        cameraObject.AddComponent<CrosshairUI>();
    }

    // ================= Small helpers =================

    static GameObject MakeCube(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material)
    {
        return MakeShape(PrimitiveType.Cube, name, parent, localPosition, size, material);
    }

    static GameObject MakeShape(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    static T GetOrCreateData<T>(string assetName) where T : ScriptableObject
    {
        string path = DataFolder + "/" + assetName + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null)
            return existing;

        var data = ScriptableObject.CreateInstance<T>(); // uses the default values written in the class
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    static Material GetOrCreateMaterial(string assetName, Color color)
    {
        string path = MaterialFolder + "/" + assetName + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;

        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/_Project/Art", "Materials");

        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static InputActionReference FindAction(string actionName)
    {
        // The .inputactions file contains one InputActionReference per action, e.g. "Player/Move".
        var reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
            .OfType<InputActionReference>()
            .FirstOrDefault(r => r.action != null && r.action.actionMap != null &&
                                 r.action.actionMap.name == "Player" && r.action.name == actionName);

        if (reference == null)
            Debug.LogError("Could not find input action Player/" + actionName + " in " + InputActionsPath);
        return reference;
    }

    // Fills in a private [SerializeField] the same way dragging something in the Inspector does.
    static void SetField(Object component, string fieldName, Object value)
    {
        var serialized = new SerializedObject(component);
        SerializedProperty property = serialized.FindProperty(fieldName);
        if (property == null)
        {
            Debug.LogError("No field '" + fieldName + "' on " + component.GetType().Name);
            return;
        }
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SaveAsPrefab(GameObject go, string prefabName)
    {
        string path = PrefabFolder + "/" + prefabName + ".prefab";
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, path, InteractionMode.AutomatedAction);
    }
}
