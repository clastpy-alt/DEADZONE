using System;
using System.Collections.Generic;
using Deadzone.Heroes;
using Deadzone.Troops;

namespace Deadzone.Combat
{
    public enum CombatSide { Player = 0, Zombie = 1 }
    public enum CombatRow { Front = 0, Back = 1 }
    public enum BuffStat { Attack, Defense }

    public sealed class CombatBuff
    {
        public BuffStat stat;
        public double percent; // +20 = +20%, -10 = -10%
        public int roundsLeft;
    }

    /// <summary>One stack of identical combatants (a troop type, one hero, a zombie type, a tower or a wall).</summary>
    public sealed class CombatGroup
    {
        public string id;
        public string nameKey;
        public CombatSide side;
        public CombatRow row;
        public long initialCount;
        public double hpPerUnit;
        public double totalHp;
        public double attack;
        public double defense;
        public bool ignoresFrontline;
        public bool isHero;
        public bool isStructure;
        /// <summary>Branch for counter lookups; heroes and structures are neutral.</summary>
        public TroopBranch branch = TroopBranch.Infantry;
        public bool hasBranch;
        public ZombieKind zombie;
        public bool isZombie;
        public double critChancePercent = 5;
        /// <summary>Share (0-0.9) of enemy debuff strength this group ignores (biological defense research).</summary>
        public double debuffResistance;
        public HeroDefinition hero;
        public int heroStars = 1;
        public HeroInstanceData heroData;
        public readonly List<CombatBuff> buffs = new List<CombatBuff>();
        public double hpMultiplier = 1;

        public double damageDealt;
        public double damageTaken;

        public long Alive => totalHp <= 0 ? 0 : (long)Math.Ceiling(totalHp / hpPerUnit);
        public bool IsAlive => totalHp > 0;
        public long Lost => initialCount - Alive;

        public double AttackNow()
        {
            double bonus = 0;
            foreach (CombatBuff buff in buffs) if (buff.stat == BuffStat.Attack) bonus += buff.percent;
            return attack * Math.Max(0.1, 1 + bonus / 100.0);
        }

        public double DefenseNow()
        {
            double bonus = 0;
            foreach (CombatBuff buff in buffs) if (buff.stat == BuffStat.Defense) bonus += buff.percent;
            return defense * Math.Max(0.1, 1 + bonus / 100.0);
        }

        public static CombatGroup FromZombie(ZombieKind kind, long count, int level, CombatRow row = CombatRow.Front)
        {
            ZombieDefinition d = ZombieCatalog.Get(kind);
            double scale = ZombieCatalog.Scale(level);
            return new CombatGroup
            {
                id = "z_" + kind + "_" + level, nameKey = d.nameKey, side = CombatSide.Zombie, row = d.ignoresFrontline ? CombatRow.Back : row,
                initialCount = count, hpPerUnit = d.health * scale, totalHp = d.health * scale * count,
                attack = d.attack * scale, defense = d.defense * scale, ignoresFrontline = d.ignoresFrontline, zombie = kind, isZombie = true, critChancePercent = 3
            };
        }

        public static CombatGroup FromTroop(TroopDefinition d, long count, CombatRow row, double attackScale = 1, double defenseScale = 1)
        {
            return new CombatGroup
            {
                id = d.troopId, nameKey = d.nameKey, side = CombatSide.Player, row = row, initialCount = count,
                hpPerUnit = d.health, totalHp = (double)d.health * count, attack = d.attack * attackScale, defense = d.defense * defenseScale,
                ignoresFrontline = d.branch == TroopBranch.Aircraft || d.unitId == "artillery", branch = d.branch, hasBranch = true
            };
        }

        public static CombatGroup FromStructure(string id, string nameKey, double attack, double defense, double health, CombatRow row)
        {
            return new CombatGroup
            {
                id = id, nameKey = nameKey, side = CombatSide.Player, row = row, initialCount = 1, hpPerUnit = health, totalHp = health,
                attack = attack, defense = defense, isStructure = true, critChancePercent = 0
            };
        }

        public static CombatGroup FromDrone(Deadzone.Drones.DroneDefinition definition, int slotIndex, int attack, int defense, int health)
        {
            return new CombatGroup
            {
                id = "drone." + definition.droneId + "." + slotIndex,
                nameKey = definition.nameKey,
                side = CombatSide.Player,
                row = CombatRow.Back,
                initialCount = 1,
                hpPerUnit = health,
                totalHp = health,
                attack = attack,
                defense = defense,
                branch = TroopBranch.Aircraft,
                hasBranch = true,
                ignoresFrontline = true,
                critChancePercent = 6
            };
        }
    }

    public sealed class CombatGroupReport
    {
        public string id;
        public string nameKey;
        public CombatSide side;
        public bool isHero;
        public bool isStructure;
        public CombatRow row;
        public long initialCount;
        public long survivors;
        public long lost;
        public double damageDealt;
        public double damageTaken;
    }

