// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Linq;
using UnityEditor;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>
    /// A theme pack's part of the Forge window: its generation choices, its character generator, its section in the
    /// parameter column and what it adds to a scene object. Subclasses in any editor assembly are found automatically
    /// and appear in the window's Theme popup; the window keeps the chosen instance (and its settings) serialized.
    /// </summary>
    [Serializable]
    public abstract class ForgeThemeEditor
    {
        /// <summary>The name in the Theme popup.</summary>
        public abstract string Name { get; }

        /// <summary>Draws the theme's generation choices as toolbar rows. Returns true when they changed (the window regenerates).</summary>
        public virtual bool DrawGenerationBar() => false;

        /// <summary>
        /// The theme's character for a seed. <paramref name = "preset"/> is the window's chosen race variant or custom
        /// preset, null for "any variant of <paramref name = "race"/>".
        /// </summary>
        public abstract CharacterDefinition Generate(RacePreset preset, CharacterRace race, int seed);

        /// <summary>Puts the theme's example gear on the character (the window's Example Gear button).</summary>
        public virtual void ApplyExampleGear(CharacterDefinition d, int seed)
        {
        }

        /// <summary>
        /// Draws the theme's section in the parameter column. <paramref name = "modify"/> applies a button's change to the
        /// definition with undo and redraws.
        /// </summary>
        public virtual void DrawSection(CharacterDefinition d, int seed, Action<string, Action<CharacterDefinition>> modify)
        {
        }

        /// <summary>Called after the window applied its character to a scene view (Apply To Selected, Create In Scene).</summary>
        public virtual void ApplyToView(PixelCharacterView view)
        {
        }

        /// <summary>
        /// The assembly whose gear constants the window's popups list while this theme is chosen. By convention the theme's
        /// editor assembly name with Runtime in place of Editor.
        /// </summary>
        public virtual string KindAssembly
        {
            get
            {
                string name = GetType().Assembly.GetName().Name;
                return name.EndsWith(".Editor") ? name.Substring(0, name.Length - 7) + ".Runtime" : name;
            }
        }

        /// <summary>Every theme editor type in the project.</summary>
        public static Type[] Types => TypeCache.GetTypesDerivedFrom<ForgeThemeEditor>().Where(t => !t.IsAbstract).OrderBy(t => t.Name).ToArray();
    }
}
