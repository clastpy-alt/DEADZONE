using System;
using System.Collections.Generic;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;

namespace Deadzone.Combat
{
    public enum SquadResult { Success, UnknownHero, NotOwned, SquadFull, AlreadyInSquad, NotInSquad, UnknownTroop, NotEnoughTroops, OverCapacity, InvalidQuantity, InvalidTemplate, EmptyTemplate }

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

        /// <summary>DZ-012 option C: HQ level for the army command bonus on troops (null = no bonus). Set by Game.</summary>
        public Func<int> HeadquartersLevel { get; set; }

        /// <summary>Extra player combat groups (e.g. activated drones). Set by Game after DroneService is wired.</summary>
        public Func<List<CombatGroup>> BuildDroneGroups { get; set; }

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

        /// <summary>
        /// Formation presets as trades (balance measured in FormationPresetBalanceTests): Assault kills faster but loses more, Fortress holds longer but kills
        /// slower. Attack and defense come from here, health from <see cref="PresetHealthScale"/>; Balanced is the neutral baseline.
        /// </summary>
        public static void PresetScales(FormationPreset preset, out double attack, out double defense)
        {
            switch (preset)
            {
                case FormationPreset.Assault: attack = 1.20; defense = 0.90; break;
                case FormationPreset.Fortress: attack = 0.90; defense = 1.15; break;
                default: attack = 1.0; defense = 1.0; break;
            }
        }

        /// <summary>Health multiplier of a preset (Assault trades some toughness for damage, Fortress the other way round).</summary>
        public static double PresetHealthScale(FormationPreset preset)
        {
            switch (preset)
            {
                case FormationPreset.Assault: return 0.85;
                case FormationPreset.Fortress: return 1.08;
                default: return 1.0;
            }
        }

