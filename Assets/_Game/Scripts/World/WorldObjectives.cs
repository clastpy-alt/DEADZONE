using System;
using System.Collections.Generic;
using Deadzone.SaveSystem;
using UnityEngine;

namespace Deadzone.World
{
    /// <summary>
    /// WM.07 strategic world objectives: one capturable objective per biome. Progress is saved; when the
    /// required points are reached the objective belongs to the player ("ours") and pays nothing twice.
    /// </summary>
    public sealed class WorldObjectiveService
    {
        public const string Ours = "ours";
        public const long RequiredPoints = 5_000;

        private readonly PlayerData data;
        private readonly Action onChanged;

        public WorldObjectiveService(PlayerData data, Action onChanged)
        {
            this.data = data;
            this.onChanged = onChanged;
            if (data.world == null) data.world = new WorldProgressData();
            Ensure();
        }

        private WorldProgressData World => data.world;
        public IReadOnlyList<WorldObjectiveData> Objectives => World.objectives;

        public WorldObjectiveData Get(string objectiveId)
        {
            foreach (WorldObjectiveData objective in World.objectives)
                if (objective.objectiveId == objectiveId) return objective;
            return null;
        }

        /// <summary>Adds points to a neutral objective; returns true when it flips to ours.</summary>
        public bool Contribute(string objectiveId, long points)
        {
            if (points <= 0) return false;
            WorldObjectiveData objective = Get(objectiveId);
            if (objective == null || objective.owner == Ours) return false;
            objective.progress = Math.Min(objective.required, objective.progress + points);
            bool captured = objective.progress >= objective.required;
            if (captured) objective.owner = Ours;
            onChanged?.Invoke();
            return captured;
        }

        public int OwnedCount()
        {
            int count = 0;
            foreach (WorldObjectiveData objective in World.objectives) if (objective.owner == Ours) count++;
            return count;
        }

        private void Ensure()
        {
            if (World.objectives == null) World.objectives = new List<WorldObjectiveData>();
            World.objectives.RemoveAll(o => o == null || string.IsNullOrEmpty(o.objectiveId) || !WorldGrid.InBounds(o.x, o.y));

            foreach (WorldBiome biome in WorldRegions.All)
            {
                string id = "objective_" + biome.ToString().ToLowerInvariant();
                if (World.objectives.Exists(o => o.objectiveId == id)) continue;
                Vector2 position = SectorCentre(biome);
                World.objectives.Add(new WorldObjectiveData
                {
                    objectiveId = id,
                    x = Mathf.Clamp(Mathf.RoundToInt(position.x), 0, WorldSettings.Width - 1),
                    y = Mathf.Clamp(Mathf.RoundToInt(position.y), 0, WorldSettings.Height - 1),
                    owner = "",
                    progress = 0,
                    required = RequiredPoints
                });
            }
        }

        private static Vector2 SectorCentre(WorldBiome biome)
        {
            Vector2 centre = WorldSettings.WorldCenter;
            if (biome == WorldBiome.SurvivorOutskirts) return centre;
            int sector = (int)biome; // 1..7 map to the sector between 45° and 45°+45°
            float angle = (sector * 45f + 22.5f) * Mathf.Deg2Rad;
            float radius = WorldSettings.Width * 0.3f;
            return centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
    }
}
