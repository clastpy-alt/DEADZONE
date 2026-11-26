namespace Deadzone.Heroes
{
    /// <summary>Supplies the bonuses of the equipment a hero wears (implemented by EquipmentService, added in PHASE 03.3).</summary>
    public interface IHeroEquipmentBonus
    {
        HeroStats GetBonusStats(string heroId);
        /// <summary>Flat power of the worn pieces (their stat bonuses are already counted through the hero power formula).</summary>
        long GetBonusPower(string heroId);
    }
}
