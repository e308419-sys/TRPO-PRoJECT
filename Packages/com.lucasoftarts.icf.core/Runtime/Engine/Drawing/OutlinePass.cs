// Copyright (c) 2026 Lucasoft Arts.
namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Resolves the material map to colours and wraps the silhouette in a 1 px outline.
    /// The default style uses a 4-connected outline: diagonal neighbours are not outlined, which rounds every
    /// convex corner and leaves the characteristic "notched" corners of chunky pixel art.
    /// Gaps of 1-2 px between parts (between the legs, between a bulky arm and the body) fill with outline
    /// automatically, to separate adjacent limbs.
    /// </summary>
    public static class OutlinePass
    {
        public static PixelImage Resolve(PartCanvas canvas, MaterialPalette palette, StyleProfile style)
        {
            var image = new PixelImage(canvas.Width, canvas.Height);
            for (int y = 0; y < canvas.Height; y++)
                for (int x = 0; x < canvas.Width; x++)
                {
                    MaterialSlot material = canvas.MaterialAt(x, y);
                    if (canvas.IsEmpty(x, y) || material == MaterialSlot.None)
                        continue;
                    image.Set(x, y, palette[material][canvas.ShadeAt(x, y)]);
                }

            if (style.outlineMode == OutlineMode.None)
                return image;
            var outlined = image.Clone();
            for (int y = 0; y < canvas.Height; y++)
                for (int x = 0; x < canvas.Width; x++)
                {
                    if (!canvas.IsEmpty(x, y))
                        continue;
                    if (!TryFindNeighbour(canvas, x, y, style.outlineDiagonals, out int nx, out int ny))
                        continue;
                    PixelColor color = style.outlineColor;
                    if (style.outlineMode == OutlineMode.Selective)
                    {
                        MaterialSlot neighbourMaterial = canvas.MaterialAt(nx, ny);
                        if (neighbourMaterial != MaterialSlot.None)
                            color = palette[neighbourMaterial].Darkest;
                    }

                    color.a = 255;
                    outlined.Set(x, y, color);
                }

            return outlined;
        }

        private static bool TryFindNeighbour(PartCanvas canvas, int x, int y, bool diagonals, out int nx, out int ny)
        {
            // Order matters for the selective outline: prefer the pixel above, then the sides, then below.
            if (!canvas.IsEmpty(x, y - 1))
            {
                nx = x;
                ny = y - 1;
                return true;
            }

            if (!canvas.IsEmpty(x - 1, y))
            {
                nx = x - 1;
                ny = y;
                return true;
            }

            if (!canvas.IsEmpty(x + 1, y))
            {
                nx = x + 1;
                ny = y;
                return true;
            }

            if (!canvas.IsEmpty(x, y + 1))
            {
                nx = x;
                ny = y + 1;
                return true;
            }

            if (diagonals)
            {
                for (int dy = -1; dy <= 1; dy += 2)
                    for (int dx = -1; dx <= 1; dx += 2)
                        if (!canvas.IsEmpty(x + dx, y + dy))
                        {
                            nx = x + dx;
                            ny = y + dy;
                            return true;
                        }
            }

            nx = 0;
            ny = 0;
            return false;
        }
    }
}
