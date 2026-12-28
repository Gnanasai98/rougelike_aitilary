using UnityEngine;

namespace Towline.Core
{
    /// <summary>
    /// Single source of colour. Style: bright, chunky WWII cartoon island seen from above.
    /// Mood: warm late-morning sun with cool blue-green shadows.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Olive = Hex(0x7C8A3E);
        public static readonly Color OliveDark = Hex(0x55622C);
        public static readonly Color EnemyGrey = Hex(0x6F7C8C);
        public static readonly Color EnemyDark = Hex(0x48525F);
        public static readonly Color Metal = Hex(0x4A4D4A);
        public static readonly Color Rubber = Hex(0x33312E);
        public static readonly Color Glass = Hex(0x8FD0E0);
        public static readonly Color Wood = Hex(0x9A6B3F);
        public static readonly Color Sandbag = Hex(0xD9BE86);
        public static readonly Color Rock = Hex(0xB08F6E);
        public static readonly Color Grass = Hex(0x86C440);
        public static readonly Color GrassDark = Hex(0x6BAA34);
        public static readonly Color Leaf = Hex(0x3F9A3A);
        public static readonly Color Dirt = Hex(0xDDB878);
        public static readonly Color Beach = Hex(0xF3DDA4);
        public static readonly Color Water = Hex(0x2FB9CF);
        public static readonly Color Accent = Hex(0xFFB22E);
        public static readonly Color Danger = Hex(0xE8503A);
        public static readonly Color Good = Hex(0x7BE05A);
        public static readonly Color Smoke = Hex(0x5C5A57);
        public static readonly Color Paper = Hex(0xFFF6E0);
        public static readonly Color Ink = Hex(0x1E2A30);
        public static readonly Color Sun = Hex(0xFFF0D2);
        public static readonly Color SkyAmbient = Hex(0x9CC4DA);
        public static readonly Color MidAmbient = Hex(0x9AA58A);
        public static readonly Color GroundAmbient = Hex(0x6B6248);

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }
    }
}
