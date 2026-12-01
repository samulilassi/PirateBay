// TestSceneSetup.cs
// ONE-TIME helper for Step 3A. It adds a menu item:
//   Tools > PirateBay > Create Test Scene (Step 3A)
// Clicking it creates TestScene with a water plane and a blue water material.
// It lives in a folder named "Editor", so Unity never puts it in the real game build.
// You can delete this file once the scene exists.

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TestSceneSetup
{
    // --- Settings (no magic numbers hidden in the code below) ---
    const string ScenePath      = "Assets/_Project/Scenes/TestScene.unity";
    const string MaterialFolder = "Assets/_Project/Art/Materials";
    const string MaterialPath   = MaterialFolder + "/M_Water.mat";

    const float SeaLevel        = 0f;   // Y height of the water. The boat floats here later.
    const float WaterScale      = 50f;  // A Plane is 10 x 10 m, so 50 makes 500 x 500 m.
    const float WaterSmoothness = 0.8f; // Shiny like water.
    static readonly Color WaterColor = new Color(0.10f, 0.35f, 0.60f); // Sea blue.

    [MenuItem("Tools/PirateBay/Create Test Scene (Step 3A)")]
    public static void CreateTestScene()
    {
        // Safety: never overwrite a scene that already exists.
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            Debug.LogWarning("TestScene already exists, nothing was changed: " + ScenePath);
            return;
        }

        // Ask to save any unsaved changes in the currently open scene first.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        // 1. New scene with Unity's default objects (Main Camera + Directional Light).
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // 2. Empty parent object used as a "folder" in the Hierarchy.
        var environment = new GameObject("Environment");

        // 3. The water plane.
        var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name = "Water";
        water.transform.SetParent(environment.transform);
        water.transform.position   = new Vector3(0f, SeaLevel, 0f);
        water.transform.localScale = new Vector3(WaterScale, 1f, WaterScale);

        // Water should not be solid, so remove the collider.
        Object.DestroyImmediate(water.GetComponent<MeshCollider>());

        // 4. Blue water material (URP Lit shader).
        water.GetComponent<MeshRenderer>().sharedMaterial = GetOrCreateWaterMaterial();

        // 5. Save the scene.
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("TestScene created at " + ScenePath);
    }

    static Material GetOrCreateWaterMaterial()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (existing != null)
            return existing;

        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/_Project/Art", "Materials");

        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", WaterColor);
        material.SetFloat("_Smoothness", WaterSmoothness);

        AssetDatabase.CreateAsset(material, MaterialPath);
        AssetDatabase.SaveAssets();
        return material;
    }
}
