// Copyright (c) 2026 Lucasoft Arts.
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// A custom race as an asset: weighted tables for body, face, ears, hair, colours and costumes.
    /// Create via Assets > Create > 2D Infinite Character Forge Core > Race Preset (starts as a copy of the Human preset),
    /// or "Customize..." in the 2D Infinite Character Forge Core window. The inspector shows a live preview.
    /// Generate characters with <c>CharacterForge.Generate(asset.preset, seed)</c>.
    /// </summary>
    [CreateAssetMenu(fileName = "PixelRacePreset", menuName = "2D Infinite Character Forge Core/Race Preset", order = 2)]
    public sealed class RacePresetAsset : ScriptableObject
    {
        public RacePreset preset = RaceLibrary.Find("Human");
        private void OnValidate()
        {
            if (preset == null)
                preset = RaceLibrary.Find("Human");
        }
    }
}
