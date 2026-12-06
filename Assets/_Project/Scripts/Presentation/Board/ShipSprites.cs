using System.Collections.Generic;
using FleetDuel.Presentation.UI;
using UnityEngine;

namespace FleetDuel.Presentation.Board
{
    /// <summary>
    /// Top-down ship sprites painted in code (one per ship type, cached): pointed bow, rounded stern, outlined
    /// hull with shading, planked deck, and details that fit the ship (bridge, funnel, turrets, flight deck).
    /// The ship points right (+x); <see cref="ShipView"/> rotates it for vertical placement.
    /// </summary>
    public static class ShipSprites
    {
        public const int PixelsPerCell = 96;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        private static readonly Color Outline = Palette.Hex(0x1F2C40);
        private static readonly Color HullLight = Palette.Hex(0xD7DFE9);
        private static readonly Color HullDark = Palette.Hex(0x8196AF);
        private static readonly Color DeckLight = Palette.Hex(0xA9B6C7);
        private static readonly Color DeckDark = Palette.Hex(0x7D8EA6);
        private static readonly Color Accent = Palette.Hex(0xE06C5A);
        private static readonly Color Metal = Palette.Hex(0x5B6B82);
        private static readonly Color MetalLight = Palette.Hex(0xC4CEDB);

        public static Sprite Get(string typeId, int length)
        {
            string key = typeId + length;
            if (!Cache.TryGetValue(key, out Sprite sprite) || sprite == null)
            {
                sprite = Paint(typeId, length);
                Cache[key] = sprite;
            }

            return sprite;
        }

        private static Sprite Paint(string typeId, int length)
        {
            int s = PixelsPerCell;
            int w = length * s, h = s;
            var raster = new Raster(w, h);
            bool submarine = typeId == "submarine";
            bool carrier = typeId == "carrier";

            float margin = s * 0.07f;
            float hullStart = margin;
            float hullLength = w - margin * 2f;
            float maxHalf = s * 0.40f;
            float bowLength = Mathf.Min(s * (submarine ? 0.8f : 1.25f), hullLength * 0.45f);
            float sternRound = Mathf.Min(s * (submarine ? 0.7f : 0.5f), hullLength * 0.3f);
            float cy = h * 0.5f;

            float HalfWidth(float a)
            {
                if (a <= 0f || a >= hullLength)
                {
                    return 0f;
                }

                if (a < sternRound)
                {
                    float k = (sternRound - a) / sternRound;
                    return maxHalf * Mathf.Pow(Mathf.Max(0f, 1f - k * k), 0.55f);
                }

                float bowStart = hullLength - bowLength;
                if (a > bowStart)
                {
                    float t = (a - bowStart) / bowLength;
                    return maxHalf * (submarine ? Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) : 1f - Mathf.Pow(t, 2.1f));
                }

                return maxHalf;
            }

            float HullSdf(float x, float y, float scale)
            {
                float a = x - hullStart;
                float hw = HalfWidth(a) * scale;
                float slope = (HalfWidth(a + 1.5f) - HalfWidth(a - 1.5f)) * scale / 3f;
                float d = (Mathf.Abs(y - cy) - hw) / Mathf.Sqrt(1f + slope * slope);
                // Beyond the two ends the profile is zero; make distance grow smoothly there.
                if (a < 0f)
                {
                    d = Mathf.Max(d, -a);
                }
                else if (a > hullLength)
                {
                    d = Mathf.Max(d, a - hullLength);
                }

                return d;
            }

            Color hullLight = submarine ? Palette.Hex(0x5E8B9B) : HullLight;
            Color hullDark = submarine ? Palette.Hex(0x2E5565) : HullDark;
            Color deckLight = submarine ? Palette.Hex(0x4A7686) : (carrier ? Palette.Hex(0x7E8A99) : DeckLight);
            Color deckDark = submarine ? Palette.Hex(0x2B4E5D) : (carrier ? Palette.Hex(0x5F6C7D) : DeckDark);

            // Outline then shaded hull body.
            raster.Shape((x, y) => HullSdf(x, y, 1f), Outline);
            float ow = s * 0.045f;
            raster.Shape((x, y) => HullSdf(x, y, 1f) + ow, (x, y) =>
            {
                float side = Mathf.Clamp01((y - cy) / maxHalf * 0.5f + 0.5f); // 0 = bottom, 1 = top
                Color c = Color.Lerp(hullDark, hullLight, side);
                // Light from the top-left: brighten towards the stern end, slightly darker at the bow tip.
                float along = (x - hullStart) / hullLength;
                return Color.Lerp(c, Color.white, (1f - along) * 0.06f);
            });

