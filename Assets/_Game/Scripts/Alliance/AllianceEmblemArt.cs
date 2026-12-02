using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Alliance
{
    /// <summary>
    /// 2.txt §3: preset alliance emblems. Six shapes × six colours are painted into small sprites
    /// (no art file, no download size) and cached; the chosen pair is stored in the alliance save.
    /// </summary>
    public static class AllianceEmblemArt
    {
        public const int Size = 64;
        private static readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();

        private static readonly Color32[] Colors =
        {
            new Color32(212, 175, 99, 255),
            new Color32(190, 55, 55, 255),
            new Color32(76, 130, 200, 255),
            new Color32(76, 150, 90, 255),
            new Color32(150, 90, 190, 255),
            new Color32(200, 205, 210, 255)
        };

        public static Sprite Get(int shape, int color)
        {
            int key = Mathf.Clamp(shape, 0, 5) * 10 + Mathf.Clamp(color, 0, 5);
            if (cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            Color32[] pixels = BuildPixels(shape, color);
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "AllianceEmblem_" + shape + "_" + color,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            cache[key] = sprite;
            return sprite;
        }

        /// <summary>Pure pixel pass; transparent outside the shape, solid colour inside with a dark rim.</summary>
        public static Color32[] BuildPixels(int shape, int color)
        {
            shape = Mathf.Clamp(shape, 0, 5);
            Color32 fill = Colors[Mathf.Clamp(color, 0, 5)];
            Color32 rim = new Color32((byte)(fill.r * 0.55f), (byte)(fill.g * 0.55f), (byte)(fill.b * 0.55f), 255);
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = (x + 0.5f - Size * 0.5f) / (Size * 0.5f);
                    float dy = (y + 0.5f - Size * 0.5f) / (Size * 0.5f);
                    float edge = ShapeDistance(shape, dx, dy);
                    if (edge > 1f) pixels[y * Size + x] = new Color32(0, 0, 0, 0);
                    else if (edge > 0.82f) pixels[y * Size + x] = rim;
                    else pixels[y * Size + x] = fill;
                }
            }
            return pixels;
        }

        /// <summary>Normalised distance: 0 at the centre, 1 at the shape edge.</summary>
        private static float ShapeDistance(int shape, float dx, float dy)
        {
            switch (shape)
            {
                case 1: // shield: flat top, tapering to a point
                {
                    float t = Mathf.Clamp01((dy + 1f) * 0.5f); // 0 bottom .. 1 top
                    float width = Mathf.Lerp(0.15f, 1f, Mathf.Pow(t, 0.6f));
                    return Mathf.Abs(dx) / width;
                }
                case 2: // triangle
                    return Mathf.Max(Mathf.Abs(dx) / (0.9f + dy * 0.1f), (-dy - 0.2f) / 0.8f);
                case 3: // diamond
                    return Mathf.Abs(dx) + Mathf.Abs(dy);
                case 4: // five-point star
                {
                    float angle = Mathf.Atan2(dy, dx);
                    float radius = Mathf.Sqrt(dx * dx + dy * dy);
                    float petals = 0.58f + 0.42f * Mathf.Cos(5f * angle);
                    return radius / Mathf.Max(0.05f, petals);
                }
                case 5: // hexagon
                {
                    float ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);
                    return Mathf.Max(ax * 0.866f + ay * 0.5f, ay);
                }
                default: // circle
                    return Mathf.Sqrt(dx * dx + dy * dy);
            }
        }
    }
}
