// PrototypeSceneBuilder.Island.cs
// JOB: build the island: sandy ground, a grassy hill, jump crates, the dock, palm trees and rocks.
// Solid ground is made with ProBuilder; palm trees are simple stacked shapes.

using UnityEngine;
using UnityEngine.ProBuilder;

public static partial class PrototypeSceneBuilder
{
    // ---------- Island layout (metres) ----------
    const int   IslandSides     = 24;    // how round the cylinders are (low = more low-poly)
    const float IslandRadius    = 30f;
    const float IslandThickness = 4f;
    const float GrassRadius     = 22f;   // grass in the middle, a sand beach around it
    const float GrassThickness  = 0.1f;

    const float HillRadius = 10f;
    const float HillHeight = 3f;
    static readonly Vector2 HillCentreXZ = new Vector2(-8f, -5f);

    static readonly Vector3 SmallCrateSize = new Vector3(1.5f, 1f, 1.5f);
    static readonly Vector3 TallCrateSize  = new Vector3(1.5f, 2f, 1.5f);
    const float SmallCrateX = 4.2f;
    const float TallCrateX  = 2.5f;

    const float DockStartX    = 26f;  // starts a few metres inside the island's edge...
    const float DockPastShore = 12f;  // ...and reaches this far out over the water
    const float DockWidth     = 3f;
    const float DockDepth     = 1.5f; // the pier goes this far below sea level, deeper than the hull,
                                      // so the boat bumps into its side instead of sliding under it
    const float DockBottleInset = 1.5f; // rum bottle stands this far from the dock's end

    // ---------- Palms and rocks ----------
    static readonly Vector2[] PalmSpots = { new Vector2(-15f, 12f), new Vector2(10f, -15f), new Vector2(-20f, -18f) };
    const float PalmHeight = 5.5f;
    const int   PalmTrunkSegments = 4;
    const float PalmTrunkWidth = 0.35f;
    const float PalmLean = 0.25f;      // metres each trunk segment shifts sideways
    const int   PalmLeafCount = 6;
    static readonly Vector3 PalmLeafSize = new Vector3(0.7f, 0.05f, 2.4f);
    const float PalmLeafDroop = 25f;   // degrees the leaves hang down

    static readonly Vector3[] RockSpots = { new Vector3(22f, 0f, 14f), new Vector3(-26f, 0f, 6f), new Vector3(-4f, 0f, 24f) };
    static readonly float[] RockSizes = { 1.5f, 2.2f, 1.2f };
    const float RockFlatten = 0.6f;    // rocks are wider than they are tall

    // Returns the X position where the dock ends (the boat moors there).
    static float BuildIsland(Palette colours, ConsumableData rum, float seaLevel, float deckTop)
    {
        var island = new GameObject("Island").transform;
        float ground = seaLevel + IslandTopHeight;

        // Main island: a wide, flat sandy cylinder whose top is the walkable ground...
        MakeCylinder("Ground", island, IslandRadius, IslandThickness,
                     new Vector3(0f, ground - IslandThickness / 2f, 0f), colours.Sand);

        // ...with a thin grassy disk on top, leaving a sand beach around the edge.
        MakeCylinder("Grass", island, GrassRadius, GrassThickness, new Vector3(0f, ground, 0f), colours.Grass);
        float grassTop = ground + GrassThickness / 2f;

        // A hill to climb.
        MakeCylinder("Hill", island, HillRadius, HillHeight,
                     new Vector3(HillCentreXZ.x, grassTop + HillHeight / 2f, HillCentreXZ.y), colours.Grass);

        // Two crates as jump steps up the hill: small (1 m) then tall (2 m), then the hill (3 m).
        GameObject smallCrate = MakeBlock("Crate_Small", island, SmallCrateSize,
                  new Vector3(SmallCrateX, grassTop + SmallCrateSize.y / 2f, HillCentreXZ.y), colours.WoodLight);
        MakeBlock("Crate_Tall", island, TallCrateSize,
                  new Vector3(TallCrateX, grassTop + TallCrateSize.y / 2f, HillCentreXZ.y), colours.WoodLight);

        // A bottle of rum on the small crate.
        MakeRumBottle(island, smallCrate.transform.position + Vector3.up * SmallCrateSize.y / 2f, rum, colours);

        // Dock: a solid pier from the island out over the water, its top level with the boat's deck.
        float dockEndX = IslandRadius + DockPastShore;
        float dockLength = dockEndX - DockStartX;
        float dockBottom = seaLevel - DockDepth;
        float dockHeight = deckTop - dockBottom;
        MakeBlock("Dock", island, new Vector3(dockLength, dockHeight, DockWidth),
                  new Vector3(DockStartX + dockLength / 2f, dockBottom + dockHeight / 2f, 0f), colours.WoodDeck);

        // Another bottle near the end of the dock, for thirsty sailors.
        MakeRumBottle(island, new Vector3(dockEndX - DockBottleInset, deckTop, DockWidth / 3f), rum, colours);

        foreach (Vector2 spot in PalmSpots)
            MakePalm(island, new Vector3(spot.x, grassTop, spot.y), colours);

        for (int i = 0; i < RockSpots.Length; i++)
            MakeRock(island, RockSpots[i] + Vector3.up * ground, RockSizes[i], colours.Rock);

        return dockEndX;
    }

    // ----- ProBuilder shapes (solid ground) -----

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

    static void MakeRock(Transform parent, Vector3 centre, float size, Material material)
    {
        // An icosahedron with no subdivisions = a 20-sided "gem": the classic low-poly rock.
        ProBuilderMesh mesh = ShapeGenerator.GenerateIcosahedron(PivotLocation.Center, size, 0);
        GameObject rock = FinishProBuilderObject(mesh, "Rock", parent, centre, material);
        rock.transform.localScale = new Vector3(1f, RockFlatten, 1f);
        rock.transform.rotation = Quaternion.Euler(0f, size * 57f, 0f); // turn each rock a bit differently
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

    // ----- Palm tree: a leaning trunk of stacked segments, and drooping leaves -----

    static void MakePalm(Transform parent, Vector3 basePosition, Palette colours)
    {
        Transform palm = MakePivot("Palm", parent, basePosition);
        palm.rotation = Quaternion.Euler(0f, basePosition.x * 31f, 0f); // lean each palm a different way

        float segmentHeight = PalmHeight / PalmTrunkSegments;
        Vector3 top = Vector3.zero;
        for (int i = 0; i < PalmTrunkSegments; i++)
        {
            float width = PalmTrunkWidth * (1f - 0.12f * i); // thinner towards the top
            Vector3 centre = new Vector3(PalmLean * i, segmentHeight * (i + 0.5f), 0f);
            MakeShape(PrimitiveType.Cylinder, "Trunk", palm, centre,
                      new Vector3(width, segmentHeight / 2f, width), colours.PalmTrunk);
            top = new Vector3(PalmLean * i, segmentHeight * (i + 1), 0f);
        }

        Transform crown = MakePivot("Leaves", palm, top);
        for (int i = 0; i < PalmLeafCount; i++)
        {
            // Each leaf pivots at the crown, turned around the trunk and drooping down.
            Transform leafPivot = MakePivot("LeafPivot", crown, Vector3.zero);
            leafPivot.localRotation = Quaternion.Euler(PalmLeafDroop, 360f / PalmLeafCount * i, 0f);
            MakeCube("Leaf", leafPivot, new Vector3(0f, 0f, PalmLeafSize.z / 2f), PalmLeafSize, colours.PalmLeaf, keepCollider: false);
        }
    }
}
