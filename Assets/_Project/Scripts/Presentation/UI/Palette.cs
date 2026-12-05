using UnityEngine;

namespace FleetDuel.Presentation.UI
{
    /// <summary>The game's colour palette: deep navy water, teal grid, sand UI, red hits, light-blue misses.</summary>
    public static class Palette
    {
        public static readonly Color BackgroundTop = Hex(0x123A66);
        public static readonly Color BackgroundBottom = Hex(0x061328);
        public static readonly Color Panel = Hex(0x0E2647);
        public static readonly Color PanelLight = Hex(0x17375F);
        public static readonly Color Water = Hex(0x14426F);
        public static readonly Color WaterAlt = Hex(0x174A7A);
        public static readonly Color GridLine = Hex(0x2EC4B6, 0.35f);
        public static readonly Color Frame = Hex(0x0A1F3C);
        public static readonly Color Teal = Hex(0x2EC4B6);
        public static readonly Color TealDark = Hex(0x1B8C82);
        public static readonly Color Sand = Hex(0xF4E9D8);
        public static readonly Color White = Color.white;
        public static readonly Color TextDim = Hex(0x9FB3C8);
        public static readonly Color TextDark = Hex(0x0B1E3A);
        public static readonly Color Hit = Hex(0xE63946);
        public static readonly Color HitDark = Hex(0x5C1A27);
        public static readonly Color SunkCell = Hex(0x3B1222);
        public static readonly Color Miss = Hex(0xA8DADC);
        public static readonly Color Gold = Hex(0xFFC857);
        public static readonly Color Fire = Hex(0xFF8C42);
        public static readonly Color ShipHull = Hex(0xC9D3DF);
        public static readonly Color ShipDeck = Hex(0x8597AE);
        public static readonly Color ShipSunkHull = Hex(0x7A3340);
        public static readonly Color ShipSunkDeck = Hex(0x4A1C26);
        public static readonly Color ValidPreview = Hex(0x2EC4B6, 0.45f);
        public static readonly Color InvalidPreview = Hex(0xE63946, 0.55f);
        public static readonly Color Dimmer = new Color(0.01f, 0.04f, 0.09f, 0.72f);

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);

        public static Color WithAlpha(this Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
