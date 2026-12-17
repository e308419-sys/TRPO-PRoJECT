// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    public enum GlowPattern { Steady, Pulse, Flicker, Scan }

    /// <summary>
    /// Colours and behaviour of a character's lights (glow material slots), shared by every theme: lit eyes, lamps,
    /// power cells, energy blades.
    /// </summary>
    [Serializable]
    public sealed class GlowParameters
    {
        public PixelColor glowColor = PixelColor.FromHex("#5CE1FF");
        public PixelColor accentColor = PixelColor.FromHex("#FFB547");
        /// <summary>Energy blades, bolts and beams.</summary>
        public PixelColor weaponGlowColor = PixelColor.FromHex("#FF4D5A");
        public GlowPattern glowPattern = GlowPattern.Pulse;
        /// <summary>Lights flash and flicker when hit.</summary>
        public bool flickerOnHurt = true;
        /// <summary>Lights sputter out on death.</summary>
        public bool shutdownOnDeath = true;
        /// <summary>Emission strength for the Unity emissive material.</summary>
        public float emissionIntensity = 2.5f;

        public GlowParameters Clone() => (GlowParameters)MemberwiseClone();

        public void Clamp()
        {
            if (!Enum.IsDefined(typeof(GlowPattern), glowPattern)) glowPattern = GlowPattern.Pulse;
            emissionIntensity = Math.Max(0f, Math.Min(10f, emissionIntensity));
        }
    }

    /// <summary>
    /// Light intensity of one animation frame. Painters ask it for the shade of a light pixel (-2 off ... +2 hot);
    /// every pattern is a function of the clip phase, so loops are seamless. Hurt flashes and flickers the lights,
    /// Die sputters them out (and the corpse frames stay dark).
    /// </summary>
    public readonly struct GlowClock
    {
        public readonly ForgeAnimation Animation;
        public readonly int Frame;
        /// <summary>0 at the first frame, approaching 1 at the last frame.</summary>
        public readonly double Phase;
        public readonly GlowPattern Pattern;
        private readonly int _global;
        private readonly bool _halfOff;
        private readonly bool _off;

        public GlowClock(ForgeAnimation animation, int frame, GlowParameters space)
        {
            space = space ?? new GlowParameters();
            Animation = animation;
            int count = ForgeAnimationInfo.FrameCount(animation);
            Frame = Math.Max(0, Math.Min(count - 1, frame));
            Phase = Frame / (double)count;
            Pattern = space.glowPattern;
            _global = 0; _halfOff = false; _off = false;
            if (animation == ForgeAnimation.Hurt && space.flickerOnHurt)
            {
                if (Frame == 0) _global = 2;
                else if (Frame == 1) _halfOff = true;
            }
            else if (animation == ForgeAnimation.Die && space.shutdownOnDeath)
            {
                // Hit flash, sputter, fade, dark. The corpse frames hold the dark state.
                if (Frame == 0) _global = 2;
                else if (Frame == 2) _halfOff = true;
                else if (Frame == 3) _global = -1;
                else if (Frame == 4) _halfOff = true;
                else if (Frame >= 5) _off = true;
            }
            else if (animation == ForgeAnimation.Celebrate || (animation == ForgeAnimation.Shoot && Frame == 2))
                _global = 1;
        }

        public static GlowClock Idle => new GlowClock(ForgeAnimation.Idle, 0, null);
        /// <summary>True when every light is off (death).</summary>
        public bool Dark => _off;
        /// <summary>True when energy blades are retracted (late death frames).</summary>
        public bool BladeOff => _off || (Animation == ForgeAnimation.Die && Frame >= 3 && _global <= 0);

        /// <summary>Shade for the light pixel at <paramref name = "index"/> along a strip (0 = its start).</summary>
        public int Shade(int index)
        {
            if (_off) return -2;
            if (_halfOff && ((index + Frame) & 1) == 0) return -2;
            int s = 0;
            switch (Pattern)
            {
                case GlowPattern.Pulse:
                {
                    double v = Math.Cos(Phase * Math.PI * 2);
                    s = v > 0.5 ? 1 : v < -0.5 ? -1 : 0;
                    break;
                }
                case GlowPattern.Scan:
                {
                    const int period = 4;
                    int head = (int)Math.Floor(Phase * period);
                    int k = ((index - head) % period + period) % period;
                    s = k == 0 ? 2 : k == 1 ? 0 : -1;
                    break;
                }
                case GlowPattern.Flicker:
                {
                    uint h = (uint)(Frame * 73856093) ^ (uint)(index * 19349663) ^ (uint)((int)Animation * 83492791);
                    h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                    s = h % 9 == 0 ? -2 : h % 4 == 0 ? 1 : 0;
                    break;
                }
            }
            s += _global;
            return s < -2 ? -2 : s > 2 ? 2 : s;
        }

        /// <summary>Energy blade shade: a hot core that hums (alternates +2/+1 along the blade), off when retracted.</summary>
        public int Blade(int index, bool core)
        {
            if (BladeOff) return -2;
            if (_halfOff && ((index + Frame) & 1) == 0) return -1;
            if (core) return 2;
            int hum = ((index + Frame) % 3) == 0 ? 0 : 1;
            return Math.Min(2, hum + Math.Max(0, _global));
        }
    }
}
