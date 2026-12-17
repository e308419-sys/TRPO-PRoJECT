// Copyright (c) 2026 Lucasoft Arts.
namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Runtime entry point. Works in builds (no UnityEditor dependency).
    /// <code>
    /// var character = CharacterForge.Generate(race: CharacterRace.Human, seed: 12345);
    /// spriteRenderer.sprite = character.GetSprite(pixelsPerUnit: 16);
    ///
    /// character.Definition.appearance.earStyle = EarStyle.Long;   // edit any parameter...
    /// character.Rebuild();                                       // ...same sprite, new pixels
    ///
    /// string json = character.ToJson();                           // save; ForgeCharacter.FromJson restores it exactly
    /// var custom = CharacterForge.Generate(myRacePresetAsset.preset, seed: 7);   // custom races
    /// </code>
    /// </summary>
    public static class CharacterForge
    {
        /// <summary>A human from a seed. Same seed, same character, on every platform.</summary>
        public static ForgeCharacter Generate(int seed, StyleProfile style = null)
        {
            return new ForgeCharacter(CharacterGenerator.Generate(seed), style);
        }

        /// <summary>A character of a built-in race. The seed also picks the variant (Human).</summary>
        public static ForgeCharacter Generate(CharacterRace race, int seed, StyleProfile style = null)
        {
            return new ForgeCharacter(CharacterGenerator.Generate(race, seed), style);
        }

        /// <summary>A character from any race preset: a built-in copy, a RacePresetAsset's preset or one made in code.</summary>
        public static ForgeCharacter Generate(RacePreset preset, int seed, StyleProfile style = null)
        {
            return new ForgeCharacter(CharacterGenerator.Generate(preset, seed), style);
        }

        /// <summary>Wraps an existing (e.g. loaded or hand-edited) definition. The definition is copied.</summary>
        public static ForgeCharacter Create(CharacterDefinition definition, StyleProfile style = null)
        {
            return new ForgeCharacter(definition.Clone(), style);
        }

        /// <summary>Only the parameters, without drawing anything.</summary>
        public static CharacterDefinition GenerateDefinition(int seed) => CharacterGenerator.Generate(seed);
        /// <summary>Only the parameters of a character of the given race.</summary>
        public static CharacterDefinition GenerateDefinition(CharacterRace race, int seed) => CharacterGenerator.Generate(race, seed);
        /// <summary>Only the pixels, without creating Unity objects (safe on worker threads).</summary>
        public static PixelImage RenderImage(CharacterDefinition definition, StyleProfile style = null)
        {
            return CharacterRenderer.Render(definition, style);
        }
    }
}
