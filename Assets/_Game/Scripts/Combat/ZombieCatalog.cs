using System;
using System.Collections.Generic;
using Deadzone.Troops;

namespace Deadzone.Combat
{
    /// <summary>Explicit values: never renumber.</summary>
    public enum ZombieKind
    {
        Walker = 0, Runner = 1, ArmoredInfected = 2, ToxicInfected = 3, Stalker = 4, Screamer = 5, MutantBrute = 6, AlphaMutant = 7, TitanBoss = 8
    }

    /// <summary>Fixed data of one zombie type. Stats are for wave/stage level 1; <see cref="ZombieCatalog.Scale"/> raises them.</summary>
    [Serializable]
    public sealed class ZombieDefinition
    {
        public ZombieKind kind;
        public string nameKey;
        public double attack;
        public double defense;
        public double health;
        public float moveSpeed;
        public float detectionRange;
        public float attackRange;
        public bool ignoresFrontline;
        /// <summary>First release: only Walker, Runner and Armored Infected spawn.</summary>
        public bool active;
        /// <summary>Damage this zombie deals against each troop branch (index = TroopBranch), 1 = neutral.</summary>
        public float[] damageVsBranch = { 1f, 1f, 1f, 1f };
        /// <summary>Damage troops of each branch deal to this zombie (index = TroopBranch), 1 = neutral.</summary>
        public float[] takenFromBranch = { 1f, 1f, 1f, 1f };
        /// <summary>Attack reduction (percent) this zombie puts on the target group for a few rounds, 0 = none.</summary>
        public float debuffAttackPercent;
        public bool isBoss;
        public long rewardGold;
        public long rewardExperience;
    }

    public static class ZombieCatalog
    {
        private static readonly ZombieDefinition[] All =
        {
            New(ZombieKind.Walker, 12, 5, 120, 1.2f, 8f, 1.5f, false, true, 0f, false, 6, 4),
            New(ZombieKind.Runner, 16, 3, 80, 3.4f, 12f, 1.5f, false, true, 0f, false, 8, 5, takenInfantry: 1.1f, takenTank: 0.8f, takenAircraft: 1.2f),
            New(ZombieKind.ArmoredInfected, 18, 25, 260, 1.0f, 8f, 1.6f, false, true, 0f, false, 14, 9, takenInfantry: 0.7f, takenTank: 1.25f, takenAircraft: 1.1f),
            New(ZombieKind.ToxicInfected, 14, 8, 160, 1.4f, 9f, 6f, true, false, 10f, false, 12, 8),
            New(ZombieKind.Stalker, 26, 6, 150, 3.0f, 16f, 1.6f, true, false, 0f, false, 16, 10),
            New(ZombieKind.Screamer, 8, 4, 140, 1.6f, 14f, 8f, true, false, 15f, false, 14, 9),
            New(ZombieKind.MutantBrute, 40, 30, 900, 1.8f, 10f, 2.2f, false, false, 0f, false, 60, 30),
            New(ZombieKind.AlphaMutant, 55, 35, 1600, 2.2f, 12f, 2.4f, false, false, 5f, true, 150, 70),
            New(ZombieKind.TitanBoss, 90, 60, 6000, 1.4f, 14f, 3.5f, false, false, 0f, true, 600, 250)
        };

        private static ZombieDefinition New(ZombieKind kind, double attack, double defense, double health, float speed, float detect, float range,
            bool ignoresFrontline, bool active, float debuff, bool boss, long gold, long xp,
            float takenInfantry = 1f, float takenTank = 1f, float takenAircraft = 1f)
        {
            return new ZombieDefinition
            {
                kind = kind, nameKey = "zombie." + kind.ToString().ToLowerInvariant(), attack = attack, defense = defense, health = health,
                moveSpeed = speed, detectionRange = detect, attackRange = range, ignoresFrontline = ignoresFrontline, active = active,
                debuffAttackPercent = debuff, isBoss = boss, rewardGold = gold, rewardExperience = xp,
                takenFromBranch = new[] { takenInfantry, takenTank, takenAircraft, 1f }
            };
        }

        public static IReadOnlyList<ZombieDefinition> Definitions => All;

        public static ZombieDefinition Get(ZombieKind kind) => All[(int)kind];

        /// <summary>04.3.2: inactive types stay in data for future packs but must not spawn in release content.</summary>
        public static bool IsSpawnable(ZombieKind kind) => Get(kind).active;

        /// <summary>Stat multiplier for a stage or wave level: +12% per level above 1.</summary>
        public static double Scale(int level) => 1.0 + 0.12 * Math.Max(0, level - 1);

        public static float CounterMultiplier(TroopBranch branch, ZombieKind kind) => Get(kind).takenFromBranch[(int)branch];
    }

    public enum ZombieState { Idle, Patrol, Detection, Chase, Attack, Hit, Death }

    /// <summary>
    /// Pure zombie state machine (no scene objects): the visual layer reads <see cref="State"/> and moves the model.
    /// Idle/Patrol -> Detection (target in range) -> Chase -> Attack; Hit is a short stagger; Death is final.
    /// </summary>
    public sealed class ZombieBrain
    {
        public const float PatrolSeconds = 4f;
        public const float HitSeconds = 0.35f;

        private readonly ZombieDefinition definition;
        private float stateTime;
        private float idleTime;

        public ZombieState State { get; private set; } = ZombieState.Idle;
        public double Health { get; private set; }
        public bool IsDead => State == ZombieState.Death;

        public ZombieBrain(ZombieDefinition definition, double health)
        {
            this.definition = definition;
            Health = health;
        }

        /// <param name="targetDistance">Distance to the nearest target, negative or infinity when there is none.</param>
        public void Tick(float deltaSeconds, float targetDistance)
        {
            if (IsDead) return;
            stateTime += deltaSeconds;
            bool hasTarget = targetDistance >= 0f && !float.IsInfinity(targetDistance);

            switch (State)
            {
                case ZombieState.Hit:
                    if (stateTime >= HitSeconds) Enter(hasTarget && targetDistance <= definition.attackRange ? ZombieState.Attack : ZombieState.Chase);
                    break;
                case ZombieState.Idle:
                    idleTime += deltaSeconds;
                    if (hasTarget && targetDistance <= definition.detectionRange) Enter(ZombieState.Detection);
                    else if (idleTime >= PatrolSeconds) { idleTime = 0f; Enter(ZombieState.Patrol); }
                    break;
                case ZombieState.Patrol:
                    if (hasTarget && targetDistance <= definition.detectionRange) Enter(ZombieState.Detection);
                    else if (stateTime >= PatrolSeconds) Enter(ZombieState.Idle);
                    break;
                case ZombieState.Detection:
                    if (!hasTarget || targetDistance > definition.detectionRange) Enter(ZombieState.Idle);
                    else Enter(ZombieState.Chase);
                    break;
                case ZombieState.Chase:
                    if (!hasTarget || targetDistance > definition.detectionRange * 1.5f) Enter(ZombieState.Idle);
                    else if (targetDistance <= definition.attackRange) Enter(ZombieState.Attack);
                    break;
                case ZombieState.Attack:
                    if (!hasTarget || targetDistance > definition.attackRange * 1.2f) Enter(hasTarget ? ZombieState.Chase : ZombieState.Idle);
                    break;
            }
        }

        public void TakeDamage(double amount)
        {
            if (IsDead || amount <= 0) return;
            Health = Math.Max(0, Health - amount);
            Enter(Health <= 0 ? ZombieState.Death : ZombieState.Hit);
        }

        private void Enter(ZombieState next)
        {
            State = next;
            stateTime = 0f;
        }
    }
}
