// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    public enum AgeGroup
    {
        Young,
        Adult,
        Old
    }

    /// <summary>A value with a relative weight. Weight 0 disables the option.</summary>
    [Serializable]
    public struct Weighted<T>
    {
        public T value;
        [ForgeRange(0, 100)]
        public int weight;
        public Weighted(T value, int weight)
        {
            this.value = value;
            this.weight = weight;
        }
    }

    /// <summary>Inclusive integer range; the generator picks uniformly inside it.</summary>
    [Serializable]
    public struct IntRange
    {
        public int min;
        public int max;
        public IntRange(int min, int max)
        {
            this.min = min;
            this.max = max;
        }

        /// <summary>Always consumes exactly one random number, so editing one range never shifts the others.</summary>
        public int Pick(ForgeRandom rng)
        {
            int lo = Math.Min(min, max), hi = Math.Max(min, max);
            return rng.Range(lo, hi);
        }
    }

    /// <summary>Probability (percent) that a generated character gets a face feature.</summary>
    [Serializable]
    public struct FeatureChance
    {
        public FaceFeature feature;
        [ForgeRange(0, 100)]
        public int chance;
        public FeatureChance(FaceFeature feature, int chance)
        {
            this.feature = feature;
            this.chance = chance;
        }
    }

    /// <summary>A body type: ranges for every anatomy measurement, picked by weight.</summary>
    [Serializable]
    public class BodyTemplate
    {
        public string name = "Average";
        [ForgeRange(0, 100)]
        public int weight = 10;
        public IntRange headWidth = new IntRange(9, 9);
        public IntRange headHeight = new IntRange(9, 10);
        public IntRange torsoWidth = new IntRange(8, 8);
        public IntRange torsoHeight = new IntRange(4, 4);
        public IntRange legLength = new IntRange(2, 2);
        public IntRange legWidth = new IntRange(2, 2);
        public IntRange belly = new IntRange(0, 0);
        public IntRange musculature = new IntRange(0, 0);
        public IntRange headLean = new IntRange(0, 0);
        public BodyTemplate()
        {
        }

        public BodyTemplate(string name, int weight)
        {
            this.name = name;
            this.weight = weight;
        }

        public BodyTemplate Clone() => (BodyTemplate)MemberwiseClone();
    }

    /// <summary>
    /// A race or race variant as pure data: weighted tables and ranges the generator draws from. Races are not
    /// rendering systems - a preset only chooses parameters of a <see cref = "CharacterDefinition"/>, and every
    /// race is drawn by the same renderer. Built-in presets live in <see cref = "RaceLibrary"/>; custom ones can
    /// be made in code or as RacePresetAsset files in Unity.
    /// </summary>
    [Serializable]
    public class RacePreset
    {
        public string variantName = "Custom";
        public CharacterRace race = CharacterRace.Human;
        /// <summary>Relative chance of this variant when generating by race (Human vs High Elf).</summary>
        [ForgeRange(0, 100)]
        public int variantWeight = 10;
        [ForgeHeader("Age")]
        public Weighted<AgeGroup>[] ages = new Weighted<AgeGroup>[0];
        [ForgeHeader("Body")]
        public BodyTemplate[] bodies = new BodyTemplate[0];
        public Weighted<HeadShape>[] headShapes = new Weighted<HeadShape>[0];
        /// <summary>Chance (percent) that the eyes sit one row higher or lower than usual.</summary>
        [ForgeRange(0, 100)]
        public int eyeOffsetChance = 15;
        [ForgeHeader("Face")]
        public Weighted<EyeStyle>[] eyeStyles = new Weighted<EyeStyle>[0];
        public Weighted<NoseStyle>[] noses = new Weighted<NoseStyle>[0];
        public Weighted<EarStyle>[] ears = new Weighted<EarStyle>[0];
        public IntRange earSize = new IntRange(1, 1);
        [ForgeRange(0, 100)]
        public int eyebrowChance = 30;
        [ForgeRange(0, 100)]
        public int mouthChance = 20;
        public FeatureChance[] features = new FeatureChance[0];
        [ForgeHeader("Hair")]
        public Weighted<HairStyle>[] hairStyles = new Weighted<HairStyle>[0];
        /// <summary>Styles for old characters. Empty = same as <see cref = "hairStyles"/>.</summary>
        public Weighted<HairStyle>[] elderHairStyles = new Weighted<HairStyle>[0];
        /// <summary>Beard chance for adults (percent). Young characters get a third of it, old ones half again more.</summary>
        [ForgeRange(0, 100)]
        public int beardChance = 0;
        public Weighted<BeardStyle>[] beardStyles = new Weighted<BeardStyle>[0];
        [ForgeHeader("Colours")]
        public Weighted<PixelColor>[] skinColors = new Weighted<PixelColor>[0];
        public Weighted<PixelColor>[] hairColors = new Weighted<PixelColor>[0];
        /// <summary>Hair colours of old characters (grey, white...). Empty = no greying.</summary>
        public Weighted<PixelColor>[] elderHairColors = new Weighted<PixelColor>[0];
        /// <summary>Chance (percent) that an old character uses <see cref = "elderHairColors"/>.</summary>
        [ForgeRange(0, 100)]
        public int greyingChance = 80;
        public Weighted<PixelColor>[] eyeColors = new Weighted<PixelColor>[0];
        /// <summary>War paint, tattoos, spots, fins and crests.</summary>
        public Weighted<PixelColor>[] markingColors = new Weighted<PixelColor>[0];
        /// <summary>Names of costume schemes from <see cref = "PaletteLibrary.Schemes"/> with weights.</summary>
        [ForgeHeader("Outfit")]
        public Weighted<string>[] outfitSchemes = new Weighted<string>[0];
        /// <summary>Deep copy, safe to edit without touching the original.</summary>
        public RacePreset Clone()
        {
            var copy = (RacePreset)MemberwiseClone();
            copy.ages = Copy(ages);
            copy.bodies = new BodyTemplate[bodies?.Length ?? 0];
            for (int i = 0; i < copy.bodies.Length; i++)
                copy.bodies[i] = bodies[i]?.Clone() ?? new BodyTemplate();
            copy.headShapes = Copy(headShapes);
            copy.eyeStyles = Copy(eyeStyles);
            copy.noses = Copy(noses);
            copy.ears = Copy(ears);
            copy.features = Copy(features);
            copy.hairStyles = Copy(hairStyles);
            copy.elderHairStyles = Copy(elderHairStyles);
            copy.beardStyles = Copy(beardStyles);
            copy.skinColors = Copy(skinColors);
            copy.hairColors = Copy(hairColors);
            copy.elderHairColors = Copy(elderHairColors);
            copy.eyeColors = Copy(eyeColors);
            copy.markingColors = Copy(markingColors);
            copy.outfitSchemes = Copy(outfitSchemes);
            return copy;
        }

        private static T[] Copy<T>(T[] source) => source == null ? new T[0] : (T[])source.Clone();
    }
}