        private static void ScaleHealth(CombatGroup group, double scale)
        {
            if (Math.Abs(scale - 1.0) < 1e-9) return;
            group.hpPerUnit *= scale;
            group.totalHp *= scale;
            group.hpMultiplier *= scale;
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

        // ------------------------------------------------------------------ quick assembly (04.2.2)

        /// <summary>No single troop branch may take more than this share of the squad's room in the first pass, so a quick squad is a mix.</summary>
        public const double BranchShareInFirstPass = 0.45;

        /// <summary>What the quick assembly did. Changed is false when the squad already was the best one.</summary>
        public readonly struct QuickAssembly
        {
            public readonly bool changed;
            public readonly int heroes;
            public readonly long troops;
            public readonly long capacity;
            public QuickAssembly(bool changed, int heroes, long troops, long capacity) { this.changed = changed; this.heroes = heroes; this.troops = troops; this.capacity = capacity; }
        }

        /// <summary>
        /// One-tap best squad from what the player owns: the strongest heroes (different classes first, for synergy), then troops filled to the
        /// leadership capacity, strongest first but with no branch above 45% until every branch had its turn. Formation preset, templates, the stock
        /// and the wallet are untouched; running it twice gives the same squad and the second run reports no change.
        /// </summary>
        public QuickAssembly AutoAssemble()
        {
            List<string> chosen = ChooseHeroes();
            long leadership = 0;
            foreach (string id in chosen) leadership += heroes.GetStats(id).leadership;
            long capacity = Math.Max(MinCapacity, leadership * TroopsPerLeadership);
            List<SquadSlotData> slots = ChooseTroops(capacity);

            bool same = chosen.Count == data.squad.heroIds.Count && slots.Count == data.squad.slots.Count;
            for (int i = 0; same && i < chosen.Count; i++) same = chosen[i] == data.squad.heroIds[i];
            for (int i = 0; same && i < slots.Count; i++)
                same = slots[i].troopId == data.squad.slots[i].troopId && slots[i].count == data.squad.slots[i].count && slots[i].row == data.squad.slots[i].row;

            long total = 0;
            foreach (SquadSlotData slot in slots) total += slot.count;
            if (same) return new QuickAssembly(false, chosen.Count, total, capacity);

            data.squad.heroIds.Clear();
            data.squad.heroIds.AddRange(chosen);
            data.squad.slots.Clear();
            data.squad.slots.AddRange(slots);
            Changed();
            return new QuickAssembly(true, chosen.Count, total, capacity);
        }

        private List<string> ChooseHeroes()
        {
            var ranked = new List<KeyValuePair<string, long>>();
            foreach (HeroInstanceData hero in heroes.Owned)
                if (heroes.GetDefinition(hero.heroId) != null) ranked.Add(new KeyValuePair<string, long>(hero.heroId, heroes.GetPower(hero.heroId)));
            ranked.Sort((a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key));

            var chosen = new List<string>();
            var classes = new HashSet<HeroClass>();
            foreach (KeyValuePair<string, long> entry in ranked)               // first pass: one hero per class, so synergy counts
            {
                if (chosen.Count >= MaxHeroes) break;
                if (classes.Add(heroes.GetDefinition(entry.Key).heroClass)) chosen.Add(entry.Key);
            }
            foreach (KeyValuePair<string, long> entry in ranked)               // second pass: the strongest of the rest
            {
                if (chosen.Count >= MaxHeroes) break;
                if (!chosen.Contains(entry.Key)) chosen.Add(entry.Key);
            }
            return chosen;
        }

        private List<SquadSlotData> ChooseTroops(long capacity)
        {
            var stock = new List<TroopDefinition>();
            foreach (TroopStackData stack in troops.Stock)
            {
                TroopDefinition d = TroopCatalog.Get(stack.troopId);
                if (d != null && stack.count > 0) stock.Add(d);
            }
            stock.Sort((a, b) => a.combatPower != b.combatPower ? b.combatPower.CompareTo(a.combatPower) : string.CompareOrdinal(a.troopId, b.troopId));

            var taken = new Dictionary<string, long>();
            var perBranch = new long[Enum.GetValues(typeof(TroopBranch)).Length];
            long left = capacity;
            long branchCap = (long)Math.Ceiling(capacity * BranchShareInFirstPass);
            for (int pass = 0; pass < 2 && left > 0; pass++)
                foreach (TroopDefinition d in stock)
                {
                    long available = troops.GetCount(d.troopId) - (taken.TryGetValue(d.troopId, out long already) ? already : 0);
                    long room = pass == 0 ? Math.Min(left, branchCap - perBranch[(int)d.branch]) : left;
                    long count = Math.Min(available, room);
                    if (count <= 0) continue;
                    taken[d.troopId] = already + count;
                    perBranch[(int)d.branch] += count;
                    left -= count;
                    if (left <= 0) break;
                }

            var slots = new List<SquadSlotData>();
            foreach (TroopDefinition d in stock)
                if (taken.TryGetValue(d.troopId, out long count) && count > 0) slots.Add(new SquadSlotData { troopId = d.troopId, count = count, row = DefaultRow(d.branch) });
            return slots;
        }

        // ------------------------------------------------------------------ templates (04.2.2)

        public const int TemplateSlots = 3;

        /// <summary>Outcome of loading a template: what could not be restored exactly (a hero no longer owned, fewer troops in stock, less capacity).</summary>
        public readonly struct TemplateLoad
        {
            public readonly SquadResult result;
            public readonly int heroesSkipped;
            public readonly long troopsCut;
            public TemplateLoad(SquadResult result, int heroesSkipped, long troopsCut) { this.result = result; this.heroesSkipped = heroesSkipped; this.troopsCut = troopsCut; }
            public bool Adjusted => heroesSkipped > 0 || troopsCut > 0;
        }

        /// <summary>The saved template of a slot (0..2), or null when the slot is empty.</summary>
        public SquadTemplateData GetTemplate(int index)
        {
            if (index < 0 || index >= TemplateSlots || data.squad.templates == null || index >= data.squad.templates.Count) return null;
            SquadTemplateData t = data.squad.templates[index];
            return t != null && t.used ? t : null;
        }

        public static long TemplateTroops(SquadTemplateData template)
        {
            long n = 0;
            if (template != null) foreach (SquadSlotData s in template.slots) n += Math.Max(0, s.count);
            return n;
        }

        /// <summary>Stores the current squad (formation, heroes, troop slots with rows) in a slot. The stock and the squad itself are not changed.</summary>
        public SquadResult SaveTemplate(int index)
        {
            if (index < 0 || index >= TemplateSlots) return SquadResult.InvalidTemplate;
            if (data.squad.heroIds.Count == 0 && data.squad.slots.Count == 0) return SquadResult.EmptyTemplate;
            if (data.squad.templates == null) data.squad.templates = new List<SquadTemplateData>();
            while (data.squad.templates.Count < TemplateSlots) data.squad.templates.Add(new SquadTemplateData());

            var template = new SquadTemplateData { used = true, preset = data.squad.preset };
            template.heroIds.AddRange(data.squad.heroIds);
            foreach (SquadSlotData s in data.squad.slots)
                template.slots.Add(new SquadSlotData { troopId = s.troopId, count = s.count, row = s.row });
            data.squad.templates[index] = template;
            Changed();
            return SquadResult.Success;
        }

        /// <summary>
        /// Applies a saved layout. Heroes that are no longer owned are skipped, troop counts are cut to the stock and the squad capacity, so the
        /// result is always a valid squad; the returned report says what was adjusted. Nothing is spent.
        /// </summary>
        public TemplateLoad LoadTemplate(int index)
        {
            if (index < 0 || index >= TemplateSlots) return new TemplateLoad(SquadResult.InvalidTemplate, 0, 0);
            SquadTemplateData template = GetTemplate(index);
            if (template == null) return new TemplateLoad(SquadResult.EmptyTemplate, 0, 0);

            data.squad.heroIds.Clear();
            int skipped = 0;
            foreach (string id in template.heroIds)
            {
                if (heroes.Get(id) != null && data.squad.heroIds.Count < MaxHeroes && !data.squad.heroIds.Contains(id)) data.squad.heroIds.Add(id);
                else skipped++;
            }

            data.squad.slots.Clear();
            long cut = 0;
            foreach (SquadSlotData s in template.slots)
            {
                if (TroopCatalog.Get(s.troopId) == null || s.count <= 0) continue;
                long count = Math.Min(s.count, troops.GetCount(s.troopId));
                cut += s.count - count;
                if (count > 0) data.squad.slots.Add(new SquadSlotData { troopId = s.troopId, count = count, row = s.row });
            }
            data.squad.preset = template.preset;

            long before = TroopCount;
            TrimToCapacity();
            cut += before - TroopCount;
            Changed();
            return new TemplateLoad(SquadResult.Success, skipped, cut);
        }

        /// <summary>Infantry commanders and heavy weapons stand in the front row; the other classes support from behind.</summary>
        public static CombatRow HeroRow(HeroClass heroClass) =>
            heroClass == HeroClass.InfantryCommander || heroClass == HeroClass.HeavyWeapons ? CombatRow.Front : CombatRow.Back;

        /// <summary>Position feedback for the squad as it is now (04.2.2): hints from the same row rules the battle uses. Nothing is changed.</summary>
        public List<FormationAdvice> Advice()
        {
            long front = 0, back = 0;
            foreach (SquadSlotData slot in data.squad.slots)
            {
                long n = Effective(slot);
                if (slot.row == CombatRow.Front) front += n; else back += n;
            }

            int heroCount = 0, frontHeroes = 0;
            var classes = new HashSet<HeroClass>();
            foreach (string id in data.squad.heroIds)
            {
                HeroDefinition definition = heroes.GetDefinition(id);
                if (definition == null) continue;
                heroCount++;
                classes.Add(definition.heroClass);
                if (HeroRow(definition.heroClass) == CombatRow.Front) frontHeroes++;
            }

            long spare = 0;
            foreach (TroopStackData stack in troops.Stock)
            {
                SquadSlotData slot = data.squad.slots.Find(s => s.troopId == stack.troopId);
                spare += Math.Max(0, stack.count - (slot == null ? 0 : Effective(slot)));
            }
            return FormationAdvisor.Analyze(new FormationFacts(front, back, heroCount, frontHeroes, classes.Count, Capacity, spare));
        }

        /// <summary>One hero as a battle group: front or back row by class, snipers and drone operators skip the front line.</summary>
        public static CombatGroup HeroGroup(HeroDefinition definition, HeroInstanceData instance, HeroStats stats, double attackScale, double defenseScale) => new CombatGroup
        {
            id = definition.heroId, nameKey = definition.nameKey, side = CombatSide.Player, isHero = true, hero = definition, heroData = instance, heroStars = instance.stars,
            row = HeroRow(definition.heroClass),
            initialCount = 1, hpPerUnit = Math.Max(1, stats.health), totalHp = Math.Max(1, stats.health),
            attack = stats.attack * attackScale, defense = stats.defense * defenseScale,
            ignoresFrontline = definition.heroClass == HeroClass.Sniper || definition.heroClass == HeroClass.DroneOperator, critChancePercent = 8
        };

        /// <summary>Builds the player's side of a battle from the current squad, preset and synergy.</summary>
        public List<CombatGroup> BuildCombatGroups()
        {
            PresetScales(data.squad.preset, out double presetAttack, out double presetDefense);
            double presetHealth = PresetHealthScale(data.squad.preset);
            double synergy = 1 + SynergyPercent / 100.0;
            int hq = HeadquartersLevel?.Invoke() ?? 0;
            double commandAttack = Buildings.HeadquartersProgression.CommandAttackScale(hq);
            double commandDefense = Buildings.HeadquartersProgression.CommandDefenseScale(hq);
            var groups = new List<CombatGroup>();

            foreach (string id in data.squad.heroIds)
            {
                HeroDefinition definition = heroes.GetDefinition(id);
                HeroInstanceData instance = heroes.Get(id);
                if (definition == null || instance == null) continue;
                CombatGroup heroGroup = HeroGroup(definition, instance, heroes.GetStats(id), presetAttack * synergy, presetDefense * synergy);
                ScaleHealth(heroGroup, presetHealth);
                groups.Add(heroGroup);
            }

            foreach (SquadSlotData slot in data.squad.slots)
            {
                long count = Effective(slot);
                TroopDefinition d = TroopCatalog.Get(slot.troopId);
                if (d == null || count <= 0) continue;
                CombatGroup troopGroup = CombatGroup.FromTroop(d, count, slot.row, presetAttack * synergy * commandAttack, presetDefense * synergy * commandDefense);
                ResearchEffects.Apply(troopGroup, d, Research);
                ScaleHealth(troopGroup, presetHealth);
                groups.Add(troopGroup);
            }
            if (BuildDroneGroups != null)
            {
                List<CombatGroup> droneGroups = BuildDroneGroups();
                if (droneGroups != null) groups.AddRange(droneGroups);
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
