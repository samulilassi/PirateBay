// PrototypeSceneBuilder.Boat.cs
// JOB: build the Sloop: a low-poly boat made of planks, with deck, rails, mast, sail, flag,
// cannons and a steering wheel, plus the scripts that make it sail.
//
// Important idea: what you SEE and what you COLLIDE with are separate.
//  - The planks are only visuals (no colliders), so they can be as detailed as we like.
//  - Simple invisible boxes do the colliding: the deck you walk on, the rails, and the
//    "Hull" box that BoatHull uses to bump into islands.

using UnityEngine;

public static partial class PrototypeSceneBuilder
{
    // ---------- Boat layout (metres, relative to the boat's centre) ----------
    static readonly Vector3 HullSize = new Vector3(4f, 1.6f, 10f); // the collision box for hitting islands
    const float BowStartZ = 2f;        // where the sides start curving in towards the bow
    const float BowCurve  = 0.75f;     // how full the bow is (1 = boxy, 0 = sharp wedge)
    const float BowCurveAt = 0.55f;    // how far along the bow the curve point sits (0..1)
    const float BottomNarrowing = 0.8f; // the hull is this much narrower at the bottom than at the deck

    const int   PlankRows = 5;
    const float PlankThickness = 0.08f;
    const float PlankGap = 0.03f;      // small gaps between planks show the plank lines
    const float DeckPlankWidth = 0.5f;
    const float DeckPlankThickness = 0.06f;
    const int   BowColliderSteps = 3;  // the walkable deck at the bow is approximated by narrowing boxes

    const float RailHeight    = 0.5f;
    const float RailThickness = 0.15f;
    const float RailPostSpacing = 1.25f;
    const float BoardingGap   = 3f;    // opening in the left rail where you step on from the dock

    const float MastHeight    = 8f;
    const float MastThickness = 0.3f;
    const float MastZ         = 1f;
    const float YardHeight    = 6.8f;  // the top spar the sail hangs from
    const float BoomHeight    = 2.2f;  // the bottom spar
    const float SparLength    = 3.2f;
    const float SparThickness = 0.14f;
    const float SailBillow    = 6f;    // degrees the sail bulges forward
    static readonly Vector3 FlagSize = new Vector3(0.02f, 0.55f, 0.9f);
    const float BowspritLength = 2.5f;
    const float BowspritAngle  = 20f;

    static readonly float[] CannonZ = { -2.6f, 1.8f }; // kept clear of the boarding gap in the middle
    const float CannonLength = 1f;
    const float CannonWidth  = 0.28f;
    const float CannonHeight = 0.32f;  // barrel height above the deck (passes between the rail posts)
    const float CannonPokeOut = 0.2f;  // how far the barrel sticks out past the side of the hull

    const float WheelZ        = -3.5f;
    const float WheelHeight   = 1f;    // centre of the wheel above the deck
    const float WheelRadius   = 0.45f;
    const int   WheelRimSegments = 8;
    const int   WheelSpokes   = 4;
    const float HelmStandZ    = -4.4f; // where the steering player stands

    static readonly Vector3 DeckCrateSize = new Vector3(0.5f, 0.5f, 0.5f);
    static readonly Vector3 DeckCratePosition = new Vector3(0.9f, 0f, -1.2f); // y is filled in from the deck height

