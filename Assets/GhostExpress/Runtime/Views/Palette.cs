using GhostExpress.Domain;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>Every color Unity draws. Ghost colors match the art contract.</summary>
    static class Palette
    {
        public static readonly Color Red = Hex(0xFF5265), Blue = Hex(0x53B6FF), Yellow = Hex(0xFFD338), Green = Hex(0x8DDB35);
        public static readonly Color Rail = Hex(0xC9A2FF), RailGlow = Hex(0x9B5CFF), RailShine = Hex(0xF6ECFF);
        public static readonly Color Tie = Hex(0x9A5F45), TieDark = Hex(0x4B2A35);
        public static readonly Color Frame = Hex(0xA67BE6), FrameDark = Hex(0x6B43AE), Velvet = Hex(0x351647), Socket = Hex(0x210C31), SocketLip = Hex(0x55306D);
        public static readonly Color Gold = Hex(0xF2B45A), Cream = Hex(0xFFF1D6), Plum = Hex(0x431A4F), PlumDark = Hex(0x27102F), Warm = Hex(0xFFC45C);
        public static readonly Color Alert = Hex(0xFF7A6B), Success = Hex(0x7BE08A);
        public static readonly Color Shadow = new Color(0.05f, 0.02f, 0.1f, 0.55f);

        public static Color Of(GhostColor color)
        {
            switch (color)
            {
                case GhostColor.Red: return Red;
                case GhostColor.Blue: return Blue;
                case GhostColor.Yellow: return Yellow;
                default: return Green;
            }
        }

        public static string Key(GhostColor color) => color.ToString().ToLowerInvariant();

        public static Color Alpha(this Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
