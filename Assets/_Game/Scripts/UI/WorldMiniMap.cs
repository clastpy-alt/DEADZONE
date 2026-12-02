using Deadzone.World;
using UnityEngine;

namespace Deadzone.UI
{
    /// <summary>
    /// 1.txt §28: a 32×32 regional minimap. Paints explored terrain, node colours, the player base and
    /// the current selection into one small texture (no art file, no download size).
    /// </summary>
    public static class WorldMiniMap
    {
        public const int Size = WorldMap.Size;

        public static Texture2D Create(int exploredRadius, string selectedId)
        {
            Color32[] pixels = BuildPixels(exploredRadius, selectedId);
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "WorldMiniMap",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>Pure pixel pass (also used by tests because the texture itself is not readable).</summary>
        public static Color32[] BuildPixels(int exploredRadius, string selectedId)
        {
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    bool visible = WorldMap.IsVisible(x, y, exploredRadius);
                    Color32 color = visible ? new Color32(52, 60, 48, 255) : new Color32(12, 16, 20, 255);
                    WorldNode node = WorldMap.At(x, y);
                    if (visible && node != null) color = ColorFor(node.kind);
                    pixels[y * Size + x] = color;
                }
            }

            if (WorldMap.IsVisible(WorldMap.BaseX, WorldMap.BaseY, exploredRadius))
                pixels[WorldMap.BaseY * Size + WorldMap.BaseX] = new Color32(212, 175, 99, 255);
            WorldNode selected = WorldMap.Get(selectedId);
            if (selected != null && WorldMap.IsVisible(selected.x, selected.y, exploredRadius))
                pixels[selected.y * Size + selected.x] = new Color32(245, 245, 240, 255);
            return pixels;
        }

        public static Color32 ColorFor(WorldNodeKind kind)
        {
            switch (kind)
            {
                case WorldNodeKind.PlayerBase: return new Color32(212, 175, 99, 255);
                case WorldNodeKind.ResourceNode: return new Color32(120, 150, 90, 255);
                case WorldNodeKind.Forest: return new Color32(64, 104, 64, 255);
                case WorldNodeKind.OilField: return new Color32(90, 90, 110, 255);
                case WorldNodeKind.ZombieHorde: return new Color32(160, 70, 60, 255);
                case WorldNodeKind.MutantBoss: return new Color32(190, 50, 50, 255);
                case WorldNodeKind.StrategicLocation: return new Color32(200, 160, 60, 255);
                default: return new Color32(110, 120, 130, 255);
            }
        }
    }
}
