#nullable enable
using System;
using System.Globalization;

namespace Fogbound.Core
{
    /// <summary>An sRGB colour without UnityEngine; Runtime converts it to Color32.</summary>
    public readonly struct Rgba : IEquatable<Rgba>
    {
        public readonly byte R, G, B, A;

        public Rgba(byte r, byte g, byte b, byte a = 255)
        {
            R = r; G = g; B = b; A = a;
        }

        /// <summary>Parses "#RRGGBB" or "#RRGGBBAA".</summary>
        public static Rgba FromHex(string hex)
        {
            var h = hex.TrimStart('#');
            if (h.Length != 6 && h.Length != 8) throw new FormatException($"Bad colour '{hex}'.");
            byte P(int i) => byte.Parse(h.Substring(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Rgba(P(0), P(2), P(4), h.Length == 8 ? P(6) : (byte)255);
        }

        public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";

        public bool Equals(Rgba o) => R == o.R && G == o.G && B == o.B && A == o.A;
        public override bool Equals(object? obj) => obj is Rgba o && Equals(o);
        public override int GetHashCode() => (R << 24) | (G << 16) | (B << 8) | A;
    }

    /// <summary>Palette tokens (GDD §15.3). The Runtime theme asset is seeded from these.</summary>
    public static class Palette
    {
        public static readonly Rgba Fog = Rgba.FromHex("#2E3B40");
        public static readonly Rgba Mist = Rgba.FromHex("#C9D3D1");
        public static readonly Rgba Parchment = Rgba.FromHex("#EFE3C8");
        public static readonly Rgba Ink = Rgba.FromHex("#1E1A17");
        public static readonly Rgba Gaslight = Rgba.FromHex("#E8A33D");
        public static readonly Rgba Oxblood = Rgba.FromHex("#7A2A2A");
        public static readonly Rgba Brass = Rgba.FromHex("#B08D57");
        public static readonly Rgba Moss = Rgba.FromHex("#5E7052");
    }
}
