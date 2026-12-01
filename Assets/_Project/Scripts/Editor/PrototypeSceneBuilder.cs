// PrototypeSceneBuilder.cs  (core part)
// Adds the menu item:  Tools > PirateBay > Build Prototype (Island, Player, Boat)
// It fills TestScene with an island, a low-poly plank boat, a first-person pirate player,
// rum bottles, the camera with its drunk effect, and the data assets they all read from.
// Running it again asks whether to rebuild (it deletes and recreates these objects).
//
// The builder is one "partial class" split over several files, one job each:
//   PrototypeSceneBuilder.cs         - this file: the overall steps + small shared helpers
//   PrototypeSceneBuilder.Island.cs  - island, dock, palms, rocks
//   PrototypeSceneBuilder.Boat.cs    - the plank boat
//   PrototypeSceneBuilder.Player.cs  - the player and the blocky pirate body
//   PrototypeSceneBuilder.Camera.cs  - first-person camera and the drunk blur effect
// This is an EDITOR script (it's in an "Editor" folder), so it is never part of the game itself.

using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

public static partial class PrototypeSceneBuilder
{
    // ---------- Where things are saved ----------
    const string ScenePath        = "Assets/_Project/Scenes/TestScene.unity";
    const string DataFolder       = "Assets/_Project/ScriptableObjects";
    const string PrefabFolder     = "Assets/_Project/Prefabs";
    const string MaterialFolder   = "Assets/_Project/Art/Materials";
    const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

    // Names of the root objects this builder owns (used for "rebuild").
    static readonly string[] BuiltRoots = { "Island", "Boat", "Player", "PlayerCamera", "GameSystems" };

    // ---------- Player start ----------
    const float IslandTopHeight = 1.2f; // height of the walkable ground above sea level
    static readonly Vector3 PlayerSpawn = new Vector3(15f, IslandTopHeight, 0f);
    const float PlayerSpawnYaw = 90f;   // facing the dock (+X)

    // ---------- Light and air ----------
    static readonly Color SunColor = new Color(1f, 0.95f, 0.86f);
    const float SunIntensity = 1.3f;
    static readonly Vector3 SunAngles = new Vector3(40f, -35f, 0f);
    static readonly Color FogColor = new Color(0.62f, 0.78f, 0.88f);
    const float FogDensity = 0.006f;

    [MenuItem("Tools/PirateBay/Build Prototype (Island, Player, Boat)")]
    public static void Build()
    {
        // Safety checks. Changes made in Play mode are thrown away when you press Stop,
        // and Unity refuses to save scenes during Play mode, so the build would silently get lost.
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Stop Play mode first",
                "The prototype can't be built while the game is running (Play mode).\n\n" +
                "Press the Play button again to stop, then run Build Prototype.", "OK");
            return;
        }
        // While Unity is still compiling, this menu would run the OLD version of the builder.
        if (EditorApplication.isCompiling)
        {
            EditorUtility.DisplayDialog("Unity is still compiling",
                "Wait until the spinner in the bottom-right corner stops, then try again.", "OK");
            return;
        }

        if (!OpenTestScene())
            return;

        if (!ClearPreviousBuild())
            return;

        string step = "starting";
        try
        {
            // 1. Data assets (ScriptableObjects). Existing ones are reused, so your tweaks are kept.
            step = "data assets";
            var water       = GetOrCreateData<WaterSettings>("WaterSettings");
            var movement    = GetOrCreateData<PlayerMovementSettings>("PlayerMovementSettings");
            var cameraData  = GetOrCreateData<PlayerCameraSettings>("PlayerCameraSettings");
            var interaction = GetOrCreateData<InteractionSettings>("InteractionSettings");
            var sloop       = GetOrCreateData<BoatStats>("BoatStats_Sloop");
            var drunk       = GetOrCreateData<DrunkSettings>("DrunkSettings");
            var rum         = GetOrCreateData<ConsumableData>("Consumable_Rum");

            // 2. Materials (colours are updated on every build, so palette changes here take effect)
            step = "materials";
            Palette colours = CreatePalette();

            // 3. Scene content
            step = "island";
            float deckTop = water.seaLevel + sloop.waterlineOffset + HullSize.y / 2f;
            float dockEndX = BuildIsland(colours, rum, water.seaLevel, deckTop);

            // The boat is moored with its left side touching the end of the dock.
            step = "boat";
            BuildBoat(colours, water, sloop, rum,
                      new Vector3(dockEndX + HullSize.x / 2f, water.seaLevel + sloop.waterlineOffset, 0f));

            step = "player";
            GameObject player = BuildPlayer(colours, movement, interaction, water, drunk);

            step = "camera";
            BuildCamera(player, cameraData, drunk, colours);

            step = "game systems";
            var systems = new GameObject("GameSystems");
            systems.AddComponent<CursorLockController>();
            systems.AddComponent<DebugOverlay>();

            step = "light and fog";
            SetupLightAndFog();

            step = "saving";
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            if (!EditorSceneManager.SaveOpenScenes())
                throw new System.Exception("Unity did not save the scene.");

            Selection.activeGameObject = player;
            Debug.Log("Prototype built and saved! WASD move, Shift run, Ctrl/C crouch, Space jump, E use, F3 debug info, Esc frees the mouse.");
        }
        catch (System.Exception e)
        {
            // Show WHERE it went wrong, instead of failing quietly.
            Debug.LogException(e);
            EditorUtility.DisplayDialog("Build failed",
                "The build stopped while making: " + step + "\n\n" + e.Message +
                "\n\nThe scene was NOT saved. Send a screenshot of the Console (the red error).", "OK");
        }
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

    static void SetupLightAndFog()
    {
        // A warm afternoon sun...
        Light sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                          .FirstOrDefault(l => l.type == LightType.Directional);
        if (sun != null)
        {
            sun.color = SunColor;
            sun.intensity = SunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(SunAngles);
        }

        // ...and a light sea haze, so far-away things fade softly into the sky.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = FogDensity;
        RenderSettings.fogColor = FogColor;
    }

    // ================= Small shared helpers =================

    // A visible box/cylinder/capsule. Pass keepCollider = false for decoration you can walk through.
    static GameObject MakeShape(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
                                Vector3 scale, Material material, bool keepCollider = true)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!keepCollider)
            Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject MakeCube(string name, Transform parent, Vector3 localPosition, Vector3 size,
                               Material material, bool keepCollider = true)
    {
        return MakeShape(PrimitiveType.Cube, name, parent, localPosition, size, material, keepCollider);
    }

    // An invisible solid box: something to stand on or bump into, without a visible model.
    static GameObject MakeInvisibleCollider(string name, Transform parent, Vector3 localPosition, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.AddComponent<BoxCollider>().size = size;
        return go;
    }

    // An empty object used as a pivot (a joint, or a group).
    static Transform MakePivot(string name, Transform parent, Vector3 localPosition)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = localPosition;
        return t;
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

    static Material GetOrCreateMaterial(string assetName, Color color, float smoothness = 0.15f)
    {
        string path = MaterialFolder + "/" + assetName + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Materials");
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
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