    static void BuildBoat(Palette colours, WaterSettings water, BoatStats stats, ConsumableData rum, Vector3 position)
    {
        var boat = new GameObject("Boat");
        boat.transform.position = position;

        // A kinematic Rigidbody = "I move by script, not by physics forces",
        // which lets the character controller collide with the moving deck properly.
        var body = boat.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        var motor = boat.AddComponent<BoatMotor>(); // also adds BoatHull (see [RequireComponent])
        SetField(motor, "stats", stats);
        SetField(boat.AddComponent<BoatHealth>(), "stats", stats);

        var floater = boat.AddComponent<BoatFloat>();
        SetField(floater, "water", water);
        SetField(floater, "stats", stats);

        boat.AddComponent<MovingPlatform>();

        Transform t = boat.transform;
        float deck = HullSize.y / 2f; // deck surface, relative to the boat centre

        // ---- Collision ----
        // "Hull": the box BoatHull uses for hitting islands. It's a TRIGGER, so players don't stand on
        // its (square) corners; they stand on the deck boxes below, which follow the pointed bow.
        GameObject hullBox = MakeInvisibleCollider("Hull", t, Vector3.zero, HullSize);
        hullBox.GetComponent<BoxCollider>().isTrigger = true;
        SetField(boat.GetComponent<BoatHull>(), "hullCollider", hullBox.GetComponent<BoxCollider>());
        BuildDeckColliders(t, deck);

        // ---- Visuals ----
        Transform visuals = MakePivot("Visuals", t, Vector3.zero);
        BuildHullPlanks(visuals, deck, colours);
        BuildDeckPlanks(visuals, deck, colours);
        BuildRails(t, visuals, deck, colours);
        BuildMastAndSail(visuals, deck, colours);
        BuildCannons(visuals, deck, colours);

        // ---- Steering wheel ----
        Transform wheel = BuildWheel(t, deck, colours);
        Transform helmPoint = MakePivot("HelmPoint", t, new Vector3(0f, deck, HelmStandZ));
        var steering = wheel.gameObject.AddComponent<SteeringWheel>();
        SetField(steering, "boat", motor);
        SetField(steering, "helmPoint", helmPoint);

        // ---- A crate with a bottle of rum on deck ----
        Vector3 cratePos = new Vector3(DeckCratePosition.x, deck + DeckCrateSize.y / 2f, DeckCratePosition.z);
        MakeCube("DeckCrate", t, cratePos, DeckCrateSize, colours.WoodLight);
        MakeRumBottle(t, t.TransformPoint(cratePos + Vector3.up * DeckCrateSize.y / 2f), rum, colours);

        SaveAsPrefab(boat, "Boat_Sloop");
    }

    // ================= Hull shape =================

    // Half the boat's width at a point along its length (z), at full deck width.
    // Straight sides from the stern to BowStartZ, then a curve in to a point at the bow.
    static float HalfWidthAt(float z)
    {
        float halfWidth = HullSize.x / 2f;
        float bowTip = HullSize.z / 2f;
        if (z <= BowStartZ)
            return halfWidth;
        if (z >= bowTip)
            return 0f;

        float along = (z - BowStartZ) / (bowTip - BowStartZ); // 0 at bow start, 1 at the tip
        if (along < BowCurveAt)
            return Mathf.Lerp(halfWidth, halfWidth * BowCurve, along / BowCurveAt);
        return Mathf.Lerp(halfWidth * BowCurve, 0f, (along - BowCurveAt) / (1f - BowCurveAt));
    }

    // The outline of one side of the hull (x >= 0), from stern to bow tip.
    static Vector2[] HullOutline(float widthScale)
    {
        float bowTip = HullSize.z / 2f;
        float curveZ = Mathf.Lerp(BowStartZ, bowTip, BowCurveAt);
        return new[]
        {
            new Vector2(HalfWidthAt(-bowTip) * widthScale, -bowTip),
            new Vector2(HalfWidthAt(BowStartZ) * widthScale, BowStartZ),
            new Vector2(HalfWidthAt(curveZ) * widthScale, curveZ),
            new Vector2(0f, bowTip),
        };
    }

