using System;
using Deadzone.Combat;
using Deadzone.Troops;

namespace Deadzone.World
{
    /// <summary>Applies researched bonuses to a troop group of a battle. Shared by squad fights, marches and defense so they can never disagree.</summary>
    public static class ResearchEffects
    {
        /// <summary>Branch-specific attack research for a troop type, or null.</summary>
        public static ResearchEffect? BranchAttack(TroopDefinition d)
        {
            switch (d.branch)
            {
                case TroopBranch.Infantry: return ResearchEffect.InfantryAttack;
                case TroopBranch.Tank: return ResearchEffect.ArmorAttack;
                case TroopBranch.Aircraft: return ResearchEffect.AirAttack;
                default: return d.unitId == "artillery" ? ResearchEffect.AirAttack : (ResearchEffect?)null;
            }
        }

        /// <param name="multiplier">Research multiplier per effect (1 = no bonus); percent-style effects are read as (multiplier - 1) * 100.</param>
        public static void Apply(CombatGroup group, TroopDefinition d, Func<ResearchEffect, double> multiplier)
        {
            if (multiplier == null) return;
            double attack = multiplier(ResearchEffect.TroopAttack);
            ResearchEffect? branch = BranchAttack(d);
            if (branch.HasValue) attack *= multiplier(branch.Value);
            group.attack *= attack;
            group.defense *= multiplier(ResearchEffect.TroopDefense);
            double health = multiplier(ResearchEffect.TroopHealth);
            group.hpPerUnit *= health;
            group.totalHp *= health;
            group.critChancePercent += (multiplier(ResearchEffect.CriticalChance) - 1.0) * 100.0;
            group.debuffResistance = Math.Min(0.9, (multiplier(ResearchEffect.BioDefense) - 1.0));
        }
    }
}
