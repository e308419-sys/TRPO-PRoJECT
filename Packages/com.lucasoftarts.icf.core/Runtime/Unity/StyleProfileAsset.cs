// Copyright (c) 2026 Lucasoft Arts.
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Asset wrapper for a <see cref = "StyleProfile"/> so styles can be shared between characters and projects.
    /// Create via Assets > Create > 2D Infinite Character Forge Core > Style Profile.
    /// </summary>
    [CreateAssetMenu(fileName = "PixelStyleProfile", menuName = "2D Infinite Character Forge Core/Style Profile", order = 0)]
    public sealed class StyleProfileAsset : ScriptableObject
    {
        public StyleProfile profile = new StyleProfile();
        private void OnValidate()
        {
            if (profile == null)
                profile = new StyleProfile();
            profile.Clamp();
        }
    }
}
