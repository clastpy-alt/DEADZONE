using Deadzone.World;
using UnityEngine;

namespace Deadzone.UI
{
    /// <summary>
    /// [PLACEHOLDER] Procedural base illustration for the loading screen (09.17): dusk sky, ruined skyline, a fortified command base with lit windows,
    /// radar mast, fence and a searchlight beam, a few shambling silhouettes. Painted once into a small texture (no art file, no download size).
    /// Replaced by the final key art when the brand pass (09.15) delivers it.
    /// </summary>
    public static class LoadingIllustration
    {
        public const int Width = 270, Height = 480;
        public const int VariantCount = 3;

        private static Color[] basePixels;
        private static readonly Texture2D[] cached = new Texture2D[VariantCount];

        public static Texture2D Create() => Create(0);

        /// <summary>Time/weather-aware choice for the loading and login art: storm → storm, night → night, else dusk.</summary>
        public static int VariantFor(long utcSeconds, WorldWeather weather)
        {
            if (weather == WorldWeather.Storm) return 2;
            return WorldTimeOfDay.IsNight(utcSeconds) ? 1 : 0;
        }

        /// <summary>0 = dusk (default), 1 = night, 2 = storm. The loading overlay rotates them per load.</summary>
        public static Texture2D Create(int variant)
        {
            variant = Mathf.Clamp(variant, 0, VariantCount - 1);
            if (cached[variant] != null) return cached[variant];
            Color[] pixels = VariantPixels(variant);
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false)
            {
                name = "LoadingIllustration_PH_" + variant,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            cached[variant] = texture;
            return texture;
        }

        /// <summary>Palette-transformed copy of the painted frame (pure, so every variant is unit-tested).</summary>
        public static Color[] VariantPixels(int variant)
        {
            variant = Mathf.Clamp(variant, 0, VariantCount - 1);
            Color[] source = PaintedPixels();
            var pixels = new Color[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                Color c = source[i];
                if (variant == 1)
                    pixels[i] = new Color(c.r * 0.58f + 0.02f, c.g * 0.68f + 0.03f, c.b * 0.92f + 0.05f, c.a);
                else if (variant == 2)
                {
                    float luma = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
                    pixels[i] = Color.Lerp(c, new Color(luma * 0.82f, luma * 0.85f, luma * 0.90f, c.a), 0.62f);
                }
                else pixels[i] = c;
            }
            return pixels;
        }

        private static Color[] PaintedPixels()
        {
            if (basePixels != null) return basePixels;
            var pixels = new Color[Width * Height];
            Sky(pixels);
            Skyline(pixels, 0.44f, 0.12f, new Color(0.16f, 0.19f, 0.25f), 11);
            Skyline(pixels, 0.37f, 0.08f, new Color(0.09f, 0.11f, 0.15f), 23);
            Hills(pixels);
            Base(pixels);
            Ground(pixels);
            Zombies(pixels);
            basePixels = pixels;
            return basePixels;
        }

        // y counts from the bottom of the texture
        private static void Set(Color[] p, int x, int y, Color c, float alpha = 1f)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            p[y * Width + x] = alpha >= 1f ? c : Color.Lerp(p[y * Width + x], c, alpha);
        }

