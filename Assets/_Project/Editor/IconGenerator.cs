using System.IO;
using UnityEditor;
using UnityEngine;

namespace FleetDuel.Editor
{
    /// <summary>Draws the 1024x1024 app icon (navy sea, teal grid, ship and a red hit marker) into a PNG asset.</summary>
    public static class IconGenerator
    {
        public const string IconPath = "Assets/_Project/Art/AppIcon.png";
        private const int Size = 1024;

        public static Texture2D GenerateAndImport()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = new Color[Size * Size];

            Color top = Hex(0x1A4E80), bottom = Hex(0x061328), teal = Hex(0x2EC4B6);
            Color hull = Hex(0xE6ECF2), deck = Hex(0x8597AE), red = Hex(0xE63946), fire = Hex(0xFF8C42);

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = (x + 0.5f) / Size, v = (y + 0.5f) / Size;
                    Color c = Color.Lerp(bottom, top, v);

                    // Grid lines.
                    float cell = 1f / 6f;
                    float gx = Mathf.Abs(Mathf.Repeat(u, cell) - cell / 2f) - cell / 2f + 0.004f;
                    float gy = Mathf.Abs(Mathf.Repeat(v, cell) - cell / 2f) - cell / 2f + 0.004f;
                    if (gx > 0f || gy > 0f)
                    {
                        c = Color.Lerp(c, teal, 0.35f);
                    }

                    // Ship: a pill from (0.2, 0.42) to (0.8, 0.42), with a deck stripe and turrets.
                    float ship = Capsule(u, v, 0.24f, 0.4f, 0.76f, 0.4f, 0.075f);
                    c = Color.Lerp(c, hull, ship);
                    c = Color.Lerp(c, deck, Capsule(u, v, 0.32f, 0.4f, 0.68f, 0.4f, 0.018f));
                    for (int t = 0; t < 3; t++)
                    {
                        c = Color.Lerp(c, hull, Disc(u, v, 0.38f + t * 0.12f, 0.4f, 0.032f));
                    }

                    // Hit marker: glow + red cross on the upper right.
                    float glow = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(0.68f, 0.68f)) / 0.2f);
                    c = Color.Lerp(c, fire, glow * glow * 0.85f);
                    float cross = Cross(u - 0.68f, v - 0.68f, 0.11f, 0.026f);
                    c = Color.Lerp(c, red, cross);

                    c.a = 1f;
                    pixels[y * Size + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(IconPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        }

        private static float Disc(float u, float v, float cx, float cy, float r)
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(cx, cy));
            return Mathf.Clamp01((r - d) * Size + 0.5f);
        }

        private static float Capsule(float u, float v, float ax, float ay, float bx, float by, float r)
        {
            var p = new Vector2(u, v);
            var a = new Vector2(ax, ay);
            var b = new Vector2(bx, by);
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            float d = Vector2.Distance(p, a + ab * t);
            return Mathf.Clamp01((r - d) * Size + 0.5f);
        }

        private static float Cross(float x, float y, float half, float thickness)
        {
            float d1 = Mathf.Abs(x - y) / 1.41421f;
            float d2 = Mathf.Abs(x + y) / 1.41421f;
            float extent = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            float line = Mathf.Clamp01((thickness - Mathf.Min(d1, d2)) * Size + 0.5f);
            return line * Mathf.Clamp01((half - extent) * Size + 0.5f);
        }

        private static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
