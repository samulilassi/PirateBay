// PrototypeSceneBuilder.Items.cs
// JOB: build items that lie in the world. For now: a bottle of rum you can drink with E.

using UnityEngine;

public static partial class PrototypeSceneBuilder
{
    // ---------- Rum bottle (metres) ----------
    const float BottleBodyWidth  = 0.16f;
    const float BottleBodyHeight = 0.24f;
    const float BottleNeckWidth  = 0.06f;
    const float BottleNeckHeight = 0.12f;
    const float BottleCorkHeight = 0.04f;
    static readonly Vector3 BottleClickBox = new Vector3(0.3f, 0.45f, 0.3f); // easier to aim at than the thin bottle

    // basePosition = world point where the bottom of the bottle stands.
    static GameObject MakeRumBottle(Transform parent, Vector3 basePosition, ConsumableData rum, Palette colours)
    {
        var bottle = new GameObject("RumBottle");
        bottle.transform.SetParent(parent, true);
        bottle.transform.position = basePosition;

        // A TRIGGER collider: the look-ray can hit it, but you can walk through it and the boat ignores it.
        var clickBox = bottle.AddComponent<BoxCollider>();
        clickBox.isTrigger = true;
        clickBox.size = BottleClickBox;
        clickBox.center = new Vector3(0f, BottleClickBox.y / 2f, 0f);

        Transform visual = MakeBottleModel(bottle.transform, Vector3.zero, colours, castShadows: true);

        var consumable = bottle.AddComponent<WorldConsumable>();
        SetField(consumable, "data", rum);
        SetField(consumable, "visual", visual.gameObject);
        return bottle;
    }

    // Just the bottle's looks: body, neck and cork. bottomPosition = where its bottom sits (local).
    static Transform MakeBottleModel(Transform parent, Vector3 bottomPosition, Palette colours, bool castShadows)
    {
        // A Unity cylinder is 2 units tall at scale 1, so scale.y = height / 2.
        Transform visual = MakePivot("Visual", parent, bottomPosition);
        var parts = new[]
        {
            MakeShape(PrimitiveType.Cylinder, "Body", visual, new Vector3(0f, BottleBodyHeight / 2f, 0f),
                      new Vector3(BottleBodyWidth, BottleBodyHeight / 2f, BottleBodyWidth), colours.Glass, keepCollider: false),
            MakeShape(PrimitiveType.Cylinder, "Neck", visual, new Vector3(0f, BottleBodyHeight + BottleNeckHeight / 2f, 0f),
                      new Vector3(BottleNeckWidth, BottleNeckHeight / 2f, BottleNeckWidth), colours.Glass, keepCollider: false),
            MakeShape(PrimitiveType.Cylinder, "Cork", visual,
                      new Vector3(0f, BottleBodyHeight + BottleNeckHeight + BottleCorkHeight / 2f, 0f),
                      new Vector3(BottleNeckWidth * 1.1f, BottleCorkHeight / 2f, BottleNeckWidth * 1.1f), colours.Cork, keepCollider: false),
        };

        if (!castShadows)
            foreach (GameObject part in parts)
                part.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        return visual;
    }
}
