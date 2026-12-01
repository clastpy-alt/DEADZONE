using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Troops;

namespace Deadzone.World
{
    /// <summary>
    /// WM.05 combat bridge: large-world hordes, elites and world bosses fight with the same CombatEngine as
    /// every other battle. Defenders scale with the entity level; only spawnable zombie kinds are used.
    /// </summary>
    public static class WorldEntityCombat
    {
        public static List<KeyValuePair<ZombieKind, long>> Defenders(WorldEntity entity)
        {
            var list = new List<KeyValuePair<ZombieKind, long>>();
            int level = entity != null ? entity.level : 1;
            switch (entity?.kind)
            {
                case WorldEntityKind.ZombieHorde:
                    list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Walker, 40 + level * 10));
                    if (level >= 8) list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Runner, level * 2));
                    if (level >= 15) list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.ArmoredInfected, level));
                    break;
                case WorldEntityKind.EliteMutant:
                    list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.ArmoredInfected, 20 + level * 4));
                    list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Runner, level * 3));
                    break;
                case WorldEntityKind.WorldBoss:
                    list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.ArmoredInfected, 200 + level * 20));
                    list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Runner, level * 10));
                    break;
            }
            return list;
        }

        /// <summary>Runs the fight and reports the survivors' losses so the returning army reflects them.</summary>
        public static CombatResult Resolve(WorldEntity entity, List<TroopStackData> army, int seed)
        {
            var player = new List<CombatGroup>();
            foreach (TroopStackData stack in army)
            {
                TroopDefinition definition = TroopCatalog.Get(stack.troopId);
                if (definition == null || stack.count <= 0) continue;
                player.Add(CombatGroup.FromTroop(definition, stack.count, SquadService.DefaultRow(definition.branch), 1.0, 1.0));
            }
            List<CombatGroup> zombies = StageCatalog.BuildZombies(Defenders(entity), entity.level);
            CombatResult result = CombatEngine.Run(player, zombies, seed);
            foreach (CombatGroup group in player)
            {
                long lost = group.Lost;
                if (lost <= 0) continue;
                TroopStackData stack = army.Find(s => s.troopId == group.id);
                if (stack != null) stack.count = System.Math.Max(0, stack.count - lost);
            }
            army.RemoveAll(s => s.count <= 0);
            return result;
        }

        /// <summary>Loot carried home by a victory (before the capacity clamp).</summary>
        public static long LootFor(WorldEntity entity) => entity?.kind switch
        {
            WorldEntityKind.ZombieHorde => 2_000 + entity.level * 500,
            WorldEntityKind.EliteMutant => 5_000 + entity.level * 800,
            WorldEntityKind.WorldBoss => 25_000 + entity.level * 1_500,
            _ => 0
        };
    }
}
