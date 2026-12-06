using System;
using UnityEngine;

namespace FleetDuel.Presentation.UI
{
    /// <summary>
    /// The chunky cartoon battleship used for the app icon and the main-menu hero image, painted in code so the icon
    /// and the in-game art always match. All design coordinates are in a 432×432 space (y up), like an adaptive icon layer.
    /// </summary>
    public static class HeroArt
    {
        private static readonly Color Outline = Palette.Hex(0x14213D);
        private static readonly Color Steel = Palette.Hex(0x7C8DA6);
        private static readonly Color SteelLight = Palette.Hex(0xB7C4D6);
        private static readonly Color SteelDark = Palette.Hex(0x4A5B78);
        private static readonly Color Red = Palette.Hex(0xE63946);
        private static readonly Color Orange = Palette.Hex(0xFF8C42);
        private static readonly Color Yellow = Palette.Hex(0xFFD23F);

        private static Sprite _heroSprite;

        /// <summary>Menu hero: ship, waves and explosion on a transparent background.</summary>
        public static Sprite Hero
        {
            get
            {
                if (_heroSprite == null)
                {
                    const int size = 384;
                    Raster raster = Composite(size, 0.92f, circle: false);
                    Texture2D texture = raster.ToTexture("hero");
                    _heroSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
                    _heroSprite.name = "hero";
                }

                return _heroSprite;
            }
        }

        /// <summary>Background + ship, masked to a rounded square (or a circle) like a store icon.</summary>
        public static Raster Composite(int size, float shipScale, bool circle)
        {
            var raster = new Raster(size, size);
            DrawBackground(raster);
            var layer = new Raster(size, size);
            DrawForeground(layer, size / 432f * shipScale, withWaves: true);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    raster.Over(x, y, layer.Get(x, y), 1f);
                    float d = circle
                        ? Raster.Circle(x + 0.5f, y + 0.5f, half, half, half - 1f)
                        : Raster.RoundBox(x + 0.5f, y + 0.5f, half, half, half - 1f, half - 1f, size * 0.2f);
                    Color c = raster.Get(x, y);
                    c.a *= Mathf.Clamp01(0.5f - d);
                    raster.Set(x, y, c);
                }
            }

