using System.Collections.Generic;
using System.Text;
using Deadzone.Core;
using Deadzone.Equipment;
using Deadzone.Heroes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// PHASE 03.3: the six equipment slots on the hero detail screen and the equipment view (candidate list, stat comparison, equip /
    /// unequip / upgrade). All rules live in EquipmentService; this part only shows state and forwards button presses.
    /// </summary>
    public sealed partial class HeroesPanel
    {
        [System.Serializable]
        public sealed class EquipmentWidgets
        {
            public GameObject view;
            public Button backButton, equipButton, unequipButton, upgradeButton;
            public TMP_Text titleText, compareText, costText, reasonText, emptyText, equipLabel, unequipLabel, upgradeLabel;
            public RectTransform rowContainer;
            public EquipmentRowView rowTemplate;
        }

        private EquipmentSlot? equipSlot;
        private string equipPieceId;
        private readonly List<GameObject> equipRows = new List<GameObject>();
        private readonly List<UnityEngine.Events.UnityAction> slotActions = new List<UnityEngine.Events.UnityAction>();

        public bool HasEquipmentView
        {
            get
            {
                if (w.equip == null || w.equip.view == null || w.equip.rowTemplate == null || w.slotViews == null || w.slotViews.Length != 6) return false;
                foreach (EquipmentSlotView slot in w.slotViews) { if (slot == null) return false; }
                return true;
            }
        }
        private bool EquipViewActive => w.equip != null && w.equip.view != null && w.equip.view.activeSelf;

        private void EquipOnEnable()
        {
            if (!HasEquipmentView) return;
            if (w.equip.backButton != null) w.equip.backButton.onClick.AddListener(OnEquipBack);
            if (w.equip.equipButton != null) w.equip.equipButton.onClick.AddListener(OnEquip);
            if (w.equip.unequipButton != null) w.equip.unequipButton.onClick.AddListener(OnUnequip);
            if (w.equip.upgradeButton != null) w.equip.upgradeButton.onClick.AddListener(OnUpgrade);
            slotActions.Clear();
            for (int i = 0; i < w.slotViews.Length; i++)
            {
                var slot = (EquipmentSlot)i;
                UnityEngine.Events.UnityAction action = () => OpenEquipView(slot);
                slotActions.Add(action);
                w.slotViews[i].Button.onClick.AddListener(action);
            }
        }

        private void EquipOnDisable()
        {
            if (!HasEquipmentView) return;
            if (w.equip.backButton != null) w.equip.backButton.onClick.RemoveListener(OnEquipBack);
            if (w.equip.equipButton != null) w.equip.equipButton.onClick.RemoveListener(OnEquip);
            if (w.equip.unequipButton != null) w.equip.unequipButton.onClick.RemoveListener(OnUnequip);
            if (w.equip.upgradeButton != null) w.equip.upgradeButton.onClick.RemoveListener(OnUpgrade);
            for (int i = 0; i < slotActions.Count && i < w.slotViews.Length; i++) w.slotViews[i].Button.onClick.RemoveListener(slotActions[i]);
            slotActions.Clear();
        }

        private void HideEquipView()
        {
            equipSlot = null;
            equipPieceId = null;
            if (w.equip != null && w.equip.view != null) w.equip.view.SetActive(false);
        }

        // ------------------------------------------------------------------ slots on the detail screen

        private void RefreshSlots()
        {
            if (!HasEquipmentView || Game.Equipment == null) return;
            w.slotsHeader.text = Loc.T("equip.header");
            for (int i = 0; i < w.slotViews.Length; i++)
            {
                var slot = (EquipmentSlot)i;
                EquipmentInstanceData piece = Game.Equipment.GetEquipped(selectedId, slot);
                w.slotViews[i].Set(slot, Game.Equipment.GetDefinition(piece), piece == null ? 0 : piece.level, Game.Equipment.MaxLevel);
            }
        }

        // ------------------------------------------------------------------ equipment view

        private void OpenEquipView(EquipmentSlot slot)
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(selectedId)) return;
            equipSlot = slot;
            EquipmentInstanceData worn = Game.Equipment.GetEquipped(selectedId, slot);
            equipPieceId = worn != null ? worn.instanceId : null;
            w.detailView.SetActive(false);
            w.equip.view.SetActive(true);
            RefreshEquip();
        }

        private void OnEquipBack()
        {
            HideEquipView();
            w.detailView.SetActive(true);
            RefreshDetail();
        }

        private void RefreshEquip()
        {
            if (!HasEquipmentView || !equipSlot.HasValue || !Game.IsInitialized || Game.Equipment == null) return;
            HeroDefinition hero = Game.Heroes.GetDefinition(selectedId);
            if (hero == null || Game.Heroes.Get(selectedId) == null) { ShowList(); return; }
            EquipmentSlot slot = equipSlot.Value;
            EquipmentService service = Game.Equipment;

            w.equip.titleText.text = Loc.T(EquipmentDefinition.SlotKeyOf(slot)) + " - " + Loc.T(hero.nameKey);

            // Candidate list (rebuilt on every refresh; the selection is kept by id).
            foreach (GameObject row in equipRows) Destroy(row);
            equipRows.Clear();
            List<EquipmentInstanceData> pieces = service.GetPieces(slot);
            if (equipPieceId != null && service.Get(equipPieceId) == null) equipPieceId = null;
            if (equipPieceId == null && pieces.Count > 0) equipPieceId = pieces[0].instanceId;
            w.equip.emptyText.gameObject.SetActive(pieces.Count == 0);
            w.equip.emptyText.text = Loc.T("equip.none");

            foreach (EquipmentInstanceData piece in pieces)
            {
                EquipmentRowView row = Instantiate(w.equip.rowTemplate, w.equip.rowContainer);
                row.gameObject.SetActive(true);
                string wornBy = string.Empty;
                if (piece.IsEquipped)
                {
                    HeroDefinition owner = Game.Heroes.GetDefinition(piece.equippedHeroId);
                    wornBy = owner != null ? Loc.T(owner.nameKey) : piece.equippedHeroId;
                }
                row.Set(service.GetDefinition(piece), piece, service, wornBy, piece.instanceId == equipPieceId);
                string id = piece.instanceId;
                row.Button.onClick.AddListener(() => { equipPieceId = id; RefreshEquip(); });
                equipRows.Add(row.gameObject);
            }

            RefreshEquipDetails(service, slot);
        }

        private void RefreshEquipDetails(EquipmentService service, EquipmentSlot slot)
        {
            EquipmentInstanceData piece = service.Get(equipPieceId);
            w.equip.equipLabel.text = Loc.T("equip.equip");
            w.equip.unequipLabel.text = Loc.T("equip.unequip");
            w.equip.upgradeLabel.text = Loc.T("equip.upgrade");

            if (piece == null)
            {
                w.equip.compareText.text = Loc.T("equip.pick");
                w.equip.costText.text = string.Empty;
                w.equip.reasonText.text = string.Empty;
                w.equip.equipButton.interactable = false;
                w.equip.unequipButton.interactable = false;
                w.equip.upgradeButton.interactable = false;
                return;
            }

            EquipmentResult canEquip = service.CanEquip(selectedId, piece.instanceId);
            EquipmentResult canUpgrade = service.CanUpgrade(piece.instanceId);
            bool wornHere = piece.equippedHeroId == selectedId;
            w.equip.equipButton.interactable = canEquip == EquipmentResult.Success;
            w.equip.unequipButton.interactable = wornHere;
            w.equip.upgradeButton.interactable = canUpgrade == EquipmentResult.Success;

            w.equip.compareText.text = BuildComparison(service, slot, piece);
            w.equip.costText.text = canUpgrade == EquipmentResult.MaxLevel ? Loc.T("equip.maxlevel")
                : string.Format(Loc.T("equip.cost"), FormatCost(service.UpgradeCost(piece)));

            string reasonKey = string.Empty;
            if (canEquip == EquipmentResult.EquippedElsewhere) reasonKey = "equip.reason.elsewhere";
            else if (canUpgrade == EquipmentResult.NotEnoughResources) reasonKey = "equip.reason.resources";
            w.equip.reasonText.text = string.IsNullOrEmpty(reasonKey) ? string.Empty : Loc.T(reasonKey);
        }

        private string BuildComparison(EquipmentService service, EquipmentSlot slot, EquipmentInstanceData piece)
        {
            HeroStats now = Game.Heroes.GetStats(selectedId);
            long powerNow = Game.Heroes.GetPower(selectedId);
            HeroStats after = now;
            long powerAfter = powerNow;
            if (piece.equippedHeroId != selectedId) service.Preview(selectedId, slot, piece, out after, out powerAfter);

            EquipmentDefinition definition = service.GetDefinition(piece);
            var sb = new StringBuilder();
            Color rarity = RarityStyle.ColorOf(definition.rarity);
            sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(rarity)).Append("><b>").Append(Loc.T(definition.nameKey)).Append("</b></color>  ")
              .Append(string.Format(Loc.T("equip.level"), piece.level, service.MaxLevel)).Append('\n');
            sb.Append(Loc.T("equip.bonus")).Append(": ").Append(EquipmentText.StatsLine(service.GetStats(piece))).Append('\n');
            AppendCompare(sb, "heroes.stat.attack", now.attack, after.attack);
            AppendCompare(sb, "heroes.stat.defense", now.defense, after.defense);
            AppendCompare(sb, "heroes.stat.health", now.health, after.health);
            AppendCompare(sb, "heroes.stat.leadership", now.leadership, after.leadership);
            sb.Append(string.Format(Loc.T("equip.compare"), NumberFormatter.Compact(powerNow), NumberFormatter.Compact(powerAfter)));
            return sb.ToString();
        }

        private static void AppendCompare(StringBuilder sb, string key, int now, int after)
        {
            sb.Append(Loc.T(key)).Append(": ").Append(NumberFormatter.Compact(now));
            if (after != now)
            {
                string color = after > now ? Green : Red;
                sb.Append(" → <b>").Append(NumberFormatter.Compact(after)).Append("</b> <color=").Append(color).Append('>')
                  .Append('(').Append(after > now ? "+" : string.Empty).Append(after - now).Append(")</color>");
            }
            sb.Append('\n');
        }

        // ------------------------------------------------------------------ actions

        private void OnEquip()
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(selectedId) || string.IsNullOrEmpty(equipPieceId)) return;
            EquipmentInstanceData piece = Game.Equipment.Get(equipPieceId);
            EquipmentResult result = Game.Equipment.Equip(selectedId, equipPieceId);
            if (result == EquipmentResult.Success) ToastView.Show(string.Format(Loc.T("equip.toast.equipped"), Loc.T(Game.Equipment.GetDefinition(piece).nameKey)));
            else ShowEquipFailure(result);
        }

        private void OnUnequip()
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(equipPieceId)) return;
            EquipmentInstanceData piece = Game.Equipment.Get(equipPieceId);
            if (piece == null || piece.equippedHeroId != selectedId) return; // only the wearer's screen unequips
            EquipmentResult result = Game.Equipment.Unequip(equipPieceId);
            if (result == EquipmentResult.Success) ToastView.Show(string.Format(Loc.T("equip.toast.unequipped"), Loc.T(Game.Equipment.GetDefinition(piece).nameKey)));
            else ShowEquipFailure(result);
        }

        private void OnUpgrade()
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(equipPieceId)) return;
            EquipmentInstanceData piece = Game.Equipment.Get(equipPieceId);
            EquipmentResult result = Game.Equipment.TryUpgrade(equipPieceId);
            if (result == EquipmentResult.Success)
                ToastView.Show(string.Format(Loc.T("equip.toast.upgraded"), Loc.T(Game.Equipment.GetDefinition(piece).nameKey), piece.level));
            else ShowEquipFailure(result);
        }

        private static void ShowEquipFailure(EquipmentResult result)
        {
            string key;
            switch (result)
            {
                case EquipmentResult.EquippedElsewhere: key = "equip.reason.elsewhere"; break;
                case EquipmentResult.AlreadyEquipped: key = "equip.reason.worn"; break;
                case EquipmentResult.NotEnoughResources: key = "equip.reason.resources"; break;
                case EquipmentResult.MaxLevel: key = "equip.reason.max"; break;
                default: key = "equip.reason.failed"; break;
            }
            ToastView.Show(Loc.T(key));
        }
    }
}
