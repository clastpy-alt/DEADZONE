using System.Collections.Generic;
using System.Text;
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
    /// Hero screen (HUD "Kahramanlar"): list of owned heroes and a detail view with stats, experience bar, abilities and the paid
    /// level-up. All rules live in HeroManager; this class only shows state and forwards button presses.
    /// </summary>
    public sealed partial class HeroesPanel : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Widgets
        {
            public UIPanel panel;
            // trainButton / trainLabel keep their names because the prefab refers to them; since PHASE 03.2 the button uses an XP book.
            public Button closeButton, dimButton, backButton, trainButton, levelUpButton;
            public GameObject listView, detailView;
            public RectTransform rowContainer;
            public HeroRowView rowTemplate;
            public TMP_Text emptyText;
            public Image portrait;
            public TMP_Text initials, nameText, classText, levelText, descriptionText, statsText, abilitiesText, costText, reasonText, trainLabel, levelUpLabel;
            public Image[] starPips;
            public ProgressBarView xpBar;
            // PHASE 03.3
            public TMP_Text slotsHeader;
            public EquipmentSlotView[] slotViews;
            public EquipmentWidgets equip = new EquipmentWidgets();
            public ProgressionWidgets progression = new ProgressionWidgets();
        }

        private const string Green = "#6BE08F";
        private const string Red = "#FF6B6B";

        [SerializeField] private Widgets w = new Widgets();

        private string selectedId;
        private readonly List<GameObject> rows = new List<GameObject>();

        public void Bind(Widgets widgets) => w = widgets;

        /// <summary>Opens the (possibly inactive) panel of the current scene on the hero list.</summary>
        public static void Open()
        {
            var instance = FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            if (instance == null || !Game.IsInitialized)
            {
                ToastView.Warn(Loc.T("nav.heroes") + ": " + Loc.T("feature.locked"));
                return;
            }
            instance.w.panel.Show();
            instance.ShowList();
        }

        public void Hide() => w.panel.Hide();

        private void OnEnable()
        {
            GameEvents.HeroChanged += OnHeroChanged;
            GameEvents.InventoryChanged += RefreshAll;
            GameEvents.EquipmentChanged += RefreshAll;
            GameEvents.ResourceChanged += OnResourceChanged;
            GameEvents.LanguageChanged += RefreshAll;
            if (w.closeButton != null) w.closeButton.onClick.AddListener(Hide);
            if (w.dimButton != null) w.dimButton.onClick.AddListener(Hide);
            if (w.backButton != null) w.backButton.onClick.AddListener(ShowList);
            if (w.trainButton != null) w.trainButton.onClick.AddListener(OnUseBook);
            if (w.levelUpButton != null) w.levelUpButton.onClick.AddListener(OnLevelUp);
            EquipOnEnable();
            ProgressionOnEnable();
            PreviewOnEnable();
        }

        private void OnDisable()
        {
            GameEvents.HeroChanged -= OnHeroChanged;
            GameEvents.InventoryChanged -= RefreshAll;
            GameEvents.EquipmentChanged -= RefreshAll;
            GameEvents.ResourceChanged -= OnResourceChanged;
            GameEvents.LanguageChanged -= RefreshAll;
            if (w.closeButton != null) w.closeButton.onClick.RemoveListener(Hide);
            if (w.dimButton != null) w.dimButton.onClick.RemoveListener(Hide);
            if (w.backButton != null) w.backButton.onClick.RemoveListener(ShowList);
            if (w.trainButton != null) w.trainButton.onClick.RemoveListener(OnUseBook);
            if (w.levelUpButton != null) w.levelUpButton.onClick.RemoveListener(OnLevelUp);
            EquipOnDisable();
            ProgressionOnDisable();
            PreviewOnDisable();
        }

        private void OnHeroChanged(string heroId) => RefreshAll();
        private void OnResourceChanged(ResourceType type, long amount)
        {
            if (!ProgressionViewActive || (progressionPage == ProgressionPage.Skills && type == ResourceType.Gold))
                RefreshAll();
        }

        private void RefreshAll()
        {
            if (ProgressionViewActive) RefreshProgression();
            else if (EquipViewActive) RefreshEquip();
            else if (w.detailView != null && w.detailView.activeSelf) RefreshDetail();
            else if (w.listView != null && w.listView.activeSelf) BuildList();
        }

        // ------------------------------------------------------------------ list

        private void ShowList()
        {
            selectedId = null;
            HideProgression();
            HideEquipView();
            w.detailView.SetActive(false);
            w.listView.SetActive(true);
            BuildList();
        }

        private void BuildList()
        {
            if (EnsureGrid()) { BuildGrid(); return; } // card grid (HeroesPanel.Grid.cs); the row code below is the fallback for a prefab without a list view
            foreach (GameObject row in rows)
            {
                row.SetActive(false);
                Destroy(row);
            }
            rows.Clear();
            if (!Game.IsInitialized) return;

            var owned = new List<HeroInstanceData>(Game.Heroes.Owned);
            owned.RemoveAll(h => Game.Heroes.GetDefinition(h.heroId) == null);
            owned.Sort((a, b) =>
            {
                int byRank = (int)Game.Heroes.GetDefinition(b.heroId).rarity - (int)Game.Heroes.GetDefinition(a.heroId).rarity;
                return byRank != 0 ? byRank : string.CompareOrdinal(a.heroId, b.heroId);
            });

            w.emptyText.gameObject.SetActive(owned.Count == 0 && (!HasProgressionView || Game.HeroDb.definitions.Count == 0));
            foreach (HeroInstanceData hero in owned)
            {
                HeroDefinition definition = Game.Heroes.GetDefinition(hero.heroId);
                AddHeroRow(definition, hero);
            }
            if (HasProgressionView)
                foreach (HeroDefinition definition in Game.HeroDb.definitions)
                    if (definition != null && Game.Heroes.Get(definition.heroId) == null) AddHeroRow(definition, null);
        }

        private void AddHeroRow(HeroDefinition definition, HeroInstanceData hero)
        {
            HeroRowView row = Instantiate(w.rowTemplate, w.rowContainer);
            row.Set(definition, hero, hero != null ? Game.Heroes.GetPower(hero.heroId) : 0);
            row.Button.onClick.AddListener(() =>
            {
                if (Game.Heroes.Get(definition.heroId) != null) ShowDetail(definition.heroId);
                else
                {
                    selectedId = definition.heroId;
                    ShowProgression(ProgressionPage.Locked);
                }
            });
            rows.Add(row.gameObject);
            row.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------------ detail

        private void ShowDetail(string heroId)
        {
            selectedId = heroId;
            HideProgression();
            HideEquipView();
            w.listView.SetActive(false);
            w.detailView.SetActive(true);
            RefreshDetail();
        }

        private void RefreshDetail()
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(selectedId)) return;
            HeroInstanceData hero = Game.Heroes.Get(selectedId);
            HeroDefinition definition = Game.Heroes.GetDefinition(selectedId);
            if (hero == null || definition == null) { ShowList(); return; }

            string heroName = Loc.T(definition.nameKey);
            HeroPortrait.Apply(w.portrait, w.initials, definition, heroName);
            w.nameText.text = heroName;
            Color rank = RarityStyle.ColorOf(definition.rarity);
            w.classText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(rank)}><b>{RarityStyle.HeroCode(definition.rarity)}</b></color>  {Loc.T(definition.ClassKey)}";
            w.levelText.text = string.Format(Loc.T("heroes.level"), hero.level, HeroRules.MaxLevel) + "    "
                + string.Format(Loc.T("heroes.power"), NumberFormatter.Compact(Game.Heroes.GetPower(selectedId)));
            w.descriptionText.text = Loc.T(definition.descKey);
            HeroPortrait.SetStars(w.starPips, hero.stars);

            bool max = hero.level >= HeroRules.MaxLevel;
            w.xpBar.SetProgress(max ? 1 : hero.experience, max ? 1 : HeroRules.XpToNext(hero.level));

            w.statsText.text = BuildStats(hero, max);
            RefreshSlots();
            w.abilitiesText.text = BuildAbilities(definition, hero);
            w.costText.text = BuildCosts(hero, max);

            ItemDefinition book = Game.Inventory.GetBestXpBook(selectedId);
            HeroActionResult levelUp = Game.Heroes.CanLevelUp(selectedId);
            w.trainButton.interactable = book != null;
            w.levelUpButton.interactable = levelUp == HeroActionResult.Success;
            w.trainLabel.text = Loc.T("heroes.xpbook");
            w.levelUpLabel.text = Loc.T("heroes.levelup");

            string reasonKey = ReasonKey(levelUp, book != null);
            w.reasonText.text = string.IsNullOrEmpty(reasonKey) ? string.Empty : Loc.T(reasonKey);
            w.reasonText.color = levelUp == HeroActionResult.Success ? UIColors.Success : UIColors.Danger;
        }

        private static string ReasonKey(HeroActionResult levelUp, bool hasBook)
        {
            switch (levelUp)
            {
                case HeroActionResult.Success: return "heroes.reason.xpfull";
                case HeroActionResult.MaxLevel: return "heroes.reason.max";
                case HeroActionResult.HeadquartersTooLow: return "heroes.reason.hq";
                case HeroActionResult.NotEnoughResources: return "heroes.reason.resources";
                case HeroActionResult.NotEnoughExperience: return hasBook ? "heroes.reason.xp" : "heroes.reason.nobook";
                default: return string.Empty;
            }
        }

        private string BuildStats(HeroInstanceData hero, bool max)
        {
            HeroDefinition definition = Game.Heroes.GetDefinition(hero.heroId);
            HeroStats now = Game.Heroes.GetStats(hero.heroId);
            HeroStats bonus = Game.Equipment != null ? Game.Equipment.GetBonusStats(hero.heroId) : default;
            // Next level's gain is shown on top of the worn equipment (equipment bonuses do not change with the hero level).
            HeroStats next = max ? now : HeroRules.Add(Game.Heroes.GetStatsAt(definition, hero.level + 1, hero.stars), bonus);
            var sb = new StringBuilder();
            AppendStat(sb, "heroes.stat.attack", now.attack, next.attack);
            AppendStat(sb, "heroes.stat.defense", now.defense, next.defense);
            AppendStat(sb, "heroes.stat.health", now.health, next.health);
            AppendStat(sb, "heroes.stat.leadership", now.leadership, next.leadership);
            return sb.ToString().TrimEnd();
        }

        private static void AppendStat(StringBuilder sb, string key, int now, int next)
        {
            sb.Append(Loc.T(key)).Append(": <b>").Append(NumberFormatter.Compact(now)).Append("</b>");
            if (next > now) sb.Append("  <color=").Append(Green).Append(">(+").Append(next - now).Append(")</color>");
            sb.Append('\n');
        }

        private static string BuildAbilities(HeroDefinition definition, HeroInstanceData hero)
        {
            var sb = new StringBuilder();
            sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(UIColors.Gold)).Append("><b>").Append(Loc.T("heroes.abilities")).Append("</b></color>\n");
            foreach (HeroAbility ability in definition.abilities)
            {
                bool unlocked = ability.IsUnlocked(hero.stars);
                string kind = Loc.T(ability.kind == HeroAbilityKind.Active ? "heroes.ability.active" : "heroes.ability.passive");
                sb.Append(unlocked ? "<b>" : "<color=#9AA7B5><b>").Append(Loc.T(ability.nameKey)).Append("</b> [").Append(kind).Append(']');
                if (ability.kind == HeroAbilityKind.Active) sb.Append("  ").Append(string.Format(Loc.T("heroes.ability.cooldown"), ability.cooldownSeconds.ToString("0")));
                float value = Game.HeroProgression.Config.SkillValue(ability, hero.SkillLevel(ability.abilityId));
                sb.Append('\n').Append(string.Format(Loc.T(ability.descKey), LocaleFormat.Decimal(value, "0.#", Loc.Current)));
                if (!unlocked) sb.Append("  (").Append(string.Format(Loc.T("heroes.ability.locked"), ability.requiredStars)).Append(")</color>");
                sb.Append('\n');
            }
            return sb.ToString().TrimEnd();
        }

        private static string BuildCosts(HeroInstanceData hero, bool max)
        {
            if (max) return Loc.T("heroes.maxlevel");
            string levelUp = string.Format(Loc.T("heroes.cost.levelup"), FormatCost(HeroRules.LevelUpCost(hero.level)));
            string books = string.Format(Loc.T("heroes.cost.books"), NumberFormatter.Compact(Game.Inventory.TotalXpBooksValue()));
            return levelUp + "\n" + books;
        }

        private static string FormatCost(List<ResourceAmount> cost)
        {
            var sb = new StringBuilder();
            foreach (ResourceAmount line in cost)
            {
                long have = Game.Wallet.Get(line.type);
                bool enough = have >= line.amount;
                if (sb.Length > 0) sb.Append("  ");
                // A shortage is also written as "have/needed", so the cost reads the same without telling green from red (02.5.6).
                string amount = enough ? NumberFormatter.Compact(line.amount) : NumberFormatter.Compact(have) + "/" + NumberFormatter.Compact(line.amount);
                sb.Append("<color=").Append(enough ? Green : Red).Append('>')
                  .Append(Loc.T("res." + line.type.ToString().ToLowerInvariant())).Append(' ').Append(amount).Append("</color>");
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ actions

        private void OnUseBook()
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(selectedId)) return;
            ItemUseOutcome outcome = Game.Inventory.UseBestXpBook(selectedId);
            if (outcome.Success)
                ToastView.Show(string.Format(Loc.T("heroes.toast.trained"), Loc.T(Game.Heroes.GetDefinition(selectedId).nameKey), outcome.effect));
            else
                ToastView.Show(Loc.T(outcome.result == ItemUseResult.NotOwned ? "heroes.reason.nobook" : "inventory.reason.herofull"));
        }

        private void OnLevelUp()
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(selectedId)) return;
            HeroActionResult result = Game.Heroes.TryLevelUp(selectedId);
            if (result == HeroActionResult.Success)
            {
                HeroInstanceData hero = Game.Heroes.Get(selectedId);
                ToastView.Show(string.Format(Loc.T("heroes.toast.levelup"), Loc.T(Game.Heroes.GetDefinition(selectedId).nameKey), hero.level));
            }
            else ShowFailure(result);
        }

        private static void ShowFailure(HeroActionResult result)
        {
            string key = ReasonKey(result, true);
            if (result == HeroActionResult.ExperienceFull) key = "heroes.reason.xpfull";
            if (!string.IsNullOrEmpty(key)) ToastView.Show(Loc.T(key));
        }
    }
}
