// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Collections.Generic;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// A theme as the in-game character creator sees it: its roles and its generator. The creator samples the
    /// generator to learn which outfits and weapons belong to the theme, so no kind ranges are needed here.
    /// </summary>
    public sealed class CreatorTheme
    {
        public readonly string Name;
        /// <summary>Role enum values as ints, in enum order.</summary>
        public readonly int[] Roles;
        public readonly string[] RoleNames;
        /// <summary>role, race (null: the role's own pick), seed.</summary>
        public readonly Func<int, CharacterRace?, int, CharacterDefinition> Generate;

        public CreatorTheme(string name, int[] roles, string[] roleNames, Func<int, CharacterRace?, int, CharacterDefinition> generate)
        {
            Name = name;
            Roles = roles;
            RoleNames = roleNames;
            Generate = generate;
        }

        /// <summary>"CorporateAgent" → "Corporate Agent".</summary>
        public static string Spaced(string pascal)
        {
            var s = new System.Text.StringBuilder(pascal.Length + 4);
            for (int i = 0; i < pascal.Length; i++)
            {
                if (i > 0 && char.IsUpper(pascal[i]) && !char.IsUpper(pascal[i - 1])) s.Append(' ');
                s.Append(pascal[i]);
            }
            return s.ToString();
        }
    }

    /// <summary>Themes offered by the in-game character creator. Each theme registers itself in its Register().</summary>
    public static class ForgeCreatorThemes
    {
        private static readonly List<CreatorTheme> Themes = new List<CreatorTheme>();
        private static readonly object Gate = new object();

        /// <summary>
        /// Adds a theme (registering a name again replaces it). <paramref name = "skip"/> leaves roles out, such as a None
        /// value the generator does not accept.
        /// </summary>
        public static void Register<TRole>(string name, Func<TRole, CharacterRace?, int, CharacterDefinition> generate, params TRole[] skip) where TRole : struct, Enum
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("A theme needs a name.", nameof(name));
            if (generate == null) throw new ArgumentNullException(nameof(generate));
            var roles = new List<int>();
            var names = new List<string>();
            foreach (TRole role in Enum.GetValues(typeof(TRole)))
            {
                if (Array.IndexOf(skip, role) >= 0) continue;
                roles.Add(Convert.ToInt32(role));
                names.Add(CreatorTheme.Spaced(role.ToString()));
            }
            var theme = new CreatorTheme(name, roles.ToArray(), names.ToArray(), (r, race, seed) => generate((TRole)Enum.ToObject(typeof(TRole), r), race, seed));
            lock (Gate)
            {
                Themes.RemoveAll(t => t.Name == name);
                Themes.Add(theme);
            }
        }

        /// <summary>The theme registered under this name, or null.</summary>
        public static CreatorTheme Find(string name)
        {
            lock (Gate)
                foreach (var t in Themes)
                    if (t.Name == name) return t;
            return null;
        }

        public static List<CreatorTheme> All
        {
            get { lock (Gate) return new List<CreatorTheme>(Themes); }
        }
    }
}
