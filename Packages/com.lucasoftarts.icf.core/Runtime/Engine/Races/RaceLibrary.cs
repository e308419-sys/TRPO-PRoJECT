// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Collections.Generic;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// The built-in race presets: Human, Elf (High, Wood, Night), Dwarf, Gnome, Goblin, Orc, Undead (Zombie,
    /// Skeleton), Aquatic (Merfolk, Fishfolk), Mutant (Brute, Husk) and Alien (Greyling, Saurian, Insectoid, Cephalid,
    /// Felid, Lithoid). They are ordinary <see cref = "RacePreset"/> data - copy one
    /// with <see cref = "Find"/> or <see cref = "Variants"/> and change any table to make a new race.
    /// </summary>
    public static class RaceLibrary
    {
        private static RacePreset[] _presets;
        private static RacePreset[] Presets => _presets ?? (_presets = CreateAll());

        /// <summary>Copies of every built-in preset.</summary>
        public static RacePreset[] All()
        {
            var copies = new RacePreset[Presets.Length];
            for (int i = 0; i < copies.Length; i++)
                copies[i] = Presets[i].Clone();
            return copies;
        }

        /// <summary>Copies of the built-in variants of one race.</summary>
        public static RacePreset[] Variants(CharacterRace race)
        {
            var list = new List<RacePreset>();
            foreach (RacePreset preset in Presets)
                if (preset.race == race)
                    list.Add(preset.Clone());
            return list.ToArray();
        }

        /// <summary>Copy of a built-in preset by variant name ("Wood Elf"), or null.</summary>
        public static RacePreset Find(string variantName)
        {
            foreach (RacePreset preset in Presets)
                if (string.Equals(preset.variantName, variantName, StringComparison.OrdinalIgnoreCase))
                    return preset.Clone();
            return null;
        }

        /// <summary>Names of the built-in variants of one race, in library order.</summary>
        public static string[] VariantNames(CharacterRace race)
        {
            var names = new List<string>();
            foreach (RacePreset preset in Presets)
                if (preset.race == race)
                    names.Add(preset.variantName);
            return names.ToArray();
        }

        /// <summary>Weighted, seeded choice of a variant (the shared instance: the generator never modifies it).</summary>
        public static RacePreset PickVariant(CharacterRace race, int seed)
        {
            var candidates = new List<RacePreset>();
            foreach (RacePreset preset in Presets)
                if (preset.race == race)
                    candidates.Add(preset);
            if (candidates.Count == 0)
                return Presets[0];
            var weights = new int[candidates.Count];
            for (int i = 0; i < weights.Length; i++)
                weights[i] = candidates[i].variantWeight;
            return candidates[ForgeRandom.ForFeature(seed, "variant/" + race).PickWeighted(weights)];
        }

        // ---- Shared colour tables -------------------------------------------------------------------------------
        private static Weighted<T> W<T>(T value, int weight) => new Weighted<T>(value, weight);
        private static Weighted<PixelColor> C(string hex, int weight = 1) => new Weighted<PixelColor>(PixelColor.FromHex(hex), weight);
        private static FeatureChance F(FaceFeature feature, int chance) => new FeatureChance(feature, chance);
        private static BodyTemplate Body(string name, int weight, (int, int) headWidth, (int, int) headHeight, (int, int) torsoWidth, (int, int) torsoHeight, (int, int) legLength, (int, int) musculature, (int, int) belly = default, (int, int) lean = default)
        {
            return new BodyTemplate(name, weight)
            {
                headWidth = new IntRange(headWidth.Item1, headWidth.Item2),
                headHeight = new IntRange(headHeight.Item1, headHeight.Item2),
                torsoWidth = new IntRange(torsoWidth.Item1, torsoWidth.Item2),
                torsoHeight = new IntRange(torsoHeight.Item1, torsoHeight.Item2),
                legLength = new IntRange(legLength.Item1, legLength.Item2),
                legWidth = new IntRange(2, 2),
                musculature = new IntRange(musculature.Item1, musculature.Item2),
                belly = new IntRange(belly.Item1, belly.Item2),
                headLean = new IntRange(lean.Item1, lean.Item2),
            };
        }

        private static Weighted<PixelColor>[] HumanSkins() => new[]
        {
            C("#FCD6B8"),
            C("#F8C49C"),
            C("#E9AE84"),
            C("#D19468"),
            C("#B98457"),
            C("#9C6640"),
            C("#7A4B32"),
            C("#5E3829"),
        };
        private const string Black = "#3A3340", DarkBrown = "#4F3229", Chestnut = "#6E3B26", Auburn = "#8C402A", Copper = "#B5552B", Ginger = "#D4743A", Honey = "#C99A4B", Blonde = "#E9C25F", Ash = "#D6C49C", Grey = "#A09B95", White = "#EEEAE2", Platinum = "#EDE6C8", Silver = "#C8CCD4";
        private const string EyeSteel = "#446C7F", EyeBlue = "#3F74B5", EyeGreen = "#4E9A47", EyeOlive = "#6E8B3D", EyeBrown = "#6B4630", EyeAmber = "#A8742A", EyeGrey = "#6F7C86", EyeDark = "#3B2F3A", EyeViolet = "#8A6FD1", EyeYellow = "#E8C23A", EyeRed = "#D04A3A", EyeOrange = "#E88A2E";
        private const string PaintRed = "#C2413A", PaintWhite = "#E8E4DA", PaintBlack = "#2E2A33", PaintBlue = "#3E6FB0";
        // ---- Presets ----------------------------------------------------------------------------------------------
        private static RacePreset[] CreateAll() => new[]
        {
            Human(),
            HighElf(),
            WoodElf(),
            NightElf(),
            Dwarf(),
            Gnome(),
            Goblin(),
            Orc(),
            Zombie(),
            Skeleton(),
            Merfolk(),
            Fishfolk(),
            Brute(),
            Husk(),
            Greyling(),
            Saurian(),
            Insectoid(),
            Cephalid(),
            Felid(),
            Lithoid(),
        };
        private static RacePreset Human() => new RacePreset
        {
            variantName = "Human",
            race = CharacterRace.Human,
            variantWeight = 10,
            ages = new[]
            {
                W(AgeGroup.Young, 30),
                W(AgeGroup.Adult, 50),
                W(AgeGroup.Old, 20)
            },
            bodies = new[]
            {
                Body("Slim", 25, (9, 9), (9, 10), (7, 7), (4, 5), (2, 3), (0, 0)),
                Body("Average", 30, (9, 9), (9, 10), (8, 8), (4, 4), (2, 3), (0, 0)),
                Body("Athletic", 15, (9, 9), (9, 10), (8, 8), (4, 4), (2, 2), (1, 1)),
                Body("Stocky", 20, (9, 10), (9, 9), (9, 9), (4, 4), (2, 2), (1, 2), belly: (0, 1)),
                Body("Heavy", 10, (9, 9), (9, 9), (9, 10), (4, 5), (1, 2), (1, 1), belly: (2, 3)),
            },
            headShapes = new[]
            {
                W(HeadShape.Oval, 70),
                W(HeadShape.Square, 15),
                W(HeadShape.Tapered, 10),
                W(HeadShape.Round, 5)
            },
            eyeOffsetChance = 15,
            eyeStyles = new[]
            {
                W(EyeStyle.Normal, 90),
                W(EyeStyle.Narrow, 10)
            },
            noses = new[]
            {
                W(NoseStyle.None, 75),
                W(NoseStyle.Button, 25)
            },
            ears = new[]
            {
                W(EarStyle.None, 40),
                W(EarStyle.Round, 60)
            },
            earSize = new IntRange(1, 1),
            eyebrowChance = 30,
            mouthChance = 20,
            features = new[]
            {
                F(FaceFeature.Freckles, 10),
                F(FaceFeature.Blush, 6),
                F(FaceFeature.Scar, 5),
                F(FaceFeature.Eyepatch, 2),
                F(FaceFeature.Earring, 6),
                F(FaceFeature.HeavyBrow, 4),
                F(FaceFeature.Tattoo, 2),
            },
            hairStyles = new[]
            {
                W(HairStyle.Bald, 5),
                W(HairStyle.Cropped, 16),
                W(HairStyle.Swept, 20),
                W(HairStyle.Bowl, 8),
                W(HairStyle.Long, 16),
                W(HairStyle.Ponytail, 10),
                W(HairStyle.Bun, 8),
                W(HairStyle.Spiky, 7),
                W(HairStyle.Curly, 7),
                W(HairStyle.Topknot, 3),
                W(HairStyle.Braids, 4),
                W(HairStyle.Mohawk, 2),
                W(HairStyle.Wild, 3),
            },
            elderHairStyles = new[]
            {
                W(HairStyle.Bald, 30),
                W(HairStyle.Cropped, 15),
                W(HairStyle.Swept, 10),
                W(HairStyle.Bowl, 5),
                W(HairStyle.Long, 20),
                W(HairStyle.Ponytail, 5),
                W(HairStyle.Bun, 10),
                W(HairStyle.Curly, 5),
            },
            beardChance = 45,
            beardStyles = new[]
            {
                W(BeardStyle.Stubble, 15),
                W(BeardStyle.Mustache, 15),
                W(BeardStyle.Goatee, 10),
                W(BeardStyle.Short, 18),
                W(BeardStyle.Full, 20),
                W(BeardStyle.Long, 12),
                W(BeardStyle.Chops, 6),
                W(BeardStyle.Forked, 2),
                W(BeardStyle.Braided, 2),
            },
            skinColors = HumanSkins(),
            hairColors = new[]
            {
                C(Black, 14),
                C(DarkBrown, 18),
                C(Chestnut, 16),
                C(Auburn, 12),
                C(Copper, 7),
                C(Ginger, 7),
                C(Honey, 8),
                C(Blonde, 10),
                C(Ash, 5),
                C(Grey, 2),
                C(White, 1),
            },
            elderHairColors = new[]
            {
                C(Ash, 18),
                C(Grey, 40),
                C(White, 31)
            },
            greyingChance = 85,
            eyeColors = new[]
            {
                C(EyeSteel),
                C(EyeBlue),
                C(EyeGreen),
                C(EyeOlive),
                C(EyeBrown),
                C(EyeAmber),
                C(EyeGrey),
                C(EyeDark)
            },
            markingColors = new[]
            {
                C(PaintRed, 3),
                C(PaintBlue, 3),
                C(PaintBlack, 2),
                C(PaintWhite, 1)
            },
            outfitSchemes = new[]
            {
                W("Peasant", 25),
                W("Noble", 15),
                W("Mystic", 10),
                W("Woodland", 15),
                W("Clergy", 10),
                W("Merchant", 25),
            },
        };
        private static BodyTemplate[] ElfBodies() => new[]
        {
            Body("Slender", 60, (8, 9), (10, 10), (7, 7), (5, 5), (3, 3), (0, 0)),
            Body("Graceful", 40, (9, 9), (10, 10), (7, 7), (4, 5), (3, 3), (0, 1)),
        };
        private static RacePreset HighElf() => new RacePreset
        {
            variantName = "High Elf",
            race = CharacterRace.Elf,
            variantWeight = 4,
            ages = new[]
            {
                W(AgeGroup.Young, 40),
                W(AgeGroup.Adult, 50),
                W(AgeGroup.Old, 10)
            },
            bodies = ElfBodies(),
            headShapes = new[]
            {
                W(HeadShape.Tapered, 55),
                W(HeadShape.Oval, 45)
            },
            eyeOffsetChance = 10,
            eyeStyles = new[]
            {
                W(EyeStyle.Normal, 70),
                W(EyeStyle.Narrow, 20),
                W(EyeStyle.Big, 10)
            },
            noses = new[]
            {
                W(NoseStyle.None, 80),
                W(NoseStyle.Button, 20)
            },
            ears = new[]
            {
                W(EarStyle.Long, 85),
                W(EarStyle.Pointed, 15)
            },
            earSize = new IntRange(2, 3),
            eyebrowChance = 25,
            mouthChance = 10,
            features = new[]
            {
                F(FaceFeature.Tattoo, 12),
                F(FaceFeature.Earring, 25),
                F(FaceFeature.Freckles, 5)
            },
            hairStyles = new[]
            {
                W(HairStyle.Long, 40),
                W(HairStyle.Swept, 15),
                W(HairStyle.Ponytail, 15),
                W(HairStyle.Bun, 8),
                W(HairStyle.Braids, 12),
                W(HairStyle.Topknot, 5),
                W(HairStyle.Cropped, 5),
            },
            elderHairStyles = new[]
            {
                W(HairStyle.Long, 60),
                W(HairStyle.Bun, 20),
                W(HairStyle.Braids, 20)
            },
            beardChance = 3,
            beardStyles = new[]
            {
                W(BeardStyle.Goatee, 50),
                W(BeardStyle.Short, 50)
            },
            skinColors = new[]
            {
                C("#FCD6B8", 3),
                C("#F8C49C", 3),
                C("#E9AE84", 2),
                C("#D19468", 1)
            },
            hairColors = new[]
            {
                C(Platinum, 3),
                C(Blonde, 3),
                C(Silver, 2),
                C(Honey, 2),
                C(Auburn, 1),
                C(Black, 1),
                C(Copper, 1)
            },
            elderHairColors = new[]
            {
                C(Silver, 2),
                C(White, 2),
                C(Platinum, 1)
            },
            greyingChance = 60,
            eyeColors = new[]
            {
                C(EyeBlue, 3),
                C(EyeGreen, 3),
                C(EyeViolet, 2),
                C(EyeSteel, 1),
                C(EyeAmber, 1),
                C("#7F95AE", 1)
            },
            markingColors = new[]
            {
                C("#E8B84A", 2),
                C(PaintBlue, 2),
                C("#4FA3A5", 1)
            },
            outfitSchemes = new[]
            {
                W("Noble", 40),
                W("Mystic", 30),
                W("Woodland", 15),
                W("Clergy", 15)
            },
        };
        private static RacePreset WoodElf() => new RacePreset
        {
            variantName = "Wood Elf",
            race = CharacterRace.Elf,
            variantWeight = 4,
            ages = new[]
            {
                W(AgeGroup.Young, 40),
                W(AgeGroup.Adult, 50),
                W(AgeGroup.Old, 10)
            },
            bodies = ElfBodies(),
            headShapes = new[]
            {
                W(HeadShape.Tapered, 50),
                W(HeadShape.Oval, 50)
            },
            eyeOffsetChance = 10,
            eyeStyles = new[]
            {
                W(EyeStyle.Normal, 75),
                W(EyeStyle.Narrow, 25)
            },
            noses = new[]
            {
                W(NoseStyle.None, 75),
                W(NoseStyle.Button, 25)
            },
            ears = new[]
            {
                W(EarStyle.Pointed, 60),
                W(EarStyle.Long, 40)
            },
            earSize = new IntRange(1, 2),
            eyebrowChance = 30,
            mouthChance = 10,
            features = new[]
            {
                F(FaceFeature.Freckles, 25),
                F(FaceFeature.WarPaint, 15),
                F(FaceFeature.Tattoo, 15),
                F(FaceFeature.Earring, 15),
                F(FaceFeature.Scar, 8),
            },
            hairStyles = new[]
            {
                W(HairStyle.Long, 25),
                W(HairStyle.Braids, 20),
                W(HairStyle.Ponytail, 20),
                W(HairStyle.Wild, 10),
                W(HairStyle.Swept, 15),
                W(HairStyle.Topknot, 10),
            },
            beardChance = 5,
            beardStyles = new[]
            {
                W(BeardStyle.Goatee, 50),
                W(BeardStyle.Short, 50)
            },
            skinColors = new[]
            {
                C("#E9AE84", 2),
                C("#D19468", 3),
                C("#B98457", 3),
                C("#9C6640", 2),
                C("#7A4B32", 1)
            },
            hairColors = new[]
            {
                C(Auburn, 3),
                C(Copper, 3),
                C(Chestnut, 3),
                C(Honey, 2),
                C(DarkBrown, 2),
                C(Blonde, 2),
                C(Black, 1)
            },
            elderHairColors = new[]
            {
                C(Ash, 1),
                C(Grey, 1)
            },
            greyingChance = 50,
            eyeColors = new[]
            {
                C(EyeGreen, 4),
                C(EyeAmber, 2),
                C(EyeBrown, 2),
                C(EyeOlive, 2)
            },
            markingColors = new[]
            {
                C("#4E9A47", 2),
                C("#6B4630", 2),
                C("#B5552B", 2),
                C(PaintWhite, 1)
            },
            outfitSchemes = new[]
            {
                W("Woodland", 75),
                W("Peasant", 15),
                W("Merchant", 10)
            },
        };
        private static RacePreset NightElf() => new RacePreset
        {
            variantName = "Night Elf",
            race = CharacterRace.Elf,
            variantWeight = 2,
            ages = new[]
            {
                W(AgeGroup.Young, 40),
                W(AgeGroup.Adult, 50),
                W(AgeGroup.Old, 10)
            },
            bodies = ElfBodies(),
            headShapes = new[]
            {
                W(HeadShape.Tapered, 60),
                W(HeadShape.Oval, 40)
            },
            eyeOffsetChance = 10,
            eyeStyles = new[]
            {
                W(EyeStyle.Glowing, 50),
                W(EyeStyle.Normal, 40),
                W(EyeStyle.Narrow, 10)
            },
            noses = new[]
            {
                W(NoseStyle.None, 85),
                W(NoseStyle.Button, 15)
            },
            ears = new[]
            {
                W(EarStyle.Long, 100)
            },
            earSize = new IntRange(2, 3),
            eyebrowChance = 20,
            mouthChance = 10,
            features = new[]
            {
                F(FaceFeature.Tattoo, 30),
                F(FaceFeature.Earring, 20),
                F(FaceFeature.WarPaint, 8)
            },
            hairStyles = new[]
            {
                W(HairStyle.Long, 40),
                W(HairStyle.Ponytail, 20),
                W(HairStyle.Braids, 15),
                W(HairStyle.Topknot, 10),
                W(HairStyle.Swept, 10),
                W(HairStyle.Mohawk, 5),
            },
            beardChance = 3,
            beardStyles = new[]
            {
                W(BeardStyle.Goatee, 50),
                W(BeardStyle.Long, 50)
            },
            skinColors = new[]
            {
                C("#9D8FC4", 3),
                C("#7F72B8", 3),
                C("#6A78B0", 2),
                C("#8E86A8", 2)
            },
            hairColors = new[]
            {
                C(White, 3),
                C(Silver, 3),
                C(Platinum, 2),
                C("#3F9C93", 2),
                C("#2E3A5C", 2)
            },
            eyeColors = new[]
            {
                C("#F0D060", 3),
                C("#C8DCE8", 2),
                C("#6FE8E0", 3),
                C("#C08AFF", 2)
            },
            markingColors = new[]
            {
                C("#6FE8E0", 2),
                C("#C8DCE8", 2),
                C("#E8B84A", 1)
            },
            outfitSchemes = new[]
            {
                W("Mystic", 50),
                W("Noble", 50)
            },
        };
        private static RacePreset Dwarf() => new RacePreset
        {
            variantName = "Dwarf",
            race = CharacterRace.Dwarf,
            variantWeight = 10,
            ages = new[]
            {
                W(AgeGroup.Young, 15),
                W(AgeGroup.Adult, 50),
                W(AgeGroup.Old, 35)
            },
            bodies = new[]
            {
                Body("Stout", 50, (10, 10), (9, 10), (9, 10), (4, 4), (1, 1), (1, 2), belly: (0, 1)),
                Body("Broad", 30, (10, 11), (9, 9), (10, 11), (4, 4), (1, 1), (2, 2), belly: (1, 2)),
                Body("Lean", 20, (9, 10), (9, 10), (9, 9), (4, 4), (1, 2), (1, 1)),
            },
            headShapes = new[]
            {
                W(HeadShape.Square, 55),
                W(HeadShape.Oval, 35),
                W(HeadShape.Round, 10)
            },
            eyeOffsetChance = 10,
            eyeStyles = new[]
            {
                W(EyeStyle.Normal, 70),
                W(EyeStyle.Narrow, 30)
            },
            noses = new[]
            {
                W(NoseStyle.Bulb, 45),
                W(NoseStyle.Button, 35),
                W(NoseStyle.None, 20)
            },
            ears = new[]
            {
                W(EarStyle.Round, 50),
                W(EarStyle.None, 50)
            },
            earSize = new IntRange(1, 2),
            eyebrowChance = 70,
            mouthChance = 5,
            features = new[]
            {
                F(FaceFeature.HeavyBrow, 30),
                F(FaceFeature.Blush, 35),
                F(FaceFeature.Scar, 12),
                F(FaceFeature.Earring, 8),
                F(FaceFeature.Eyepatch, 4),
                F(FaceFeature.Tattoo, 5),
            },
            hairStyles = new[]
            {
                W(HairStyle.Bald, 15),
                W(HairStyle.Cropped, 10),
                W(HairStyle.Swept, 10),
                W(HairStyle.Long, 15),
                W(HairStyle.Braids, 20),
                W(HairStyle.Topknot, 10),
                W(HairStyle.Wild, 10),
                W(HairStyle.Bowl, 5),
                W(HairStyle.Ponytail, 5),
            },
            elderHairStyles = new[]
            {
                W(HairStyle.Bald, 35),
                W(HairStyle.Long, 25),
                W(HairStyle.Braids, 20),
                W(HairStyle.Wild, 20)
            },
            beardChance = 92,
            beardStyles = new[]
            {
                W(BeardStyle.Full, 22),
                W(BeardStyle.Long, 22),
                W(BeardStyle.Braided, 26),
                W(BeardStyle.Forked, 15),
                W(BeardStyle.Short, 10),
                W(BeardStyle.Chops, 5),
            },
            skinColors = new[]
            {
                C("#FCD6B8"),
                C("#F8C49C"),
                C("#F2B49A", 2),
                C("#E9AE84"),
                C("#D19468"),
                C("#B98457"),
                C("#9C6640"),
                C("#7A4B32"),
            },
            hairColors = new[]
            {
                C(Black, 3),
                C(DarkBrown, 3),
                C(Chestnut, 3),
                C(Auburn, 3),
                C(Copper, 3),
                C(Ginger, 3),
                C(Honey, 2),
                C(Blonde, 1),
            },
            elderHairColors = new[]
            {
                C(Grey, 4),
                C(White, 4),
                C(Ash, 2)
            },
            greyingChance = 85,
            eyeColors = new[]
            {
                C(EyeBrown, 3),
                C(EyeSteel, 2),
                C(EyeBlue, 2),
                C(EyeGreen, 1),
                C(EyeGrey, 2),
                C(EyeDark, 2)
            },
            markingColors = new[]
            {
                C(PaintBlue, 2),
                C(PaintRed, 1),
                C(PaintBlack, 1)
            },
            outfitSchemes = new[]
            {
                W("Peasant", 30),
                W("Merchant", 25),
                W("Noble", 15),
                W("Woodland", 10),
                W("Tribal", 20)
            },
        };
        private static RacePreset Gnome() => new RacePreset
        {
            variantName = "Gnome",
            race = CharacterRace.Gnome,
            variantWeight = 10,
            ages = new[]
            {
                W(AgeGroup.Young, 30),
                W(AgeGroup.Adult, 40),
                W(AgeGroup.Old, 30)
            },
            bodies = new[]
            {
                Body("Small", 60, (10, 10), (9, 9), (7, 7), (3, 3), (1, 1), (0, 0), belly: (0, 1)),
                Body("Tiny", 40, (9, 10), (9, 9), (6, 7), (3, 3), (1, 1), (0, 0)),
            },
            headShapes = new[]
            {
                W(HeadShape.Round, 65),
                W(HeadShape.Oval, 35)
            },
            eyeOffsetChance = 10,
            eyeStyles = new[]
            {
                W(EyeStyle.Normal, 55),
                W(EyeStyle.Big, 45)
            },
            noses = new[]
            {
                W(NoseStyle.Bulb, 65),
                W(NoseStyle.Button, 25),
                W(NoseStyle.Pointed, 10)
            },
            ears = new[]
            {
                W(EarStyle.Pointed, 55),
                W(EarStyle.Round, 45)
            },
            earSize = new IntRange(1, 3),
            eyebrowChance = 50,
            mouthChance = 15,
            features = new[]
            {
                F(FaceFeature.Blush, 65),
                F(FaceFeature.Freckles, 25),
                F(FaceFeature.Earring, 15),
                F(FaceFeature.Tattoo, 5)
            },
            hairStyles = new[]
            {
                W(HairStyle.Bald, 10),
                W(HairStyle.Spiky, 15),
                W(HairStyle.Curly, 15),
                W(HairStyle.Wild, 20),
                W(HairStyle.Bun, 10),
                W(HairStyle.Ponytail, 10),
                W(HairStyle.Swept, 10),
                W(HairStyle.Bowl, 10),
            },
            elderHairStyles = new[]
            {
                W(HairStyle.Bald, 30),
                W(HairStyle.Wild, 30),
                W(HairStyle.Curly, 20),
                W(HairStyle.Bun, 20)
            },
            beardChance = 55,
            beardStyles = new[]
            {
                W(BeardStyle.Full, 30),
                W(BeardStyle.Long, 30),
                W(BeardStyle.Forked, 15),
                W(BeardStyle.Mustache, 15),
                W(BeardStyle.Chops, 10),
            },
            skinColors = new[]
            {
                C("#FCD6B8"),
                C("#F8C49C"),
                C("#F2B49A"),
                C("#E9AE84"),
                C("#D19468"),
                C("#B98457")
            },
            hairColors = new[]
            {
                C(White, 5),
                C(Grey, 2),
                C(Ginger, 3),
                C(Copper, 3),
                C(Honey, 2),
                C(Blonde, 2),
                C("#E58FB0", 2),
                C("#5DB5A8", 2),
                C("#A98FD6", 2),
            },
            elderHairColors = new[]
            {
                C(White, 3),
                C(Grey, 1)
            },
            greyingChance = 90,
            eyeColors = new[]
            {
                C(EyeBlue, 3),
                C(EyeGreen, 3),
                C(EyeBrown, 2),
                C(EyeViolet, 1),
                C(EyeAmber, 1)
            },
            markingColors = new[]
            {
                C("#E58FB0", 1),
                C(PaintBlue, 1),
                C("#E8B84A", 1)
            },
            outfitSchemes = new[]
            {
                W("Merchant", 35),
                W("Mystic", 25),
                W("Peasant", 20),
                W("Woodland", 20)
            },
        };
        private static RacePreset Goblin() => new RacePreset
        {
            variantName = "Goblin",
            race = CharacterRace.Goblin,
            variantWeight = 10,
            ages = new[]
            {
                W(AgeGroup.Young, 35),
                W(AgeGroup.Adult, 50),
                W(AgeGroup.Old, 15)
            },
            bodies = new[]
            {
                Body("Scrawny", 60, (9, 10), (8, 9), (6, 7), (3, 3), (1, 2), (0, 0), lean: (1, 1)),
                Body("Wiry", 40, (10, 10), (9, 9), (7, 7), (3, 4), (2, 2), (0, 1), lean: (0, 1)),
            },
            headShapes = new[]
            {
                W(HeadShape.Tapered, 50),
                W(HeadShape.Round, 30),
                W(HeadShape.Oval, 20)
            },
            eyeOffsetChance = 20,
            eyeStyles = new[]
            {
                W(EyeStyle.Normal, 45),
                W(EyeStyle.Narrow, 35),
                W(EyeStyle.Big, 20)
            },
            noses = new[]
            {
                W(NoseStyle.Pointed, 45),
                W(NoseStyle.Hooked, 45),
                W(NoseStyle.Button, 10)
            },
            ears = new[]
            {
                W(EarStyle.Wide, 65),
                W(EarStyle.Droopy, 25),
                W(EarStyle.Long, 10)
            },
            earSize = new IntRange(2, 3),
            eyebrowChance = 20,
            mouthChance = 25,
            features = new[]
            {
                F(FaceFeature.Warts, 35),
                F(FaceFeature.Earring, 30),
                F(FaceFeature.Scar, 15),
                F(FaceFeature.Fangs, 25),
                F(FaceFeature.Spots, 15),
                F(FaceFeature.Eyepatch, 6),
                F(FaceFeature.WarPaint, 8),
            },
            hairStyles = new[]
            {
                W(HairStyle.Bald, 35),
                W(HairStyle.Mohawk, 15),
                W(HairStyle.Wild, 20),
                W(HairStyle.Spiky, 15),
                W(HairStyle.Topknot, 10),
                W(HairStyle.Ponytail, 5),
            },
            elderHairStyles = new[]
            {
                W(HairStyle.Bald, 60),
                W(HairStyle.Wild, 40)
            },
            beardChance = 8,
            beardStyles = new[]
            {
                W(BeardStyle.Goatee, 40),
                W(BeardStyle.Stubble, 30),
                W(BeardStyle.Chops, 30)
            },
            skinColors = new[]
            {
                C("#8FA14A", 3),
                C("#6E8F3A", 3),
                C("#A8B34E", 2),
                C("#7E8C66", 2),
                C("#5E8050", 2),
                C("#57703F", 1)
            },
            hairColors = new[]
            {
                C(Black, 3),
                C(DarkBrown, 2),
                C(Grey, 1),
                C("#A8643A", 2),
                C("#D8D2C0", 1)
            },
            elderHairColors = new[]
            {
                C(Grey, 1),
                C(White, 1)
            },
            greyingChance = 70,
            eyeColors = new[]
            {
                C(EyeYellow, 3),
                C(EyeRed, 3),
                C(EyeOrange, 2),
                C(EyeAmber, 2)
            },
            markingColors = new[]
            {
                C(PaintRed, 2),
                C(PaintWhite, 1),
                C(PaintBlack, 1),
                C("#6B4630", 1)
            },
            outfitSchemes = new[]
            {
                W("Peasant", 35),
                W("Woodland", 35),
                W("Tribal", 30)
            },
        };
        private static RacePreset Orc() => new RacePreset
        {
            variantName = "Orc",
            race = CharacterRace.Orc,
            variantWeight = 10,
            ages = new[]
            {
                W(AgeGroup.Young, 25),
                W(AgeGroup.Adult, 60),
                W(AgeGroup.Old, 15)
            },
            bodies = new[]
            {
                Body("Brute", 60, (10, 11), (9, 10), (10, 11), (5, 5), (2, 2), (2, 2), belly: (0, 1)),
                Body("Warrior", 40, (10, 10), (10, 10), (9, 10), (4, 5), (2, 2), (1, 2)),
            },
            headShapes = new[]
            {
                W(HeadShape.Jaw, 60),
                W(HeadShape.Square, 40)
            },
            eyeOffsetChance = 10,
            eyeStyles = new[]
            {
                W(EyeStyle.Narrow, 55),
                W(EyeStyle.Normal, 45)
            },
            noses = new[]
            {
                W(NoseStyle.Flat, 70),
                W(NoseStyle.Button, 20),
                W(NoseStyle.None, 10)
            },
            ears = new[]
            {
                W(EarStyle.Pointed, 80),
                W(EarStyle.Round, 20)
            },
            earSize = new IntRange(1, 2),
            eyebrowChance = 30,
            mouthChance = 10,
            features = new[]
            {
                F(FaceFeature.Tusks, 85),
                F(FaceFeature.WarPaint, 35),
                F(FaceFeature.Scar, 35),
                F(FaceFeature.HeavyBrow, 55),
                F(FaceFeature.Earring, 25),
                F(FaceFeature.Eyepatch, 6),
                F(FaceFeature.Tattoo, 10),
            },
            hairStyles = new[]
            {
                W(HairStyle.Mohawk, 20),
                W(HairStyle.Topknot, 20),
                W(HairStyle.Bald, 20),
                W(HairStyle.Ponytail, 15),
                W(HairStyle.Braids, 10),
                W(HairStyle.Wild, 15),
            },
            elderHairStyles = new[]
            {
                W(HairStyle.Bald, 40),
                W(HairStyle.Topknot, 30),
                W(HairStyle.Braids, 30)
            },
            beardChance = 25,
            beardStyles = new[]
            {
                W(BeardStyle.Goatee, 30),
                W(BeardStyle.Short, 25),
                W(BeardStyle.Braided, 25),
                W(BeardStyle.Chops, 20)
            },
            skinColors = new[]
            {
                C("#6F9A52", 3),
                C("#7A8A46", 3),
                C("#708062", 2),
                C("#4E6E43", 2),
                C("#7C7350", 2),
                C("#8A8F84", 1)
            },
            hairColors = new[]
            {
                C(Black, 4),
                C(DarkBrown, 3),
                C(Chestnut, 2),
                C(Grey, 1)
            },
            elderHairColors = new[]
            {
                C(Grey, 1),
                C(White, 1)
            },
            greyingChance = 70,
            eyeColors = new[]
            {
                C(EyeRed, 3),
                C(EyeYellow, 2),
                C(EyeAmber, 2),
                C(EyeDark, 2)
            },
            markingColors = new[]
            {
                C(PaintRed, 3),
                C(PaintWhite, 2),
                C(PaintBlack, 2),
                C(PaintBlue, 1)
            },
            outfitSchemes = new[]
            {
                W("Tribal", 55),
                W("Peasant", 25),
                W("Woodland", 20)
            },
        };
        private static RacePreset Zombie() => new RacePreset
        {
            variantName = "Zombie",
            race = CharacterRace.Undead,
            variantWeight = 5,
            ages = new[]
            {
                W(AgeGroup.Adult, 60),
                W(AgeGroup.Old, 40)
            },
            bodies = new[]
            {
                Body("Gaunt", 60, (9, 9), (9, 10), (7, 7), (4, 5), (2, 3), (0, 0), lean: (0, 1)),
                Body("Bloated", 40, (9, 9), (9, 9), (9, 9), (4, 4), (2, 2), (1, 1), belly: (1, 2), lean: (1, 1)),
            },
            headShapes = new[]
            {
                W(HeadShape.Tapered, 40),
                W(HeadShape.Oval, 40),
                W(HeadShape.Round, 20)
            },
            eyeOffsetChance = 25,
            eyeStyles = new[]
            {
                W(EyeStyle.Glowing, 45),
                W(EyeStyle.Normal, 35),
                W(EyeStyle.Narrow, 20)
            },
            noses = new[]
            {
                W(NoseStyle.None, 50),
                W(NoseStyle.Button, 25),
                W(NoseStyle.Hole, 25)
            },
            ears = new[]
            {
                W(EarStyle.Round, 50),
                W(EarStyle.None, 50)
            },
            earSize = new IntRange(1, 1),
            eyebrowChance = 10,
            mouthChance = 30,
            features = new[]
            {
                F(FaceFeature.Stitches, 50),
                F(FaceFeature.Scar, 35),
                F(FaceFeature.Grin, 20),
                F(FaceFeature.Spots, 25),
                F(FaceFeature.Eyepatch, 5),
            },
            hairStyles = new[]
            {
                W(HairStyle.Wild, 40),
                W(HairStyle.Bald, 25),
                W(HairStyle.Long, 15),
                W(HairStyle.Cropped, 10),
                W(HairStyle.Swept, 10),
            },
            beardChance = 15,
            beardStyles = new[]
            {
                W(BeardStyle.Stubble, 60),
                W(BeardStyle.Short, 40)
            },
            skinColors = new[]
            {
                C("#9AA58A", 3),
                C("#A8B59A", 2),
                C("#A7B4BE", 2),
                C("#9A8FA6", 2),
                C("#7D8C78", 2)
            },
            hairColors = new[]
            {
                C(Grey, 3),
                C(Black, 3),
                C(DarkBrown, 2),
                C(White, 2)
            },
            eyeColors = new[]
            {
                C("#E8E6C8", 2),
                C("#B8E070", 3),
                C("#FF5A4A", 2),
                C("#6FE8E0", 2)
            },
            markingColors = new[]
            {
                C("#5E4A5A", 2),
                C("#6E5A80", 2),
                C("#556B3A", 1)
            },
            outfitSchemes = new[]
            {
                W("Tattered", 70),
                W("Peasant", 20),
                W("Clergy", 10)
            },
        };
        private static RacePreset Skeleton() => new RacePreset
        {
            variantName = "Skeleton",
            race = CharacterRace.Undead,
            variantWeight = 4,
            ages = new[]
            {
                W(AgeGroup.Adult, 100)
            },
            bodies = new[]
            {
                Body("Bones", 100, (9, 9), (9, 10), (6, 7), (4, 5), (2, 3), (0, 0))
            },
            headShapes = new[]
            {
                W(HeadShape.Tapered, 50),
                W(HeadShape.Round, 30),
                W(HeadShape.Oval, 20)
            },
            eyeOffsetChance = 0,
            eyeStyles = new[]
            {
                W(EyeStyle.Hollow, 100)
            },
            noses = new[]
            {
                W(NoseStyle.Hole, 100)
            },
            ears = new[]
            {
                W(EarStyle.None, 100)
            },
            earSize = new IntRange(1, 1),
            eyebrowChance = 0,
            mouthChance = 0,
            features = new[]
            {
                F(FaceFeature.Grin, 100),
                F(FaceFeature.Earring, 5)
            },
            hairStyles = new[]
            {
                W(HairStyle.Bald, 85),
                W(HairStyle.Wild, 10),
                W(HairStyle.Long, 5)
            },
            beardChance = 3,
            beardStyles = new[]
            {
                W(BeardStyle.Long, 100)
            },
            skinColors = new[]
            {
                C("#E6DCC3", 3),
                C("#D8CDB0", 3),
                C("#EDE6D6", 2),
                C("#CFC6B4", 2)
            },
            hairColors = new[]
            {
                C(Grey, 1),
                C(White, 1)
            },
            eyeColors = new[]
            {
                C("#6FE8E0", 3),
                C("#9BE85A", 2),
                C("#FF5A4A", 3),
                C("#C08AFF", 2),
                C("#F0D060", 1)
            },
            markingColors = new[]
            {
                C("#5E4A5A", 1)
            },
            outfitSchemes = new[]
            {
                W("Tattered", 60),
                W("Mystic", 30),
                W("Clergy", 10)
            },
        };
        private static RacePreset Merfolk() => new RacePreset
        {
            variantName = "Merfolk",
            race = CharacterRace.Aquatic,
            variantWeight = 5,
            ages = new[]
            {
                W(AgeGroup.Young, 35),
                W(AgeGroup.Adult, 50),
                W(AgeGroup.Old, 15)
            },
            bodies = new[]
            {
                Body("Swimmer", 70, (9, 9), (10, 10), (7, 8), (4, 5), (2, 3), (0, 1)),
                Body("Sturdy", 30, (9, 10), (9, 10), (8, 9), (4, 4), (2, 2), (1, 1)),
            },
            headShapes = new[]
            {
                W(HeadShape.Oval, 50),
                W(HeadShape.Tapered, 30),
                W(HeadShape.Round, 20)
            },
            eyeOffsetChance = 10,
            eyeStyles = new[]
            {
                W(EyeStyle.Big, 45),
                W(EyeStyle.Normal, 55)
            },
            noses = new[]
            {
                W(NoseStyle.None, 70),
                W(NoseStyle.Button, 30)
            },
            ears = new[]
            {
                W(EarStyle.Fin, 100)
            },
            earSize = new IntRange(1, 3),
            eyebrowChance = 10,
            mouthChance = 15,
            features = new[]
            {
                F(FaceFeature.Gills, 70),
                F(FaceFeature.Spots, 35),
                F(FaceFeature.Earring, 20),
                F(FaceFeature.Tattoo, 10)
            },
            hairStyles = new[]
            {
                W(HairStyle.Long, 35),
                W(HairStyle.Wild, 15),
                W(HairStyle.Ponytail, 12),
                W(HairStyle.Bun, 8),
                W(HairStyle.Swept, 10),
                W(HairStyle.Crest, 15),
                W(HairStyle.Braids, 5),
            },
            beardChance = 10,
            beardStyles = new[]
            {
                W(BeardStyle.Short, 50),
                W(BeardStyle.Full, 50)
            },
            skinColors = new[]
            {
                C("#4FA3A5", 3),
                C("#4C8CC2", 2),
                C("#6BC0B5", 3),
                C("#5FA67D", 2),
                C("#A7D8D0", 2),
                C("#3E6E9E", 1)
            },
            hairColors = new[]
            {
                C("#4E7D3A", 3),
                C("#6B8F3D", 2),
                C("#2F7F78", 2),
                C("#E07A6A", 2),
                C("#7E5FB0", 2),
                C(White, 1),
                C("#2E3A5C", 2),
                C("#9FD8C8", 1),
            },
            eyeColors = new[]
            {
                C("#E8D24A", 2),
                C("#D9A030", 2),
                C("#2A2A3A", 2),
                C(EyeAmber, 1),
                C("#C8DCE8", 1)
            },
            markingColors = new[]
            {
                C("#E8826E", 3),
                C("#E8B84A", 2),
                C("#4FC3B5", 2),
                C("#9A7FD6", 2),
                C("#E99BB0", 2),
                C("#F0E6D0", 1)
            },
            outfitSchemes = new[]
            {
                W("Mariner", 70),
                W("Mystic", 20),
                W("Merchant", 10)
            },
        };
        private static RacePreset Fishfolk() => new RacePreset
        {
            variantName = "Fishfolk",
            race = CharacterRace.Aquatic,
            variantWeight = 3,
            ages = new[]
            {
                W(AgeGroup.Young, 30),
                W(AgeGroup.Adult, 55),
                W(AgeGroup.Old, 15)
            },
            bodies = new[]
            {
                Body("Stocky", 60, (10, 10), (9, 10), (8, 9), (4, 4), (1, 2), (1, 1), belly: (0, 1), lean: (0, 1)),
                Body("Lanky", 40, (9, 10), (9, 10), (7, 7), (4, 5), (2, 3), (0, 0), lean: (1, 1)),
            },
            headShapes = new[]
            {
                W(HeadShape.Round, 60),
                W(HeadShape.Tapered, 40)
            },
            eyeOffsetChance = 20,
            eyeStyles = new[]
            {
                W(EyeStyle.Big, 80),
                W(EyeStyle.Glowing, 20)
            },
            noses = new[]
            {
                W(NoseStyle.None, 100)
            },
            ears = new[]
            {
                W(EarStyle.Fin, 100)
            },
            earSize = new IntRange(2, 3),
            eyebrowChance = 0,
            mouthChance = 60,
            features = new[]
            {
                F(FaceFeature.Gills, 100),
                F(FaceFeature.Spots, 55),
                F(FaceFeature.Fangs, 20),
                F(FaceFeature.Earring, 10)
            },
            hairStyles = new[]
            {
                W(HairStyle.Crest, 70),
                W(HairStyle.Bald, 30)
            },
            beardChance = 0,
            skinColors = new[]
            {
                C("#6E8FA8", 2),
                C("#6F8F6A", 2),
                C("#3F7F80", 2),
                C("#5A6E9A", 2),
                C("#B8CFC0", 1)
            },
            hairColors = new[]
            {
                C("#2F7F78", 1)
            },
            eyeColors = new[]
            {
                C("#E8D24A", 2),
                C("#D9A030", 2),
                C(EyeOrange, 1),
                C("#E8E6C8", 1)
            },
            markingColors = new[]
            {
                C("#E8826E", 3),
                C("#E8B84A", 2),
                C("#4FC3B5", 2),
                C("#9A7FD6", 2),
                C(PaintRed, 1),
                C("#F0E6D0", 1)
            },
            outfitSchemes = new[]
            {
                W("Mariner", 60),
                W("Tattered", 20),
                W("Tribal", 20)
            },
        };

        // ---- Mutants (Wasteland set) ---------------------------------------------------------------
        // Generated in a role, mutants always carry at least the Mutated layer (see SpaceEmpireLibrary).

        /// <summary>Hulking, small-headed and thick-jawed, with sallow or grey-green hide.</summary>
        private static RacePreset Brute() => new RacePreset
        {
            variantName = "Brute",
            race = CharacterRace.Mutant,
            variantWeight = 5,
            ages = new[] { W(AgeGroup.Adult, 80), W(AgeGroup.Old, 20) },
            bodies = new[]
            {
                Body("Hulk", 65, (8, 9), (9, 9), (11, 12), (5, 6), (2, 3), (2, 2), belly: (0, 1)),
                Body("Hunched", 35, (8, 8), (9, 9), (10, 11), (5, 5), (2, 2), (2, 2), lean: (1, 2)),
            },
            headShapes = new[] { W(HeadShape.Jaw, 70), W(HeadShape.Square, 30) },
            eyeOffsetChance = 30,
            eyeStyles = new[] { W(EyeStyle.Narrow, 60), W(EyeStyle.Normal, 40) },
            noses = new[] { W(NoseStyle.Flat, 60), W(NoseStyle.Hole, 20), W(NoseStyle.None, 20) },
            ears = new[] { W(EarStyle.None, 50), W(EarStyle.Round, 35), W(EarStyle.Droopy, 15) },
            earSize = new IntRange(1, 1),
            eyebrowChance = 10,
            mouthChance = 25,
            features = new[]
            {
                F(FaceFeature.HeavyBrow, 70),
                F(FaceFeature.Scar, 45),
                F(FaceFeature.Warts, 35),
                F(FaceFeature.Fangs, 25),
                F(FaceFeature.Stitches, 20),
                F(FaceFeature.Spots, 20),
            },
            hairStyles = new[] { W(HairStyle.Bald, 60), W(HairStyle.Cropped, 20), W(HairStyle.Wild, 20) },
            beardChance = 10,
            beardStyles = new[] { W(BeardStyle.Stubble, 100) },
            skinColors = new[]
            {
                C("#B7A86A", 3),
                C("#8FA06A", 3),
                C("#A39A82", 2),
                C("#9AA89A", 2),
                C("#C2956E", 1),
            },
            hairColors = new[] { C(Black, 3), C(DarkBrown, 2), C(Grey, 1) },
            eyeColors = new[] { C(EyeYellow, 3), C(EyeRed, 2), C("#E8E6C8", 2), C(EyeAmber, 1) },
            markingColors = new[] { C("#6E5040", 2), C("#5A4A3A", 2) },
            outfitSchemes = new[] { W("Tattered", 70), W("Peasant", 30) },
        };

        /// <summary>Gaunt and radiation-scarred, thin hair, sunken nose; skin from ash grey to raw pink.</summary>
        private static RacePreset Husk() => new RacePreset
        {
            variantName = "Husk",
            race = CharacterRace.Mutant,
            variantWeight = 5,
            ages = new[] { W(AgeGroup.Adult, 55), W(AgeGroup.Old, 45) },
            bodies = new[]
            {
                Body("Gaunt", 70, (9, 9), (9, 10), (7, 7), (4, 5), (2, 3), (0, 1), lean: (0, 1)),
                Body("Stooped", 30, (9, 9), (9, 9), (7, 8), (4, 4), (2, 2), (0, 0), lean: (1, 2)),
            },
            headShapes = new[] { W(HeadShape.Tapered, 45), W(HeadShape.Oval, 40), W(HeadShape.Round, 15) },
            eyeOffsetChance = 20,
            eyeStyles = new[] { W(EyeStyle.Normal, 40), W(EyeStyle.Glowing, 25), W(EyeStyle.Big, 20), W(EyeStyle.Narrow, 15) },
            noses = new[] { W(NoseStyle.Hole, 55), W(NoseStyle.None, 30), W(NoseStyle.Button, 15) },
            ears = new[] { W(EarStyle.None, 45), W(EarStyle.Round, 40), W(EarStyle.Pointed, 15) },
            earSize = new IntRange(1, 1),
            eyebrowChance = 5,
            mouthChance = 45,
            features = new[]
            {
                F(FaceFeature.Grin, 30),
                F(FaceFeature.Spots, 45),
                F(FaceFeature.Scar, 30),
                F(FaceFeature.Stitches, 15),
                F(FaceFeature.Eyepatch, 8),
            },
            hairStyles = new[] { W(HairStyle.Wild, 35), W(HairStyle.Bald, 35), W(HairStyle.Long, 15), W(HairStyle.Swept, 15) },
            beardChance = 10,
            beardStyles = new[] { W(BeardStyle.Stubble, 70), W(BeardStyle.Long, 30) },
            skinColors = new[]
            {
                C("#B49A8A", 3),
                C("#A8A096", 3),
                C("#C79C8E", 2),
                C("#9C8C7A", 2),
                C("#8E9686", 1),
            },
            hairColors = new[] { C(Grey, 3), C(White, 2), C(Black, 2), C(Ash, 1) },
            eyeColors = new[] { C("#E8E6C8", 3), C(EyeYellow, 2), C("#B8E070", 2), C(EyeGrey, 1) },
            markingColors = new[] { C("#7A4A44", 2), C("#5E4A5A", 2) },
            outfitSchemes = new[] { W("Tattered", 80), W("Peasant", 20) },
        };

        // ---- Aliens (Space Empire) ----------------------------------------------------------------------------------
        // Alien features (antennae, mandibles, tentacles, shards, whiskers, frills) are ordinary face features, so any
        // race can borrow them and these presets can be edited like every other.

        /// <summary>Big domed head, large black almond eyes, small body, grey skin.</summary>
        private static RacePreset Greyling() => new RacePreset
        {
            variantName = "Greyling",
            race = CharacterRace.Alien,
            variantWeight = 10,
            ages = new[] { W(AgeGroup.Adult, 80), W(AgeGroup.Old, 20) },
            bodies = new[]
            {
                Body("Slight", 70, (11, 12), (11, 12), (6, 7), (3, 4), (2, 3), (0, 0)),
                Body("Tall", 30, (10, 11), (11, 12), (6, 7), (4, 5), (3, 4), (0, 0)),
            },
            headShapes = new[] { W(HeadShape.Dome, 100) },
            eyeOffsetChance = 0,
            eyeStyles = new[] { W(EyeStyle.Almond, 100) },
            noses = new[] { W(NoseStyle.None, 70), W(NoseStyle.Button, 30) },
            ears = new[] { W(EarStyle.None, 100) },
            earSize = new IntRange(1, 1),
            eyebrowChance = 0,
            mouthChance = 15,
            features = new[] { F(FaceFeature.Spots, 10) },
            hairStyles = new[] { W(HairStyle.Bald, 100) },
            beardChance = 0,
            beardStyles = new[] { W(BeardStyle.None, 100) },
            skinColors = new[] { C("#A8B0B4", 3), C("#9AA89C", 2), C("#B4AEC2", 2), C("#8E9AA6", 2), C("#C2C6BE", 1) },
            hairColors = new[] { C(Grey, 1) },
            eyeColors = new[] { C("#16161E", 4), C("#1E2A26", 1) },
            markingColors = new[] { C("#6E7A86", 2), C("#7A6E8E", 1) },
            outfitSchemes = new[] { W("Peasant", 100) },
        };

        /// <summary>Scaled reptilian: frill, heavy brow, slit-yellow eyes, greens and browns.</summary>
        private static RacePreset Saurian() => new RacePreset
        {
            variantName = "Saurian",
            race = CharacterRace.Alien,
            variantWeight = 10,
            ages = new[] { W(AgeGroup.Young, 20), W(AgeGroup.Adult, 65), W(AgeGroup.Old, 15) },
            bodies = new[]
            {
                Body("Hunter", 60, (9, 10), (9, 10), (8, 10), (4, 5), (2, 3), (1, 2), lean: (0, 1)),
                Body("Hulking", 40, (10, 10), (9, 10), (10, 11), (5, 5), (2, 2), (2, 2), lean: (1, 1)),
            },
            headShapes = new[] { W(HeadShape.Jaw, 50), W(HeadShape.Tapered, 50) },
            eyeOffsetChance = 20,
            eyeStyles = new[] { W(EyeStyle.Narrow, 60), W(EyeStyle.Glowing, 20), W(EyeStyle.Normal, 20) },
            noses = new[] { W(NoseStyle.Flat, 50), W(NoseStyle.None, 50) },
            ears = new[] { W(EarStyle.None, 80), W(EarStyle.Fin, 20) },
            earSize = new IntRange(1, 2),
            eyebrowChance = 0,
            mouthChance = 40,
            features = new[] { F(FaceFeature.Frill, 65), F(FaceFeature.HeavyBrow, 60), F(FaceFeature.Spots, 45), F(FaceFeature.Fangs, 35), F(FaceFeature.Scar, 20) },
            hairStyles = new[] { W(HairStyle.Bald, 70), W(HairStyle.Crest, 30) },
            beardChance = 0,
            beardStyles = new[] { W(BeardStyle.None, 100) },
            skinColors = new[] { C("#5E8A4A", 3), C("#7A9A52", 2), C("#8A7A4A", 2), C("#4E7A6A", 2), C("#9A5A3E", 1) },
            hairColors = new[] { C("#C2413A", 2), C("#D8A23A", 2), C("#3E6FB0", 1) },
            eyeColors = new[] { C(EyeYellow, 4), C(EyeOrange, 2), C(EyeRed, 1) },
            markingColors = new[] { C("#C2413A", 2), C("#D8A23A", 2), C("#2E4A3A", 2), C("#E8E0B0", 1) },
            outfitSchemes = new[] { W("Tribal", 100) },
        };

        /// <summary>Chitin-skinned with antennae, mandibles and faceted compound eyes.</summary>
        private static RacePreset Insectoid() => new RacePreset
        {
            variantName = "Insectoid",
            race = CharacterRace.Alien,
            variantWeight = 8,
            ages = new[] { W(AgeGroup.Adult, 100) },
            bodies = new[]
            {
                Body("Drone", 60, (8, 9), (9, 10), (7, 8), (4, 5), (3, 4), (0, 1)),
                Body("Soldier", 40, (9, 10), (9, 10), (9, 10), (5, 5), (2, 3), (1, 2)),
            },
            headShapes = new[] { W(HeadShape.Tapered, 60), W(HeadShape.Round, 40) },
            eyeOffsetChance = 0,
            eyeStyles = new[] { W(EyeStyle.Compound, 100) },
            noses = new[] { W(NoseStyle.None, 100) },
            ears = new[] { W(EarStyle.None, 100) },
            earSize = new IntRange(1, 1),
            eyebrowChance = 0,
            mouthChance = 0,
            features = new[] { F(FaceFeature.Antennae, 90), F(FaceFeature.Mandibles, 85), F(FaceFeature.Spots, 25) },
            hairStyles = new[] { W(HairStyle.Bald, 100) },
            beardChance = 0,
            beardStyles = new[] { W(BeardStyle.None, 100) },
            skinColors = new[] { C("#3E5A3A", 2), C("#5A3E2E", 2), C("#4A3A5E", 2), C("#2E4A5A", 2), C("#8A6A2E", 1) },
            hairColors = new[] { C(Black, 1) },
            eyeColors = new[] { C("#C83A3A", 2), C("#3AC88A", 2), C("#E8C23A", 2), C("#3A8AE8", 1) },
            markingColors = new[] { C("#E8C23A", 2), C("#2E2A33", 2), C("#C8E87A", 1) },
            outfitSchemes = new[] { W("Tribal", 100) },
        };

        /// <summary>Soft-skinned with face tentacles and big eyes; violet, teal and coral tones.</summary>
        private static RacePreset Cephalid() => new RacePreset
        {
            variantName = "Cephalid",
            race = CharacterRace.Alien,
            variantWeight = 8,
            ages = new[] { W(AgeGroup.Young, 20), W(AgeGroup.Adult, 60), W(AgeGroup.Old, 20) },
            bodies = new[]
            {
                Body("Scholar", 60, (10, 11), (10, 11), (7, 8), (4, 4), (2, 2), (0, 1)),
                Body("Broad", 40, (10, 11), (10, 10), (9, 10), (4, 5), (2, 2), (1, 1)),
            },
            headShapes = new[] { W(HeadShape.Dome, 50), W(HeadShape.Round, 50) },
            eyeOffsetChance = 10,
            eyeStyles = new[] { W(EyeStyle.Big, 60), W(EyeStyle.Normal, 25), W(EyeStyle.Glowing, 15) },
            noses = new[] { W(NoseStyle.None, 100) },
            ears = new[] { W(EarStyle.None, 70), W(EarStyle.Fin, 30) },
            earSize = new IntRange(1, 2),
            eyebrowChance = 0,
            mouthChance = 0,
            features = new[] { F(FaceFeature.Tentacles, 95), F(FaceFeature.Spots, 55), F(FaceFeature.Gills, 25) },
            hairStyles = new[] { W(HairStyle.Bald, 100) },
            beardChance = 0,
            beardStyles = new[] { W(BeardStyle.None, 100) },
            skinColors = new[] { C("#8A6AA8", 3), C("#5A9A9A", 2), C("#C87A7A", 2), C("#6A7AB8", 2), C("#A8A07A", 1) },
            hairColors = new[] { C(Black, 1) },
            eyeColors = new[] { C(EyeYellow, 2), C("#2E2A33", 2), C(EyeOrange, 1), C("#7AE0FF", 1) },
            markingColors = new[] { C("#E8D0F0", 2), C("#2E3A5A", 2), C("#F0A0A0", 1) },
            outfitSchemes = new[] { W("Mariner", 100) },
        };

        /// <summary>Feline: tall pointed ears, whiskers, fur colours, manes.</summary>
        private static RacePreset Felid() => new RacePreset
        {
            variantName = "Felid",
            race = CharacterRace.Alien,
            variantWeight = 10,
            ages = new[] { W(AgeGroup.Young, 30), W(AgeGroup.Adult, 55), W(AgeGroup.Old, 15) },
            bodies = new[]
            {
                Body("Lithe", 65, (9, 10), (9, 10), (7, 8), (4, 5), (2, 3), (0, 1)),
                Body("Prowler", 35, (9, 10), (9, 10), (8, 9), (4, 5), (2, 3), (1, 2)),
            },
            headShapes = new[] { W(HeadShape.Round, 50), W(HeadShape.Tapered, 30), W(HeadShape.Oval, 20) },
            eyeOffsetChance = 10,
            eyeStyles = new[] { W(EyeStyle.Big, 45), W(EyeStyle.Narrow, 35), W(EyeStyle.Normal, 20) },
            noses = new[] { W(NoseStyle.Button, 100) },
            ears = new[] { W(EarStyle.Pointed, 70), W(EarStyle.Long, 30) },
            earSize = new IntRange(2, 3),
            eyebrowChance = 0,
            mouthChance = 20,
            features = new[] { F(FaceFeature.Whiskers, 90), F(FaceFeature.Spots, 30), F(FaceFeature.Fangs, 25), F(FaceFeature.WarPaint, 15) },
            hairStyles = new[] { W(HairStyle.Wild, 30), W(HairStyle.Swept, 25), W(HairStyle.Mohawk, 20), W(HairStyle.Long, 15), W(HairStyle.Cropped, 10) },
            beardChance = 0,
            beardStyles = new[] { W(BeardStyle.None, 100) },
            skinColors = new[] { C("#C8964E", 3), C("#A87A4A", 2), C("#8A8A8A", 2), C("#3E3A3A", 1), C("#E0D0B8", 2), C("#C86A3A", 1) },
            hairColors = new[] { C("#E0C090", 2), C(Black, 2), C("#8A5A3A", 2), C(White, 1), C(Copper, 1) },
            eyeColors = new[] { C(EyeGreen, 3), C(EyeAmber, 3), C(EyeYellow, 2), C(EyeBlue, 1) },
            markingColors = new[] { C("#3E2E26", 3), C("#E8E0D0", 1), C("#5A4A3A", 2) },
            outfitSchemes = new[] { W("Tribal", 50), W("Peasant", 50) },
        };

        /// <summary>Living stone: square heads, glowing eyes and crystal shards in vivid colours.</summary>
        private static RacePreset Lithoid() => new RacePreset
        {
            variantName = "Lithoid",
            race = CharacterRace.Alien,
            variantWeight = 6,
            ages = new[] { W(AgeGroup.Adult, 60), W(AgeGroup.Old, 40) },
            bodies = new[]
            {
                Body("Monolith", 70, (9, 10), (9, 10), (10, 12), (5, 6), (2, 2), (2, 2)),
                Body("Shard", 30, (9, 9), (10, 11), (8, 9), (5, 5), (2, 3), (1, 2)),
            },
            headShapes = new[] { W(HeadShape.Square, 80), W(HeadShape.Jaw, 20) },
            eyeOffsetChance = 0,
            eyeStyles = new[] { W(EyeStyle.Glowing, 80), W(EyeStyle.Narrow, 20) },
            noses = new[] { W(NoseStyle.None, 70), W(NoseStyle.Flat, 30) },
            ears = new[] { W(EarStyle.None, 100) },
            earSize = new IntRange(1, 1),
            eyebrowChance = 0,
            mouthChance = 20,
            features = new[] { F(FaceFeature.Shards, 95), F(FaceFeature.HeavyBrow, 70), F(FaceFeature.Spots, 30) },
            hairStyles = new[] { W(HairStyle.Bald, 100) },
            beardChance = 0,
            beardStyles = new[] { W(BeardStyle.None, 100) },
            skinColors = new[] { C("#7A7E86", 3), C("#6A6458", 2), C("#5A6A7A", 2), C("#8A7A6E", 2), C("#4E5258", 1) },
            hairColors = new[] { C(Grey, 1) },
            eyeColors = new[] { C("#7AE0FF", 3), C("#FF7AD0", 2), C(EyeOrange, 2), C("#9DFF7A", 1) },
            markingColors = new[] { C("#7AE0FF", 3), C("#E07AFF", 2), C("#FFC04D", 2), C("#9DFF7A", 1) },
            outfitSchemes = new[] { W("Peasant", 100) },
        };
    }
}
