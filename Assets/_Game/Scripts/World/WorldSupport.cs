using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.SaveSystem;
using UnityEngine;

namespace Deadzone.World
{
    /// <summary>WM.06 base shield: time-limited protection, extendable up to 72 hours, saved as a UTC timestamp.</summary>
    public sealed class WorldShieldService
    {
        public const int MaxShieldHours = 72;

        private readonly PlayerData data;
        private readonly IGameClock clock;
        private readonly Action onChanged;

        public WorldShieldService(PlayerData data, IGameClock clock, Action onChanged)
        {
            this.data = data;
            this.clock = clock;
            this.onChanged = onChanged;
            if (data.world == null) data.world = new WorldProgressData();
        }

        private WorldProgressData World => data.world;
        public long UntilUtc => World.shieldUntilUtc;
        public bool IsActive => untilWorld() > clock.UtcNowSeconds;
        public long RemainingSeconds => Math.Max(0, untilWorld() - clock.UtcNowSeconds);

        private long untilWorld() => World.shieldUntilUtc;

        /// <summary>Adds hours to the shield, capped at <see cref="MaxShieldHours"/> total remaining.</summary>
        public bool Grant(int hours)
        {
            if (hours <= 0) return false;
            long now = clock.UtcNowSeconds;
            long baseTime = Math.Max(now, World.shieldUntilUtc);
            long cap = now + MaxShieldHours * 3600L;
            long target = Math.Min(cap, baseTime + hours * 3600L);
            if (target <= World.shieldUntilUtc) return false;
            World.shieldUntilUtc = target;
            onChanged?.Invoke();
            return true;
        }

        public bool Revoke()
        {
            if (!IsActive) return false;
            World.shieldUntilUtc = 0;
            onChanged?.Invoke();
            return true;
        }
    }

    /// <summary>WM.06 scouting: a small team reveals target intel after a travel time; reports expire after 24 h.</summary>
    public sealed class WorldScoutService
    {
        public const int SecondsPerTile = 10;
        public const int MaxScouts = 2;
        public const int ReportLifetimeSeconds = 86400;

        private readonly PlayerData data;
        private readonly IGameClock clock;
        private readonly Action onChanged;

        public WorldScoutService(PlayerData data, IGameClock clock, Action onChanged)
        {
            this.data = data;
            this.clock = clock;
            this.onChanged = onChanged;
            if (data.world == null) data.world = new WorldProgressData();
            Sanitize();
        }

        private WorldProgressData World => data.world;
        public IReadOnlyList<WorldScoutReportData> Reports => World.scouts;

        public long TravelSeconds(Vector2Int target)
        {
            int distance = Mathf.Abs(target.x - WorldSettings.WorldCenter.x) + Mathf.Abs(target.y - WorldSettings.WorldCenter.y);
            return Math.Max(5, distance * SecondsPerTile);
        }

        public bool Send(WorldEntity entity, out WorldScoutReportData report)
        {
            report = null;
            if (entity == null || !WorldGrid.InBounds(entity.x, entity.y)) return false;
            if (World.scouts.Count >= MaxScouts) return false;
            long now = clock.UtcNowSeconds;
            report = new WorldScoutReportData
            {
                entityId = entity.id,
                x = entity.x,
                y = entity.y,
                kind = (int)entity.kind,
                level = entity.level,
                resource = (int)entity.resource,
                amount = entity.amount,
                arriveUtc = now + TravelSeconds(new Vector2Int(entity.x, entity.y))
            };
            World.scouts.Add(report);
            onChanged?.Invoke();
            return true;
        }

        public bool IsReady(WorldScoutReportData report) => report != null && clock.UtcNowSeconds >= report.arriveUtc;

        /// <summary>Removes expired reports; returns how many were dropped.</summary>
        public int Process()
        {
            long now = clock.UtcNowSeconds;
            int removed = World.scouts.RemoveAll(r => r == null || now > r.arriveUtc + ReportLifetimeSeconds);
            if (removed > 0) onChanged?.Invoke();
            return removed;
        }

        private void Sanitize()
        {
            if (World.scouts == null) World.scouts = new List<WorldScoutReportData>();
            World.scouts.RemoveAll(r => r == null || string.IsNullOrEmpty(r.entityId) || !WorldGrid.InBounds(r.x, r.y));
        }
    }

    /// <summary>WM.06 base relocation on the large world: saved coordinates and a 24-hour cooldown.</summary>
    public sealed class WorldRelocationService
    {
        public const int CooldownSeconds = 24 * 3600;

        private readonly PlayerData data;
        private readonly IGameClock clock;
        private readonly Action onChanged;

        public WorldRelocationService(PlayerData data, IGameClock clock, Action onChanged)
        {
            this.data = data;
            this.clock = clock;
            this.onChanged = onChanged;
            if (data.world == null) data.world = new WorldProgressData();
            if (!WorldGrid.InBounds(data.world.baseX, data.world.baseY))
            {
                data.world.baseX = WorldSettings.WorldCenter.x;
                data.world.baseY = WorldSettings.WorldCenter.y;
            }
        }

        private WorldProgressData World => data.world;
        public Vector2Int BaseTile => new Vector2Int(World.baseX, World.baseY);
        public long LastRelocateUtc => World.lastRelocateUtc;
        public long CooldownRemaining => Math.Max(0, World.lastRelocateUtc + CooldownSeconds - clock.UtcNowSeconds);

        public bool CanRelocate(Vector2Int tile) =>
            WorldGrid.InBounds(tile.x, tile.y) && tile != BaseTile && CooldownRemaining <= 0;

        public bool Relocate(Vector2Int tile)
        {
            if (!CanRelocate(tile)) return false;
            World.baseX = tile.x;
            World.baseY = tile.y;
            World.lastRelocateUtc = clock.UtcNowSeconds;
            onChanged?.Invoke();
            return true;
        }
    }
}
