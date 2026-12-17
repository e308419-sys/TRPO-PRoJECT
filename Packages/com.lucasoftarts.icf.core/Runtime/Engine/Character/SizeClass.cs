// Copyright (c) 2026 Lucasoft Arts.
namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// How big a body is, at the same pixel size. Characters are never scaled: a larger class is a larger sprite with
    /// more pixels, on the same pixels-per-unit, so a Large character is about 1.5 times as tall in the scene.
    /// </summary>
    public enum SizeClass
    {
        /// <summary>Organic bodies of every race (about 16-24 px tall).</summary>
        Normal,
        /// <summary>About 1.5x: power armour and giants (about 27-33 px tall).</summary>
        Large,
        /// <summary>About 2x: walkers and mechs (<see cref = "ArmorFrame.Mech"/>), on a bigger canvas.</summary>
        Huge,
        /// <summary>About 0.75x: sidekicks and tiny heroes (about 12-16 px tall, <see cref = "ArmorFrame.Small"/>).</summary>
        Small
    }

    public static class SizeClasses
    {
        /// <summary>Motion scale of a size class (stride, swing and reach offsets).</summary>
        public static float Scale(SizeClass size) => size == SizeClass.Large ? 1.5f : size == SizeClass.Huge ? 2f : size == SizeClass.Small ? 0.75f : 1f;

        /// <summary>The size class a definition renders at (power armour and giants are Large, the small frame Small, mechs Huge).</summary>
        public static SizeClass Of(CharacterDefinition definition)
        {
            var f = definition != null ? ForgeLayers.Frame(definition) : ArmorFrame.None;
            return f == ArmorFrame.PowerArmor || f == ArmorFrame.Giant ? SizeClass.Large : f == ArmorFrame.Small ? SizeClass.Small : f == ArmorFrame.Mech || f == ArmorFrame.Mount ? SizeClass.Huge : SizeClass.Normal;
        }
    }
}