    static void BuildHullPlanks(Transform visuals, float deck, Palette colours)
    {
        float bottom = -HullSize.y / 2f;
        float rowHeight = (deck - bottom) / PlankRows;
        float stern = -HullSize.z / 2f;

        for (int row = 0; row < PlankRows; row++)
        {
            float y = bottom + rowHeight * (row + 0.5f);
            float rowUp = (row + 0.5f) / PlankRows; // 0 at the keel, 1 at the deck
            float widthScale = Mathf.Lerp(BottomNarrowing, 1f, rowUp);
            Material wood = row == PlankRows - 1 ? colours.WoodDark      // dark top plank, like a trim
                          : row % 2 == 0 ? colours.WoodLight : colours.WoodDark;
            float plankHeight = rowHeight - PlankGap;

            Vector2[] outline = HullOutline(widthScale);
            for (int side = -1; side <= 1; side += 2) // -1 = left, +1 = right
            {
                for (int i = 0; i < outline.Length - 1; i++)
                {
                    // The long straight part is split into several boards, staggered per row like real planking.
                    int boards = i == 0 ? (row % 2 == 0 ? 3 : 4) : 1;
                    for (int b = 0; b < boards; b++)
                    {
                        Vector2 from = Vector2.Lerp(outline[i], outline[i + 1], (float)b / boards);
                        Vector2 to = Vector2.Lerp(outline[i], outline[i + 1], (float)(b + 1) / boards);
                        MakePlank(visuals, new Vector3(from.x * side, y, from.y), new Vector3(to.x * side, y, to.y),
                                  plankHeight, wood);
                    }
                }
            }

            // Flat back of the boat (the transom).
            float sternHalf = outline[0].x;
            MakeCube("Transom", visuals, new Vector3(0f, y, stern),
                     new Vector3(sternHalf * 2f + PlankThickness, plankHeight, PlankThickness), wood, keepCollider: false);
        }

        // A dark inside, so you can't see through the gaps between planks.
        float innerHeight = deck - bottom - DeckPlankThickness;
        float straightLength = BowStartZ - stern;
        MakeCube("HullInside", visuals, new Vector3(0f, bottom + innerHeight / 2f, stern + straightLength / 2f),
                 new Vector3(HullSize.x * BottomNarrowing, innerHeight, straightLength), colours.HullInside, keepCollider: false);
    }

    // One plank: a thin box stretched between two points.
    static void MakePlank(Transform parent, Vector3 from, Vector3 to, float height, Material material)
    {
        Vector3 along = to - from;
        GameObject plank = MakeCube("Plank", parent, (from + to) / 2f,
                                    new Vector3(PlankThickness, height, along.magnitude + PlankThickness), material,
                                    keepCollider: false);
        plank.transform.localRotation = Quaternion.LookRotation(along.normalized, Vector3.up);
    }

    static void BuildDeckPlanks(Transform visuals, float deck, Palette colours)
    {
        float stern = -HullSize.z / 2f;
        int count = Mathf.RoundToInt(HullSize.x / DeckPlankWidth);

        for (int i = 0; i < count; i++)
        {
            float x = -HullSize.x / 2f + DeckPlankWidth * (i + 0.5f);
            float outerEdge = Mathf.Abs(x) + DeckPlankWidth / 2f;

            // Each plank runs forward until the curving bow is too narrow for it.
            float end = BowStartZ;
            while (end < HullSize.z / 2f && HalfWidthAt(end) >= outerEdge)
                end += 0.05f;

            float length = end - stern;
            MakeCube("DeckPlank", visuals, new Vector3(x, deck - DeckPlankThickness / 2f, stern + length / 2f),
                     new Vector3(DeckPlankWidth - PlankGap, DeckPlankThickness, length),
                     i % 2 == 0 ? colours.WoodDeck : colours.WoodLight, keepCollider: false);
        }
    }

    // Invisible boxes you walk on: one big one for the straight part, then narrowing steps at the bow.
    static void BuildDeckColliders(Transform boat, float deck)
    {
        float bottom = -HullSize.y / 2f;
        float height = deck - bottom;
        float stern = -HullSize.z / 2f;
        float bowTip = HullSize.z / 2f;

        float straightLength = BowStartZ - stern;
        MakeInvisibleCollider("Deck", boat, new Vector3(0f, bottom + height / 2f, stern + straightLength / 2f),
                              new Vector3(HullSize.x, height, straightLength));

        float stepLength = (bowTip - BowStartZ) / BowColliderSteps;
        for (int i = 0; i < BowColliderSteps; i++)
        {
            float z0 = BowStartZ + stepLength * i;
            float z1 = z0 + stepLength;
            float width = HalfWidthAt((z0 + z1) / 2f) * 2f;
            MakeInvisibleCollider("Deck_Bow", boat, new Vector3(0f, bottom + height / 2f, (z0 + z1) / 2f),
                                  new Vector3(width, height, stepLength));
        }
    }

    // ================= Rails =================

