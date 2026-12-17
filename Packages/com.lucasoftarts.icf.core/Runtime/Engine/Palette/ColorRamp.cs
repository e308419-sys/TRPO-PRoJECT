// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// How a base colour is expanded into a shading ramp. Integer fields keep sliders simple and the result
    /// deterministic. Lightness is OKLab L in thousandths (1000 = white).
    /// </summary>
    [Serializable]
    public class RampSettings
    {
        [ForgeRange(0, 400)]
        public int shadowStep = 120;
        [ForgeRange(0, 400)]
        public int lightStep = 70;
        [ForgeRange(0, 90)]
        public int shadowHueShift = 25;
        [ForgeRange(0, 90)]
        public int lightHueShift = 15;
        [ForgeRange(0, 150)]
        public int shadowChroma = 80;
        [ForgeRange(0, 150)]
        public int lightChroma = 90;
        public RampSettings()
        {
        }

        public RampSettings(int shadowStep, int lightStep, int shadowHueShift, int lightHueShift, int shadowChroma, int lightChroma)
        {
            this.shadowStep = shadowStep;
            this.lightStep = lightStep;
            this.shadowHueShift = shadowHueShift;
            this.lightHueShift = lightHueShift;
            this.shadowChroma = shadowChroma;
            this.lightChroma = lightChroma;
        }

        public RampSettings Clone() => (RampSettings)MemberwiseClone();
    }

    /// <summary>
    /// Five-step shading ramp: index 0 = deep shadow, 1 = shadow, 2 = base, 3 = light, 4 = highlight.
    /// Shadows shift hue towards a cool target (violet by default) and highlights towards a warm one, the
    /// pixel-art hue-shifting technique (e.g. rust hair -> maroon shadow).
    /// </summary>
    public sealed class ColorRamp
    {
        public const int Count = 5;
        public const int BaseIndex = 2;
        private readonly PixelColor[] _colors = new PixelColor[Count];
        /// <summary>Colour for a shade offset in [-2, +2] (clamped).</summary>
        public PixelColor this[int shade]
        {
            get
            {
                int index = shade + BaseIndex;
                if (index < 0)
                    index = 0;
                if (index >= Count)
                    index = Count - 1;
                return _colors[index];
            }
        }

        public PixelColor Base => _colors[BaseIndex];
        public PixelColor Darkest => _colors[0];

        /// <summary>A ramp of five given colours, darkest (shade -2) to lightest (+2), for a theme with its own hand-made ramps.</summary>
        public static ColorRamp FromColors(PixelColor darkest, PixelColor dark, PixelColor baseColor, PixelColor light, PixelColor lightest)
        {
            var ramp = new ColorRamp();
            ramp._colors[0] = darkest; ramp._colors[1] = dark; ramp._colors[2] = baseColor; ramp._colors[3] = light; ramp._colors[4] = lightest;
            for (int i = 0; i < Count; i++) ramp._colors[i].a = 255;
            return ramp;
        }

        public static ColorRamp Build(PixelColor baseColor, RampSettings settings, int shadowHue, int lightHue, double minLightness)
        {
            var ramp = new ColorRamp();
            OkLab.Lch lch = OkLab.ToLch(baseColor);
            ramp._colors[BaseIndex] = baseColor;
            for (int step = 1; step <= 2; step++)
            {
                double shadowL = Math.Max(minLightness, lch.L - step * settings.shadowStep / 1000.0);
                double shadowC = lch.C * Math.Pow(settings.shadowChroma / 100.0, step);
                double shadowH = ShiftHue(lch.H, shadowHue, step * settings.shadowHueShift);
                ramp._colors[BaseIndex - step] = OkLab.FromLch(new OkLab.Lch(shadowL, shadowC, shadowH), baseColor.a);
                double lightL = Math.Min(0.985, lch.L + step * settings.lightStep / 1000.0);
                double lightC = lch.C * Math.Pow(settings.lightChroma / 100.0, step);
                double lightH = ShiftHue(lch.H, lightHue, step * settings.lightHueShift);
                ramp._colors[BaseIndex + step] = OkLab.FromLch(new OkLab.Lch(lightL, lightC, lightH), baseColor.a);
            }

            return ramp;
        }

        /// <summary>
        /// Light intensity ramp for glow materials: -2 switched off (dark glass), -1 dim, 0 base, +1 bright, +2 hot.
        /// </summary>
        public static ColorRamp Glow(PixelColor color, double minLightness)
        {
            var ramp = new ColorRamp();
            color.a = 255;
            OkLab.Lch lch = OkLab.ToLch(color);
            ramp._colors[0] = OkLab.FromLch(new OkLab.Lch(Math.Max(minLightness + 0.04, Math.Min(0.36, lch.L * 0.42)), lch.C * 0.30, lch.H), 255);
            ramp._colors[1] = OkLab.FromLch(new OkLab.Lch(Math.Max(minLightness + 0.06, lch.L * 0.74), lch.C * 0.80, lch.H), 255);
            ramp._colors[2] = color;
            ramp._colors[3] = OkLab.FromLch(new OkLab.Lch(lch.L + (0.985 - lch.L) * 0.40, lch.C * 0.80, lch.H), 255);
            ramp._colors[4] = OkLab.FromLch(new OkLab.Lch(lch.L + (0.985 - lch.L) * 0.78, lch.C * 0.35, lch.H), 255);
            return ramp;
        }

        /// <summary>A ramp where every step is the same colour (used for holes and other flat details).</summary>
        public static ColorRamp Flat(PixelColor color)
        {
            var ramp = new ColorRamp();
            for (int i = 0; i < Count; i++)
                ramp._colors[i] = color;
            return ramp;
        }

        /// <summary>Moves <paramref name = "hue"/> towards <paramref name = "target"/> along the shorter arc, at most maxDegrees.</summary>
        public static double ShiftHue(double hue, double target, double maxDegrees)
        {
            double delta = ((target - hue) % 360.0 + 540.0) % 360.0 - 180.0;
            if (delta > maxDegrees)
                delta = maxDegrees;
            if (delta < -maxDegrees)
                delta = -maxDegrees;
            double result = (hue + delta) % 360.0;
            return result < 0 ? result + 360.0 : result;
        }
    }
}
