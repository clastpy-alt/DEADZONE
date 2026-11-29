using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.Equipment;
using Deadzone.Heroes;
using Deadzone.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// The full-screen hero detail: the 3D model fills the screen (facing the player, on a war-zone backdrop), the hero's rank/class sit on top and three tabs
    /// along the bottom show Statistics (power, stars, level, the four stats, the headquarters requirement and the level-up buttons), Abilities and Parts
    /// (the equipment slots). Layout only; every number comes from the same services the hero list uses. All art here is generated or a placeholder (_PH).
    /// </summary>
    public sealed partial class HeroPreviewScreen
    {
        public enum DetailTab { Stats = 0, Abilities = 1, Parts = 2 }

        public const float TabBarHeight = 150f;
        public const float ContentHeight = 780f;

        private static readonly Color Olive = new Color(0.33f, 0.40f, 0.17f, 0.96f);
        private static readonly Color Lime = new Color(0.74f, 0.92f, 0.27f, 1f);
        private static readonly Color Shade = new Color(0.03f, 0.035f, 0.04f, 0.72f);
        private static readonly Color BarColor = new Color(0.04f, 0.045f, 0.05f, 0.96f);

        public DetailTab CurrentTab { get; private set; }
        public RectTransform Content => content;

        private RectTransform content;
        private readonly Image[] tabImages = new Image[3];
        private readonly Image[] tabLines = new Image[3];
        private readonly TMP_Text[] tabLabels = new TMP_Text[3];
        private string selectedAbilityId;
        private HeroDefinition detailDefinition;

        // ------------------------------------------------------------------ build

        private void BuildDetailUi(HeroDefinition definition)
        {
            detailDefinition = definition;

            // The stage picture fills the whole screen (cover): it has the aspect of a phone, anything wider is cropped, never stretched.
            var view = new GameObject("View", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            view.transform.SetParent(transform, false);
            var raw = view.GetComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = true;
            var fitter = view.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)TextureWidth / TextureHeight;
            var viewRect = (RectTransform)view.transform;
            viewRect.anchorMin = viewRect.anchorMax = new Vector2(0.5f, 0.5f);

            BuildTopBar(definition);
            BuildSideArrows();

            // Content area above the tab bar.
            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(transform, false);
            content = (RectTransform)contentGo.transform;
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(1f, 0f);
            content.pivot = new Vector2(0.5f, 0f);
            content.offsetMin = new Vector2(0f, TabBarHeight);
            content.offsetMax = new Vector2(0f, TabBarHeight + ContentHeight);

            BuildTabBar();
            SelectTab(CurrentTab);
        }

        private static void Fill(RectTransform rt, float ax0, float ay0, float ax1, float ay1, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = new Vector2(ax0, ay0);
            rt.anchorMax = new Vector2(ax1, ay1);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Absolute box inside a parent, measured from its bottom-left corner in canvas units.</summary>
        private static RectTransform Abs(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        private static TMP_Text Label(Transform parent, string text, float size, Color color, TextAlignmentOptions align, float x, float y, float width, float height)
        {
            TMP_Text t = MilitaryPanel.NewText(parent, text, size, color, align);
            Abs(t.rectTransform, x, y, width, height);
            t.raycastTarget = false;
            return t;
        }

        private static Image Box(Transform parent, string name, Color color, float x, float y, float width, float height)
        {
            Image image = MilitaryPanel.NewImage(name, parent, color);
            Abs(image.rectTransform, x, y, width, height);
            image.raycastTarget = false;
            return image;
        }

        private static Button ActionButton(Transform parent, string label, System.Action onClick, Color color, float x, float y, float width, float height, bool enabled)
        {
            Button button = MilitaryPanel.NewButton(parent, label, onClick, 0f, color);
            Abs((RectTransform)button.transform, x, y, width, height);
            button.interactable = enabled;
            if (!enabled) button.GetComponent<Image>().color = Color.Lerp(color, new Color(0.2f, 0.2f, 0.2f, 1f), 0.65f);
            return button;
        }

        private void BuildTopBar(HeroDefinition definition)
        {
            Color rank = RarityStyle.ColorOf(definition.rarity);
            var bar = new GameObject("TopBar", typeof(RectTransform));
            bar.transform.SetParent(transform, false);
            var barRect = (RectTransform)bar.transform;
            barRect.anchorMin = new Vector2(0f, 1f); barRect.anchorMax = new Vector2(1f, 1f); barRect.pivot = new Vector2(0.5f, 1f);
            barRect.offsetMin = new Vector2(0f, -330f); barRect.offsetMax = Vector2.zero;

            // Rank chip (rank colour) + class chip.
            Image rankChip = Box(bar.transform, "RankChip", Color.Lerp(rank, Color.black, 0.35f), 30f, 220f, 190f, 74f);
            Label(rankChip.transform, RarityStyle.HeroCode(definition.rarity), 40, Color.white, TextAlignmentOptions.Center, 0f, 0f, 190f, 74f);
            Image classChip = Box(bar.transform, "ClassChip", Shade, 220f, 220f, 560f, 74f);
            Label(classChip.transform, HeroCardTile.ClassCode(definition.heroClass) + "   " + Loc.T(definition.ClassKey), 30, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, 22f, 0f, 520f, 74f);

            nameText = Label(bar.transform, Loc.T(definition.nameKey), 64, rank, TextAlignmentOptions.MidlineLeft, 30f, 130f, 900f, 84f);
            nameText.fontStyle = FontStyles.Bold;
            nameText.overflowMode = TextOverflowModes.Ellipsis;
        }

        private TMP_Text nameText;

        private void BuildSideArrows()
        {
            AddArrow("PrevHero", -1, 0.02f);
            AddArrow("NextHero", +1, 0.98f);
        }

        private void AddArrow(string name, int direction, float anchorX)
        {
            Image image = MilitaryPanel.NewImage(name, transform, Shade);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(anchorX, 0.5f);
            image.rectTransform.pivot = new Vector2(anchorX, 0.5f);
            image.rectTransform.sizeDelta = new Vector2(70f, 110f);
            Image icon = MilitaryPanel.NewImage("Icon", image.transform, UIColors.TextPrimary);
            icon.sprite = HeroGridArt.ChevronDown;
            icon.raycastTarget = false;
            Fill(icon.rectTransform, 0.15f, 0.3f, 0.85f, 0.7f);
            icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, direction < 0 ? -90f : 90f);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => CycleHero(direction));
        }

        /// <summary>Opens the next (+1) or previous (-1) owned hero, wrapping around.</summary>
        public void CycleHero(int direction)
        {
            if (!Game.IsInitialized) return;
            IReadOnlyList<HeroInstanceData> owned = Game.Heroes.Owned;
            if (owned.Count < 2) return;
            int index = 0;
            for (int i = 0; i < owned.Count; i++) if (owned[i].heroId == heroId) { index = i; break; }
            string next = owned[((index + direction) % owned.Count + owned.Count) % owned.Count].heroId;
            DetailTab keep = CurrentTab;
            HeroPreviewScreen screen = Open(next);
            if (screen != null) screen.SelectTab(keep);
        }

        private void BuildTabBar()
        {
            Image bar = MilitaryPanel.NewImage("TabBar", transform, BarColor);
            bar.rectTransform.anchorMin = new Vector2(0f, 0f); bar.rectTransform.anchorMax = new Vector2(1f, 0f); bar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bar.rectTransform.offsetMin = Vector2.zero; bar.rectTransform.offsetMax = new Vector2(0f, TabBarHeight);

            // Back button (left), then the three tabs.
            Image back = MilitaryPanel.NewImage("Back", bar.transform, new Color(1f, 1f, 1f, 0.04f));
            Fill(back.rectTransform, 0f, 0f, 0.18f, 1f);
            Image backIcon = MilitaryPanel.NewImage("Icon", back.transform, UIColors.TextPrimary);
            backIcon.sprite = HeroGridArt.ChevronDown;
            backIcon.raycastTarget = false;
            Fill(backIcon.rectTransform, 0.28f, 0.28f, 0.72f, 0.72f);
            backIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Button backButton = back.gameObject.AddComponent<Button>();
            backButton.targetGraphic = back;
            backButton.onClick.AddListener(Close);

            string[] keys = { "herodetail.tab.stats", "herodetail.tab.abilities", "herodetail.tab.parts" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                float x0 = 0.18f + i * (0.82f / 3f), x1 = 0.18f + (i + 1) * (0.82f / 3f);
                Image tab = MilitaryPanel.NewImage("Tab" + i, bar.transform, Color.clear);
                Fill(tab.rectTransform, x0, 0f, x1, 1f);
                Button button = tab.gameObject.AddComponent<Button>();
                button.targetGraphic = tab;
                button.onClick.AddListener(() => SelectTab((DetailTab)index));
                tabImages[i] = tab;
                tabLabels[i] = MilitaryPanel.NewText(tab.transform, Loc.T(keys[i]), 38, UIColors.TextSecondary, TextAlignmentOptions.Center);
                tabLabels[i].enableAutoSizing = true; tabLabels[i].fontSizeMin = 20; tabLabels[i].fontSizeMax = 38;
                tabLabels[i].raycastTarget = false;
                MilitaryPanel.Stretch(tabLabels[i].rectTransform, 8, 8, 8, 8);
                Image line = MilitaryPanel.NewImage("Line", tab.transform, Lime);
                line.raycastTarget = false;
                line.rectTransform.anchorMin = new Vector2(0f, 1f); line.rectTransform.anchorMax = new Vector2(1f, 1f); line.rectTransform.pivot = new Vector2(0.5f, 1f);
                line.rectTransform.offsetMin = new Vector2(0f, -6f); line.rectTransform.offsetMax = Vector2.zero;
                tabLines[i] = line;
            }
        }

        // ------------------------------------------------------------------ tabs

        public void SelectTab(DetailTab tab)
        {
            CurrentTab = tab;
            for (int i = 0; i < 3; i++)
            {
                bool on = i == (int)tab;
                if (tabImages[i] != null) tabImages[i].color = on ? Olive : Color.clear;
                if (tabLines[i] != null) tabLines[i].enabled = on;
                if (tabLabels[i] != null) tabLabels[i].color = on ? Color.white : UIColors.TextSecondary;
            }
            RebuildContent();
        }

        /// <summary>Refreshes the open tab (after a level-up, a skill raise or equipment changes).</summary>
        public void RebuildContent()
        {
            if (content == null || !Game.IsInitialized) return;
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            switch (CurrentTab)
            {
                case DetailTab.Abilities: BuildAbilitiesTab(); break;
                case DetailTab.Parts: BuildPartsTab(); break;
                default: BuildStatsTab(); break;
            }
        }

        // ------------------------------------------------------------------ statistics

        private void BuildStatsTab()
        {
            HeroInstanceData hero = Game.Heroes.Get(heroId);
            if (hero == null) return;
            HeroStats stats = Game.Heroes.GetStats(heroId);
            bool max = hero.level >= HeroRules.MaxLevel;
            int cap = Game.Heroes.LevelCap;

            // Power.
            Image coin = Box(content, "PowerIcon", new Color(0.85f, 0.7f, 0.3f, 1f), 360f, 690f, 64f, 64f);
            coin.sprite = HeroGridArt.Circle;
            Label(content, NumberFormatter.Compact(Game.Heroes.GetPower(heroId)), 60, Lime, TextAlignmentOptions.MidlineLeft, 440f, 686f, 400f, 72f);

            // Stars and the level-up arrow.
            Image starsBack = Box(content, "StarsBack", Shade, 0f, 590f, 1080f, 90f);
            for (int i = 0; i < HeroRules.MaxStars; i++)
            {
                Image star = Box(content, "Star" + i, i < hero.stars ? new Color(1f, 0.82f, 0.2f, 1f) : new Color(1f, 1f, 1f, 0.18f), 250f + i * 100f, 600f, 70f, 70f);
                star.sprite = HeroGridArt.Star;
            }
            if (Game.Heroes.CanLevelUp(heroId) == HeroActionResult.Success)
            {
                Image arrow = Box(content, "LevelUpArrow", new Color(0.45f, 0.85f, 0.25f, 1f), 940f, 598f, 74f, 74f);
                arrow.sprite = HeroGridArt.ArrowUp;
            }

            // Level, cap and the experience bar.
            Box(content, "LevelBack", Shade, 0f, 500f, 1080f, 80f);
            Label(content, string.Format(Loc.T("herodetail.level"), hero.level), 56, UIColors.TextPrimary, TextAlignmentOptions.Center, 300f, 504f, 480f, 72f);
            Label(content, string.Format(Loc.T("herodetail.levelcap"), max ? HeroRules.MaxLevel : cap), 26, UIColors.TextSecondary, TextAlignmentOptions.MidlineRight, 760f, 508f, 290f, 60f);
            Box(content, "XpBack", new Color(1f, 1f, 1f, 0.15f), 140f, 486f, 800f, 12f);
            float fraction = max ? 1f : Mathf.Clamp01(hero.experience / (float)System.Math.Max(1L, HeroRules.XpToNext(hero.level)));
            Image fill = Box(content, "XpFill", Lime, 140f, 486f, 800f * fraction, 12f);
            fill.name = "XpFill";

            // The four stats.
            Box(content, "StatsBack", Shade, 0f, 350f, 1080f, 124f);
            string[] names = { "heroes.stat.attack", "heroes.stat.health", "heroes.stat.defense", "herodetail.stat.force" };
            long[] values = { stats.attack, stats.health, stats.defense, stats.leadership };
            for (int i = 0; i < 4; i++)
            {
                float x = 12f + i * 264f;
                Label(content, Loc.T(names[i]), 26, UIColors.TextSecondary, TextAlignmentOptions.Center, x, 416f, 256f, 44f);
                Label(content, NumberFormatter.Compact(values[i]), 50, UIColors.TextPrimary, TextAlignmentOptions.Center, x, 356f, 256f, 64f);
            }

            // Requirement (red tag + card) when the headquarters is the limit, otherwise the reason or hint.
            HeroActionResult state = Game.Heroes.CanLevelUp(heroId);
            if (state == HeroActionResult.HeadquartersTooLow)
            {
                Image tag = Box(content, "RequireTag", new Color(0.65f, 0.2f, 0.17f, 1f), 400f, 296f, 280f, 44f);
                Label(tag.transform, Loc.T("herodetail.requires"), 28, new Color(1f, 0.85f, 0.8f, 1f), TextAlignmentOptions.Center, 0f, 0f, 280f, 44f);
                Image card = Box(content, "RequireCard", Shade, 250f, 150f, 580f, 138f);
                int need = HeroRules.HeadquartersLevelNeededFor(hero.level);
                Label(card.transform, string.Format(Loc.T("herodetail.require.hq"), need), 34, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, 20f, 10f, 400f, 118f);
                ActionButton(card.transform, Loc.T("herodetail.go"), OnGoToHeadquarters, new Color(0.3f, 0.36f, 0.16f, 1f), 440f, 40f, 130f, 58f, true);
            }
            else
            {
                string reason = state == HeroActionResult.Success ? "heroes.reason.xpfull" : state == HeroActionResult.MaxLevel ? "heroes.reason.max"
                    : state == HeroActionResult.NotEnoughResources ? "heroes.reason.resources" : "heroes.reason.xp";
                Label(content, Loc.T(reason), 30, state == HeroActionResult.Success ? UIColors.Success : UIColors.TextSecondary, TextAlignmentOptions.Center, 40f, 230f, 1000f, 60f);
            }

            // Buttons.
            ItemDefinition book = Game.Inventory.GetBestXpBook(heroId);
            ActionButton(content, Loc.T("heroes.xpbook"), OnXpBook, new Color(0.2f, 0.34f, 0.5f, 1f), 40f, 30f, 480f, 100f, book != null);
            ActionButton(content, Loc.T("heroes.levelup"), OnLevelUp, new Color(0.38f, 0.52f, 0.14f, 1f), 560f, 30f, 480f, 100f, state == HeroActionResult.Success);
        }

        private void OnXpBook()
        {
            if (!Game.IsInitialized) return;
            ItemUseOutcome outcome = Game.Inventory.UseBestXpBook(heroId);
            if (outcome.Success) ToastView.Show(string.Format(Loc.T("heroes.toast.trained"), Loc.T(detailDefinition.nameKey), outcome.effect));
            else ToastView.Show(Loc.T(outcome.result == ItemUseResult.NotOwned ? "heroes.reason.nobook" : "inventory.reason.herofull"));
            RebuildContent();
        }

        private void OnLevelUp()
        {
            if (!Game.IsInitialized) return;
            HeroActionResult result = Game.Heroes.TryLevelUp(heroId);
            if (result == HeroActionResult.Success)
                ToastView.Show(string.Format(Loc.T("heroes.toast.levelup"), Loc.T(detailDefinition.nameKey), Game.Heroes.Get(heroId).level));
            else if (result == HeroActionResult.HeadquartersTooLow) ToastView.Show(Loc.T("heroes.reason.hq"));
            else if (result == HeroActionResult.NotEnoughResources) ToastView.Show(Loc.T("heroes.reason.resources"));
            RebuildContent();
        }

        private void OnGoToHeadquarters()
        {
            foreach (var building in UnityEngine.Object.FindObjectsByType<Deadzone.Buildings.BuildingSelectable>(FindObjectsSortMode.None))
            {
                if (building.Definition == null || building.Definition.type != Deadzone.Buildings.BuildingType.Headquarters) continue;
                Close();
                var heroes = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>();
                if (heroes != null) heroes.gameObject.SetActive(false);
                var camera = UnityEngine.Object.FindAnyObjectByType<IsometricCameraController>();
                if (camera != null) camera.SelectBuilding(building);
                else GameEvents.RaiseBuildingSelected(building);
                return;
            }
            ToastView.Show(Loc.T("herodetail.go.hint"));
        }

        // ------------------------------------------------------------------ abilities

        private void BuildAbilitiesTab()
        {
            HeroInstanceData hero = Game.Heroes.Get(heroId);
            HeroProgressionService service = Game.HeroProgression;
            if (hero == null || service == null) return;
            if (detailDefinition.heroId != "marcus" || detailDefinition.abilities.Count == 0)
            {
                Label(content, Loc.T("herodetail.coming"), 40, UIColors.TextSecondary, TextAlignmentOptions.Center, 40f, 300f, 1000f, 120f);
                return;
            }
            if (string.IsNullOrEmpty(selectedAbilityId) || detailDefinition.abilities.Find(a => a.abilityId == selectedAbilityId) == null)
                selectedAbilityId = detailDefinition.abilities[0].abilityId;

            // Ability tiles (up to four) with their skill level and the stars they need.
            float tileWidth = 240f, gap = 20f;
            for (int i = 0; i < detailDefinition.abilities.Count && i < 4; i++)
            {
                HeroAbility ability = detailDefinition.abilities[i];
                bool selected = ability.abilityId == selectedAbilityId;
                bool unlocked = ability.IsUnlocked(hero.stars);
                float x = 40f + i * (tileWidth + gap);
                Image tile = Box(content, "Ability" + i, selected ? Lime : new Color(1f, 1f, 1f, 0.2f), x, 560f, tileWidth, 200f);
                tile.raycastTarget = true;
                Image inner = MilitaryPanel.NewImage("Inner", tile.transform, new Color(0.08f, 0.1f, 0.12f, 0.96f));
                inner.raycastTarget = false;
                MilitaryPanel.Stretch(inner.rectTransform, 4, 4, 4, 4);
                string abilityId = ability.abilityId;
                Button button = tile.gameObject.AddComponent<Button>();
                button.targetGraphic = tile;
                button.onClick.AddListener(() => { selectedAbilityId = abilityId; RebuildContent(); });
                Label(tile.transform, string.Format(Loc.T("herodetail.level"), hero.SkillLevel(ability.abilityId)), 34, unlocked ? UIColors.Gold : UIColors.TextSecondary, TextAlignmentOptions.Center, 8f, 140f, tileWidth - 16f, 48f);
                TMP_Text name = Label(tile.transform, Loc.T(ability.nameKey), 28, UIColors.TextPrimary, TextAlignmentOptions.Center, 10f, 40f, tileWidth - 20f, 96f);
                name.enableAutoSizing = true; name.fontSizeMin = 16; name.fontSizeMax = 28;
                for (int s = 0; s < HeroRules.MaxStars; s++)
                {
                    Image star = Box(tile.transform, "S" + s, s < ability.requiredStars ? new Color(1f, 0.82f, 0.2f, unlocked ? 1f : 0.45f) : new Color(1f, 1f, 1f, 0.12f), 28f + s * 36f, 8f, 28f, 28f);
                    star.sprite = HeroGridArt.Star;
                }
            }

            // Details of the selected ability.
            HeroAbility current = detailDefinition.abilities.Find(a => a.abilityId == selectedAbilityId);
            int level = hero.SkillLevel(current.abilityId);
            Box(content, "AbilityBack", Shade, 20f, 230f, 1040f, 310f);
            string kind = Loc.T(current.kind == HeroAbilityKind.Active ? "heroes.ability.active" : "heroes.ability.passive");
            Label(content, $"<b>{Loc.T(current.nameKey)}</b>   <color=#8C97A3>{kind}</color>", 36, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, 50f, 470f, 760f, 56f);
            if (current.kind == HeroAbilityKind.Active && current.cooldownSeconds > 0f)
                Label(content, string.Format(Loc.T("heroes.ability.cooldown"), Mathf.RoundToInt(current.cooldownSeconds)), 30, UIColors.Gold, TextAlignmentOptions.MidlineRight, 780f, 470f, 250f, 56f);
            string effect = LocaleFormat.Decimal(service.Config.SkillValue(current, level), "0.#", Loc.Current);
            if (level < HeroProgressionConfig.MaxSkillLevel) effect += " → " + LocaleFormat.Decimal(service.Config.SkillValue(current, level + 1), "0.#", Loc.Current);
            TMP_Text description = Label(content, string.Format(Loc.T(current.descKey), effect), 30, UIColors.TextPrimary, TextAlignmentOptions.TopLeft, 50f, 330f, 980f, 130f);
            description.overflowMode = TextOverflowModes.Ellipsis;

            HeroProgressionResult check = service.CheckSkill(heroId, current.abilityId);
            string status;
            Color statusColor = UIColors.TextSecondary;
            if (check == HeroProgressionResult.SkillLocked) { status = string.Format(Loc.T("heroes.ability.locked"), current.requiredStars); statusColor = UIColors.Danger; }
            else if (check == HeroProgressionResult.MaxSkill) status = Loc.T("hero.progression.max_skill");
            else
            {
                status = string.Format(Loc.T("hero.skill.requirement"), service.Config.RequiredHeroLevel(level + 1)) + "\n" +
                         string.Format(Loc.T("hero.skill.book.cost"), service.Config.SkillBookCost(level + 1));
                if (check == HeroProgressionResult.HeroLevelRequired) statusColor = UIColors.Danger;
            }
            Label(content, status, 24, statusColor, TextAlignmentOptions.MidlineLeft, 50f, 210f, 980f, 110f);

            string abilityToRaise = current.abilityId;
            ActionButton(content, Loc.T("hero.skill.raise"), () => OnRaiseSkill(abilityToRaise, level), new Color(0.38f, 0.52f, 0.14f, 1f), 300f, 80f, 480f, 100f, check == HeroProgressionResult.Success);
        }

        private static string FormatCost(List<ResourceAmount> cost)
        {
            var parts = new List<string>();
            foreach (ResourceAmount line in cost) parts.Add(Loc.T("res." + line.type.ToString().ToLowerInvariant()) + " " + NumberFormatter.Compact(line.amount));
            return string.Join(", ", parts);
        }

        private void OnRaiseSkill(string abilityId, int expectedLevel)
        {
            if (!Game.IsInitialized) return;
            HeroProgressionResult result = Game.HeroProgression.TryRaiseSkill(heroId, abilityId, expectedLevel);
            if (result == HeroProgressionResult.Success) ToastView.Show(Loc.T("herodetail.skill.raised"));
            RebuildContent();
        }

        // ------------------------------------------------------------------ parts (equipment)

        private void BuildPartsTab()
        {
            Box(content, "PartsBack", Shade, 20f, 60f, 1040f, 620f);
            Image coin = Box(content, "PowerIcon", new Color(0.85f, 0.7f, 0.3f, 1f), 360f, 690f, 64f, 64f);
            coin.sprite = HeroGridArt.Circle;
            long bonus = Game.Equipment != null ? Game.Equipment.GetBonusPower(heroId) : 0;
            Label(content, "+" + NumberFormatter.Compact(bonus), 60, Lime, TextAlignmentOptions.MidlineLeft, 440f, 686f, 400f, 72f);

            // Six slots for this hero (the infantry commander wears all six), two rows of three; tapping one opens the equipment view.
            int index = 0;
            foreach (EquipmentSlot slot in System.Enum.GetValues(typeof(EquipmentSlot)))
            {
                int column = index % 3, row = index / 3;
                float x = 50f + column * 330f, y = 360f - row * 290f;
                EquipmentInstanceData piece = Game.Equipment != null ? Game.Equipment.GetEquipped(heroId, slot) : null;
                EquipmentDefinition definition = Game.Equipment != null ? Game.Equipment.GetDefinition(piece) : null;
                Color rank = definition != null ? RarityStyle.ColorOf(definition.rarity) : new Color(1f, 1f, 1f, 0.2f);
                Image frame = Box(content, "Slot" + index, rank, x, y, 300f, 260f);
                frame.raycastTarget = true;
                Image inner = MilitaryPanel.NewImage("Inner", frame.transform, new Color(0.08f, 0.1f, 0.12f, 0.96f));
                inner.raycastTarget = false;
                MilitaryPanel.Stretch(inner.rectTransform, 4, 4, 4, 4);
                EquipmentSlot captured = slot;
                Button button = frame.gameObject.AddComponent<Button>();
                button.targetGraphic = frame;
                button.onClick.AddListener(() => OpenEquipment(captured));
                Label(frame.transform, Loc.T(EquipmentDefinition.SlotKeyFor(detailDefinition.heroClass, slot)), 28, UIColors.TextSecondary, TextAlignmentOptions.Center, 8f, 200f, 284f, 48f);
                if (definition != null)
                {
                    TMP_Text name = Label(frame.transform, Loc.T(definition.nameKey), 30, UIColors.TextPrimary, TextAlignmentOptions.Center, 10f, 80f, 280f, 110f);
                    name.enableAutoSizing = true; name.fontSizeMin = 16; name.fontSizeMax = 30;
                    Label(frame.transform, string.Format(Loc.T("equip.level"), piece.level, Game.Equipment.MaxLevel), 26, UIColors.Gold, TextAlignmentOptions.Center, 8f, 24f, 284f, 48f);
                }
                else Label(frame.transform, Loc.T("heropreview.empty"), 30, UIColors.TextSecondary, TextAlignmentOptions.Center, 8f, 70f, 284f, 80f);
                index++;
            }
        }

        private void OpenEquipment(EquipmentSlot slot)
        {
            string id = heroId;
            Close();
            HeroesPanel.OpenEquipmentFor(id, slot);
        }

        // ------------------------------------------------------------------ backdrop

        /// <summary>Generated dusk sky with ruined skyline, smoke and distant fire glow (placeholder art, _PH). Unlit.</summary>
        private static Material MakeBackdropMaterial()
        {
            const int w = 192, h = 384;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false) { name = "HeroBackdrop_PH", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var pixels = new Color[w * h];
            float horizon = 0.36f;
            Color top = new Color(0.09f, 0.12f, 0.17f), haze = new Color(0.62f, 0.42f, 0.27f), ground = new Color(0.1f, 0.09f, 0.085f), ruin = new Color(0.06f, 0.065f, 0.075f);
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    Color c;
                    if (t < horizon) c = Color.Lerp(ground, haze * 0.45f, Mathf.Pow(t / horizon, 2f));
                    else
                    {
                        float k = Mathf.Clamp01((t - horizon) / (1f - horizon));
                        c = Color.Lerp(haze, top, Mathf.Pow(k, 0.55f));
                        float smoke = Mathf.PerlinNoise(u * 4f + 3f, t * 6f) * Mathf.PerlinNoise(u * 9f, t * 3f + 7f);
                        c = Color.Lerp(c, new Color(0.18f, 0.17f, 0.17f), Mathf.Clamp01(smoke * 1.4f - 0.25f) * 0.7f);
                    }
                    // Ruined skyline: columns of different height with a ragged top.
                    float column = Mathf.Floor(u * 22f);
                    float height = 0.07f + 0.15f * Mathf.PerlinNoise(column * 1.7f, 0.5f) + 0.03f * Mathf.PerlinNoise(u * 60f, 1.5f);
                    if (t >= horizon - 0.02f && t < horizon + height) c = Color.Lerp(ruin, haze * 0.25f, (t - horizon) / Mathf.Max(0.01f, height) * 0.35f);
                    // Fire glows on the horizon.
                    float glow = Mathf.Exp(-(Mathf.Pow((u - 0.22f) * 7f, 2f) + Mathf.Pow((t - horizon - 0.03f) * 9f, 2f)))
                               + 0.7f * Mathf.Exp(-(Mathf.Pow((u - 0.78f) * 8f, 2f) + Mathf.Pow((t - horizon - 0.02f) * 10f, 2f)));
                    c += new Color(0.9f, 0.45f, 0.12f) * glow * 0.55f;
                    pixels[y * w + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var material = new Material(shader) { name = "HeroBackdrop_PH", mainTexture = tex };
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", tex);
            return material;
        }
    }
}
