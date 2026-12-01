// PrototypeSceneBuilder.Palette.cs
// JOB: every colour (material) the prototype uses, in one place.
// Low-poly style = flat colours, no textures. Change a colour here and rebuild to update it everywhere.

using UnityEngine;

public static partial class PrototypeSceneBuilder
{
    // A "struct" here is just a bundle of materials we pass around together.
    struct Palette
    {
        // World
        public Material Water, Sand, Grass, Rock, PalmTrunk, PalmLeaf;
        // Wood (boat, dock, crates)
        public Material WoodLight, WoodDark, WoodDeck, HullInside;
        // Boat fittings
        public Material Sail, Flag, Iron;
        // Pirate
        public Material Coat, Shirt, Sash, Pants, Boots, Skin, Hat, Feather, Beard, Gold;
        // Rum bottle
        public Material Glass, Cork;
    }

    static Palette CreatePalette()
    {
        return new Palette
        {
            Water      = GetOrCreateMaterial("M_Water",      new Color(0.10f, 0.55f, 0.62f), 0.9f),
            Sand       = GetOrCreateMaterial("M_Sand",       new Color(0.93f, 0.84f, 0.62f)),
            Grass      = GetOrCreateMaterial("M_Grass",      new Color(0.42f, 0.66f, 0.30f)),
            Rock       = GetOrCreateMaterial("M_Rock",       new Color(0.52f, 0.50f, 0.47f)),
            PalmTrunk  = GetOrCreateMaterial("M_PalmTrunk",  new Color(0.55f, 0.41f, 0.26f)),
            PalmLeaf   = GetOrCreateMaterial("M_PalmLeaf",   new Color(0.25f, 0.55f, 0.22f)),

            WoodLight  = GetOrCreateMaterial("M_WoodLight",  new Color(0.62f, 0.42f, 0.24f)),
            WoodDark   = GetOrCreateMaterial("M_WoodDark",   new Color(0.40f, 0.25f, 0.14f)),
            WoodDeck   = GetOrCreateMaterial("M_WoodDeck",   new Color(0.70f, 0.52f, 0.32f)),
            HullInside = GetOrCreateMaterial("M_HullInside", new Color(0.20f, 0.12f, 0.07f)),

            Sail       = GetOrCreateMaterial("M_Sail",       new Color(0.95f, 0.91f, 0.80f)),
            Flag       = GetOrCreateMaterial("M_Flag",       new Color(0.08f, 0.08f, 0.08f)),
            Iron       = GetOrCreateMaterial("M_Iron",       new Color(0.18f, 0.18f, 0.20f), 0.5f),

            Coat       = GetOrCreateMaterial("M_Coat",       new Color(0.12f, 0.17f, 0.32f)),
            Shirt      = GetOrCreateMaterial("M_Shirt",      new Color(0.90f, 0.86f, 0.74f)),
            Sash       = GetOrCreateMaterial("M_Sash",       new Color(0.65f, 0.12f, 0.10f)),
            Pants      = GetOrCreateMaterial("M_Pants",      new Color(0.66f, 0.57f, 0.42f)),
            Boots      = GetOrCreateMaterial("M_Boots",      new Color(0.13f, 0.10f, 0.08f)),
            Skin       = GetOrCreateMaterial("M_Skin",       new Color(0.86f, 0.66f, 0.52f)),
            Hat        = GetOrCreateMaterial("M_Hat",        new Color(0.10f, 0.09f, 0.09f)),
            Feather    = GetOrCreateMaterial("M_Feather",    new Color(0.95f, 0.95f, 0.92f)),
            Beard      = GetOrCreateMaterial("M_Beard",      new Color(0.45f, 0.42f, 0.40f)),
            Gold       = GetOrCreateMaterial("M_Gold",       new Color(0.85f, 0.68f, 0.25f), 0.6f),

            Glass      = GetOrCreateMaterial("M_BottleGlass", new Color(0.28f, 0.18f, 0.08f), 0.85f),
            Cork       = GetOrCreateMaterial("M_Cork",       new Color(0.72f, 0.58f, 0.40f)),
        };
    }
}
