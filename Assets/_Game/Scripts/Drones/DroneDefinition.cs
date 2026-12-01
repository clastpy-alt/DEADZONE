using UnityEngine;

namespace Deadzone.Drones
{
    /// <summary>Static combat drone design data (ScriptableObject). Player fleet levels live in save data.</summary>
    [CreateAssetMenu(menuName = "DEADZONE/Drone Definition", fileName = "Drone_")]
    public sealed class DroneDefinition : ScriptableObject
    {
        public string droneId = "combat_drone";
        public string nameKey = "drone.unit.combat";

        public int baseAttack = 28;
        public int baseDefense = 10;
        public int baseHealth = 120;
        public int attackPerLevel = 4;
        public int defensePerLevel = 2;
        public int healthPerLevel = 8;

        public void StatsForLevel(int level, out int attack, out int defense, out int health)
        {
            int lv = Mathf.Max(1, level);
            attack = baseAttack + attackPerLevel * (lv - 1);
            defense = baseDefense + defensePerLevel * (lv - 1);
            health = baseHealth + healthPerLevel * (lv - 1);
        }
    }
}