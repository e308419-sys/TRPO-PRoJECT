// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// A plain RGBA pixel buffer. Row 0 is the TOP row (image convention).
    /// Unity textures store row 0 at the bottom; <c>ForgeTextureUtility</c> flips rows when uploading.
    /// </summary>
    public sealed class PixelImage
    {
        public readonly int Width;
        public readonly int Height;
        public readonly PixelColor[] Pixels;
        public PixelImage(int width, int height)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "Image size must be positive.");
            Width = width;
            Height = height;
            Pixels = new PixelColor[width * height];
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        public PixelColor Get(int x, int y) => InBounds(x, y) ? Pixels[y * Width + x] : PixelColor.Transparent;
        public void Set(int x, int y, PixelColor color)
        {
            if (InBounds(x, y))
                Pixels[y * Width + x] = color;
        }

        public void Clear(PixelColor color)
        {
            for (int i = 0; i < Pixels.Length; i++)
                Pixels[i] = color;
        }

        public PixelImage Clone()
        {
            var copy = new PixelImage(Width, Height);
            Array.Copy(Pixels, copy.Pixels, Pixels.Length);
            return copy;
        }

        /// <summary>Returns a mirrored copy (used to face left; lighting mirrors with the character).</summary>
        public PixelImage FlippedHorizontally()
        {
            var flipped = new PixelImage(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    flipped.Pixels[y * Width + (Width - 1 - x)] = Pixels[y * Width + x];
            return flipped;
        }

        /// <summary>Integer nearest-neighbour upscale. Keeps every pixel crisp (no filtering, no antialiasing).</summary>
        public PixelImage ScaledNearest(int factor)
        {
            if (factor < 1)
                throw new ArgumentOutOfRangeException(nameof(factor));
            if (factor == 1)
                return Clone();
            var scaled = new PixelImage(Width * factor, Height * factor);
            for (int y = 0; y < scaled.Height; y++)
            {
                int srcRow = (y / factor) * Width;
                int dstRow = y * scaled.Width;
                for (int x = 0; x < scaled.Width; x++)
                    scaled.Pixels[dstRow + x] = Pixels[srcRow + x / factor];
            }

            return scaled;
        }

        /// <summary>Copies <paramref name = "source"/> into this image at (dx, dy); transparent source pixels are skipped.</summary>
        public void Blit(PixelImage source, int dx, int dy)
        {
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                {
                    PixelColor c = source.Pixels[y * source.Width + x];
                    if (c.a != 0)
                        Set(dx + x, dy + y, c);
                }
        }

        /// <summary>Bounding box of all non-transparent pixels. Returns false when the image is empty.</summary>
        public bool TryGetOpaqueBounds(out int minX, out int minY, out int maxX, out int maxY)
        {
            minX = Width;
            minY = Height;
            maxX = -1;
            maxY = -1;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (Pixels[y * Width + x].a == 0)
                        continue;
                    if (x < minX)
                        minX = x;
                    if (y < minY)
                        minY = y;
                    if (x > maxX)
                        maxX = x;
                    if (y > maxY)
                        maxY = y;
                }

            return maxX >= 0;
        }

        public bool ContentEquals(PixelImage other)
        {
            if (other == null || other.Width != Width || other.Height != Height)
                return false;
            for (int i = 0; i < Pixels.Length; i++)
                if (Pixels[i] != other.Pixels[i])
                    return false;
            return true;
        }
    }
}
