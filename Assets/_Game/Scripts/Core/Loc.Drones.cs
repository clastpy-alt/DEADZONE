using System.Collections.Generic;

namespace Deadzone.Core
{
    public static partial class Loc
    {
        private static readonly Dictionary<string, string[]> DroneTable = new Dictionary<string, string[]>
        {
            { "drone.title", new[] { "İHA Filosu", "Drone Fleet" } },
            { "drone.unit.combat", new[] { "Muharip İHA", "Combat Drone" } },
            { "drone.base_level", new[] { "İHA Üssü Lv.{0}  ·  {1}/{2} slot", "Drone Base Lv.{0}  ·  {1}/{2} slots" } },
            { "drone.slot", new[] { "Slot {0}", "Slot {0}" } },
            { "drone.locked", new[] { "Kilitli (üs seviyesi)", "Locked (upgrade base)" } },
            { "drone.empty", new[] { "Aktifleştirilmedi", "Not activated" } },
            { "drone.level", new[] { "Seviye {0}", "Level {0}" } },
            { "drone.power", new[] { "Güç: {0}", "Power: {0}" } },
            { "drone.unlock", new[] { "Aktifleştir", "Activate" } },
            { "drone.upgrade", new[] { "Geliştir", "Upgrade" } },
            { "drone.next_slot", new[] { "Sonraki slot: üs Lv.{0}", "Next slot at base Lv.{0}" } },
            { "drone.block.BaseMissing", new[] { "İHA Üssü gerekli.", "Drone Base required." } },
            { "drone.block.SlotLocked", new[] { "Bu slot henüz açık değil.", "This slot is not available yet." } },
            { "drone.block.SlotEmpty", new[] { "Önce aktifleştirin.", "Activate the drone first." } },
            { "drone.block.AlreadyMax", new[] { "Maksimum seviye.", "Already at max level." } },
            { "drone.block.CannotAfford", new[] { "Yetersiz kaynak.", "Not enough resources." } }
        };
    }
}