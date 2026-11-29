using Deadzone.Data;
using Deadzone.Heroes;
using UnityEngine;

namespace Deadzone.Equipment
{
    /// <summary>Static design data of one equipment type (level 1 values). Owned pieces are EquipmentInstanceData (save).</summary>
    [CreateAssetMenu(menuName = "DEADZONE/Equipment Definition", fileName = "Equipment")]
    public sealed class EquipmentDefinition : ScriptableObject
    {
        public string equipmentId;
        public string nameKey;
        [Tooltip("Equipment set this piece belongs to (an id from EquipmentConfig.sets); empty = no set.")]
        public string setId;
        public EquipmentSlot slot;
        /// <summary>Equipment ranks: Rare = R, Epic = SR, Legendary = SSR, Mythic = UR (same as heroes).</summary>
        public Rarity rarity = Rarity.Rare;
        /// <summary>Null = temporary icon (rarity-coloured letter, no art yet).</summary>
        public Sprite icon;
        public bool placeholder = true;

        [Header("Bonuses at level 1")]
        public int attack;
        public int defense;
        public int health;
        public int leadership;
        [Tooltip("Flat combat power added on top of the power that the stat bonuses already give.")]
        public int powerBonus;

        public string SlotKey => SlotKeyOf(slot);
        public string NameKey => nameKey;

        public static string SlotKeyOf(EquipmentSlot slot) => "equip.slot." + slot.ToString().ToLowerInvariant();

        // All classes retain the same saved slots; only the class-specific presentation changes.
        public static string SlotKeyFor(HeroClass heroClass, EquipmentSlot slot) => slot == EquipmentSlot.Weapon
            ? "equip.weapon.class." + (int)heroClass : SlotKeyOf(slot);

        public HeroStats GetStats(int level, EquipmentConfig config)
        {
            double m = config.LevelMultiplier(level);
            return new HeroStats
            {
                attack = (int)System.Math.Round(attack * m),
                defense = (int)System.Math.Round(defense * m),
                health = (int)System.Math.Round(health * m),
                leadership = (int)System.Math.Round(leadership * m)
            };
        }

        /// <summary>Flat power of the piece (grows with the level like the stats). The stat part is counted by the hero's power formula.</summary>
        public long GetFlatPower(int level, EquipmentConfig config) => (long)System.Math.Round(powerBonus * config.LevelMultiplier(level));

        /// <summary>The piece's own power for display: its stats through the hero power formula plus the flat part.</summary>
        public long GetPower(int level, EquipmentConfig config) => HeroRules.PowerOf(GetStats(level, config)) + GetFlatPower(level, config);
    }
}
