// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// The zombie layer's surfaces, applied to the finished material map after <see cref = "SurfacePass"/> (after
    /// shading, before colour). Androids and droids are skipped.
    ///   Skin  - rot in blotches (the worst of it opens into raw spots), dark veins, bloody hands.
    ///   Cloth - the clothes rot with the body: grime, blood stains, frayed hems, torn edges and holes from Risen on.
    ///           Thin limbs never lose pixels, so arms and legs stay connected.
    /// Every decision is a pure function of the variation seed, the part and the pixel's texture coordinates
    /// (<see cref = "PartCanvas.UAt"/>/<see cref = "PartCanvas.VAt"/>), so every mark stays on its part in every frame
    /// and in both facings.
    /// </summary>
    public static class UndeadSurfacePass
    {
        public static void Apply(PartCanvas c, CharacterDefinition d)
        {
            var z = d.zombie;
            if (z == null || !z.Any) return;
            int seed = d.variationSeed * 31 + (d.quality != null ? d.quality.wearSeed : 0);
            int decay = Infection.ClothDecay(d);
            var source = Snapshot(c);
            for (int y = 1; y < c.Height - 1; y++)
                for (int x = 1; x < c.Width - 1; x++)
                {
                    var part = source.PartAt(x, y);
                    if (part == PartId.None || part == PartId.Detail) continue;
                    var material = source.MaterialAt(x, y);
                    if (material == MaterialSlot.Skin)
                        InfectedSkin(c, source, x, y, part, z, seed);
                    else if (IsCloth(material))
                        RottingCloth(c, source, x, y, part, material, z, decay, seed);
                }
        }

        private static bool IsCloth(MaterialSlot m) =>
            m == MaterialSlot.ClothPrimary || m == MaterialSlot.ClothSecondary || m == MaterialSlot.Leather ||
            m == MaterialSlot.ArmorLeather || m == MaterialSlot.HelmetLeather || m == MaterialSlot.AccessoryLeather || m == MaterialSlot.EquipmentLeather;

        // ---- Skin ---------------------------------------------------------------------------------------------

        private static void InfectedSkin(PartCanvas c, PartCanvas s, int x, int y, PartId part, ZombieParameters z, int seed)
        {
            int u = s.UAt(x, y), v = s.VAt(x, y);
            uint key = Hash((uint)seed ^ 0x2B1Eu, (uint)part * 131u);
            bool hand = part == PartId.NearArm || part == PartId.FarArm;
            if (z.rot > 0 && Cell(key ^ 0x11u, u, v, 2) < z.rot / 100.0 * 0.55)
            {
                bool raw = z.rot >= 50 && Roll(key ^ 0x12u, u, v) < (z.rot - 40) / 2;
                c.SetMaterial(x, y, raw ? MaterialSlot.Wound : MaterialSlot.Rot);
                if (raw) c.SetShade(x, y, -1);
                return;
            }
            if (z.veins && Mod(u + 2 * v, 5) == 0 && Cell(key ^ 0x13u, u, v, 3) < 0.45)
            {
                c.SetMaterial(x, y, MaterialSlot.Vein);
                return;
            }
            if (hand && z.blood >= 40 && Roll(key ^ 0x14u, u, v) < z.blood / 2)
                c.SetMaterial(x, y, Roll(key ^ 0x15u, u, v) < 50 ? MaterialSlot.Blood : MaterialSlot.DriedBlood);
        }

        // ---- Cloth --------------------------------------------------------------------------------------------

        private static void RottingCloth(PartCanvas c, PartCanvas s, int x, int y, PartId part, MaterialSlot material, ZombieParameters z, int decay, int seed)
        {
            int u = s.UAt(x, y), v = s.VAt(x, y);
            uint key = Hash((uint)seed ^ 0x5C17u, (uint)part * 131u + (uint)material * 7u);
            bool limb = part == PartId.NearArm || part == PartId.FarArm || part == PartId.NearLeg || part == PartId.FarLeg;
            bool sheet = part == PartId.Torso || part == PartId.Skirt || part == PartId.Pelvis;
            bool edge = IsEdge(s, x, y);
            bool hem = s.IsEmpty(x, y + 1) && part == PartId.Skirt;
            double dmg = decay / 100.0;
            if (decay >= 20 && sheet && !limb)
            {
                // Frayed hems first, then torn edges, then holes.
                double tear = (dmg - 0.12) * 1.1;
                if (hem && Hash(key ^ 0x3Cu, (uint)(u * 13 + 7)) % 100 < (int)(tear * 120))
                {
                    c.Erase(x, y);
                    return;
                }
                if (edge && SameNeighbours(s, x, y) >= 2 && Roll(key ^ 0x3Au, u, v) < (int)(tear * 22))
                {
                    c.Erase(x, y);
                    return;
                }
                if (!edge && SameNeighbours(s, x, y) == 4 && Roll(key ^ 0x3Bu, u, v) > 99 - (int)(tear * 10))
                {
                    c.Plot(x, y, new Brush(part, MaterialSlot.Void, 0, true));
                    return;
                }
            }
            // Blood soaks into the clothes (more on the chest and the hands' reach), grime gathers at the hem.
            double blood = z.blood / 100.0 * (part == PartId.Torso || part == PartId.Armor ? 0.18 : 0.10);
            if (blood > 0 && Cell(key ^ 0xB1u, u, v, 2) < blood && Roll(key ^ 0xB2u, u, v) < 60)
            {
                c.SetMaterial(x, y, Roll(key ^ 0xB3u, u, v) < 45 ? MaterialSlot.Blood : MaterialSlot.DriedBlood);
                return;
            }
            double grime = dmg * (hem || s.IsEmpty(x, y + 1) ? 0.8 : 0.32);
            if (grime > 0 && Cell(key ^ 0x5Eu, u, v, 2) < grime && Roll(key ^ 0x5Fu, u, v) < 50)
                c.SetMaterial(x, y, MaterialSlot.Grime);
        }

        // ---- Helpers ------------------------------------------------------------------------------------------

        private static PartCanvas Snapshot(PartCanvas c)
        {
            var copy = new PartCanvas(c.Width, c.Height);
            for (int y = 0; y < c.Height; y++)
                for (int x = 0; x < c.Width; x++)
                    copy.CopyPixel(c, x, y, x, y);
            return copy;
        }

        private static bool IsEdge(PartCanvas s, int x, int y)
        {
            var p = s.PartAt(x, y);
            return s.PartAt(x - 1, y) != p || s.PartAt(x + 1, y) != p || s.PartAt(x, y - 1) != p || s.PartAt(x, y + 1) != p;
        }

        private static int SameNeighbours(PartCanvas s, int x, int y)
        {
            var p = s.PartAt(x, y);
            int n = 0;
            if (s.PartAt(x - 1, y) == p) n++;
            if (s.PartAt(x + 1, y) == p) n++;
            if (s.PartAt(x, y - 1) == p) n++;
            if (s.PartAt(x, y + 1) == p) n++;
            return n;
        }

        private static int Floor(int a, int size) => a >= 0 ? a / size : (a - size + 1) / size;
        private static int Mod(int a, int m) => ((a % m) + m) % m;

        /// <summary>0..99 per pixel.</summary>
        private static int Roll(uint key, int u, int v) => (int)(Hash(key, unchecked((uint)(u * 73856093) ^ (uint)(v * 19349663))) % 100);

        /// <summary>0..1 per cell of <paramref name = "size"/> pixels: clustered (blocky) noise.</summary>
        private static double Cell(uint key, int u, int v, int size) => (Hash(key, unchecked((uint)(Floor(u, size) * 83492791) ^ (uint)Floor(v, size) * 2654435761u)) % 1000) / 1000.0;

        /// <summary>Integer avalanche hash: stable on every platform.</summary>
        public static uint Hash(uint a, uint b) => SurfacePass.Hash(a, b);
    }
}