            return raster;
        }

        /// <summary>Sea gradient with light rays and soft swells.</summary>
        public static void DrawBackground(Raster r)
        {
            int w = r.Width, h = r.Height;
            Color top = Palette.Hex(0x35B6FF), bottom = Palette.Hex(0x0B3A8F);
            for (int y = 0; y < h; y++)
            {
                float v = y / (h - 1f);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (w - 1f);
                    Color c = Color.Lerp(bottom, top, Mathf.Pow(v, 0.8f));

                    // Light rays fanning out from above the top edge.
                    float dx = u - 0.5f, dy = v - 1.25f;
                    float angle = Mathf.Atan2(dx, -dy);
                    float ray = Mathf.Clamp01(Mathf.Sin(angle * 9f + 0.4f) * 2.2f);
                    float fade = Mathf.Clamp01(1.15f - Mathf.Sqrt(dx * dx + dy * dy) * 0.75f);
                    c = Color.Lerp(c, Color.white, ray * fade * 0.22f);

                    // Glow behind the ship.
                    float glow = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.62f)) * 1.5f);
                    c = Color.Lerp(c, Palette.Hex(0x9BE3FF), glow * glow * 0.35f);

                    // Gentle swell bands near the bottom.
                    float swell = Mathf.Sin(u * 18f + v * 9f) * 0.5f + 0.5f;
                    c = Color.Lerp(c, Palette.Hex(0x0A2F78), (1f - v) * swell * 0.18f);
                    c.a = 1f;
                    r.Set(x, y, c);
                }
            }
        }

        /// <summary>
        /// Ship + explosion (+ foreground waves). <paramref name="scale"/> maps design units to pixels (1 = canvas
        /// width equals 432 units); adaptive icons use about 0.78 so the art stays inside the safe zone.
        /// </summary>
        public static void DrawForeground(Raster r, float scale, bool withWaves)
        {
            float cx = r.Width * 0.5f, cy = r.Height * 0.5f;
            // Design point (dx, dy) relative to the design centre (216, 216) → pixel.
            Func<float, float> inX = px => (px - cx) / scale + 216f;
            Func<float, float> inY = py => (py - cy) / scale + 216f;

            void Draw(Func<float, float, float> sdf, Func<float, float, Color> fill, float outline)
            {
                if (outline > 0f)
                {
                    r.Shape((px, py) => (sdf(inX(px), inY(py)) - outline) * scale, Outline);
                }

                r.Shape((px, py) => sdf(inX(px), inY(py)) * scale, (px, py) => fill(inX(px), inY(py)));
            }

            void Solid(Func<float, float, float> sdf, Color color, float outline = 0f) => Draw(sdf, (x, y) => color, outline);

            const float O = 6.5f;

            // Hull.
            var hull = new[]
            {
                new Vector2(58f, 214f), new Vector2(360f, 214f), new Vector2(398f, 242f),
                new Vector2(352f, 142f), new Vector2(110f, 142f), new Vector2(72f, 172f)
            };
            Draw((x, y) => Raster.Polygon(x, y, hull),
                (x, y) => Color.Lerp(SteelDark, Steel, Mathf.Clamp01((y - 142f) / 72f * 1.2f)), O);
            // Red waterline stripe and light deck rim.
            Solid((x, y) => Mathf.Max(Raster.Polygon(x, y, hull), Mathf.Abs(y - 168f) - 10f), Red);
            Solid((x, y) => Mathf.Max(Raster.Polygon(x, y, hull), Mathf.Abs(y - 205f) - 5f), SteelLight);
            // Portholes.
            for (int i = 0; i < 6; i++)
            {
                float px = 120f + i * 38f;
                Solid((x, y) => Raster.Circle(x, y, px, 188f, 6f), Palette.Hex(0xFFE9A8), 2.5f);
            }

            // Funnel with a red band.
            Draw((x, y) => Raster.RoundBox(x, y, 152f, 246f, 18f, 30f, 6f), (x, y) => Color.Lerp(SteelDark, Steel, Mathf.Clamp01((x - 134f) / 36f)), O);
            Solid((x, y) => Mathf.Max(Raster.RoundBox(x, y, 152f, 246f, 18f, 30f, 6f), Mathf.Abs(y - 262f) - 8f), Red);

            // Bridge: two stacked blocks, windows, mast and flag.
            Draw((x, y) => Raster.RoundBox(x, y, 232f, 244f, 46f, 30f, 8f), (x, y) => Color.Lerp(Steel, SteelLight, Mathf.Clamp01((y - 214f) / 60f)), O);
            Draw((x, y) => Raster.RoundBox(x, y, 232f, 290f, 28f, 18f, 7f), (x, y) => Color.Lerp(Steel, SteelLight, Mathf.Clamp01((y - 272f) / 36f)), O);
            Solid((x, y) => Raster.RoundBox(x, y, 232f, 292f, 20f, 7f, 3f), Palette.Hex(0x7FD6FF));
            for (int i = 0; i < 3; i++)
            {
                float px = 208f + i * 24f;
                Solid((x, y) => Raster.RoundBox(x, y, px, 246f, 7f, 7f, 2f), Palette.Hex(0x7FD6FF));
            }

            Solid((x, y) => Raster.Segment(x, y, 232f, 306f, 232f, 352f, 7f), Outline);
            Solid((x, y) => Raster.Segment(x, y, 232f, 306f, 232f, 350f, 3.2f), SteelLight);
            Solid((x, y) => Raster.Polygon(x, y, new[] { new Vector2(234f, 350f), new Vector2(264f, 341f), new Vector2(234f, 332f) }), Red, 2.5f);

            // Turrets with barrels: forward pair raised, aft one.
            Turret(Solid, 306f, 226f, 1f);
            Turret(Solid, 96f, 226f, 0.85f);

            // Explosion burst on the bow.
            DrawBurst(Solid, 332f, 304f, 58f);

            if (withWaves)
            {
                DrawWaves(Draw, Solid);
            }
        }

        private static void Turret(Action<Func<float, float, float>, Color, float> solid, float x0, float y0, float k)
        {
            solid((x, y) => Raster.Segment(x, y, x0 + 6f * k, y0 + 14f * k, x0 + 62f * k, y0 + 34f * k, 11f * k), Outline, 0f);
            solid((x, y) => Raster.Segment(x, y, x0 + 6f * k, y0 + 14f * k, x0 + 62f * k, y0 + 34f * k, 6f * k), SteelLight, 0f);
            solid((x, y) => Raster.RoundBox(x, y, x0, y0 + 8f * k, 28f * k + 6.5f, 17f * k + 6.5f, 10f * k), Outline, 0f);
            solid((x, y) => Raster.RoundBox(x, y, x0, y0 + 8f * k, 28f * k, 17f * k, 8f * k), Steel, 0f);
            solid((x, y) => Raster.RoundBox(x, y, x0 - 5f * k, y0 + 14f * k, 16f * k, 6f * k, 4f * k), SteelLight, 0f);
        }

        private static void DrawBurst(Action<Func<float, float, float>, Color, float> solid, float bx, float by, float radius)
        {
            Vector2[] Star(float outer, float inner, float rotation)
            {
                const int spikes = 9;
                var pts = new Vector2[spikes * 2];
                for (int i = 0; i < pts.Length; i++)
                {
                    float a = rotation + i * Mathf.PI / spikes;
                    float rad = i % 2 == 0 ? outer : inner;
                    pts[i] = new Vector2(bx + Mathf.Cos(a) * rad, by + Mathf.Sin(a) * rad);
                }

                return pts;
            }

            Vector2[] outerStar = Star(radius, radius * 0.58f, 0.2f);
            Vector2[] midStar = Star(radius * 0.76f, radius * 0.44f, 0.55f);
            Vector2[] coreStar = Star(radius * 0.46f, radius * 0.28f, 0.1f);
            solid((x, y) => Raster.Polygon(x, y, outerStar), Red, 6.5f);
            solid((x, y) => Raster.Polygon(x, y, midStar), Orange, 0f);
            solid((x, y) => Raster.Polygon(x, y, coreStar), Yellow, 0f);
        }

        private static void DrawWaves(
            Action<Func<float, float, float>, Func<float, float, Color>, float> draw,
            Action<Func<float, float, float>, Color, float> solid)
        {
            // Back swell, then a white-capped front wave that hides the keel.
            draw((x, y) => y - (146f + Mathf.Sin(x / 26f) * 9f) - 6f, (x, y) => Color.Lerp(Palette.Hex(0x1B78C9), Palette.Hex(0x2C9CF0), Mathf.Clamp01((y - 90f) / 60f)), 6.5f);
            solid((x, y) => Mathf.Abs(y - (150f + Mathf.Sin(x / 26f) * 9f)) - 4f, Palette.Hex(0xE8F6FF), 0f);
            draw((x, y) => y - (124f + Mathf.Sin(x / 30f + 2f) * 8f) - 4f, (x, y) => Color.Lerp(Palette.Hex(0x0E5DB0), Palette.Hex(0x1B78C9), Mathf.Clamp01((y - 60f) / 70f)), 6.5f);
            solid((x, y) => Mathf.Abs(y - (127f + Mathf.Sin(x / 30f + 2f) * 8f)) - 3.5f, Palette.Hex(0xE8F6FF), 0f);
        }
    }
}
