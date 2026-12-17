// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Globalization;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Engine-agnostic 8-bit RGBA color. Serializable by Unity (public byte fields) and by JsonUtility.
    /// The drawing engine never uses UnityEngine types so it can run (and be tested) outside Unity.
    /// </summary>
    [Serializable]
    public struct PixelColor : IEquatable<PixelColor>
    {
        public byte r;
        public byte g;
        public byte b;
        public byte a;
        public static readonly PixelColor Transparent = new PixelColor(0, 0, 0, 0);
        public PixelColor(byte r, byte g, byte b, byte a = 255)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }

        public bool IsTransparent => a == 0;

        /// <summary>Parses "#RRGGBB", "RRGGBB", "#RRGGBBAA" or "RRGGBBAA".</summary>
        public static PixelColor FromHex(string hex)
        {
            if (hex == null)
                throw new ArgumentNullException(nameof(hex));
            string s = hex.StartsWith("#", StringComparison.Ordinal) ? hex.Substring(1) : hex;
            if (s.Length != 6 && s.Length != 8)
                throw new FormatException("Expected #RRGGBB or #RRGGBBAA, got '" + hex + "'.");
            byte Parse(int i) => byte.Parse(s.Substring(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new PixelColor(Parse(0), Parse(2), Parse(4), s.Length == 8 ? Parse(6) : (byte)255);
        }

        public string ToHex()
        {
            return a == 255 ? string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", r, g, b) : string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}{3:X2}", r, g, b, a);
        }

        public bool Equals(PixelColor other) => r == other.r && g == other.g && b == other.b && a == other.a;
        public override bool Equals(object obj) => obj is PixelColor other && Equals(other);
        public override int GetHashCode() => (r << 24) | (g << 16) | (b << 8) | a;
        public static bool operator ==(PixelColor x, PixelColor y) => x.Equals(y);
        public static bool operator !=(PixelColor x, PixelColor y) => !x.Equals(y);
        public override string ToString() => ToHex();
    }
}
