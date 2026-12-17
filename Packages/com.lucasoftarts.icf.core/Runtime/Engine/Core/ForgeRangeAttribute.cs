// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Integer range for a definition field. Inside Unity it is a PropertyAttribute (drawn as a slider by the
    /// editor assembly); outside Unity it is a plain attribute, so the engine compiles without UnityEngine.
    /// The engine itself enforces the same limits in the definition's Clamp methods.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class ForgeRangeAttribute 
#if UNITY_5_3_OR_NEWER
        : UnityEngine.PropertyAttribute
#else
    : Attribute
#endif
    {
        public readonly int Min;
        public readonly int Max;
        public ForgeRangeAttribute(int min, int max)
        {
            Min = min;
            Max = max;
        }
    }
}