    public sealed class CombatResult
    {
        public bool victory;
        public int rounds;
        public List<CombatGroupReport> groups = new List<CombatGroupReport>();
        /// <summary>Alive count of every group (same order as groups) at the start and after every round; used to replay the fight.</summary>
        public List<long[]> timeline = new List<long[]>();
        public double totalDamageDealt;
        public double totalDamageTaken;

        public long ZombiesKilled()
        {
            long n = 0;
            foreach (CombatGroupReport g in groups) if (g.side == CombatSide.Zombie) n += g.lost;
            return n;
        }
    }

    /// <summary>
    /// Deterministic, visual-free battle simulation. Turn-based rounds: damage = attack x counters x crit x 100/(100+defense).
    /// Result depends on composition (rows, counters, hero skills, buffs), not on total power alone. Same seed = same outcome.
    /// </summary>
    public static class CombatEngine
    {
        public const int MaxRounds = 40;
        public const double DamageScale = 0.35;
        public const double CritMultiplier = 1.5;
        public const double SecondsPerRound = 5.0;
        public const double HeroAttackScale = 4.0;

        public static CombatResult Run(IList<CombatGroup> player, IList<CombatGroup> zombies, int seed)
        {
            var rng = new Random(seed);
            var all = new List<CombatGroup>();
            all.AddRange(player);
            all.AddRange(zombies);
            ApplyPassives(player);

            var timeline = new List<long[]> { Snapshot(all) };
            int round = 0;
            while (round < MaxRounds && AnyAlive(player) && AnyAlive(zombies))
            {
                round++;
                CastActives(player, zombies, round);
                Strike(player, zombies, rng, round);
                Strike(zombies, player, rng, round);
                foreach (CombatGroup group in all)
                {
                    for (int i = group.buffs.Count - 1; i >= 0; i--)
                    {
                        if (--group.buffs[i].roundsLeft <= 0) group.buffs.RemoveAt(i);
                    }
                }
                timeline.Add(Snapshot(all));
            }

            var result = new CombatResult { victory = AnyAlive(player) && !AnyAlive(zombies), rounds = round, timeline = timeline };
            foreach (CombatGroup group in all)
            {
                result.groups.Add(new CombatGroupReport
                {
                    id = group.id, nameKey = group.nameKey, side = group.side, isHero = group.isHero, isStructure = group.isStructure, row = group.row,
                    initialCount = group.initialCount, survivors = group.Alive, lost = group.Lost,
                    damageDealt = group.damageDealt, damageTaken = group.damageTaken
                });
                if (group.side == CombatSide.Player) result.totalDamageDealt += group.damageDealt; else result.totalDamageTaken += group.damageDealt;
            }
            return result;
        }

        private static long[] Snapshot(IList<CombatGroup> groups)
        {
            var alive = new long[groups.Count];
            for (int i = 0; i < alive.Length; i++) alive[i] = groups[i].Alive;
            return alive;
        }

        private static bool AnyAlive(IList<CombatGroup> groups)
        {
            foreach (CombatGroup g in groups) if (g.IsAlive) return true;
            return false;
        }

        // ------------------------------------------------------------------ attacks

        private static void Strike(IList<CombatGroup> attackers, IList<CombatGroup> defenders, Random rng, int round)
        {
            // Snapshot first: every group acts on the state at the start of its side's turn.
            for (int i = 0; i < attackers.Count; i++)
            {
                CombatGroup attacker = attackers[i];
                if (!attacker.IsAlive) continue;
                CombatGroup target = PickTarget(attacker, defenders, i + round);
                if (target == null) return;

                double damage = attacker.Alive * attacker.AttackNow() * DamageScale * (attacker.isHero ? HeroAttackScale / Math.Max(1, attacker.Alive) : 1);
                damage *= CounterMultiplier(attacker, target);
                if (rng.NextDouble() * 100.0 < attacker.critChancePercent) damage *= CritMultiplier;
                Hit(attacker, target, damage);
                ApplyDebuff(attacker, target);
            }
        }

        private static double CounterMultiplier(CombatGroup attacker, CombatGroup target)
        {
            if (attacker.side == CombatSide.Player && attacker.hasBranch && target.isZombie) return ZombieCatalog.CounterMultiplier(attacker.branch, target.zombie);
            if (attacker.side == CombatSide.Zombie && target.hasBranch) return ZombieCatalog.Get(attacker.zombie).damageVsBranch[(int)target.branch];
            return 1.0;
        }

        private static void ApplyDebuff(CombatGroup attacker, CombatGroup target)
        {
            if (!attacker.isZombie || !target.IsAlive) return;
            float percent = ZombieCatalog.Get(attacker.zombie).debuffAttackPercent;
            if (percent <= 0f || target.buffs.Exists(b => b.percent < 0 && b.stat == BuffStat.Attack)) return;
            double effective = percent * (1.0 - Math.Max(0.0, Math.Min(0.9, target.debuffResistance)));
            if (effective <= 0) return;
            target.buffs.Add(new CombatBuff { stat = BuffStat.Attack, percent = -effective, roundsLeft = 3 });
        }

