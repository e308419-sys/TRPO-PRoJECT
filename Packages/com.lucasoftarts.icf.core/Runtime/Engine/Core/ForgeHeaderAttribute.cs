// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Section heading above a definition field. Inside Unity it is a PropertyAttribute drawn by the editor
    /// assembly (like Unity's [Header]); outside Unity it is a plain attribute, so the engine has no
    /// UnityEngine dependency.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class ForgeHeaderAttribute 
#if UNITY_5_3_OR_NEWER
        : UnityEngine.PropertyAttribute
#else
    : Attribute
#endif
    {
        public readonly string Text;
        public ForgeHeaderAttribute(string text)
        {
            Text = text;
        }
    }
}