    static void BuildRails(Transform boat, Transform visuals, float deck, Palette colours)
    {
        float halfWidth = HullSize.x / 2f;
        float stern = -HullSize.z / 2f;
        float x = halfWidth - RailThickness / 2f;
        float railY = deck + RailHeight / 2f;

        // Straight sides. Right: full length. Left: two pieces with a boarding gap in the middle.
        MakeRail(boat, visuals, new Vector3(x, deck, stern), new Vector3(x, deck, BowStartZ), colours);
        MakeRail(boat, visuals, new Vector3(-x, deck, stern), new Vector3(-x, deck, -BoardingGap / 2f), colours);
        MakeRail(boat, visuals, new Vector3(-x, deck, BoardingGap / 2f), new Vector3(-x, deck, BowStartZ), colours);

        // Across the stern.
        MakeRail(boat, visuals, new Vector3(-x, deck, stern + RailThickness / 2f), new Vector3(x, deck, stern + RailThickness / 2f), colours);

        // Along the curved bow, following the hull outline.
        Vector2[] outline = HullOutline(1f);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 1; i < outline.Length - 1; i++)
            {
                Vector3 from = new Vector3((outline[i].x - RailThickness / 2f) * side, deck, outline[i].y);
                Vector3 to = new Vector3(Mathf.Max(0f, outline[i + 1].x - RailThickness / 2f) * side, deck, outline[i + 1].y);
                MakeRail(boat, visuals, from, to, colours);
            }
        }
    }

    // A rail between two points on the deck: an invisible solid wall + a visible top bar and posts.
    static void MakeRail(Transform boat, Transform visuals, Vector3 from, Vector3 to, Palette colours)
    {
        Vector3 along = to - from;
        float length = along.magnitude;
        Quaternion rotation = Quaternion.LookRotation(along.normalized, Vector3.up);
        Vector3 middle = (from + to) / 2f;

        GameObject wall = MakeInvisibleCollider("Rail", boat, middle + Vector3.up * RailHeight / 2f,
                                                new Vector3(RailThickness, RailHeight, length));
        wall.transform.localRotation = rotation;

        GameObject bar = MakeCube("RailBar", visuals, middle + Vector3.up * (RailHeight - RailThickness / 2f),
                                  new Vector3(RailThickness, RailThickness, length), colours.WoodDark, keepCollider: false);
        bar.transform.localRotation = rotation;

        int posts = Mathf.Max(2, Mathf.RoundToInt(length / RailPostSpacing) + 1);
        for (int i = 0; i < posts; i++)
        {
            Vector3 p = Vector3.Lerp(from, to, (float)i / (posts - 1));
            MakeCube("RailPost", visuals, p + Vector3.up * RailHeight / 2f,
                     new Vector3(RailThickness * 0.7f, RailHeight, RailThickness * 0.7f), colours.WoodDark, keepCollider: false);
        }
    }

    // ================= Mast, sail, flag =================

    static void BuildMastAndSail(Transform visuals, float deck, Palette colours)
    {
        // A Unity cylinder is 2 units tall at scale 1, so scale.y = length / 2.
        MakeShape(PrimitiveType.Cylinder, "Mast", visuals, new Vector3(0f, deck + MastHeight / 2f, MastZ),
                  new Vector3(MastThickness, MastHeight / 2f, MastThickness), colours.WoodDark);

        // Two horizontal spars (yard at the top, boom at the bottom), lying sideways (rotated 90° on Z).
        foreach (float height in new[] { YardHeight, BoomHeight })
        {
            GameObject spar = MakeShape(PrimitiveType.Cylinder, "Spar", visuals, new Vector3(0f, deck + height, MastZ + MastThickness),
                                        new Vector3(SparThickness, SparLength / 2f, SparThickness), colours.WoodDark, keepCollider: false);
            spar.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        // The sail hangs between them, bulging a little forward.
        float sailHeight = YardHeight - BoomHeight;
        GameObject sail = MakeCube("Sail", visuals, new Vector3(0f, deck + BoomHeight + sailHeight / 2f, MastZ + MastThickness * 1.5f),
                                   new Vector3(SparLength * 0.95f, sailHeight, 0.05f), colours.Sail, keepCollider: false);
        sail.transform.localRotation = Quaternion.Euler(-SailBillow, 0f, 0f);

        // Black flag at the top of the mast, flying backwards. (Later: the crew's custom pennant.)
        MakeCube("Flag", visuals, new Vector3(0f, deck + MastHeight - FlagSize.y / 2f, MastZ - FlagSize.z / 2f - MastThickness / 2f),
                 FlagSize, colours.Flag, keepCollider: false);

        // Bowsprit: the spar sticking forward out of the bow, angled up.
        float bowTip = HullSize.z / 2f;
        GameObject bowsprit = MakeShape(PrimitiveType.Cylinder, "Bowsprit", visuals,
                                        new Vector3(0f, deck + 0.3f, bowTip),
                                        new Vector3(SparThickness * 1.3f, BowspritLength / 2f, SparThickness * 1.3f), colours.WoodDark, keepCollider: false);
        bowsprit.transform.localRotation = Quaternion.Euler(90f - BowspritAngle, 0f, 0f);
    }

    // ================= Cannons =================

    static void BuildCannons(Transform visuals, float deck, Palette colours)
    {
        float x = HullSize.x / 2f - CannonLength / 2f + CannonPokeOut;
        foreach (float z in CannonZ)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                // Wooden carriage
                MakeCube("CannonCarriage", visuals, new Vector3((x - 0.15f) * side, deck + CannonHeight / 2f - 0.05f, z),
                         new Vector3(0.6f, CannonHeight - 0.1f, 0.5f), colours.WoodDark, keepCollider: false);
                // Iron barrel pointing out over the side (cylinder turned to lie along X)
                GameObject barrel = MakeShape(PrimitiveType.Cylinder, "CannonBarrel", visuals, new Vector3(x * side, deck + CannonHeight, z),
                                              new Vector3(CannonWidth, CannonLength / 2f, CannonWidth), colours.Iron, keepCollider: false);
                barrel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }
    }

    // ================= Steering wheel =================

    static Transform BuildWheel(Transform boat, float deck, Palette colours)
    {
        // The wheel object holds the collider you aim at, plus the model as children.
        Transform wheel = MakePivot("SteeringWheel", boat, new Vector3(0f, deck + WheelHeight, WheelZ));
        wheel.gameObject.AddComponent<BoxCollider>().size = new Vector3(WheelRadius * 2.4f, WheelRadius * 2.4f, 0.2f);

        // Post holding the wheel up.
        MakeCube("WheelPost", boat, new Vector3(0f, deck + WheelHeight / 2f, WheelZ + 0.15f),
                 new Vector3(0.15f, WheelHeight, 0.15f), colours.WoodDark);

        // Rim: short straight pieces around a circle (low-poly!).
        float segmentLength = 2f * WheelRadius * Mathf.Sin(Mathf.PI / WheelRimSegments) + 0.02f;
        for (int i = 0; i < WheelRimSegments; i++)
        {
            float angle = 360f / WheelRimSegments * (i + 0.5f);
            Transform piece = MakePivot("RimPivot", wheel, Vector3.zero);
            piece.localRotation = Quaternion.Euler(0f, 0f, angle);
            MakeCube("Rim", piece, new Vector3(0f, WheelRadius * Mathf.Cos(Mathf.PI / WheelRimSegments), 0f),
                     new Vector3(segmentLength, 0.07f, 0.07f), colours.WoodDark, keepCollider: false);
        }

        // Spokes with handles sticking out past the rim.
        for (int i = 0; i < WheelSpokes; i++)
        {
            Transform spoke = MakePivot("SpokePivot", wheel, Vector3.zero);
            spoke.localRotation = Quaternion.Euler(0f, 0f, 180f / WheelSpokes * i);
            MakeCube("Spoke", spoke, Vector3.zero, new Vector3(0.05f, WheelRadius * 2.6f, 0.05f), colours.WoodLight, keepCollider: false);
        }

        // Hub in the middle.
        GameObject hub = MakeShape(PrimitiveType.Cylinder, "Hub", wheel, Vector3.zero,
                                   new Vector3(0.14f, 0.06f, 0.14f), colours.Gold, keepCollider: false);
        hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        return wheel;
    }
}
