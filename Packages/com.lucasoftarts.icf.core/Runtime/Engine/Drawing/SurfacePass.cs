// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Material surface, wear and mutated skin, applied to the finished material map (after shading, before colour).
    /// Light sources (glow slots), visor glass and insignia are never worn.
    ///
    /// Every decision is a pure function of the wear seed, the gear slot, the part and the pixel's texture
    /// coordinates (<see cref = "PartCanvas.UAt"/>/<see cref = "PartCanvas.VAt"/>), which painters record relative to
    /// the part's own anchor. A scorch mark on a swinging arm or a falling rifle therefore stays on the same spot of that
    /// arm or rifle in every frame and in both facings.
    ///
    /// What appears, per component:
    ///   Plating - material texture (salvaged panels, weld marks), scorch marks (clustered, heavier on edges),
    ///             grime, dents, scratches and micrometeoroid pits, blaster holes and chipped plate edges.
    ///   Polymer - grain, grime and cracks on grips and stocks.
    ///   Soft    - grime (heavier at the hem), sealant patches, holes and torn edges on suits, robes, capes
    ///             and body cloth. Thin limbs never lose pixels, so arms and legs stay connected.
    ///   Skin   - the mutation skin (blotches, scales, peeling, lesions).
    /// </summary>
    public static class SurfacePass
    {
        private enum Component { None, Metal, Wood, Soft }

        public static void Apply(PartCanvas c, CharacterDefinition d)
        {
            var q = d.quality ?? new GearQualitySet();
            int seed = d.variationSeed * 31 + q.wearSeed;
            var m = d.mutations ?? new MutationParameters();
            // Decide on a snapshot so erased pixels never change the edge test of their neighbours.
            var source = Snapshot(c);
            for (int y = 1; y < c.Height - 1; y++)
                for (int x = 1; x < c.Width - 1; x++)
                {
                    var part = source.PartAt(x, y);
                    if (part == PartId.None || part == PartId.Detail) continue;
                    var material = source.MaterialAt(x, y);
                    if (material == MaterialSlot.Skin)
                    {
                        if (m.skin != MutantSkin.Normal) Skin(c, source, x, y, part, m.skin, seed);
                        continue;
                    }
                    if (!Classify(material, out GearSlot slot, out Component comp)) continue;
                    var quality = q[slot] ?? new GearQuality();
                    int u = source.UAt(x, y), v = source.VAt(x, y);
                    uint key = Hash((uint)seed, (uint)slot * 977u + (uint)part * 131u);
                    switch (comp)
                    {
                        case Component.Metal: Metal(c, source, x, y, u, v, key, part, material, quality); break;
                        case Component.Wood: Wood(c, x, y, u, v, key, quality); break;
                        default: Soft(c, source, x, y, u, v, key, part, slot, quality); break;
                    }
                }
        }

        // ---- Classification -------------------------------------------------------------------------------

        private static bool Classify(MaterialSlot material, out GearSlot slot, out Component comp)
        {
            slot = GearSlot.Outfit;
            comp = Component.None;
            switch (material)
            {
                case MaterialSlot.ClothPrimary:
                case MaterialSlot.ClothSecondary:
                case MaterialSlot.Leather:
                    slot = GearSlot.Outfit; comp = Component.Soft; return true;
                case MaterialSlot.ProstheticMetal:
                    slot = GearSlot.Prosthetics; comp = Component.Metal; return true;
                case MaterialSlot.ProstheticJoint:
                    slot = GearSlot.Prosthetics; comp = Component.Soft; return true;
                case MaterialSlot.Chassis:
                case MaterialSlot.ChassisJoint:
                    // Droid plating wears like prosthetic hardware (the prosthetics quality is the chassis quality).
                    slot = GearSlot.Prosthetics; comp = Component.Metal; return true;
            }
            int i = (int)material - (int)MaterialSlot.WeaponMetal;
            if (i < 0 || material > MaterialSlot.AccessoryTrim) return false;
            switch (i / 4)
            {
                case 0: slot = GearSlot.Weapon; break;
                case 1: slot = GearSlot.Shield; break;
                case 2: slot = GearSlot.Headwear; break;
                case 3: slot = GearSlot.Armor; break;
                default: slot = GearSlot.Accessories; break;
            }
            switch (i % 4)
            {
                case 0: comp = Component.Metal; break;
                case 1: comp = Component.Wood; break;
                case 2: comp = Component.Soft; break;
                default: comp = Component.Metal; break;
            }
            return true;
        }

        // ---- Metal ----------------------------------------------------------------------------------------

        private static void Metal(PartCanvas c, PartCanvas s, int x, int y, int u, int v, uint key, PartId part, MaterialSlot material, GearQuality q)
        {
            double dmg = q.Damage;
            bool trim = IsTrim(material);
            bool edge = IsEdge(s, x, y);
            bool thick = SameNeighbours(s, x, y) >= 3;
            // Material texture: junk is a patchwork of painted panels; scrap and forged steel show hammer marks.
            if (!trim)
            {
                uint panel = Hash(key ^ 0xA511u, (uint)(Floor(u, 4) * 7919 + Floor(v, 3) * 104729));
                if (q.material == GearMaterial.Salvage && panel % 100 < 20 && thick)
                {
                    c.SetMaterial(x, y, MaterialSlot.ScrapPaint);
                    if (panel % 7 == 0) c.SetShade(x, y, Math.Max(-2, s.ShadeAt(x, y) - 1));
                }
                else if (q.material == GearMaterial.Salvage && panel % 100 < 38)
                    c.SetShade(x, y, Clamp(s.ShadeAt(x, y) + (panel % 2 == 0 ? -1 : 1)));
                else if ((q.material == GearMaterial.Colony || q.material == GearMaterial.Military) && Roll(key ^ 0x51u, u, v) < 5)
                    c.SetShade(x, y, Clamp(s.ShadeAt(x, y) - 1));
            }
            if (q.Allows(WearKinds.Damage))
            {
                // Blaster holes and chipped plate edges on big pieces only (helmets, plates, shields, chassis).
                bool plate = part == PartId.Armor || part == PartId.Helmet || part == PartId.Shield || part == PartId.Torso;
                int roll = Roll(key ^ 0xD3u, u, v);
                if (plate && edge && thick && dmg > 0.62 && roll < (int)((dmg - 0.62) * 70))
                {
                    c.Erase(x, y);
                    return;
                }
                if (plate && !edge && thick && dmg > 0.55 && roll > 100 - (int)((dmg - 0.55) * 22))
                {
                    c.Plot(x, y, new Brush(part, MaterialSlot.Void, 0, true));
                    return;
                }
                // Dents darken a pixel; scratches catch the light. Alloy shows scratches most.
                int scratch = (int)(dmg * (q.material == GearMaterial.Xenotech ? 16 : 9));
                int dent = dmg > 0.3 ? (int)((dmg - 0.3) * 14) : 0;
                int r2 = Roll(key ^ 0x7Au, u, v);
                if (r2 < dent) { c.SetShade(x, y, -2); return; }
                if (r2 > 99 - scratch && !trim) { c.SetShade(x, y, 2); return; }
            }
            if (q.Allows(WearKinds.Scorch) && GearMaterials.Scorches(q.material))
            {
                // Coverage: about a third of the plating at condition 15, a fifth at 35, a few pixels at 70.
                double prone = q.material == GearMaterial.Salvage ? 1.2 : q.material == GearMaterial.Colony ? 1.05 : q.material == GearMaterial.Imperial ? 0.6 : 0.85;
                double coverage = Math.Max(0, dmg - 0.22) * 0.4 * prone * (edge ? 1.2 : 0.5);
                // Clustered: a 2x2 cell must be scorched and the pixel must pass its own roll.
                if (Cell(key ^ 0x2Bu, u, v, 2) < coverage * 1.8 && Roll(key ^ 0x2Cu, u, v) < 55)
                {
                    c.SetMaterial(x, y, MaterialSlot.Scorch);
                    c.SetShade(x, y, Clamp(s.ShadeAt(x, y) + (Roll(key ^ 0x2Du, u, v) < 30 ? -1 : 0)));
                    return;
                }
            }
            if (q.Allows(WearKinds.Grime) && Cell(key ^ 0x6Eu, u, v, 2) < dmg * 0.3 && Roll(key ^ 0x6Fu, u, v) < 40)
                c.SetMaterial(x, y, MaterialSlot.Grime);
        }

        // ---- Wood -----------------------------------------------------------------------------------------

        private static void Wood(PartCanvas c, int x, int y, int u, int v, uint key, GearQuality q)
        {
            double dmg = q.Damage;
            int shade = c.ShadeAt(x, y);
            if (q.material <= GearMaterial.Colony && Hash(key ^ 0x1Fu, (uint)(v * 7 + 3)) % 3 == 0)
                c.SetShade(x, y, Clamp(shade - 1));
            if (q.Allows(WearKinds.Damage) && dmg > 0.5 && Roll(key ^ 0x9Cu, u, v) < (int)((dmg - 0.5) * 18))
            {
                c.SetShade(x, y, -2);
                return;
            }
            if (q.Allows(WearKinds.Grime) && Cell(key ^ 0x9Du, u, v, 2) < dmg * 0.3 && Roll(key ^ 0x9Eu, u, v) < 45)
                c.SetMaterial(x, y, MaterialSlot.Grime);
        }

        // ---- Cloth and leather ----------------------------------------------------------------------------

        private static void Soft(PartCanvas c, PartCanvas s, int x, int y, int u, int v, uint key, PartId part, GearSlot slot, GearQuality q)
        {
            double dmg = q.Damage;
            bool limb = part == PartId.NearArm || part == PartId.FarArm || part == PartId.NearLeg || part == PartId.FarLeg;
            bool sheet = part == PartId.Torso || part == PartId.Skirt || part == PartId.Helmet || part == PartId.Armor;
            bool edge = IsEdge(s, x, y);
            bool hem = IsEmptyBelow(s, x, y) && part == PartId.Skirt;
            int roll = Roll(key ^ 0x3Au, u, v);
            // Rags: mottled weave.
            if (q.material == GearMaterial.Salvage && Roll(key ^ 0x3Bu, u, v) < 10)
                c.SetShade(x, y, Clamp(s.ShadeAt(x, y) - 1));
            if (q.Allows(WearKinds.Tears) && sheet && !limb && dmg > 0.32)
            {
                double tear = (dmg - 0.32) * (q.material == GearMaterial.Xenotech ? 0.6 : 1.0);
                // Frayed hems first, then torn edges, then holes.
                if (hem && Hash(key ^ 0x3Cu, (uint)(u * 13 + 7)) % 100 < (int)(tear * 120))
                {
                    c.Erase(x, y);
                    return;
                }
                if (edge && SameNeighbours(s, x, y) >= 2 && roll < (int)(tear * 30))
                {
                    c.Erase(x, y);
                    return;
                }
                if (!edge && SameNeighbours(s, x, y) == 4 && roll > 99 - (int)(tear * 12))
                {
                    c.Plot(x, y, new Brush(part, MaterialSlot.Void, 0, true));
                    return;
                }
            }
            if (q.Allows(WearKinds.Patches) && dmg > 0.22 && SameNeighbours(s, x, y) >= 2)
            {
                // A patch covers a 2x2 cell; its lower-right pixel is the dark stitch.
                double patches = Math.Min(0.6, (dmg - 0.22) * 0.55) * (q.material <= GearMaterial.Colony ? 1.3 : 0.8);
                int cu = Floor(u, 2), cv = Floor(v, 2);
                uint cell = Hash(key ^ 0x4Du, (uint)(cu * 7919 + cv * 104729));
                if ((cell % 1000) / 1000.0 < patches * 0.35)
                {
                    c.SetMaterial(x, y, MaterialSlot.Patch);
                    bool stitch = (u - cu * 2) == 1 && (v - cv * 2) == 1;
                    c.SetShade(x, y, stitch ? -2 : Clamp(s.ShadeAt(x, y)));
                    return;
                }
            }
            if (q.Allows(WearKinds.Grime))
            {
                double dirt = dmg * (hem || IsEmptyBelow(s, x, y) ? 0.7 : 0.3) * (q.material == GearMaterial.Xenotech ? 0.6 : 1.0);
                if (Cell(key ^ 0x5Eu, u, v, 2) < dirt && Roll(key ^ 0x5Fu, u, v) < 50)
                    c.SetMaterial(x, y, MaterialSlot.Grime);
                else if (q.material == GearMaterial.Military && slot != GearSlot.Outfit && Roll(key ^ 0x60u, u, v) < (int)(dmg * 10))
                    c.SetShade(x, y, Clamp(s.ShadeAt(x, y) + 1)); // scuffed leather
            }
        }

        // ---- Mutated skin ---------------------------------------------------------------------------------

        private static void Skin(PartCanvas c, PartCanvas s, int x, int y, PartId part, MutantSkin skin, int seed)
        {
            int u = s.UAt(x, y), v = s.VAt(x, y);
            uint key = Hash((uint)seed ^ 0x5C1Bu, (uint)part * 131u);
            switch (skin)
            {
                case MutantSkin.Blotched:
                    if (Cell(key, u, v, 2) < 0.28)
                        c.SetMaterial(x, y, MaterialSlot.MutantSkin);
                    break;
                case MutantSkin.Scaly:
                    if (Mod(u + 2 * v, 3) == 0)
                        c.SetShade(x, y, Clamp(s.ShadeAt(x, y) - 1));
                    else if (Mod(u + 2 * v, 3) == 1 && Roll(key, u, v) < 30)
                        c.SetMaterial(x, y, MaterialSlot.MutantSkin);
                    break;
                case MutantSkin.Peeling:
                    if (Cell(key, u, v, 2) < 0.3)
                    {
                        c.SetMaterial(x, y, MaterialSlot.MutantSkin);
                        c.SetShade(x, y, 1);
                    }
                    else if (Roll(key ^ 0x77u, u, v) < 8)
                        c.SetMaterial(x, y, MaterialSlot.MutantFlesh);
                    break;
                case MutantSkin.Lesions:
                    if (Roll(key, u, v) < 12)
                    {
                        c.SetMaterial(x, y, MaterialSlot.Lesion);
                        c.SetShade(x, y, 1);
                    }
                    else if (Cell(key ^ 0x31u, u, v, 3) < 0.15)
                        c.SetMaterial(x, y, MaterialSlot.MutantSkin);
                    break;
            }
        }

        // ---- Helpers --------------------------------------------------------------------------------------

        private static PartCanvas Snapshot(PartCanvas c)
        {
            var copy = new PartCanvas(c.Width, c.Height);
            for (int y = 0; y < c.Height; y++)
                for (int x = 0; x < c.Width; x++)
                    copy.CopyPixel(c, x, y, x, y);
            return copy;
        }

        private static bool IsTrim(MaterialSlot m) => m == MaterialSlot.WeaponTrim || m == MaterialSlot.ShieldTrim || m == MaterialSlot.HelmetTrim || m == MaterialSlot.ArmorTrim || m == MaterialSlot.AccessoryTrim;

        /// <summary>On the silhouette or against another part.</summary>
        private static bool IsEdge(PartCanvas s, int x, int y)
        {
            var p = s.PartAt(x, y);
            return s.PartAt(x - 1, y) != p || s.PartAt(x + 1, y) != p || s.PartAt(x, y - 1) != p || s.PartAt(x, y + 1) != p;
        }

        private static bool IsEmptyBelow(PartCanvas s, int x, int y) => s.IsEmpty(x, y + 1);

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

        private static int Clamp(int shade) => shade < -2 ? -2 : shade > 2 ? 2 : shade;
        private static int Floor(int a, int size) => a >= 0 ? a / size : (a - size + 1) / size;
        private static int Mod(int a, int m) => ((a % m) + m) % m;

        /// <summary>0..99 per pixel.</summary>
        private static int Roll(uint key, int u, int v) => (int)(Hash(key, (uint)(u * 73856093) ^ (uint)(v * 19349663)) % 100);

        /// <summary>0..1 per cell of <paramref name = "size"/> pixels: clustered (blocky) noise.</summary>
        private static double Cell(uint key, int u, int v, int size) => (Hash(key, (uint)(Floor(u, size) * 83492791) ^ (uint)(Floor(v, size) * 2654435761u)) % 1000) / 1000.0;

        /// <summary>Integer avalanche hash: stable on every platform.</summary>
        public static uint Hash(uint a, uint b)
        {
            unchecked
            {
                uint h = a * 0x9E3779B1u ^ (b + 0x7F4A7C15u + (a << 6) + (a >> 2));
                h ^= h >> 16; h *= 0x85EBCA6Bu;
                h ^= h >> 13; h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return h;
            }
        }
    }
}