            // Deck inset.
            float deckScale = carrier ? 0.9f : 0.66f;
            float deckInset = s * 0.12f;
            raster.Shape((x, y) => Mathf.Max(HullSdf(x, y, deckScale) + deckInset * (carrier ? 0.5f : 1f), Mathf.Abs(x - (hullStart + hullLength * 0.48f)) - hullLength * 0.43f), (x, y) =>
            {
                float side = Mathf.Clamp01((y - cy) / (maxHalf * deckScale) * 0.5f + 0.5f);
                Color c = Color.Lerp(deckDark, deckLight, side);
                float plank = Mathf.Abs(Mathf.Sin(x / (s * 0.085f)));
                return Color.Lerp(c, deckDark, plank > 0.97f ? 0.35f : 0f);
            });

            if (carrier)
            {
                PaintCarrier(raster, s, w, cy, hullStart, hullLength);
            }
            else if (submarine)
            {
                PaintSubmarine(raster, s, cy, hullStart, hullLength);
            }
            else
            {
                PaintWarship(raster, typeId, s, cy, hullStart, hullLength);
            }

            Texture2D texture = raster.ToTexture("ship-" + typeId);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "ship-" + typeId;
            return sprite;
        }

        // ----- details -----

        private static void Block(Raster r, float cx, float cy, float halfW, float halfH, float radius, Color fill, Color top)
        {
            r.Shape((x, y) => Raster.RoundBox(x, y, cx, cy, halfW + 1.6f, halfH + 1.6f, radius + 1.6f), Outline);
            r.Shape((x, y) => Raster.RoundBox(x, y, cx, cy, halfW, halfH, radius), (x, y) => Color.Lerp(fill, top, Mathf.Clamp01((y - (cy - halfH)) / (2f * halfH))));
        }

        private static void Turret(Raster r, float cx, float cy, float radius, float barrelLength, int barrels)
        {
            for (int i = 0; i < barrels; i++)
            {
                float offset = barrels == 1 ? 0f : (i - (barrels - 1) / 2f) * radius * 0.7f;
                float by = cy + offset;
                r.Shape((x, y) => Raster.Segment(x, y, cx, by, cx + barrelLength, by, radius * 0.26f + 2.4f), Outline);
                r.Shape((x, y) => Raster.Segment(x, y, cx, by, cx + barrelLength, by, radius * 0.26f), Metal);
            }

            r.Shape((x, y) => Raster.Circle(x, y, cx, cy, radius + 1.6f), Outline);
            r.Shape((x, y) => Raster.Circle(x, y, cx, cy, radius), (x, y) => Color.Lerp(Metal, MetalLight, Mathf.Clamp01((y - cy) / radius * 0.5f + 0.5f)));
            r.Shape((x, y) => Raster.Circle(x, y, cx - radius * 0.2f, cy + radius * 0.25f, radius * 0.3f), new Color(1f, 1f, 1f, 0.35f));
        }

        private static void Funnel(Raster r, float cx, float cy, float radiusX, float radiusY)
        {
            r.Shape((x, y) => Raster.Ellipse(x, y, cx, cy, radiusX + 1.6f, radiusY + 1.6f), Outline);
            r.Shape((x, y) => Raster.Ellipse(x, y, cx, cy, radiusX, radiusY), Metal);
            r.Shape((x, y) => Raster.Ellipse(x, y, cx, cy, radiusX * 0.62f, radiusY * 0.62f), Palette.Hex(0x2A3548));
            r.Shape((x, y) => Mathf.Max(Mathf.Abs(x - cx) - radiusX * 0.9f, Mathf.Abs(y - (cy + radiusY * 0.15f)) - radiusY * 0.14f), Accent);
        }

