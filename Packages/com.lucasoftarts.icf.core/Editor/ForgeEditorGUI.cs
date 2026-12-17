// Copyright (c) 2026 Lucasoft Arts.
using UnityEditor;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>Shared IMGUI helpers for the 2D Infinite Character Forge Core editors.</summary>
    public static class ForgeEditorGUI
    {
        public static readonly Color DarkBackground = new Color(0.16f, 0.17f, 0.19f);
        public static readonly Color LightBackground = new Color(0.86f, 0.86f, 0.84f);
        /// <summary>
        /// Draws a pixel texture centred in <paramref name = "area"/> at the largest integer zoom that fits,
        /// so every pixel has the same size on screen.
        /// </summary>
        public static void DrawPixelTexture(Rect area, Texture2D texture, Color background)
        {
            EditorGUI.DrawRect(area, background);
            if (texture == null)
                return;
            float zoom = Mathf.Max(1f, Mathf.Floor(Mathf.Min(area.width / texture.width, area.height / texture.height)));
            float w = texture.width * zoom, h = texture.height * zoom;
            var target = new Rect(Mathf.Round(area.x + (area.width - w) * 0.5f), Mathf.Round(area.y + (area.height - h) * 0.5f), w, h);
            GUI.DrawTexture(target, texture, ScaleMode.StretchToFill, true);
        }
    }
}
