using System.Collections.Generic;

namespace Deadzone.Core
{
    public static partial class Loc
    {
        private static readonly Dictionary<string, string[]> TroopTable = new Dictionary<string, string[]>
        {
            { "troop.title", new[] { "Birlikler", "Troops" } },
            { "troop.train", new[] { "Eğit", "Train" } },
            { "troop.promote", new[] { "Terfi Ettir", "Promote" } },
            { "troop.quantity", new[] { "Miktar: {0}", "Quantity: {0}" } },
            { "troop.count", new[] { "Mevcut: {0}", "Owned: {0}" } },
            { "troop.tier", new[] { "T{0}", "T{0}" } },
            { "troop.queue", new[] { "Eğitim Kuyruğu", "Training Queue" } },
            { "troop.queue.empty", new[] { "Eğitimde birlik yok.", "No troops in training." } },
            { "troop.trained", new[] { "{0} x{1} eğitimi tamamlandı.", "{0} x{1} training complete." } },
            { "troop.stat.attack", new[] { "Saldırı", "Attack" } },
            { "troop.stat.defense", new[] { "Savunma", "Defense" } },
            { "troop.stat.health", new[] { "Can", "Health" } },
            { "troop.stat.carry", new[] { "Taşıma", "Carry" } },
            { "troop.stat.speed", new[] { "Hız", "Speed" } },
            { "troop.stat.power", new[] { "Güç", "Power" } },
            { "troop.branch.infantry", new[] { "Piyade", "Infantry" } },
            { "troop.branch.tank", new[] { "Tank", "Tanks" } },
            { "troop.branch.aircraft", new[] { "Hava", "Aircraft" } },
            { "troop.branch.support", new[] { "Destek", "Support" } },
            { "troop.block.UnknownTroop", new[] { "Bilinmeyen birlik.", "Unknown troop." } },
            { "troop.block.NotActive", new[] { "Bu kademe henüz açık değil.", "This tier is not available yet." } },
            { "troop.block.BuildingMissing", new[] { "Gerekli eğitim binası yok.", "The training building is missing." } },
            { "troop.block.BuildingLevelTooLow", new[] { "Eğitim binası seviyesi yetersiz.", "Training building level is too low." } },
            { "troop.block.InvalidQuantity", new[] { "Geçersiz miktar.", "Invalid quantity." } },
            { "troop.block.QuantityTooHigh", new[] { "Tek seferde eğitilebilecek miktarı aştı.", "Above the per-batch limit." } },
            { "troop.block.QueueBusy", new[] { "Eğitim kuyruğu dolu.", "Training queue is busy." } },
            { "troop.block.CannotAfford", new[] { "Kaynak yetersiz.", "Not enough resources." } },
            { "troop.block.NoNextTier", new[] { "Sonraki kademe yok.", "No higher tier." } },
            { "troop.recruit", new[] { "Acemi", "Recruit" } },
            { "troop.assault_infantry", new[] { "Saldırı Piyadesi", "Assault Infantry" } },
            { "troop.heavy_infantry", new[] { "Ağır Piyade", "Heavy Infantry" } },
            { "troop.elite_infantry", new[] { "Elit Piyade", "Elite Infantry" } },
            { "troop.light_tank", new[] { "Hafif Tank", "Light Tank" } },
            { "troop.medium_tank", new[] { "Orta Tank", "Medium Tank" } },
            { "troop.heavy_tank", new[] { "Ağır Tank", "Heavy Tank" } },
            { "troop.advanced_tank", new[] { "Gelişmiş Tank", "Advanced Tank" } },
            { "troop.scout_helicopter", new[] { "Keşif Helikopteri", "Scout Helicopter" } },
            { "troop.attack_helicopter", new[] { "Saldırı Helikopteri", "Attack Helicopter" } },
            { "troop.fighter_aircraft", new[] { "Savaş Uçağı", "Fighter Aircraft" } },
            { "troop.combat_drone", new[] { "Savaş Dronu", "Combat Drone" } },
            { "troop.artillery", new[] { "Topçu", "Artillery" } },
            { "troop.medical_unit", new[] { "Sağlık Birimi", "Medical Unit" } },
            { "troop.engineering_unit", new[] { "Mühendis Birimi", "Engineering Unit" } },
            { "troop.logistics_unit", new[] { "Lojistik Birimi", "Logistics Unit" } }
        };
    }
}
