using System.Collections.Generic;
using System.Text;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Equipment;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// PHASE 03.3: the six equipment slots on the hero detail screen and the equipment view (candidate list, stat comparison, equip /
    /// unequip / upgrade / craft). All rules live in EquipmentService; this part only shows state and forwards button presses.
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

        // Lock and dismantle row (03.3.3). The buttons are cloned from the generated unequip button at run time, so the prefab is untouched.
        private Button lockButton, dismantleButton, bulkButton, craftButton;
        private TMP_Text lockLabel, dismantleLabel, bulkLabel, craftLabel;
        private string dismantleArmedId, bulkArmedSignature;
        private UnityEngine.Events.UnityAction lockAction, dismantleAction, bulkAction, craftAction;
        /// <summary>The bulk action never touches pieces rarer than this (SR); worn and locked pieces are always kept.</summary>
        private const Rarity BulkUpTo = Rarity.Epic;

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
            EnsureSafetyButtons();
            EnsureCraftButton();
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
            if (lockButton != null) lockButton.onClick.RemoveListener(lockAction);
            if (dismantleButton != null) dismantleButton.onClick.RemoveListener(dismantleAction);
            if (bulkButton != null) bulkButton.onClick.RemoveListener(bulkAction);
            if (craftButton != null) craftButton.onClick.RemoveListener(craftAction);
            for (int i = 0; i < slotActions.Count && i < w.slotViews.Length; i++) w.slotViews[i].Button.onClick.RemoveListener(slotActions[i]);
            slotActions.Clear();
        }

        private void HideEquipView()
        {
            equipSlot = null;
            equipPieceId = null;
            dismantleArmedId = null;
            bulkArmedSignature = null;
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
                row.Button.onClick.AddListener(() => { equipPieceId = id; dismantleArmedId = null; RefreshEquip(); });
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

            if (dismantleArmedId != null && (piece == null || piece.instanceId != dismantleArmedId)) dismantleArmedId = null;
            if (piece == null)
            {
                EquipmentConfig.CraftRecipe recipe = service.FindRecipeForSlot(slot);
                if (recipe != null)
                {
                    EquipmentDefinition def = service.Database.Get(recipe.outputEquipmentId);
                    if (def != null)
                    {
                        w.equip.compareText.text = BuildCraftPreview(service, def);
                        EquipmentResult canCraft = service.CanCraft(recipe.recipeId);
                        w.equip.costText.text = string.Format(Loc.T("equip.craft.cost"), FormatCost(service.CraftCost(recipe.recipeId)));
                        w.equip.reasonText.text = canCraft == EquipmentResult.NotEnoughResources ? Loc.T("equip.reason.craft.resources") : string.Empty;
                    }
                    else
                    {
                        w.equip.compareText.text = Loc.T("equip.pick");
                        w.equip.costText.text = string.Empty;
                        w.equip.reasonText.text = string.Empty;
                    }
                }
                else
                {
                    w.equip.compareText.text = Loc.T("equip.pick");
                    w.equip.costText.text = string.Empty;
                    w.equip.reasonText.text = string.Empty;
                }
                w.equip.equipButton.interactable = false;
                w.equip.unequipButton.interactable = false;
                w.equip.upgradeButton.interactable = false;
                RefreshSafetyButtons(service, null);
                RefreshCraft(service, slot);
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
            RefreshSafetyButtons(service, piece);
            RefreshCraft(service, slot);
        }

        // ------------------------------------------------------------------ crafting (03.3.2)

        private const float CraftTop = 1004f, CraftHeight = 84f;

        private void EnsureCraftButton()
        {
            if (w.equip.upgradeButton == null) return;
            if (craftButton != null)
            {
                craftButton.onClick.RemoveListener(craftAction);
                craftButton.onClick.AddListener(craftAction);
                return;
            }
            craftButton = Instantiate(w.equip.upgradeButton, w.equip.upgradeButton.transform.parent);
            craftButton.name = "CraftButton";
            craftButton.onClick.RemoveAllListeners();
            var rect = (RectTransform)craftButton.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(28f, -(CraftTop + CraftHeight));
            rect.offsetMax = new Vector2(-28f, -CraftTop);
            craftLabel = craftButton.GetComponentInChildren<TMP_Text>(true);
            if (craftLabel != null)
            {
                craftLabel.enableAutoSizing = true;
                craftLabel.fontSizeMin = 18f;
                craftLabel.fontSizeMax = 32f;
            }
            craftAction = OnCraft;
            craftButton.onClick.AddListener(craftAction);
        }

        private void RefreshCraft(EquipmentService service, EquipmentSlot slot)
        {
            if (craftButton == null) return;
            EquipmentConfig.CraftRecipe recipe = service.FindRecipeForSlot(slot);
            if (recipe == null)
            {
                craftButton.gameObject.SetActive(false);
                return;
            }
            craftButton.gameObject.SetActive(true);
            craftLabel.text = Loc.T("equip.craft");
            EquipmentResult can = service.CanCraft(recipe.recipeId);
            craftButton.interactable = can == EquipmentResult.Success;
            if (can == EquipmentResult.NotEnoughResources && string.IsNullOrEmpty(w.equip.reasonText.text))
                w.equip.reasonText.text = Loc.T("equip.reason.craft.resources");
        }

        private static string BuildCraftPreview(EquipmentService service, EquipmentDefinition definition)
        {
            var sb = new StringBuilder();
            Color rarity = RarityStyle.ColorOf(definition.rarity);
            sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(rarity)).Append("><b>").Append(Loc.T(definition.nameKey)).Append("</b></color>  ")
              .Append(string.Format(Loc.T("equip.level"), 1, service.MaxLevel)).Append('\n');
            sb.Append(Loc.T("equip.bonus")).Append(": ").Append(EquipmentText.StatsLine(definition.GetStats(1, service.Config)));
            return sb.ToString();
        }

        private void OnCraft()
        {
            if (!Game.IsInitialized || !equipSlot.HasValue) return;
            EquipmentConfig.CraftRecipe recipe = Game.Equipment.FindRecipeForSlot(equipSlot.Value);
            if (recipe == null) return;
            EquipmentResult result = Game.Equipment.TryCraft(recipe.recipeId, out EquipmentInstanceData crafted);
            if (result == EquipmentResult.Success && crafted != null)
            {
                dismantleArmedId = null;
                bulkArmedSignature = null;
                equipPieceId = crafted.instanceId;
                ToastView.Show(string.Format(Loc.T("equip.toast.crafted"), Loc.T(Game.Equipment.GetDefinition(crafted).nameKey)));
                RefreshEquip();
                return;
            }
            ShowEquipFailure(result, true);
            RefreshEquip();
        }

        // ------------------------------------------------------------------ lock and dismantle

        private const float ReasonTop = 1098f, ReasonHeight = 52f, ActionTop = 1156f, ActionHeight = 84f, SafetyTop = 1248f;

        private static void SetBand(RectTransform rect, float top, float height)
        {
            rect.offsetMin = new Vector2(rect.offsetMin.x, -(top + height));
            rect.offsetMax = new Vector2(rect.offsetMax.x, -top);
        }

        private void EnsureSafetyButtons()
        {
            if (w.equip.unequipButton == null) return;
            if (lockButton == null)
            {
                SetBand(w.equip.reasonText.rectTransform, ReasonTop, ReasonHeight);
                foreach (Button main in new[] { w.equip.equipButton, w.equip.unequipButton, w.equip.upgradeButton }) SetBand((RectTransform)main.transform, ActionTop, ActionHeight);
                lockButton = CloneRowButton(w.equip.unequipButton, "LockButton", 0f, 0.34f, 28f, 6f, out lockLabel);
                dismantleButton = CloneRowButton(w.equip.unequipButton, "DismantleButton", 0.34f, 0.67f, 6f, 6f, out dismantleLabel);
                bulkButton = CloneRowButton(w.equip.unequipButton, "BulkDismantleButton", 0.67f, 1f, 6f, 28f, out bulkLabel);
                lockAction = OnToggleLock;
                dismantleAction = OnDismantle;
                bulkAction = OnBulkDismantle;
            }
            lockButton.onClick.RemoveListener(lockAction);
            dismantleButton.onClick.RemoveListener(dismantleAction);
            bulkButton.onClick.RemoveListener(bulkAction);
            lockButton.onClick.AddListener(lockAction);
            dismantleButton.onClick.AddListener(dismantleAction);
            bulkButton.onClick.AddListener(bulkAction);
        }

        private static Button CloneRowButton(Button template, string name, float xMin, float xMax, float left, float right, out TMP_Text label)
        {
            Button clone = Instantiate(template, template.transform.parent);
            clone.name = name;
            clone.onClick.RemoveAllListeners();
            var rect = (RectTransform)clone.transform;
            const float Height = ActionHeight, Top = SafetyTop;
            rect.anchorMin = new Vector2(xMin, 1f);
            rect.anchorMax = new Vector2(xMax, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, -(Top + Height));
            rect.offsetMax = new Vector2(-right, -Top);
            label = clone.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = 16f;
                label.fontSizeMax = 30f;
            }
            return clone;
        }

        private void RefreshSafetyButtons(EquipmentService service, EquipmentInstanceData piece)
        {
            if (lockButton == null || dismantleButton == null) return;
            RefreshBulkButton(service);
            bool has = piece != null;
            lockButton.interactable = has;
            lockLabel.text = Loc.T(has && piece.locked ? "equip.unlock" : "equip.lock");
            EquipmentResult can = has ? service.CanDismantle(piece.instanceId) : EquipmentResult.UnknownEquipment;
            dismantleButton.interactable = can == EquipmentResult.Success;
            bool armed = has && dismantleArmedId == piece.instanceId;
            dismantleLabel.text = Loc.T(armed ? "equip.dismantle.confirm" : "equip.dismantle");

            if (armed && can == EquipmentResult.Success)
                w.equip.reasonText.text = string.Format(Loc.T("equip.dismantle.preview"), FormatGain(service.DismantleRefund(piece)));
            else if (has && string.IsNullOrEmpty(w.equip.reasonText.text) && (can == EquipmentResult.Locked || can == EquipmentResult.StorageFull))
                w.equip.reasonText.text = Loc.T(DismantleReasonKey(can));
        }

        private static string SpareSignature(List<EquipmentInstanceData> spare) => string.Join("|", spare.ConvertAll(p => p.instanceId));

        private void RefreshBulkButton(EquipmentService service)
        {
            if (bulkButton == null) return;
            List<EquipmentInstanceData> spare = service.Spare(BulkUpTo);
            string signature = SpareSignature(spare);
            if (bulkArmedSignature != null && bulkArmedSignature != signature) bulkArmedSignature = null;
            string tier = RarityStyle.HeroCode(BulkUpTo);
            bulkButton.interactable = spare.Count > 0;
            bulkLabel.text = bulkArmedSignature != null ? string.Format(Loc.T("equip.bulk.confirm"), spare.Count) : Loc.T("equip.bulk");
            if (bulkArmedSignature != null)
            {
                List<string> ids = spare.ConvertAll(p => p.instanceId);
                w.equip.reasonText.text = string.Format(Loc.T("equip.bulk.preview"), spare.Count, FormatGain(service.DismantleRefund(ids)), tier);
            }
        }

        private void OnBulkDismantle()
        {
            if (!Game.IsInitialized) return;
            List<EquipmentInstanceData> spare = Game.Equipment.Spare(BulkUpTo);
            if (spare.Count == 0) { bulkArmedSignature = null; ToastView.Show(Loc.T("equip.bulk.none")); RefreshEquip(); return; }
            string signature = SpareSignature(spare);
            if (bulkArmedSignature != signature)
            {
                bulkArmedSignature = signature;
                dismantleArmedId = null;
                RefreshEquip();
                return;
            }

            bulkArmedSignature = null;
            EquipmentService.BulkDismantle result = Game.Equipment.DismantleMany(spare.ConvertAll(p => p.instanceId));
            ToastView.Show(string.Format(Loc.T("equip.toast.bulk"), result.dismantled, FormatGain(result.refund)));
            RefreshEquip();
        }

        private static string DismantleReasonKey(EquipmentResult result)
        {
            switch (result)
            {
                case EquipmentResult.Locked: return "equip.reason.locked";
                case EquipmentResult.InUse: return "equip.reason.inuse";
                case EquipmentResult.StorageFull: return "equip.reason.storagefull";
                default: return null;
            }
        }

        private static string FormatGain(List<ResourceAmount> lines)
        {
            var sb = new StringBuilder();
            foreach (ResourceAmount line in lines)
            {
                if (sb.Length > 0) sb.Append("  ");
                sb.Append(Loc.T("res." + line.type.ToString().ToLowerInvariant())).Append(' ').Append(NumberFormatter.Compact(line.amount));
            }
            return sb.ToString();
        }

        private void OnToggleLock()
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(equipPieceId)) return;
            EquipmentInstanceData piece = Game.Equipment.Get(equipPieceId);
            if (piece == null) return;
            bool lockIt = !piece.locked;
            dismantleArmedId = null;
            if (Game.Equipment.SetLocked(equipPieceId, lockIt) != EquipmentResult.Success) { ShowEquipFailure(EquipmentResult.UnknownEquipment); return; }
            ToastView.Show(string.Format(Loc.T(lockIt ? "equip.toast.locked" : "equip.toast.unlocked"), Loc.T(Game.Equipment.GetDefinition(piece).nameKey)));
            RefreshEquip();
        }

        private void OnDismantle()
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(equipPieceId)) return;
            EquipmentInstanceData piece = Game.Equipment.Get(equipPieceId);
            if (piece == null) return;
            EquipmentResult can = Game.Equipment.CanDismantle(equipPieceId);
            if (can != EquipmentResult.Success) { RefreshEquip(); return; }

            if (dismantleArmedId != equipPieceId)
            {
                dismantleArmedId = equipPieceId;
                bulkArmedSignature = null;
                RefreshEquip();
                return;
            }

            string name = Loc.T(Game.Equipment.GetDefinition(piece).nameKey);
            string gain = FormatGain(Game.Equipment.DismantleRefund(piece));
            dismantleArmedId = null;
            EquipmentResult result = Game.Equipment.Dismantle(equipPieceId);
            if (result == EquipmentResult.Success)
            {
                equipPieceId = null;
                ToastView.Show(string.Format(Loc.T("equip.toast.dismantled"), name, gain));
            }
            else ShowEquipFailure(result);
            RefreshEquip();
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
            AppendSetInfo(sb, service, slot, piece, definition);
            AppendCompare(sb, "heroes.stat.attack", now.attack, after.attack);
            AppendCompare(sb, "heroes.stat.defense", now.defense, after.defense);
            AppendCompare(sb, "heroes.stat.health", now.health, after.health);
            AppendCompare(sb, "heroes.stat.leadership", now.leadership, after.leadership);
            sb.Append(string.Format(Loc.T("equip.compare"), NumberFormatter.Compact(powerNow), NumberFormatter.Compact(powerAfter)));
            return sb.ToString();
        }

        private void AppendSetInfo(StringBuilder sb, EquipmentService service, EquipmentSlot slot, EquipmentInstanceData piece, EquipmentDefinition definition)
        {
            EquipmentConfig.EquipmentSet set = service.Config.GetSet(definition.setId);
            if (set == null) return;
            int worn = piece.equippedHeroId == selectedId ? service.SetPieces(selectedId, set.setId) : service.SetPieces(selectedId, set.setId, slot, piece);
            sb.Append("<color=#8FEBFF>").Append(string.Format(Loc.T("equip.set.line"), Loc.T(set.nameKey), worn, service.SetSize(set.setId))).Append("</color>\n");
            foreach (EquipmentConfig.SetTier tier in set.tiers)
            {
                var stats = new HeroStats { attack = tier.attack, defense = tier.defense, health = tier.health, leadership = tier.leadership };
                sb.Append("<color=").Append(worn >= tier.pieces ? Green : "#8C97A3").Append('>')
                  .Append(string.Format(Loc.T("equip.set.tier"), tier.pieces, EquipmentText.StatsLine(stats))).Append("</color>\n");
            }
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
            if (piece == null || piece.equippedHeroId != selectedId) return;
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

        private static void ShowEquipFailure(EquipmentResult result, bool crafting = false)
        {
            string key;
            switch (result)
            {
                case EquipmentResult.EquippedElsewhere: key = "equip.reason.elsewhere"; break;
                case EquipmentResult.AlreadyEquipped: key = "equip.reason.worn"; break;
                case EquipmentResult.NotEnoughResources: key = crafting ? "equip.reason.craft.resources" : "equip.reason.resources"; break;
                case EquipmentResult.UnknownRecipe: key = "equip.reason.failed"; break;
                case EquipmentResult.Busy: key = "equip.reason.failed"; break;
                case EquipmentResult.MaxLevel: key = "equip.reason.max"; break;
                case EquipmentResult.Locked: key = "equip.reason.locked"; break;
                case EquipmentResult.InUse: key = "equip.reason.inuse"; break;
                case EquipmentResult.StorageFull: key = "equip.reason.storagefull"; break;
                default: key = "equip.reason.failed"; break;
            }
            ToastView.Show(Loc.T(key));
        }
    }
}