// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Turns a seed into a complete <see cref = "CharacterDefinition"/> by drawing from a <see cref = "RacePreset"/>.
    /// The generator is the same for every race: races differ only in their preset data.
    ///
    /// Determinism: each aspect (age, body, face, features, colours, hair, beard, outfit) uses its own random
    /// stream keyed by the seed and the preset's variant name, so the same seed and preset always give the same
    /// character on every platform, and changing one table of a preset never reshuffles the other aspects.
    /// The generator only chooses parameters; drawing is done by <see cref = "CharacterRenderer"/>, so every
    /// generated value can be edited afterwards.
    /// </summary>
    public static class CharacterGenerator
    {
        /// <summary>A human commoner with a stick (see <see cref = "Generate(CharacterRace, int, CoreOptions)"/>).</summary>
        public static CharacterDefinition Generate(int seed) => Generate(CharacterRace.Human, seed, null);
        public static CharacterDefinition Generate(int seed, CharacterRace race) => Generate(race, seed, null);
        /// <summary>A commoner of a built-in race; the race's variant (Human) is chosen by the seed too.</summary>
        public static CharacterDefinition Generate(CharacterRace race, int seed) => Generate(race, seed, null);

        /// <summary>
        /// The Core's character: race appearance and clothes, the stick, gear quality, prostheses, mutations and an
        /// optional zombie stage, all from one seed. Themes generate their roles on top of
        /// <see cref = "Generate(RacePreset, int)"/> and reuse <see cref = "ApplyQuality"/> and the other steps.
        /// </summary>
        public static CharacterDefinition Generate(CharacterRace race, int seed, CoreOptions options) => Generate(RaceLibrary.PickVariant(race, seed), seed, options);

        /// <summary>As <see cref = "Generate(CharacterRace, int, CoreOptions)"/> from any preset, including custom ones.</summary>
        public static CharacterDefinition Generate(RacePreset preset, int seed, CoreOptions options)
        {
            options = options ?? new CoreOptions();
            var d = Generate(preset, seed);
            d.role = CharacterRole.Commoner;
            d.equipment.weapon = options.stick ? WeaponKind.Stick : WeaponKind.None;
            ApplyQuality(d, options.grade, seed, options.mixedQuality);
            ApplyProsthetics(d, options.prosthetics, seed);
            ApplyMutation(d, options.mutation ?? DefaultMutation(d.race, seed), seed);
            if (options.zombie != ZombieStage.None)
                Undeath.ApplyZombie(d, options.zombie, seed, false);
            if (options.spirit > 0)
                Undeath.ApplySpirit(d, options.spirit, seed);
            return d;
        }

        private static readonly GearGrade[] Ladder = { GearGrade.Junk, GearGrade.Frontier, GearGrade.Standard, GearGrade.Military, GearGrade.Imperial };

        /// <summary>
        /// Sets every gear slot from a grade. With <paramref name = "mixed"/>, each slot may land one step above or below
        /// on the Junk-to-Imperial ladder, so a character's kit is rarely uniform. Also rerolls the wear seed.
        /// </summary>
        public static void ApplyQuality(CharacterDefinition d, GearGrade grade, int seed, bool mixed = true)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            d.Clamp();
            var rng = ForgeRandom.ForFeature(seed, "space-quality");
            if (grade == GearGrade.Custom) grade = GearGrade.Standard;
            int baseIndex = Array.IndexOf(Ladder, grade);
            foreach (var slot in GearQualitySet.Slots)
            {
                var g = grade;
                if (mixed && baseIndex >= 0)
                {
                    int shift = rng.PickWeighted(new[] { 22, 56, 22 }) - 1;
                    g = Ladder[Math.Max(0, Math.Min(Ladder.Length - 1, baseIndex + shift))];
                }
                else if (mixed && grade == GearGrade.Derelict && rng.Chance(35))
                    g = GearGrade.Frontier;
                else if (mixed && grade == GearGrade.Xenotech && rng.Chance(20))
                    g = GearGrade.Military;
                d.quality[slot] = new GearQuality(g);
            }
            d.quality.wearSeed = rng.Range(0, 9999);
        }

        /// <summary>Rerolls the prostheses at a level. Keeps everything else.</summary>
        public static void ApplyProsthetics(CharacterDefinition d, ProstheticLevel level, int seed)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            d.Clamp();
            d.prosthetics.Randomize(seed, level);
            d.Clamp();
        }

        /// <summary>Rerolls the mutation layer at a level. Keeps everything else.</summary>
        public static void ApplyMutation(CharacterDefinition d, MutationLevel level, int seed)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            d.Clamp();
            d.mutations.Randomize(seed, level, d.appearance.skinColor);
            d.Clamp();
        }

        /// <summary>Mutants are always at least Mutated; other races are clean.</summary>
        public static MutationLevel DefaultMutation(CharacterRace race, int seed)
        {
            var rng = ForgeRandom.ForFeature(seed, "core-mutation");
            return race == CharacterRace.Mutant ? (MutationLevel)rng.PickWeighted(new[] { 0, 0, 45, 35, 20 }) : MutationLevel.None;
        }

        /// <summary>A character from any preset, including custom ones.</summary>
        public static CharacterDefinition Generate(RacePreset preset, int seed)
        {
            if (preset == null)
                throw new ArgumentNullException(nameof(preset));
            string key = (preset.variantName ?? "") + "/";
            ForgeRandom Stream(string aspect) => ForgeRandom.ForFeature(seed, key + aspect);
            var definition = new CharacterDefinition
            {
                displayName = preset.variantName + " " + seed,
                race = preset.race,
                variant = preset.variantName,
                variationSeed = seed,
            };
            AgeGroup age = Pick(preset.ages, Stream("age"), AgeGroup.Adult);
            GenerateBody(definition.anatomy, preset, Stream("body"));
            GenerateFace(definition.appearance, preset, age, Stream("face"));
            GenerateFeatures(definition.appearance, preset, Stream("features"));
            GenerateColours(definition.appearance, preset, age, Stream("colours"));
            GenerateHair(definition.appearance, preset, age, Stream("hair"));
            GenerateOutfit(definition.outfit, definition.appearance, preset, Stream("outfit"));
            definition.Clamp();
            return definition;
        }

        private static void GenerateBody(AnatomyParameters a, RacePreset preset, ForgeRandom rng)
        {
            BodyTemplate body = PickBody(preset.bodies, rng) ?? new BodyTemplate();
            a.headWidth = body.headWidth.Pick(rng);
            a.headHeight = body.headHeight.Pick(rng);
            a.torsoWidth = body.torsoWidth.Pick(rng);
            a.torsoHeight = body.torsoHeight.Pick(rng);
            a.legLength = body.legLength.Pick(rng);
            a.legWidth = body.legWidth.Pick(rng);
            a.belly = body.belly.Pick(rng);
            a.musculature = body.musculature.Pick(rng);
            a.headLean = body.headLean.Pick(rng);
            a.headShape = Pick(preset.headShapes, rng, HeadShape.Oval);
            bool shifted = rng.Chance(preset.eyeOffsetChance);
            bool up = rng.Chance(50);
            a.eyeOffset = shifted ? (up ? -1 : 1) : 0;
        }

        private static void GenerateFace(AppearanceParameters look, RacePreset preset, AgeGroup age, ForgeRandom rng)
        {
            look.eyeStyle = Pick(preset.eyeStyles, rng, EyeStyle.Normal);
            look.noseStyle = Pick(preset.noses, rng, NoseStyle.None);
            look.earStyle = Pick(preset.ears, rng, EarStyle.None);
            look.earSize = preset.earSize.Pick(rng);
            look.eyebrows = rng.Chance(Math.Min(100, preset.eyebrowChance + (age == AgeGroup.Old ? 20 : 0)));
            look.mouth = rng.Chance(preset.mouthChance);
        }

        private static void GenerateFeatures(AppearanceParameters look, RacePreset preset, ForgeRandom rng)
        {
            look.features = FaceFeature.None;
            if (preset.features == null)
                return;
            foreach (FeatureChance chance in preset.features)
                if (rng.Chance(chance.chance))
                    look.features |= chance.feature;
            // One mouth detail at a time: tusks win over a skull grin, which wins over fangs.
            if ((look.features & FaceFeature.Tusks) != 0)
                look.features &= ~(FaceFeature.Grin | FaceFeature.Fangs);
            if ((look.features & FaceFeature.Grin) != 0)
                look.features &= ~FaceFeature.Fangs;
        }

        private static void GenerateColours(AppearanceParameters look, RacePreset preset, AgeGroup age, ForgeRandom rng)
        {
            look.skinColor = Pick(preset.skinColors, rng, look.skinColor);
            look.eyeColor = Pick(preset.eyeColors, rng, look.eyeColor);
            look.markingColor = Pick(preset.markingColors, rng, look.markingColor);
            bool grey = age == AgeGroup.Old && preset.elderHairColors != null && preset.elderHairColors.Length > 0 && rng.Chance(preset.greyingChance);
            PixelColor normal = Pick(preset.hairColors, rng, look.hairColor);
            PixelColor elder = Pick(preset.elderHairColors, rng, normal);
            look.hairColor = grey ? elder : normal;
            look.beardColor = look.hairColor;
        }

        private static void GenerateHair(AppearanceParameters look, RacePreset preset, AgeGroup age, ForgeRandom rng)
        {
            bool elderTable = age == AgeGroup.Old && preset.elderHairStyles != null && preset.elderHairStyles.Length > 0;
            HairStyle young = Pick(preset.hairStyles, rng, HairStyle.Cropped);
            HairStyle old = Pick(preset.elderHairStyles, rng, young);
            look.hairStyle = elderTable ? old : young;
            int chance = preset.beardChance;
            if (age == AgeGroup.Young)
                chance /= 3;
            if (age == AgeGroup.Old)
                chance = Math.Min(100, chance * 3 / 2);
            bool beard = rng.Chance(chance);
            BeardStyle style = Pick(preset.beardStyles, rng, BeardStyle.None);
            look.beardStyle = beard ? style : BeardStyle.None;
        }

        private static void GenerateOutfit(OutfitParameters outfit, AppearanceParameters look, RacePreset preset, ForgeRandom rng)
        {
            string schemeName = Pick(preset.outfitSchemes, rng, null);
            OutfitScheme scheme = PaletteLibrary.FindScheme(schemeName) ?? PaletteLibrary.Schemes[rng.Range(0, PaletteLibrary.Schemes.Length - 1)];
            int[] weights = (int[])scheme.OutfitWeights.Clone();
            bool facialHair = look.beardStyle != BeardStyle.None && look.beardStyle != BeardStyle.Stubble;
            if (facialHair)
                weights[(int)OutfitStyle.CivilianDress] = 0;
            outfit.style = (OutfitStyle)rng.PickWeighted(weights);
            outfit.primaryColor = rng.Pick(scheme.Primary).Color;
            outfit.secondaryColor = rng.Pick(scheme.Secondary).Color;
            if (outfit.secondaryColor == outfit.primaryColor)
                outfit.secondaryColor = scheme.Secondary[0].Color;
            outfit.leatherColor = rng.Pick(scheme.Leather).Color;
            outfit.accentColor = rng.Pick(scheme.Accent).Color;
            switch (outfit.style)
            {
                case OutfitStyle.ServiceTunic:
                    outfit.belt = rng.Chance(75);
                    outfit.strap = rng.Chance(18);
                    outfit.neckline = (Neckline)rng.PickWeighted(new[] { 40, 35, 25 });
                    break;
                case OutfitStyle.Greatcoat:
                    outfit.belt = rng.Chance(45);
                    outfit.strap = false;
                    outfit.neckline = rng.Chance(25) ? Neckline.VNeck : Neckline.Closed;
                    break;
                default:
                    outfit.belt = rng.Chance(35);
                    outfit.strap = false;
                    outfit.neckline = rng.Chance(40) ? Neckline.VNeck : Neckline.Closed;
                    break;
            }

            outfit.shoes = rng.Chance(90);
        }

        // ---- Weighted picks: always consume exactly one random number, even for empty tables ------------------
        public static T Pick<T>(Weighted<T>[] options, ForgeRandom rng, T fallback)
        {
            int total = 0;
            if (options != null)
                foreach (Weighted<T> option in options)
                    total += Math.Max(0, option.weight);
            int roll = rng.Range(0, Math.Max(0, total - 1));
            if (total <= 0)
                return fallback;
            foreach (Weighted<T> option in options)
            {
                int w = Math.Max(0, option.weight);
                if (roll < w)
                    return option.value;
                roll -= w;
            }

            return fallback;
        }

        private static BodyTemplate PickBody(BodyTemplate[] bodies, ForgeRandom rng)
        {
            int total = 0;
            if (bodies != null)
                foreach (BodyTemplate body in bodies)
                    total += body == null ? 0 : Math.Max(0, body.weight);
            int roll = rng.Range(0, Math.Max(0, total - 1));
            if (total <= 0)
                return null;
            foreach (BodyTemplate body in bodies)
            {
                int w = body == null ? 0 : Math.Max(0, body.weight);
                if (roll < w)
                    return body;
                roll -= w;
            }

            return null;
        }
    }
}

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>Choices for <see cref = "CharacterGenerator.Generate(CharacterRace, int, CoreOptions)"/>.</summary>
    [System.Serializable]
    public sealed class CoreOptions
    {
        /// <summary>Put the stick in the hand.</summary>
        public bool stick = true;
        public GearGrade grade = GearGrade.Standard;
        public bool mixedQuality = true;
        public ProstheticLevel prosthetics = ProstheticLevel.None;
        /// <summary>Null: the race decides (mutants are mutated).</summary>
        public MutationLevel? mutation;
        public ZombieStage zombie = ZombieStage.None;
        /// <summary>0 solid; above 0 the character is its own ghost (see Undeath.ApplySpirit).</summary>
        public int spirit = 0;
        public CoreOptions Clone() => (CoreOptions)MemberwiseClone();
    }
}