        /// <summary>Applies defense and records the damage. Returns the damage actually taken.</summary>
        private static double Hit(CombatGroup attacker, CombatGroup target, double rawDamage)
        {
            double taken = rawDamage * 100.0 / (100.0 + Math.Max(0, target.DefenseNow()));
            taken = Math.Min(taken, target.totalHp);
            target.totalHp -= taken;
            target.damageTaken += taken;
            attacker.damageDealt += taken;
            return taken;
        }

        private static CombatGroup PickTarget(CombatGroup attacker, IList<CombatGroup> defenders, int salt)
        {
            CombatRow first = attacker.ignoresFrontline ? CombatRow.Back : CombatRow.Front;
            CombatGroup chosen = PickInRow(defenders, first, salt);
            return chosen ?? PickInRow(defenders, first == CombatRow.Front ? CombatRow.Back : CombatRow.Front, salt);
        }

        private static CombatGroup PickInRow(IList<CombatGroup> defenders, CombatRow row, int salt)
        {
            int count = 0;
            foreach (CombatGroup g in defenders) if (g.IsAlive && g.row == row) count++;
            if (count == 0) return null;
            int pick = salt % count;
            foreach (CombatGroup g in defenders)
            {
                if (!g.IsAlive || g.row != row) continue;
                if (pick-- == 0) return g;
            }
            return null;
        }

        // ------------------------------------------------------------------ hero skills

        private static double SkillLevelMultiplier(CombatGroup hero, HeroAbility ability) =>
            1.0 + 0.1 * (Math.Max(1, hero.heroData?.SkillLevel(ability.abilityId) ?? 1) - 1);

        private static void ApplyPassives(IList<CombatGroup> player)
        {
            foreach (CombatGroup hero in player)
            {
                if (!hero.isHero || hero.hero == null) continue;
                foreach (HeroAbility ability in hero.hero.abilities)
                {
                    if (ability.kind != HeroAbilityKind.Passive || !ability.IsUnlocked(hero.heroStars)) continue;
                    double value = ability.value * SkillLevelMultiplier(hero, ability);
                    ApplyEffectToSide(player, ability.effect, value, int.MaxValue / 2);
                }
            }
        }

        private static void CastActives(IList<CombatGroup> player, IList<CombatGroup> zombies, int round)
        {
            foreach (CombatGroup hero in player)
            {
                if (!hero.isHero || !hero.IsAlive || hero.hero == null) continue;
                foreach (HeroAbility ability in hero.hero.abilities)
                {
                    if (ability.kind != HeroAbilityKind.Active || !ability.IsUnlocked(hero.heroStars)) continue;
                    int cooldown = Math.Max(2, (int)Math.Ceiling(ability.cooldownSeconds / SecondsPerRound));
                    if ((round - 1) % cooldown != 0) continue;

                    double value = ability.value * SkillLevelMultiplier(hero, ability);
                    int rounds = Math.Max(2, (int)Math.Ceiling(ability.durationSeconds / SecondsPerRound));
                    switch (ability.effect)
                    {
                        case HeroAbilityEffect.DirectDamage:
                        {
                            CombatGroup target = PickTarget(hero, zombies, round);
                            if (target != null) Hit(hero, target, hero.AttackNow() * value / 100.0 * HeroAttackScale);
                            break;
                        }
                        case HeroAbilityEffect.AreaDamage:
                            foreach (CombatGroup target in zombies)
                                if (target.IsAlive) Hit(hero, target, hero.AttackNow() * value / 100.0 * HeroAttackScale * 0.5);
                            break;
                        default:
                            ApplyEffectToSide(player, ability.effect, value, rounds);
                            break;
                    }
                }
            }
        }

        private static void ApplyEffectToSide(IList<CombatGroup> side, HeroAbilityEffect effect, double value, int rounds)
        {
            foreach (CombatGroup group in side)
            {
                if (!group.IsAlive) continue;
                switch (effect)
                {
                    case HeroAbilityEffect.AttackBoost:
                        group.buffs.Add(new CombatBuff { stat = BuffStat.Attack, percent = value, roundsLeft = rounds });
                        break;
                    case HeroAbilityEffect.LeadershipBoost:
                        group.buffs.Add(new CombatBuff { stat = BuffStat.Attack, percent = value * 0.5, roundsLeft = rounds });
                        break;
                    case HeroAbilityEffect.DefenseBoost:
                        group.buffs.Add(new CombatBuff { stat = BuffStat.Defense, percent = value, roundsLeft = rounds });
                        break;
                    case HeroAbilityEffect.HealthBoost:
                        if (rounds >= int.MaxValue / 2)
                        {
                            // Passive: permanently more health per unit.
                            double factor = 1 + value / 100.0;
                            group.hpPerUnit *= factor;
                            group.totalHp *= factor;
                            group.hpMultiplier *= factor;
                        }
                        else
                        {
                            // Active: heals a share of the group's maximum health, never above it.
                            double max = group.hpPerUnit * group.initialCount;
                            group.totalHp = Math.Min(max, group.totalHp + max * value / 100.0 * 0.25);
                        }
                        break;
                    case HeroAbilityEffect.CriticalChance:
                        group.critChancePercent += value;
                        break;
                }
            }
        }
    }
}
