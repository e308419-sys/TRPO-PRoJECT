// Copyright (c) 2026 Lucasoft Arts.
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// A saved character definition. The definition itself is plain serializable data, so it can also be
    /// stored as JSON (<see cref = "ForgeCharacter.ToJson"/>) without any asset.
    /// Create via Assets > Create > 2D Infinite Character Forge Core > Character Preset, or "Save Preset" in the
    /// 2D Infinite Character Forge Core window.
    /// </summary>
    [CreateAssetMenu(fileName = "PixelCharacterPreset", menuName = "2D Infinite Character Forge Core/Character Preset", order = 1)]
    public sealed class CharacterPresetAsset : ScriptableObject
    {
        public CharacterDefinition definition = new CharacterDefinition();
        private void OnValidate()
        {
            if (definition == null)
                definition = new CharacterDefinition();
            definition.Clamp();
        }
    }
}
