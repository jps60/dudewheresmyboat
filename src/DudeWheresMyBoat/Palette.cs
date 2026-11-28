using System;
using System.Globalization;

namespace DudeWheresMyBoat
{
    public enum ColorPreset { White, Gold, Blue, Green, Red, Purple, Custom }

    internal readonly struct Rgba
    {
        public readonly byte R, G, B, A;
        public Rgba(byte r, byte g, byte b, byte a = 255) { R = r; G = g; B = b; A = a; }
    }

    internal static class Palette
    {
        internal static bool TryHex(string? text, out Rgba color)
        {
            color = new Rgba(255, 255, 255);
            text = text?.Trim();
            if (text == null || (text.Length != 7 && text.Length != 9) || text[0] != '#') return false;
            if (!uint.TryParse(text.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint value)) return false;
            if (text.Length == 7) value = (value << 8) | 255;
            color = new Rgba((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);
            return true;
        }

        internal static Rgba Resolve(ColorPreset preset, string custom, out bool valid)
        {
            string hex = preset switch {
                ColorPreset.Gold => "#FFD166", ColorPreset.Blue => "#6EC6FF",
                ColorPreset.Green => "#8BD17C", ColorPreset.Red => "#FF7B7B",
                ColorPreset.Purple => "#C5A3FF", ColorPreset.Custom => custom, _ => "#FFFFFF"
            };
            valid = TryHex(hex, out var color);
            return color;
        }
    }
}
