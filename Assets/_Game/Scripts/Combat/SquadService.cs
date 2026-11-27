using System;
using System.Collections.Generic;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;

namespace Deadzone.Combat
{
    public enum SquadResult { Success, UnknownHero, NotOwned, SquadFull, AlreadyInSquad, NotInSquad, UnknownTroop, NotEnoughTroops, OverCapacity, InvalidQuantity }

    /// <summary>
    /// Squad building: heroes, troop slots (frontline/backline), formation presets, hero synergy and capacity.
    /// Troops are not removed from the stock; they are committed to a battle and only lost through casualties.
    /// </summary>
    public sealed class SquadService
    {
        public const int MaxHeroes = 3;
        public const int TroopsPerLeadership = 10;
        public const int MinCapacity = 50;
        public const double SynergyPerExtraClass = 3.0;

        private readonly PlayerData data;
        private readonly HeroManager heroes;
        private readonly TroopService troops;
        private readonly Action onChanged;

        public SquadService(PlayerData data, HeroManager heroes, TroopService troops, Action onChanged)
        {
            this.data = data;
            this.heroes = heroes;
            this.troops = troops;
            this.onChanged = onChanged;
            if (data.squad == null) data.squad = new SquadData();
        }

        /// <summary>Research bonuses (multipliers, 1 = none). Set by Game once the research service exists.</summary>
        public Func<ResearchEffect, double> Research { get; set; }

        public SquadData Squad => data.squad;

        /// <summary>Troop room from the squad heroes' leadership (never below a minimum so troops-only squads work).</summary>
        public long Capacity
        {
            get
            {
                long leadership = 0;
                foreach (string id in data.squad.heroIds) leadership += heroes.GetStats(id).leadership;
                return Math.Max(MinCapacity, leadership * TroopsPerLeadership);
            }
        }

        public long TroopCount
        {
            get { long n = 0; foreach (SquadSlotData s in data.squad.slots) n += Effective(s); return n; }
        }

        private long Effective(SquadSlotData slot) => Math.Min(slot.count, troops.GetCount(slot.troopId));

        public SquadResult AddHero(string heroId)
        {
            if (heroes.GetDefinition(heroId) == null) return SquadResult.UnknownHero;
            if (heroes.Get(heroId) == null) return SquadResult.NotOwned;
            if (data.squad.heroIds.Contains(heroId)) return SquadResult.AlreadyInSquad;
            if (data.squad.heroIds.Count >= MaxHeroes) return SquadResult.SquadFull;
            data.squad.heroIds.Add(heroId);
            Changed();
            return SquadResult.Success;
        }

        public SquadResult RemoveHero(string heroId)
        {
            if (!data.squad.heroIds.Remove(heroId)) return SquadResult.NotInSquad;
            // Less leadership can leave the squad over capacity: trim the largest slots so the rule always holds.
            TrimToCapacity();
            Changed();
            return SquadResult.Success;
        }

        /// <summary>Sets how many troops of one type go into the squad (0 removes the slot).</summary>
        public SquadResult SetTroops(string troopId, long count, CombatRow row)
        {
            if (count < 0) return SquadResult.InvalidQuantity;
            if (TroopCatalog.Get(troopId) == null) return SquadResult.UnknownTroop;
            if (count > troops.GetCount(troopId)) return SquadResult.NotEnoughTroops;

            SquadSlotData slot = data.squad.slots.Find(s => s.troopId == troopId);
            long others = TroopCount - (slot == null ? 0 : Effective(slot));
            if (others + count > Capacity) return SquadResult.OverCapacity;

            if (count == 0)
            {
                if (slot != null) data.squad.slots.Remove(slot);
            }
            else
            {
                if (slot == null) { slot = new SquadSlotData { troopId = troopId }; data.squad.slots.Add(slot); }
                slot.count = count;
                slot.row = row;
            }
            Changed();
            return SquadResult.Success;
        }

        public void SetPreset(FormationPreset preset)
        {
            if (data.squad.preset == preset) return;
            data.squad.preset = preset;
            Changed();
        }