        private static void PaintWarship(Raster r, string typeId, int s, float cy, float start, float length)
        {
            float x(float t) => start + length * t;

            switch (typeId)
            {
                case "destroyer":
                    Turret(r, x(0.72f), cy, s * 0.12f, s * 0.2f, 1);
                    Funnel(r, x(0.32f), cy, s * 0.09f, s * 0.12f);
                    Block(r, x(0.48f), cy, s * 0.14f, s * 0.12f, s * 0.04f, DeckLight, Color.white);
                    break;
                case "cruiser":
                    Turret(r, x(0.8f), cy, s * 0.13f, s * 0.24f, 2);
                    Turret(r, x(0.2f), cy, s * 0.12f, s * 0.22f, 1);
                    Funnel(r, x(0.4f), cy, s * 0.1f, s * 0.13f);
                    Block(r, x(0.58f), cy, s * 0.17f, s * 0.14f, s * 0.05f, DeckLight, Color.white);
                    break;
                default: // battleship
                    Turret(r, x(0.84f), cy, s * 0.15f, s * 0.28f, 2);
                    Turret(r, x(0.7f), cy, s * 0.15f, s * 0.28f, 2);
                    Turret(r, x(0.14f), cy, s * 0.14f, s * 0.26f, 2);
                    Funnel(r, x(0.34f), cy, s * 0.11f, s * 0.14f);
                    Block(r, x(0.5f), cy, s * 0.2f, s * 0.15f, s * 0.05f, DeckLight, Color.white);
                    Block(r, x(0.5f), cy, s * 0.08f, s * 0.07f, s * 0.03f, Palette.Hex(0xE6ECF4), Color.white);
                    break;
            }
        }

        private static void PaintSubmarine(Raster r, int s, float cy, float start, float length)
        {
            Color deck = Palette.Hex(0x3C6577);
            float tower = start + length * 0.52f;
            r.Shape((x, y) => Raster.Segment(x, y, start + length * 0.12f, cy, start + length * 0.9f, cy, s * 0.04f), new Color(0f, 0f, 0f, 0.25f));
            r.Shape((x, y) => Raster.Ellipse(x, y, tower, cy, s * 0.34f + 1.6f, s * 0.15f + 1.6f), Outline);
            r.Shape((x, y) => Raster.Ellipse(x, y, tower, cy, s * 0.34f, s * 0.15f), (x, y) => Color.Lerp(deck, Palette.Hex(0x8DB7C6), Mathf.Clamp01((y - cy) / (s * 0.15f) * 0.5f + 0.5f)));
            r.Shape((x, y) => Raster.Circle(x, y, tower + s * 0.1f, cy, s * 0.06f), Palette.Hex(0x1B2A3A));
            r.Shape((x, y) => Raster.Segment(x, y, tower - s * 0.05f, cy, tower - s * 0.05f, cy + s * 0.2f, s * 0.035f), Metal); // periscope
            r.Shape((x, y) => Mathf.Max(Mathf.Abs(x - (start + length * 0.84f)) - s * 0.05f, Mathf.Abs(y - cy) - s * 0.2f), new Color(0.1f, 0.18f, 0.24f, 0.5f)); // bow planes hint
        }

        private static void PaintCarrier(Raster r, int s, int w, float cy, float start, float length)
        {
            float x(float t) => start + length * t;
            Color paint = new Color(1f, 1f, 1f, 0.85f);

            // Centre line dashes and landing-strip edge lines.
            for (int i = 0; i < 9; i++)
            {
                float a = x(0.1f + i * 0.095f);
                r.Shape((px, py) => Mathf.Max(Mathf.Abs(px - a) - s * 0.11f, Mathf.Abs(py - (cy - s * 0.04f)) - s * 0.018f), paint);
            }

            r.Shape((px, py) => Mathf.Max(Mathf.Abs(px - x(0.46f)) - length * 0.4f, Mathf.Abs(py - (cy - s * 0.24f)) - s * 0.014f), new Color(1f, 0.85f, 0.35f, 0.9f));

            // Island (bridge) on the upper edge.
            Block(r, x(0.62f), cy + s * 0.3f, s * 0.2f, s * 0.1f, s * 0.04f, DeckLight, Color.white);
            Block(r, x(0.6f), cy + s * 0.3f, s * 0.07f, s * 0.05f, s * 0.02f, Palette.Hex(0xE6ECF4), Color.white);

            // Elevators.
            Block(r, x(0.3f), cy - s * 0.04f, s * 0.14f, s * 0.12f, s * 0.02f, Palette.Hex(0x6E7C8E), Palette.Hex(0x8A98AA));
            Block(r, x(0.84f), cy - s * 0.04f, s * 0.12f, s * 0.1f, s * 0.02f, Palette.Hex(0x6E7C8E), Palette.Hex(0x8A98AA));

            // Parked aircraft: tiny crosses.
            for (int i = 0; i < 3; i++)
            {
                float px0 = x(0.12f + i * 0.09f);
                float py0 = cy + s * 0.16f;
                r.Shape((px, py) => Raster.Segment(px, py, px0 - s * 0.07f, py0, px0 + s * 0.07f, py0, s * 0.035f), Accent);
                r.Shape((px, py) => Raster.Segment(px, py, px0, py0 - s * 0.06f, px0, py0 + s * 0.06f, s * 0.03f), Accent);
            }
        }
    }
}
