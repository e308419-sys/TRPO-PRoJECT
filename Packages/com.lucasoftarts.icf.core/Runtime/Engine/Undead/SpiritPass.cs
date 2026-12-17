// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>The spirit layer (from the Horror forge): any character can be its own ghost, clothes and gear kept.</summary>
    [Serializable]
    public class SpiritParameters
    {
        /// <summary>0 solid; above 0 the body is pulled towards the ghost light and turns translucent (100 = fully spectral).</summary>
        [ForgeRange(0, 100)]
        public int spectral = 0;
        /// <summary>Below the hips the body thins out to nothing at the ground.</summary>
        public bool wisp;
        /// <summary>The character hovers above the ground with a slow bob.</summary>
        public bool floating;

        public bool IsSpectral => spectral > 0;
        public SpiritParameters Clone() => (SpiritParameters)MemberwiseClone();
        public void Clamp() => spectral = Math.Max(0, Math.Min(100, spectral));

        /// <summary>Rows a floating spirit is lifted in a frame: 3 with a slow two-pixel bob, phase-locked so loops stay seamless.</summary>
        public int HoverHeight(ForgeAnimation animation, int frame)
        {
            if (!floating || animation == ForgeAnimation.Float || animation == ForgeAnimation.Die || animation == ForgeAnimation.Rise || animation == ForgeAnimation.Roll) return 0;
            int count = ForgeAnimationInfo.FrameCount(animation);
            int f = Math.Max(0, Math.Min(count - 1, frame));
            return 3 + (int)Math.Round(Math.Sin(f / (double)count * Math.PI * 2), MidpointRounding.AwayFromZero);
        }
    }

    /// <summary>
    /// The image-space spirit step of a frame: every pixel is pulled towards the ghost light (the glow colour) by its
    /// lightness and turned translucent, while the outline stays a firm edge; the same pixels go to the emission mask
    /// at a lower strength, so a bloom post-process gives the spirit its halo. A wisp thins out below the hips. A
    /// floating spirit leaves a thin pool of cold mist on the ground.
    /// </summary>
    public static class SpiritPass
    {
        /// <summary>Opacity of a fully spectral body (spectral = 100).</summary>
        public const float MinimumOpacity = 0.38f;

        public static void Apply(PixelImage image, PixelImage emission, CharacterRig rig, SpiritParameters h, MaterialPalette palette)
        {
            double s = h.spectral / 100.0;
            var ramp = palette[MaterialSlot.Glow];
            double tint = 0.25 + 0.4 * s;
            double opacity = 1.0 - (1.0 - MinimumOpacity) * s;
            if (!image.TryGetOpaqueBounds(out int bx0, out int by0, out int bx1, out int by1)) return;
            // The wisp starts at the hips of the body as drawn (it may hover) and ends at its lowest pixel.
            int lowest = by1;
            int hips = Math.Min(lowest - 1, by0 + (rig.PelvisY - rig.HeadY0) + 1);
            for (int y = by0; y <= by1; y++)
                for (int x = bx0; x <= bx1; x++)
                {
                    var c = image.Get(x, y);
                    if (c.a == 0) continue;
                    double l = Luma(c);
                    var target = l < 0.30 ? ramp[0] : l < 0.50 ? ramp[1] : l < 0.72 ? ramp[2] : ramp[3];
                    var mixed = MaterialPalette.Mix(c, target, tint);
                    // The outline stays a firm, dark edge in the glow's deepest tone so the spirit keeps its shape.
                    bool edge = l < 0.12;
                    if (edge) mixed = MaterialPalette.Mix(c, ramp[0], 0.55);
                    double a = (edge ? Math.Min(1.0, opacity + 0.3) : opacity) * c.a / 255.0;
                    if (h.wisp && y > hips)
                    {
                        double t = (y - hips) / (double)Math.Max(1, lowest - hips);
                        a *= Math.Max(0.0, 1.0 - t * 1.05);
                        // The wisp also narrows: drop the outer columns as it fades.
                        if (t > 0.45 && ((x + y) & 1) == 0 && (image.Get(x - 1, y).a == 0 || image.Get(x + 1, y).a == 0)) a = 0;
                    }
                    mixed.a = (byte)Math.Round(255 * Math.Max(0, Math.Min(1, a)));
                    image.Set(x, y, mixed);
                    // Ghost light: the body glows softly; lit pixels keep their own (stronger) emission.
                    var glow = emission.Get(x, y);
                    if (glow.a == 0 && mixed.a > 0)
                    {
                        var e = target;
                        e.a = (byte)Math.Round(mixed.a * (0.10 + 0.18 * s));
                        emission.Set(x, y, e);
                    }
                    else if (glow.a != 0)
                    {
                        glow.a = (byte)Math.Max(mixed.a, glow.a * 0.9);
                        emission.Set(x, y, glow);
                    }
                }
        }

        /// <summary>The thin cold mist under a hovering spirit (into the image and the emission mask).</summary>
        public static void Mist(PixelImage image, PixelImage emission, CharacterRig rig, ForgePose pose, int frame, MaterialPalette palette)
        {
            // A soft pool of ghost light on the ground: brightest under the body, fading to the sides in dithered
            // steps, two rows deep; a slow shimmer moves along it with the frame.
            var mist = palette[MaterialSlot.Glow][1];
            int y = rig.Ground;
            double cx = (rig.TorsoX0 + rig.TorsoX1) / 2.0 + pose.RootX;
            double half = (rig.TorsoX1 - rig.TorsoX0) / 2.0 + 4;
            for (int row = 0; row < 2; row++)
            {
                double reach = row == 0 ? half : half * 0.6;
                for (int x = (int)Math.Floor(cx - reach); x <= (int)Math.Ceiling(cx + reach); x++)
                {
                    double t = Math.Abs(x - cx) / reach;
                    if (t > 1) continue;
                    int alpha = (int)Math.Round((row == 0 ? 64 : 34) * (1 - t * t));
                    if (t > 0.6 && ((x + frame) & 1) == 0) continue; // dithered edge
                    if (((x + frame / 2) % 7) == 0) alpha += 14; // shimmer
                    if (alpha < 10) continue;
                    LightPixel(image, x, y - row, mist, alpha);
                    LightPixel(emission, x, y - row, mist, alpha);
                }
            }
        }

        private static void LightPixel(PixelImage image, int x, int y, PixelColor color, int alpha)
        {
            if (x <= 0 || y <= 0 || x >= image.Width - 1 || y >= image.Height - 1 || image.Get(x, y).a != 0) return;
            color.a = (byte)Math.Max(0, Math.Min(255, alpha));
            image.Set(x, y, color);
        }

        private static double Luma(PixelColor c) => (0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b) / 255.0;
    }
}
