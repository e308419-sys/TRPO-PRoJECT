// Copyright (c) 2026 Lucasoft Arts.
namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Turns a seed into a complete <see cref = "CharacterDefinition"/> (human archetype).
    /// Each feature uses its own random stream, so the same seed always yields the same character and
    /// future features cannot reshuffle existing seeds. The generator only chooses parameters; drawing is
    /// done by <see cref = "CharacterRenderer"/>, so every generated value can be edited afterwards.
    /// </summary>
    public static class LegacyCharacterGenerator
    {
        private enum BodyType
        {
            Slim,
            Average,
            Stocky,
            Heavy
        }

        private enum Age
        {
            Young,
            Adult,
            Old
        }

        public static CharacterDefinition Generate(int seed)
        {
            var definition = new CharacterDefinition
            {
                displayName = "Human " + seed,
                variationSeed = seed,
            };
            Age age = (Age)ForgeRandom.ForFeature(seed, "age").PickWeighted(new[] { 30, 50, 20 });
            GenerateAnatomy(definition.anatomy, ForgeRandom.ForFeature(seed, "anatomy"));
            GenerateLook(definition.appearance, age, ForgeRandom.ForFeature(seed, "look"));
            GenerateOutfit(definition.outfit, definition.appearance, ForgeRandom.ForFeature(seed, "outfit"));
            definition.Clamp();
            return definition;
        }

        private static void GenerateAnatomy(AnatomyParameters a, ForgeRandom rng)
        {
            var body = (BodyType)rng.PickWeighted(new[] { 25, 45, 20, 10 });
            a.headWidth = 9;
            a.headHeight = rng.Range(9, 10);
            a.legWidth = 2;
            a.legLength = rng.PickWeighted(new[] { 0, 15, 70, 15 });
            a.eyeOffset = rng.Chance(85) ? 0 : (rng.Chance(50) ? -1 : 1);
            a.belly = 0;
            switch (body)
            {
                case BodyType.Slim:
                    a.torsoWidth = 7;
                    a.torsoHeight = rng.Range(4, 5);
                    a.musculature = 0;
                    break;
                case BodyType.Average:
                    a.torsoWidth = 8;
                    a.torsoHeight = 4;
                    a.musculature = rng.Chance(70) ? 0 : 1;
                    break;
                case BodyType.Stocky:
                    a.headWidth = rng.Range(9, 10);
                    a.headHeight = 9;
                    a.torsoWidth = 9;
                    a.torsoHeight = 4;
                    a.musculature = rng.Chance(50) ? 1 : 2;
                    a.belly = rng.Chance(30) ? 1 : 0;
                    break;
                case BodyType.Heavy:
                    a.headHeight = 9;
                    a.torsoWidth = rng.Range(9, 10);
                    a.torsoHeight = rng.Range(4, 5);
                    a.musculature = 1;
                    a.belly = rng.Range(2, 3);
                    a.legLength = rng.Range(1, 2);
                    break;
            }
        }

        private static void GenerateLook(AppearanceParameters look, Age age, ForgeRandom rng)
        {
            look.skinColor = rng.Pick(LegacyPaletteLibrary.Skin).Color;
            look.eyeColor = rng.Pick(LegacyPaletteLibrary.Eyes).Color;
            // Hair colour (indices follow LegacyPaletteLibrary.Hair).
            int[] hairColorWeights = age == Age.Old ? new[]
            {
                2,
                2,
                1,
                1,
                1,
                1,
                1,
                2,
                18,
                40,
                31
            }

            : new[]
            {
                14,
                18,
                16,
                12,
                7,
                7,
                8,
                10,
                5,
                2,
                1
            };
            look.hairColor = LegacyPaletteLibrary.Hair[rng.PickWeighted(hairColorWeights)].Color;
            look.beardColor = look.hairColor;
            // Hair style: Bald, Cropped, Swept, Bowl, Long, Ponytail, Bun, Spiky, Curly.
            int[] styleWeights = age == Age.Old ? new[]
            {
                30,
                15,
                10,
                5,
                20,
                5,
                10,
                0,
                5
            }

            : new[]
            {
                5,
                16,
                20,
                10,
                16,
                10,
                8,
                8,
                7
            };
            look.hairStyle = (HairStyle)rng.PickWeighted(styleWeights);
            // Beard: None, Stubble, Mustache, Goatee, Short, Full, Long.
            int beardChance = age == Age.Young ? 15 : age == Age.Adult ? 45 : 65;
            if (rng.Chance(beardChance))
            {
                int[] beardWeights = age == Age.Old ? new[]
                {
                    0,
                    5,
                    10,
                    5,
                    15,
                    30,
                    35
                }

                : new[]
                {
                    0,
                    15,
                    15,
                    10,
                    20,
                    25,
                    15
                };
                look.beardStyle = (BeardStyle)rng.PickWeighted(beardWeights);
            }
            else
            {
                look.beardStyle = BeardStyle.None;
            }

            look.eyebrows = rng.Chance(age == Age.Old ? 50 : 30);
            look.mouth = rng.Chance(20);
        }

        private static void GenerateOutfit(OutfitParameters outfit, AppearanceParameters look, ForgeRandom rng)
        {
            LegacyOutfitScheme scheme = rng.Pick(LegacyPaletteLibrary.Schemes);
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
    }
}
