using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.SaveSystem;

namespace Deadzone.Drones
{
    /// <summary>Turns activated fleet drones into back-row combat groups for SquadService / BattleService.</summary>
    public static class DroneCombatRules
    {
        public static List<CombatGroup> BuildCombatGroups(PlayerData data, int droneBaseLevel)
        {
            DroneService.EnsureDroneData(data);
            int allowed = DroneBaseRules.DroneSlots(droneBaseLevel);
            DroneDefinition definition = DroneCatalog.Default;
            var groups = new List<CombatGroup>();
            if (definition == null || allowed <= 0) return groups;

            foreach (DroneSlotData slot in data.drones)
            {
                if (slot == null || slot.slot >= allowed || slot.level <= 0) continue;
                definition.StatsForLevel(slot.level, out int attack, out int defense, out int health);
                groups.Add(CombatGroup.FromDrone(definition, slot.slot, attack, defense, health));
            }
            return groups;
        }
    }
}