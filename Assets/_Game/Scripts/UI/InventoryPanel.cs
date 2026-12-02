using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.Inventory;
using Deadzone.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// Inventory screen (HUD "Envanter"): category filter, item cards, and a detail view with target choice, quantity and the Use button.
    /// All rules live in InventoryService; this class only shows state and forwards button presses.
    /// </summary>
    public sealed class InventoryPanel : MonoBehaviour
    {
        [Serializable]
        public sealed class Widgets
        {
            public UIPanel panel;
            public Button closeButton, dimButton, backButton, useButton, minusButton, plusButton, maxButton;
            public GameObject listView, detailView, targetArea;
            public RectTransform filterContainer, gridContainer, targetContainer;
            public Button filterTemplate, targetTemplate;
            public InventoryCardView cardTemplate;
            public TMP_Text emptyText, nameText, metaText, ownedText, descriptionText, targetLabel, quantityText, reasonText, useLabel, iconLetter;
            public Image icon;
        }

        private const int AllFilter = -1;
        private const int MaxTargetButtons = 8;

        [SerializeField] private Widgets w = new Widgets();

        private int filter = AllFilter;
        private string selectedItemId;
        private string selectedTargetId;
        private int quantity = 1;
        private bool listLayoutApplied;
        private Button speedupButton;
        private readonly List<GameObject> cards = new List<GameObject>();
        private readonly List<GameObject> filters = new List<GameObject>();
        private readonly List<GameObject> targets = new List<GameObject>();

        public void Bind(Widgets widgets) => w = widgets;

        /// <summary>Opens the (possibly inactive) panel of the current scene on the item list.</summary>
        public static void Open()
        {
            var instance = FindAnyObjectByType<InventoryPanel>(FindObjectsInactive.Include);
            if (instance == null || !Game.IsInitialized)
            {
                ToastView.Warn(Loc.T("nav.inventory") + ": " + Loc.T("feature.locked"));
                return;
            }
            instance.w.panel.Show();
            instance.ShowList();
            SpeedupSummaryPanel.EnsureExists();
            instance.EnsureSpeedupButton();
            Deadzone.Audio.SoundService.PlayUi("ui.panel");
        }

        public void Hide() => w.panel.Hide();

        private void OnEnable()
        {
            GameEvents.InventoryChanged += RefreshAll;
            GameEvents.HeroChanged += OnHeroChanged;
            GameEvents.ConstructionChanged += RefreshAll;
            GameEvents.ResourceChanged += OnResourceChanged;
            GameEvents.LanguageChanged += RefreshAll;
            if (w.closeButton != null) w.closeButton.onClick.AddListener(Hide);
            if (w.dimButton != null) w.dimButton.onClick.AddListener(Hide);
            if (w.backButton != null) w.backButton.onClick.AddListener(ShowList);
            if (w.useButton != null) w.useButton.onClick.AddListener(OnUse);
            if (w.minusButton != null) w.minusButton.onClick.AddListener(OnMinus);
            if (w.plusButton != null) w.plusButton.onClick.AddListener(OnPlus);
            if (w.maxButton != null) w.maxButton.onClick.AddListener(OnMax);
        }

        private void OnDisable()
        {
            GameEvents.InventoryChanged -= RefreshAll;
            GameEvents.HeroChanged -= OnHeroChanged;
            GameEvents.ConstructionChanged -= RefreshAll;
            GameEvents.ResourceChanged -= OnResourceChanged;
            GameEvents.LanguageChanged -= RefreshAll;
            if (w.closeButton != null) w.closeButton.onClick.RemoveListener(Hide);
            if (w.dimButton != null) w.dimButton.onClick.RemoveListener(Hide);
            if (w.backButton != null) w.backButton.onClick.RemoveListener(ShowList);
            if (w.useButton != null) w.useButton.onClick.RemoveListener(OnUse);
            if (w.minusButton != null) w.minusButton.onClick.RemoveListener(OnMinus);
            if (w.plusButton != null) w.plusButton.onClick.RemoveListener(OnPlus);
            if (w.maxButton != null) w.maxButton.onClick.RemoveListener(OnMax);
        }

        private void OnHeroChanged(string heroId) => RefreshAll();
        private void OnResourceChanged(ResourceType type, long amount) { if (w.detailView != null && w.detailView.activeSelf) RefreshDetail(); }

        /// <summary>Sağ alt köşedeki "HIZLANDIRMA" düğmesi: hızlandırıcı özet panelini açar (prefab değişmez).</summary>
        private void EnsureSpeedupButton()
        {
            if (speedupButton != null || w == null || w.panel == null) return;

            var go = new GameObject("SpeedupSummaryButton", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(w.panel.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(300f, 96f);
            // Floating quick action above the persistent bottom navigation (it may overlap the last scroll row by design).
            rect.anchoredPosition = new Vector2(-24f, 190f);

            var image = go.GetComponent<Image>();
            image.color = new Color(0.16f, 0.17f, 0.19f, 0.96f);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var label = labelGo.GetComponent<TextMeshProUGUI>();
            label.text = Loc.T("inventory.summary");
            label.fontSize = 30;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.86f, 0.70f, 0.36f, 1f);
            label.raycastTarget = false;

            speedupButton = go.GetComponent<Button>();
            speedupButton.onClick.AddListener(SpeedupSummaryPanel.Toggle);
        }

        private void RefreshAll()
        {
            if (!isActiveAndEnabled) return;
            if (w.detailView != null && w.detailView.activeSelf) RefreshDetail();
            else if (w.listView != null && w.listView.activeSelf) BuildList();
        }

        // ------------------------------------------------------------------ list

        private void ShowList()
        {
            ApplyListLayout();
            selectedItemId = null;
            selectedTargetId = null;
            w.detailView.SetActive(false);
            w.listView.SetActive(true);
            BuildList();
        }

        private static IEnumerable<ItemCategory> Categories()
        {
            foreach (ItemCategory category in Enum.GetValues(typeof(ItemCategory))) yield return category;
        }

        private void BuildList()
        {
            foreach (GameObject card in cards) { card.SetActive(false); Destroy(card); }
            cards.Clear();
            foreach (GameObject chip in filters) { chip.SetActive(false); Destroy(chip); }
            filters.Clear();
            if (!Game.IsInitialized) return;

            AddFilter(AllFilter, Loc.T("inventory.all"));
            foreach (int page in Deadzone.Inventory.InventoryPages.All())
                AddFilter(page, Loc.T(Deadzone.Inventory.InventoryPages.KeyOf(page)));

            var owned = new List<InventoryItemData>(Game.Inventory.Items);
            owned.RemoveAll(s => s.amount <= 0 || Game.Inventory.GetDefinition(s.itemId) == null);
            if (filter != AllFilter) owned.RemoveAll(s => !Deadzone.Inventory.InventoryPages.Contains(filter, Game.Inventory.GetDefinition(s.itemId).category));
            owned.Sort((a, b) =>
            {
                ItemDefinition x = Game.Inventory.GetDefinition(a.itemId);
                ItemDefinition y = Game.Inventory.GetDefinition(b.itemId);
                int byCategory = Deadzone.Inventory.InventoryPages.PageOf(x.category) - Deadzone.Inventory.InventoryPages.PageOf(y.category);
                if (byCategory != 0) return byCategory;
                int byValue = x.effectValue.CompareTo(y.effectValue);
                return byValue != 0 ? byValue : string.CompareOrdinal(x.itemId, y.itemId);
            });

            w.emptyText.gameObject.SetActive(owned.Count == 0);
            foreach (InventoryItemData stack in owned)
            {
                ItemDefinition item = Game.Inventory.GetDefinition(stack.itemId);
                InventoryCardView card = Instantiate(w.cardTemplate, w.gridContainer);
                card.gameObject.SetActive(true);
                card.Set(item, stack.amount);
                string id = stack.itemId;
                card.Button.onClick.AddListener(() => ShowDetail(id));
                cards.Add(card.gameObject);
            }
        }

        private void ApplyListLayout()
        {
            if (listLayoutApplied) return;
            listLayoutApplied = true;

            var list = (RectTransform)w.listView.transform;
            list.offsetMin = new Vector2(list.offsetMin.x, 32f);

            var close = (RectTransform)w.closeButton.transform;
            close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
            close.anchoredPosition = new Vector2(-24f, -18f);
            close.sizeDelta = new Vector2(180f, 90f);

            var title = close.parent.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                title.alignment = TextAlignmentOptions.MidlineLeft;
                title.color = UIColors.TextPrimary;
                title.rectTransform.offsetMax = new Vector2(-228f, title.rectTransform.offsetMax.y);
            }
        }

        private static string CategoryKey(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.ResourcePack: return "item.cat.resource";
                case ItemCategory.HeroXpBook: return "item.cat.xp";
                case ItemCategory.GeneralSpeedup: return "item.cat.general";
                case ItemCategory.ConstructionSpeedup: return "item.cat.construction";
                case ItemCategory.ResearchSpeedup: return "item.cat.research";
                case ItemCategory.TrainingSpeedup: return "item.cat.training";
                case ItemCategory.Equipment: return "item.cat.equipment";
                case ItemCategory.HeroShard: return "item.cat.shard";
                case ItemCategory.RecruitmentTicket: return "recruit.ticket";
                default: return "item.cat.special";
            }
        }

        private void AddFilter(int value, string label)
        {
            Button chip = Instantiate(w.filterTemplate, w.filterContainer);
            chip.gameObject.SetActive(true);
            var text = chip.GetComponentInChildren<TMP_Text>(true);
            text.text = label;
            bool selected = value == filter;
            var image = chip.GetComponent<Image>();
            if (image != null) image.color = selected ? UIColors.Gold : UIColors.Panel;
            if (chip.TryGetComponent(out Outline outline)) outline.enabled = false;
            text.color = selected ? UIColors.Background : UIColors.TextPrimary;
            text.fontStyle = FontStyles.Bold;
            text.fontSizeMax = 30f;
            if (chip.TryGetComponent(out LayoutElement layout))
                layout.minWidth = layout.preferredWidth = Mathf.Max(180f, text.GetPreferredValues(label).x + 40f);
            chip.onClick.AddListener(() => { filter = value; BuildList(); });
            filters.Add(chip.gameObject);
        }

        // ------------------------------------------------------------------ detail

        private void ShowDetail(string itemId)
        {
            selectedItemId = itemId;
            selectedTargetId = null;
            quantity = 1;
            w.listView.SetActive(false);
            w.detailView.SetActive(true);
            RefreshDetail();
        }

        private struct Target
        {
            public string id;
            public string label;
        }

        private List<Target> BuildTargetList(ItemDefinition item)
        {
            var list = new List<Target>();
            if (item.TargetKind == ItemTargetKind.Hero)
            {
                foreach (HeroInstanceData hero in Game.Heroes.Owned)
                {
                    HeroDefinition definition = Game.Heroes.GetDefinition(hero.heroId);
                    if (definition == null) continue;
                    string label = string.Format(Loc.T("inventory.hero.target"), Loc.T(definition.nameKey), hero.level,
                        hero.level >= HeroRules.MaxLevel ? HeroRules.XpToNext(hero.level) : hero.experience, HeroRules.XpToNext(hero.level));
                    list.Add(new Target { id = hero.heroId, label = label });
                }
            }
            else if (item.TargetKind == ItemTargetKind.Construction)
            {
                foreach (ConstructionJobData job in Game.Upgrades.Queue)
                {
                    BuildingDefinition building = Game.BuildingDb.Get(job.buildingId);
                    string name = building != null ? Loc.T(building.nameKey) : job.buildingId;
                    string remaining = NumberFormatter.Duration(TimeSpan.FromSeconds(Game.Upgrades.RemainingSeconds(job)));
                    list.Add(new Target { id = job.buildingId, label = string.Format(Loc.T("inventory.job.target"), name, remaining) });
                }
            }
            return list;
        }

        /// <summary>Where the item can come from; an item with only the starter gift says that nothing else gives it yet.</summary>
        private static string SourceLine(ItemDefinition item)
        {
            if (ItemSources.StarterOnly(item)) return Loc.T("inventory.sources.none");
            var names = new List<string>();
            foreach (ItemSource source in ItemSources.For(item)) names.Add(Loc.T(ItemSources.KeyOf(source)));
            return names.Count == 0 ? string.Empty : string.Format(Loc.T("inventory.sources"), string.Join(", ", names));
        }

        private void RefreshDetail()
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(selectedItemId)) return;
            ItemDefinition item = Game.Inventory.GetDefinition(selectedItemId);
            int count = Game.Inventory.Count(selectedItemId);
            if (item == null || count <= 0) { ShowList(); return; }

            Color rarity = RarityStyle.ColorOf(item.rarity);
            ItemIcon.Apply(w.icon, w.iconLetter, item);
            w.nameText.text = item.GetName();
            w.nameText.color = rarity;
            w.metaText.text = Loc.T(item.CategoryKey) + "  ·  <color=#" + ColorUtility.ToHtmlStringRGB(rarity) + ">" + Loc.T(item.RarityKey) + "</color>";
            w.descriptionText.text = item.GetDescription() + "\n<color=#8C97A3>" + SourceLine(item) + "</color>";
            w.ownedText.text = string.Format(Loc.T("inventory.owned"), count);

            // Target choice (heroes / running constructions).
            List<Target> list = BuildTargetList(item);
            bool needsTarget = item.TargetKind != ItemTargetKind.None;
            if (needsTarget && (string.IsNullOrEmpty(selectedTargetId) || !list.Exists(t => t.id == selectedTargetId)))
                selectedTargetId = PickDefaultTarget(item, list);
            if (!needsTarget) selectedTargetId = null;

            w.targetLabel.gameObject.SetActive(needsTarget);
            w.targetArea.SetActive(needsTarget);
            w.targetLabel.text = Loc.T("inventory.target");
            foreach (GameObject old in targets) Destroy(old);
            targets.Clear();
            for (int i = 0; i < list.Count && i < MaxTargetButtons; i++)
            {
                Target target = list[i];
                Button button = Instantiate(w.targetTemplate, w.targetContainer);
                button.gameObject.SetActive(true);
                var label = button.GetComponentInChildren<TMP_Text>(true);
                label.text = target.label;
                bool selected = target.id == selectedTargetId;
                var image = button.GetComponent<Image>();
                if (image != null) image.color = selected ? UIColors.MilitaryGreen : UIColors.Panel;
                label.color = selected ? UIColors.Gold : UIColors.TextPrimary;
                string id = target.id;
                button.onClick.AddListener(() => { selectedTargetId = id; quantity = 1; RefreshDetail(); });
                targets.Add(button.gameObject);
            }

            // Quantity: never above what can be used without waste.
            int max = Game.Inventory.MaxUsable(selectedItemId, selectedTargetId);
            quantity = Mathf.Clamp(quantity, 1, Mathf.Max(1, max));
            w.quantityText.text = quantity.ToString();
            w.minusButton.interactable = quantity > 1;
            w.plusButton.interactable = quantity < max;
            w.maxButton.interactable = quantity < max;
            w.maxButton.GetComponentInChildren<TMP_Text>(true).text = Loc.T("inventory.max");
            w.quantityText.transform.parent.gameObject.SetActive(item.IsUsable);

            ItemUseResult result = needsTarget && list.Count == 0 ? ItemUseResult.InvalidTarget : Game.Inventory.CanUse(selectedItemId, quantity, selectedTargetId);
            w.useButton.gameObject.SetActive(!item.IsHeroProgressionCurrency);
            w.useButton.interactable = result == ItemUseResult.Success;
            w.useLabel.text = item.IsUsable ? (quantity > 1 ? string.Format(Loc.T("inventory.use.multi"), quantity) : Loc.T("inventory.use")) : Loc.T("inventory.locked");
            w.reasonText.text = item.IsHeroProgressionCurrency ? string.Empty : Loc.T(ReasonKey(result, item));
            w.reasonText.color = result == ItemUseResult.Success ? UIColors.Success : UIColors.Danger;
        }

        private static string PickDefaultTarget(ItemDefinition item, List<Target> list)
        {
            if (list.Count == 0) return null;
            if (item.TargetKind == ItemTargetKind.Hero)
            {
                // First hero that can still take experience.
                foreach (Target target in list)
                {
                    if (Game.Inventory.MaxUsable(item.itemId, target.id) > 0) return target.id;
                }
            }
            return list[0].id;
        }

        private static string ReasonKey(ItemUseResult result, ItemDefinition item)
        {
            switch (result)
            {
                case ItemUseResult.Success: return "inventory.reason.ready";
                case ItemUseResult.NotUsable: return "inventory.reason.notusable";
                case ItemUseResult.NoTarget: return "inventory.reason.notarget";
                case ItemUseResult.InvalidTarget: return item.TargetKind == ItemTargetKind.Construction ? "inventory.reason.nojob" : "inventory.reason.nohero";
                case ItemUseResult.TargetFull: return item.TargetKind == ItemTargetKind.Construction ? "inventory.reason.nojob" : "inventory.reason.herofull";
                case ItemUseResult.StorageFull: return "inventory.reason.storage";
                case ItemUseResult.QuantityTooHigh: return "inventory.reason.quantity";
                case ItemUseResult.NotEnoughItems:
                case ItemUseResult.NotOwned: return "inventory.reason.notenough";
                default: return "inventory.toast.failed";
            }
        }

        // ------------------------------------------------------------------ actions

        private void OnMinus() { quantity = Mathf.Max(1, quantity - 1); RefreshDetail(); }
        private void OnPlus() { quantity++; RefreshDetail(); }
        private void OnMax() { quantity = Mathf.Max(1, Game.Inventory.MaxUsable(selectedItemId, selectedTargetId)); RefreshDetail(); }

        private void OnUse()
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(selectedItemId)) return;
            ItemDefinition item = Game.Inventory.GetDefinition(selectedItemId);
            if (item == null) return;

            ItemUseOutcome outcome = Game.Inventory.TryUse(selectedItemId, quantity, selectedTargetId);
            if (!outcome.Success)
            {
                ToastView.Show(Loc.T(ReasonKey(outcome.result, item)));
                RefreshDetail();
                return;
            }

            switch (item.effect)
            {
                case ItemEffect.GrantResource:
                    ToastView.Show(string.Format(Loc.T("inventory.toast.pack"), NumberFormatter.Compact(outcome.effect), Loc.T("res." + item.effectResource.ToString().ToLowerInvariant())));
                    break;
                case ItemEffect.HeroExperience:
                    ToastView.Show(string.Format(Loc.T("inventory.toast.xp"), Loc.T(Game.Heroes.GetDefinition(selectedTargetId).nameKey), outcome.effect));
                    break;
                case ItemEffect.ConstructionSpeedup:
                    ToastView.Show(string.Format(Loc.T("inventory.toast.speedup"), NumberFormatter.Duration(TimeSpan.FromSeconds(outcome.effect))));
                    break;
            }
            quantity = 1; // InventoryChanged has already redrawn the detail view (or returned to the list when the stack is gone)
        }
    }
}