        /// <summary>Default row for a branch: tanks and infantry hold the front, aircraft and support stay behind.</summary>
        public static CombatRow DefaultRow(TroopBranch branch) => branch == TroopBranch.Infantry || branch == TroopBranch.Tank ? CombatRow.Front : CombatRow.Back;

        public static void PresetScales(FormationPreset preset, out double attack, out double defense)
        {
            switch (preset)
            {
                case FormationPreset.Assault: attack = 1.10; defense = 0.90; break;
                case FormationPreset.Fortress: attack = 0.90; defense = 1.10; break;
                default: attack = 1.0; defense = 1.0; break;
            }
        }

        /// <summary>+3% attack and defense for every distinct hero class beyond the first.</summary>
        public double SynergyPercent
        {
            get
            {
                var classes = new HashSet<HeroClass>();
                foreach (string id in data.squad.heroIds)
                {
                    HeroDefinition d = heroes.GetDefinition(id);
                    if (d != null) classes.Add(d.heroClass);
                }
                return Math.Max(0, classes.Count - 1) * SynergyPerExtraClass;
            }
        }

        public long GetPower()
        {
            long power = 0;
            foreach (string id in data.squad.heroIds) power += heroes.GetPower(id);
            foreach (SquadSlotData slot in data.squad.slots)
            {
                TroopDefinition d = TroopCatalog.Get(slot.troopId);
                if (d != null) power += d.combatPower * Effective(slot);
            }
            return power;
        }

        public bool IsEmpty => data.squad.heroIds.Count == 0 && TroopCount == 0;

        /// <summary>Builds the player's side of a battle from the current squad, preset and synergy.</summary>
        public List<CombatGroup> BuildCombatGroups()
        {
            PresetScales(data.squad.preset, out double presetAttack, out double presetDefense);
            double synergy = 1 + SynergyPercent / 100.0;
            var groups = new List<CombatGroup>();

            foreach (string id in data.squad.heroIds)
            {
                HeroDefinition definition = heroes.GetDefinition(id);
                HeroInstanceData instance = heroes.Get(id);
                if (definition == null || instance == null) continue;
                HeroStats stats = heroes.GetStats(id);
                groups.Add(new CombatGroup
                {
                    id = id, nameKey = definition.nameKey, side = CombatSide.Player, isHero = true, hero = definition, heroData = instance, heroStars = instance.stars,
                    row = definition.heroClass == HeroClass.InfantryCommander || definition.heroClass == HeroClass.HeavyWeapons ? CombatRow.Front : CombatRow.Back,
                    initialCount = 1, hpPerUnit = Math.Max(1, stats.health), totalHp = Math.Max(1, stats.health),
                    attack = stats.attack * presetAttack * synergy, defense = stats.defense * presetDefense * synergy,
                    ignoresFrontline = definition.heroClass == HeroClass.Sniper || definition.heroClass == HeroClass.DroneOperator, critChancePercent = 8
                });
            }

            foreach (SquadSlotData slot in data.squad.slots)
            {
                long count = Effective(slot);
                TroopDefinition d = TroopCatalog.Get(slot.troopId);
                if (d == null || count <= 0) continue;
                double rAttack = Research?.Invoke(ResearchEffect.TroopAttack) ?? 1.0;
                double rDefense = Research?.Invoke(ResearchEffect.TroopDefense) ?? 1.0;
                double rHealth = Research?.Invoke(ResearchEffect.TroopHealth) ?? 1.0;
                CombatGroup troopGroup = CombatGroup.FromTroop(d, count, slot.row, presetAttack * synergy * rAttack, presetDefense * synergy * rDefense);
                troopGroup.hpPerUnit *= rHealth;
                troopGroup.totalHp *= rHealth;
                groups.Add(troopGroup);
            }
            return groups;
        }

        private void TrimToCapacity()
        {
            long excess = TroopCount - Capacity;
            for (int i = data.squad.slots.Count - 1; i >= 0 && excess > 0; i--)
            {
                SquadSlotData slot = data.squad.slots[i];
                long cut = Math.Min(slot.count, excess);
                slot.count -= cut;
                excess -= cut;
                if (slot.count <= 0) data.squad.slots.RemoveAt(i);
            }
        }

        private void Changed() => onChanged?.Invoke();
    }
}