        private static void Rect(Color[] p, int x, int y, int w, int h, Color c, float alpha = 1f)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++) Set(p, i, j, c, alpha);
        }

        private static void Sky(Color[] p)
        {
            Color top = new Color(0.04f, 0.06f, 0.10f), mid = new Color(0.16f, 0.14f, 0.22f), horizon = new Color(0.78f, 0.42f, 0.22f);
            for (int y = 0; y < Height; y++)
            {
                float t = y / (float)(Height - 1);                         // 0 bottom .. 1 top
                float k = Mathf.Clamp01((t - 0.40f) / 0.60f);
                Color c = k > 0.45f ? Color.Lerp(mid, top, (k - 0.45f) / 0.55f) : Color.Lerp(horizon, mid, k / 0.45f);
                for (int x = 0; x < Width; x++) p[y * Width + x] = c;
            }
            var rnd = new System.Random(5);
            for (int i = 0; i < 70; i++) Set(p, rnd.Next(Width), (int)(Height * (0.55f + 0.45f * (float)rnd.NextDouble())), new Color(0.85f, 0.88f, 0.95f), 0.35f + 0.5f * (float)rnd.NextDouble());
            // moon
            int mx = 218, my = 345;
            for (int y = -14; y <= 14; y++)
                for (int x = -14; x <= 14; x++)
                    if (x * x + y * y <= 196) Set(p, mx + x, my + y, new Color(0.93f, 0.9f, 0.8f), x * x + y * y > 150 ? 0.7f : 1f);
        }

        private static void Skyline(Color[] p, float baseHeight, float variation, Color color, int seed)
        {
            var rnd = new System.Random(seed);
            int x = 0;
            while (x < Width)
            {
                int w = 8 + rnd.Next(18);
                int h = (int)(Height * (baseHeight + variation * (float)rnd.NextDouble()));
                Rect(p, x, 0, w, h, color);
                if (rnd.Next(3) == 0) Rect(p, x + w / 2, h, 2, 6 + rnd.Next(10), color);   // broken antenna
                for (int i = 0; i < 3; i++) Rect(p, x + 2 + rnd.Next(Mathf.Max(1, w - 4)), rnd.Next(Mathf.Max(1, h)), 2, 2, new Color(0.05f, 0.06f, 0.08f)); // dark windows
                x += w + rnd.Next(4);
            }
        }

        private static void Hills(Color[] p)
        {
            Color c = new Color(0.05f, 0.07f, 0.09f);
            for (int x = 0; x < Width; x++)
            {
                int h = (int)(Height * (0.32f + 0.025f * Mathf.Sin(x * 0.035f) + 0.015f * Mathf.Sin(x * 0.11f + 1f)));
                Rect(p, x, 0, 1, h, c);
            }
        }

        private static void Base(Color[] p)
        {
            Color wall = new Color(0.10f, 0.13f, 0.12f), roof = new Color(0.07f, 0.09f, 0.09f), glow = new Color(1f, 0.78f, 0.35f);
            int gx = 40, gy = (int)(Height * 0.30f);
            // searchlight beam (drawn first, behind the building)
            for (int y = 0; y < 150; y++)
            {
                int cx = gx + 150 + (int)(y * 0.55f), half = 4 + y / 8;
                for (int x = -half; x <= half; x++) Set(p, cx + x, gy + 78 + y, new Color(1f, 0.95f, 0.75f), 0.10f * (1f - y / 160f));
            }
            Rect(p, gx, gy, 190, 46, wall);                 // main hall
            Rect(p, gx - 4, gy + 44, 198, 6, roof);         // roof slab
            Rect(p, gx + 20, gy + 50, 72, 34, wall);        // command tower
            Rect(p, gx + 16, gy + 82, 80, 5, roof);
            Rect(p, gx + 56, gy + 87, 2, 40, roof);         // mast
            for (int i = 0; i < 3; i++) Rect(p, gx + 48, gy + 98 + i * 9, 18 - i * 4, 1, roof);
            Rect(p, gx + 56, gy + 127, 3, 3, new Color(0.9f, 0.2f, 0.18f));   // beacon
            for (int i = 0; i < 5; i++) Rect(p, gx + 26 + i * 13, gy + 62, 7, 8, glow, 0.95f);   // tower windows
            for (int i = 0; i < 8; i++) Rect(p, gx + 12 + i * 22, gy + 22, 9, 8, glow, i % 3 == 0 ? 0.35f : 0.9f);  // hall windows
            Rect(p, gx + 150, gy + 50, 3, 30, roof);        // flag pole
            Rect(p, gx + 153, gy + 66, 16, 10, new Color(0.55f, 0.12f, 0.1f));
            for (int i = 0; i < 4; i++) Rect(p, gx + 100 + i * 22, gy + 50, 14, 3, wall);   // roof equipment
            // corner guard posts and fence
            Rect(p, gx - 20, gy, 14, 62, wall); Rect(p, gx - 24, gy + 60, 22, 5, roof); Rect(p, gx - 16, gy + 46, 4, 4, glow);
            Rect(p, gx + 196, gy, 14, 62, wall); Rect(p, gx + 192, gy + 60, 22, 5, roof); Rect(p, gx + 200, gy + 46, 4, 4, glow);
            for (int x = 0; x < Width; x += 7) { Rect(p, x, gy - 6, 1, 14, roof); }
            Rect(p, 0, gy + 4, Width, 1, roof);
        }

        private static void Ground(Color[] p)
        {
            int top = (int)(Height * 0.30f) - 8;
            for (int y = 0; y < top; y++)
            {
                float k = y / (float)top;
                Color c = Color.Lerp(new Color(0.015f, 0.02f, 0.025f), new Color(0.07f, 0.075f, 0.08f), k);
                for (int x = 0; x < Width; x++) p[y * Width + x] = c;
            }
            Rect(p, 112, 0, 46, top, new Color(0.10f, 0.105f, 0.11f), 0.9f);   // road to the gate
            Rect(p, 133, 0, 3, top, new Color(0.75f, 0.6f, 0.2f), 0.55f);
        }

        private static void Zombies(Color[] p)
        {
            Color c = new Color(0.015f, 0.02f, 0.02f);
            // 2026-12-01 design pass: the shambling silhouettes sit in the fog band above the ground line,
            // where the loading screen actually shows them (they used to be hidden behind the bottom shade).
            // Against the orange horizon band, like the preview: the silhouettes read clearly there
            // (their old spot sat behind the base roofline and disappeared).
            int[] xs = { 16, 58, 112, 204, 246 };
            int baseY = (int)(Height * 0.405f);
            for (int i = 0; i < xs.Length; i++)
            {
                int x = xs[i], y = baseY + (i % 2) * 4, h = 34 + (i % 3) * 4;
                float alpha = 0.95f - i * 0.13f;                  // distance fades the far ones
                Rect(p, x, y, 5, h, c, alpha);                    // body
                Rect(p, x - 1, y + h, 8, 6, c, alpha);            // head
                Rect(p, x + 6, y + h - 9, 9, 2, c, alpha);        // reaching arm
                Rect(p, x - 4, y + 3, 3, h / 2, c, alpha);        // hanging arm
                Rect(p, x + 1, y - 1, 2, 12, c, alpha);           // legs
                Rect(p, x + 4, y - 1, 2, 12, c, alpha);
            }
        }
    }
}
