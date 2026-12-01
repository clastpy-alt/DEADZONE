using UnityEngine;

namespace Deadzone.World
{
    /// <summary>
    /// WM.02 camera math for the large world: pan/zoom limits and screen↔tile mapping, kept pure so the
    /// streamer, the HUD and tests agree. The render side arrives with WM.08; this is the shared rule set.
    /// </summary>
    public static class WorldCameraMath
    {
        public const float MinHalfViewTiles = 6f;
        public const float MaxHalfViewTiles = 220f;

        /// <summary>Keeps the camera centre so the visible rectangle stays inside the world (or centred when zoomed out).</summary>
        public static Vector2 ClampCenter(Vector2 center, float halfViewTiles, float aspect = 1f)
        {
            float halfX = Mathf.Max(0f, halfViewTiles * Mathf.Max(0.1f, aspect));
            float halfY = Mathf.Max(0f, halfViewTiles);
            float x = WorldSettings.Width <= halfX * 2f
                ? WorldSettings.Width * 0.5f
                : Mathf.Clamp(center.x, halfX, WorldSettings.Width - halfX);
            float y = WorldSettings.Height <= halfY * 2f
                ? WorldSettings.Height * 0.5f
                : Mathf.Clamp(center.y, halfY, WorldSettings.Height - halfY);
            return new Vector2(x, y);
        }

        public static Vector2 Pan(Vector2 center, Vector2 deltaTiles, float halfViewTiles, float aspect = 1f)
            => ClampCenter(center + deltaTiles, halfViewTiles, aspect);

        public static float ClampHalfView(float halfView) => Mathf.Clamp(halfView, MinHalfViewTiles, MaxHalfViewTiles);

        /// <summary>Screen position (0..1) → world tile at the given camera state. Aspect widens the X axis.</summary>
        public static Vector2 ScreenToTile(Vector2 screen01, Vector2 center, float halfViewTiles, float aspect = 1f)
        {
            float halfX = halfViewTiles * Mathf.Max(0.1f, aspect);
            return new Vector2(
                center.x + (screen01.x - 0.5f) * 2f * halfX,
                center.y + (screen01.y - 0.5f) * 2f * halfViewTiles);
        }

        /// <summary>World tile → screen position (0..1); useful for edge markers and cursor reads.</summary>
        public static Vector2 TileToScreen(Vector2 tile, Vector2 center, float halfViewTiles, float aspect = 1f)
        {
            float halfX = Mathf.Max(0.01f, halfViewTiles * Mathf.Max(0.1f, aspect));
            float halfY = Mathf.Max(0.01f, halfViewTiles);
            return new Vector2(
                0.5f + (tile.x - center.x) / (2f * halfX),
                0.5f + (tile.y - center.y) / (2f * halfY));
        }

        /// <summary>Chunk the camera is over — the streamer's centre argument.</summary>
        public static Vector2Int CenterChunk(Vector2 centerTile) => WorldGrid.ChunkOf(
            Mathf.Clamp(Mathf.FloorToInt(centerTile.x), 0, WorldSettings.Width - 1),
            Mathf.Clamp(Mathf.FloorToInt(centerTile.y), 0, WorldSettings.Height - 1));
    }

    /// <summary>
    /// WM.02 coordinate navigation: parse "x:y" / "x,y" / "x y", keep inside the world, name the region.
    /// </summary>
    public static class WorldNavigation
    {
        public static bool TryParse(string text, out Vector2Int tile)
        {
            tile = default;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string[] parts = text.Trim().Split(new[] { ':', ',', ';', ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) return false;
            if (!int.TryParse(parts[0], out int x) || !int.TryParse(parts[1], out int y)) return false;
            if (!WorldGrid.InBounds(x, y)) return false;
            tile = new Vector2Int(x, y);
            return true;
        }

        public static string Format(Vector2Int tile) => tile.x + ":" + tile.y;

        public static Vector2Int Clamp(Vector2Int tile) => new Vector2Int(
            Mathf.Clamp(tile.x, 0, WorldSettings.Width - 1),
            Mathf.Clamp(tile.y, 0, WorldSettings.Height - 1));

        /// <summary>Localized biome name for a world tile.</summary>
        public static string RegionName(int x, int y)
        {
            WorldBiome biome = WorldRegions.BiomeAt(x, y);
            string key = WorldRegions.KeyOf(biome);
            return Core.Loc.Has(key) ? Core.Loc.T(key) : biome.ToString();
        }

        /// <summary>Home-map node coordinates → large-world tile (the saved map is centred).</summary>
        public static Vector2Int HomeToWorld(Vector2Int home) => WorldGrid.TryHomeToWorld(home.x, home.y, out Vector2Int world)
            ? world
            : new Vector2Int(home.x + WorldSettings.HomeOriginX, home.y + WorldSettings.HomeOriginY);
    }
}
