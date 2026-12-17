// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// OKLab / OKLCH colour space helpers (Björn Ottosson, 2020). Used to build hue-shifted shading ramps
    /// whose steps look evenly spaced to the eye regardless of hue.
    /// </summary>
    public static class OkLab
    {
        public struct Lch
        {
            public double L; // 0..1
            public double C; // chroma, ~0..0.37
            public double H; // hue in degrees, 0..360
            public Lch(double l, double c, double h)
            {
                L = l;
                C = c;
                H = h;
            }
        }

        public static Lch ToLch(PixelColor color)
        {
            ToLab(color, out double l, out double a, out double b);
            double c = Math.Sqrt(a * a + b * b);
            double h = Math.Atan2(b, a) * (180.0 / Math.PI);
            if (h < 0)
                h += 360.0;
            return new Lch(l, c, h);
        }

        /// <summary>Converts back to sRGB. Out-of-gamut colours keep their lightness and hue and lose chroma.</summary>
        public static PixelColor FromLch(Lch lch, byte alpha = 255)
        {
            double l = Math.Max(0.0, Math.Min(1.0, lch.L));
            double h = lch.H * (Math.PI / 180.0);
            double cosH = Math.Cos(h), sinH = Math.Sin(h);
            double chroma = Math.Max(0.0, lch.C);
            if (!InGamut(l, chroma * cosH, chroma * sinH))
            {
                double lo = 0.0, hi = chroma;
                for (int i = 0; i < 24; i++)
                {
                    double mid = (lo + hi) * 0.5;
                    if (InGamut(l, mid * cosH, mid * sinH))
                        lo = mid;
                    else
                        hi = mid;
                }

                chroma = lo;
            }

            LabToLinear(l, chroma * cosH, chroma * sinH, out double r, out double g, out double bl);
            return new PixelColor(ToByte(r), ToByte(g), ToByte(bl), alpha);
        }

        /// <summary>Squared perceptual distance, handy for nearest-colour searches.</summary>
        public static double DistanceSquared(PixelColor x, PixelColor y)
        {
            ToLab(x, out double l1, out double a1, out double b1);
            ToLab(y, out double l2, out double a2, out double b2);
            double dl = l1 - l2, da = a1 - a2, db = b1 - b2;
            return dl * dl + da * da + db * db;
        }

        public static void ToLab(PixelColor color, out double l, out double a, out double b)
        {
            double r = SrgbToLinear(color.r / 255.0);
            double g = SrgbToLinear(color.g / 255.0);
            double bl = SrgbToLinear(color.b / 255.0);
            double lm = 0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * bl;
            double mm = 0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * bl;
            double sm = 0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * bl;
            double l_ = Cbrt(lm), m_ = Cbrt(mm), s_ = Cbrt(sm);
            l = 0.2104542553 * l_ + 0.7936177850 * m_ - 0.0040720468 * s_;
            a = 1.9779984951 * l_ - 2.4285922050 * m_ + 0.4505937099 * s_;
            b = 0.0259040371 * l_ + 0.7827717662 * m_ - 0.8086757660 * s_;
        }

        private static bool InGamut(double l, double a, double b)
        {
            LabToLinear(l, a, b, out double r, out double g, out double bl);
            const double eps = 1e-6;
            return r >= -eps && r <= 1 + eps && g >= -eps && g <= 1 + eps && bl >= -eps && bl <= 1 + eps;
        }

        private static void LabToLinear(double l, double a, double b, out double r, out double g, out double bl)
        {
            double l_ = l + 0.3963377774 * a + 0.2158037573 * b;
            double m_ = l - 0.1055613458 * a - 0.0638541728 * b;
            double s_ = l - 0.0894841775 * a - 1.2914855480 * b;
            double lm = l_ * l_ * l_, mm = m_ * m_ * m_, sm = s_ * s_ * s_;
            r = 4.0767416621 * lm - 3.3077115913 * mm + 0.2309699292 * sm;
            g = -1.2684380046 * lm + 2.6097574011 * mm - 0.3413193965 * sm;
            bl = -0.0041960863 * lm - 0.7034186147 * mm + 1.7076147010 * sm;
        }

        private static double Cbrt(double v) => v < 0 ? -Math.Pow(-v, 1.0 / 3.0) : Math.Pow(v, 1.0 / 3.0);
        private static double SrgbToLinear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        private static byte ToByte(double linear)
        {
            double c = linear <= 0.0031308 ? 12.92 * linear : 1.055 * Math.Pow(Math.Max(0.0, linear), 1.0 / 2.4) - 0.055;
            int v = (int)Math.Round(c * 255.0, MidpointRounding.AwayFromZero);
            return (byte)(v < 0 ? 0 : v > 255 ? 255 : v);
        }
    }
}
