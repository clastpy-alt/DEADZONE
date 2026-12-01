using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Drones;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    public sealed partial class MilitaryPanel
    {
        private void DrawDrones()
        {
            DroneService drones = Game.Drones;
            int baseLevel = 0;
            foreach (BuildingInstanceData b in Game.Buildings.Instances)
                if (b.buildingId == "drone_base") { baseLevel = b.level; break; }

            int allowed = drones.AllowedSlots;
            NewText(content, L("drone.base_level", baseLevel, allowed, DroneBaseRules.MaxDrones), 28, UIColors.TextSecondary);
            NewText(content, L("drone.power", drones.GetPower()), 28, UIColors.Gold);

            int nextSlotLevel = DroneBaseRules.NextSlotLevel(baseLevel);
            if (nextSlotLevel > 0) NewText(content, L("drone.next_slot", nextSlotLevel), 24, UIColors.TextSecondary);

            foreach (DroneSlotData slot in drones.Slots)
            {
                bool unlocked = drones.SlotUnlocked(slot.slot);
                int level = slot.level;
                RectTransform card = NewCard(content, unlocked ? 130 : 100);
                string status = !unlocked ? Loc.T("drone.locked") : level <= 0 ? Loc.T("drone.empty") : L("drone.level", level);
                NewText(card, $"{L("drone.slot", slot.slot + 1)}  ·  {status}", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

                if (!unlocked) continue;
                int captured = slot.slot;
                if (level <= 0)
                {
                    DroneActionResult can = drones.CanUnlock(captured);
                    NewButton(card, Loc.T("drone.unlock"), () => Act(() => DroneToast(drones.Unlock(captured))), 200,
                        can == DroneActionResult.Success ? UIColors.Success : UIColors.MilitaryGreen);
                }
                else if (level < DroneBalance.MaxLevel)
                {
                    DroneActionResult can = drones.CanUpgrade(captured);
                    NewButton(card, Loc.T("drone.upgrade"), () => Act(() => DroneToast(drones.Upgrade(captured))), 200,
                        can == DroneActionResult.Success ? UIColors.Success : UIColors.MilitaryGreen);
                }
            }
        }

        private static void DroneToast(DroneActionResult result)
        {
            if (result == DroneActionResult.Success) return;
            ToastView.Warn(Loc.T("drone.block." + result));
        }
    }
}