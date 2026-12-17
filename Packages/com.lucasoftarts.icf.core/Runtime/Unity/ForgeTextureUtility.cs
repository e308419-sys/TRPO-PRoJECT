// Copyright (c) 2026 Lucasoft Arts.
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Bridges engine images to Unity: point-filtered, mip-free, uncompressed RGBA32 textures so every pixel
    /// stays crisp at any zoom. The only place where image rows are flipped (engine: row 0 = top,
    /// Unity: row 0 = bottom).
    /// </summary>
    public static class ForgeTextureUtility
    {
        /// <summary>
        /// Uploads <paramref name = "image"/> into a texture. Pass the previous texture as <paramref name = "reuse"/>
        /// to avoid allocations when the size is unchanged; a new texture is created otherwise.
        /// </summary>
        public static Texture2D ToTexture(PixelImage image, Texture2D reuse = null)
        {
            Texture2D texture = reuse;
            if (texture == null || texture.width != image.Width || texture.height != image.Height || texture.format != TextureFormat.RGBA32)
            {
                if (texture != null)
                    DestroySafe(texture);
                texture = new Texture2D(image.Width, image.Height, TextureFormat.RGBA32, false)
                {
                    name = "PixelCharacter",
                    hideFlags = HideFlags.DontSave,
                };
            }

            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.anisoLevel = 0;
            var pixels = new Color32[image.Width * image.Height];
            for (int y = 0; y < image.Height; y++)
            {
                int source = (image.Height - 1 - y) * image.Width;
                int target = y * image.Width;
                for (int x = 0; x < image.Width; x++)
                {
                    PixelColor c = image.Pixels[source + x];
                    pixels[target + x] = new Color32(c.r, c.g, c.b, c.a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false); // stays readable so it can be exported later
            return texture;
        }

        /// <summary>Shader property name of the emission mask attached to every forge sprite as a secondary texture.</summary>
        public const string EmissionTextureName = "_EmissionMap";

        /// <summary>Full-rect sprite with the pivot between the character's feet.</summary>
        public static Sprite ToSprite(Texture2D texture, float pivotX, float pivotY, float pixelsPerUnit, Texture2D emission = null)
        {
            var sprite = CreateSprite(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(pivotX, pivotY), pixelsPerUnit, emission);
            sprite.name = "PixelCharacter";
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        /// <summary>
        /// Full-rect sprite. When <paramref name = "emission"/> is given, it is attached as the secondary texture
        /// "_EmissionMap" (same rect and UVs), which emissive sprite shaders sample directly.
        /// </summary>
        public static Sprite CreateSprite(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit, Texture2D emission)
        {
            float ppu = Mathf.Max(0.01f, pixelsPerUnit);
#if UNITY_2021_2_OR_NEWER
            if (emission != null)
                return Sprite.Create(texture, rect, pivot, ppu, 0, SpriteMeshType.FullRect, Vector4.zero, false,
                    new[] { new SecondarySpriteTexture { name = EmissionTextureName, texture = emission } });
#endif
            return Sprite.Create(texture, rect, pivot, ppu, 0, SpriteMeshType.FullRect);
        }

        /// <summary>PNG bytes (Unity's compressed encoder), upscaled by an integer factor without filtering.</summary>
        public static byte[] EncodePng(PixelImage image, int scale = 1)
        {
            Texture2D texture = ToTexture(image.ScaledNearest(Mathf.Max(1, scale)));
            byte[] png = ImageConversion.EncodeToPNG(texture);
            DestroySafe(texture);
            return png;
        }

        public static void DestroySafe(Object obj)
        {
            if (obj == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(obj);
            else
                Object.DestroyImmediate(obj);
        }
    }
}
