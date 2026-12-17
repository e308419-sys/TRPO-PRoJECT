// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>Apply a generated race's anatomy/look while keeping the existing character's name, outfit, equipment, gear quality, prostheses, mutations and space layer (faction, frame, life support, lights).</summary>
    public static class RaceChange
    {
        public static CharacterDefinition Apply(CharacterDefinition source, CharacterDefinition generated)
        {
            if (source == null || generated == null)
                throw new ArgumentNullException();
            var d = generated.Clone();
            d.displayName = source.displayName;
            d.facing = source.facing;
            d.role = source.role;
            d.outfit = (source.outfit ?? new OutfitParameters()).Clone();
            d.equipment = (source.equipment ?? new EquipmentParameters()).Clone();
            d.prosthetics = (source.prosthetics ?? new ProstheticParameters()).Clone();
            d.mutations = (source.mutations ?? new MutationParameters()).Clone();
            d.quality = (source.quality ?? new GearQualitySet()).Clone();
            d.glow = (source.glow ?? new GlowParameters()).Clone();
            d.themes = new System.Collections.Generic.List<ThemeData>();
            if (source.themes != null)
                foreach (var t in source.themes)
                    if (t != null) d.themes.Add(t.CloneTheme());
            d.zombie = (source.zombie ?? new ZombieParameters()).Clone();
            return d;
        }
    }
}
