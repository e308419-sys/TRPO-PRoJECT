// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    // Enum values are serialized as integers: new members are only ever appended.

    /// <summary>
    /// What an item is made of, from worst to best. One ladder serves every kind of gear; each step names a
    /// concrete material per component (see <see cref = "GearMaterials"/>): Salvage is stripped hull plate and
    /// patched canvas, Xenotech is grown alien alloy that never scorches.
    /// </summary>
    public enum GearMaterial { Salvage, Colony, Military, Imperial, Xenotech }

    /// <summary>
    /// How an item was made. Craft changes the silhouette at pixel level: jury-rigged gear shows sealant tape,
    /// cable lashings, clamps, bent emitters and mismatched parts; fabricator gear is clean with sights and guards.
    /// The base shape and every anchor (grip, muzzle, head, torso) stay the same.
    /// </summary>
    public enum GearCraft { JuryRigged, Licensed, Fabricator }

    /// <summary>
    /// A preset for material, craft and condition together. <see cref = "Custom"/> means the three values were
    /// edited by hand. Derelict is imperial gear stripped from a wreck; Xenotech is alien-made.
    /// </summary>
    public enum GearGrade { Custom, Junk, Frontier, Standard, Military, Imperial, Derelict, Xenotech }

    /// <summary>The gear groups that carry their own quality. Accessories include packs, capes and life support.</summary>
    public enum GearSlot { Weapon, Shield, Headwear, Armor, Outfit, Accessories, Prosthetics }

    /// <summary>Wear categories. Condition decides how much of each appears; material decides which apply.</summary>
    [Flags]
    public enum WearKinds
    {
        None = 0,
        /// <summary>Dust, grease and dirt.</summary>
        Grime = 1,
        /// <summary>Scorch marks and blast soot on plating.</summary>
        Scorch = 2,
        /// <summary>Sealant patches on suits and cloth.</summary>
        Patches = 4,
        Tears = 8,
        /// <summary>Dents, scratches, micrometeoroid pits, blaster holes and chipped plate edges.</summary>
        Damage = 16,
        All = Grime | Scorch | Patches | Tears | Damage
    }

    /// <summary>
    /// Material, craft and condition of one gear slot. The same item kind (a blaster rifle, a visor helmet, a
    /// flight suit) renders as the same object at every quality: material changes its colours and surface, craft
    /// its construction details and condition its wear (grime, scorch marks, sealant patches, tears, dents, holes).
    /// </summary>
    [Serializable]
    public sealed class GearQuality
    {
        public GearGrade grade = GearGrade.Standard;
        public GearMaterial material = GearMaterial.Colony;
        public GearCraft craft = GearCraft.Licensed;
        /// <summary>0 = falling apart, 100 = as new.</summary>
        [ForgeRange(0, 100)]
        public int condition = 62;
        /// <summary>Which wear categories may appear. Turn one off to keep, for example, a scorched but untorn suit.</summary>
        public WearKinds wear = WearKinds.All;

        public GearQuality() { }
        public GearQuality(GearGrade grade) { SetGrade(grade); }
        public GearQuality(GearMaterial material, GearCraft craft, int condition)
        {
            grade = GearGrade.Custom;
            this.material = material;
            this.craft = craft;
            this.condition = condition;
        }

        /// <summary>0 for pristine, 1 for wrecked.</summary>
        public double Damage => 1.0 - Math.Max(0, Math.Min(100, condition)) / 100.0;
        public bool Allows(WearKinds kind) => (wear & kind) != 0;

        public GearQuality Clone() => (GearQuality)MemberwiseClone();

        /// <summary>Applies a grade preset. Custom keeps the current values.</summary>
        public void SetGrade(GearGrade value)
        {
            grade = value;
            switch (value)
            {
                case GearGrade.Junk: material = GearMaterial.Salvage; craft = GearCraft.JuryRigged; condition = 18; break;
                case GearGrade.Frontier: material = GearMaterial.Colony; craft = GearCraft.JuryRigged; condition = 40; break;
                case GearGrade.Standard: material = GearMaterial.Colony; craft = GearCraft.Licensed; condition = 62; break;
                case GearGrade.Military: material = GearMaterial.Military; craft = GearCraft.Fabricator; condition = 74; break;
                case GearGrade.Imperial: material = GearMaterial.Imperial; craft = GearCraft.Fabricator; condition = 95; break;
                case GearGrade.Derelict: material = GearMaterial.Imperial; craft = GearCraft.Fabricator; condition = 22; break;
                case GearGrade.Xenotech: material = GearMaterial.Xenotech; craft = GearCraft.Fabricator; condition = 88; break;
            }
        }

        /// <summary>Marks the values as hand-edited unless they still match the current grade.</summary>
        public void RefreshGrade()
        {
            if (grade == GearGrade.Custom) return;
            var probe = new GearQuality(grade);
            if (probe.material != material || probe.craft != craft || probe.condition != condition)
                grade = GearGrade.Custom;
        }

        public void Clamp()
        {
            if (!Enum.IsDefined(typeof(GearGrade), grade)) grade = GearGrade.Custom;
            if (!Enum.IsDefined(typeof(GearMaterial), material)) material = GearMaterial.Colony;
            if (!Enum.IsDefined(typeof(GearCraft), craft)) craft = GearCraft.Licensed;
            condition = Math.Max(0, Math.Min(100, condition));
            wear &= WearKinds.All;
        }

        public override string ToString() => grade == GearGrade.Custom
            ? material + " / " + craft + " / " + condition + "%"
            : grade + " (" + material + ", " + craft + ", " + condition + "%)";
    }

    /// <summary>
    /// Quality of every gear slot of one character, plus a wear seed. Wear patterns are a pure function of the
    /// wear seed, the slot and each pixel's position on its part, so they are identical in every animation
    /// frame and facing; change <see cref = "wearSeed"/> to reroll where the damage sits without changing anything else.
    /// </summary>
    [Serializable]
    public sealed class GearQualitySet
    {
        public GearQuality weapon = new GearQuality(GearGrade.Standard);
        public GearQuality shield = new GearQuality(GearGrade.Standard);
        public GearQuality headwear = new GearQuality(GearGrade.Standard);
        public GearQuality armor = new GearQuality(GearGrade.Standard);
        public GearQuality outfit = new GearQuality(GearGrade.Standard);
        public GearQuality accessories = new GearQuality(GearGrade.Standard);
        public GearQuality prosthetics = new GearQuality(GearGrade.Standard);
        public int wearSeed;

        public GearQuality this[GearSlot slot]
        {
            get
            {
                switch (slot)
                {
                    case GearSlot.Weapon: return weapon;
                    case GearSlot.Shield: return shield;
                    case GearSlot.Headwear: return headwear;
                    case GearSlot.Armor: return armor;
                    case GearSlot.Outfit: return outfit;
                    case GearSlot.Accessories: return accessories;
                    default: return prosthetics;
                }
            }
            set
            {
                value = value ?? new GearQuality();
                switch (slot)
                {
                    case GearSlot.Weapon: weapon = value; break;
                    case GearSlot.Shield: shield = value; break;
                    case GearSlot.Headwear: headwear = value; break;
                    case GearSlot.Armor: armor = value; break;
                    case GearSlot.Outfit: outfit = value; break;
                    case GearSlot.Accessories: accessories = value; break;
                    default: prosthetics = value; break;
                }
            }
        }

        public static readonly GearSlot[] Slots = { GearSlot.Weapon, GearSlot.Shield, GearSlot.Headwear, GearSlot.Armor, GearSlot.Outfit, GearSlot.Accessories, GearSlot.Prosthetics };

        /// <summary>Sets every slot to one grade.</summary>
        public void SetAll(GearGrade grade)
        {
            foreach (var slot in Slots) this[slot] = new GearQuality(grade);
        }

        public GearQualitySet Clone()
        {
            var copy = (GearQualitySet)MemberwiseClone();
            foreach (var slot in Slots) copy[slot] = (this[slot] ?? new GearQuality()).Clone();
            return copy;
        }

        public void Clamp()
        {
            foreach (var slot in Slots)
            {
                if (this[slot] == null) this[slot] = new GearQuality();
                this[slot].Clamp();
            }
        }
    }

    /// <summary>Material names and colours. All values are base colours; ramps are generated per style.</summary>
    public static class GearMaterials
    {
        /// <summary>Component colours of one material step: plating, grips/polymer, soft parts, fittings.</summary>
        public readonly struct Swatch
        {
            public readonly PixelColor Metal, Wood, Soft, Trim;
            public Swatch(string metal, string wood, string soft, string trim)
            {
                Metal = PixelColor.FromHex(metal); Wood = PixelColor.FromHex(wood); Soft = PixelColor.FromHex(soft); Trim = PixelColor.FromHex(trim);
            }
        }

        private static readonly Swatch[] Swatches =
        {
            // Salvage: stripped hull plate, cracked polymer, patched canvas, bronze fittings.
            new Swatch("#7E7F78", "#6A665C", "#7F7666", "#9A7B55"),
            // Colony: industrial grey, grey grips, work canvas, hazard-yellow fittings.
            new Swatch("#8A8D88", "#55585A", "#7A7058", "#C9A23A"),
            // Military: gunmetal, black polymer, drab webbing, steel.
            new Swatch("#5C6460", "#36393C", "#55594A", "#9AA0A4"),
            // Imperial: ceramic composite, black lacquer, dark weave, gold.
            new Swatch("#C9CED3", "#2E3138", "#39404E", "#C8A24A"),
            // Xenotech: iridescent alien alloy, chitin, membrane, teal veins.
            new Swatch("#6C6A8E", "#2C2838", "#47425E", "#7FE0D0"),
        };

        public static Swatch Get(GearMaterial material) => Swatches[Math.Max(0, Math.Min(Swatches.Length - 1, (int)material))];

        /// <summary>True when this material takes scorch marks (xenotech alloy does not; it only scratches).</summary>
        public static bool Scorches(GearMaterial material) => material != GearMaterial.Xenotech;

        /// <summary>Concrete material name of the hard parts (what the item is mostly made of).</summary>
        public static string HardName(GearMaterial m)
        {
            switch (m)
            {
                case GearMaterial.Salvage: return "Salvaged hull plate";
                case GearMaterial.Colony: return "Colony-grade alloy";
                case GearMaterial.Military: return "Military gunmetal";
                case GearMaterial.Imperial: return "Imperial ceramite";
                default: return "Xenotech alloy";
            }
        }

        /// <summary>Concrete material name of soft parts (suits, straps, padding).</summary>
        public static string SoftName(GearMaterial m)
        {
            switch (m)
            {
                case GearMaterial.Salvage: return "Patched canvas";
                case GearMaterial.Colony: return "Work canvas";
                case GearMaterial.Military: return "Ballistic weave";
                case GearMaterial.Imperial: return "Pressure weave";
                default: return "Living membrane";
            }
        }

        public static string ConditionName(int condition)
        {
            if (condition >= 90) return "Pristine";
            if (condition >= 70) return "Good";
            if (condition >= 50) return "Worn";
            if (condition >= 30) return "Battered";
            if (condition >= 12) return "Ruined";
            return "Falling apart";
        }
    }
}
