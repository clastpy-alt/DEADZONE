using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.Heroes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// The hero list as a card grid (PHASE 03 redesign): sort button and hero count on top, one tab per class, four cards per row, and the
    /// squad and recruitment buttons at the bottom. Built from code inside the list view; the old row template stays in the prefab but is hidden.
    /// </summary>
    public sealed partial class HeroesPanel
    {
        private enum GridSort { Quality, Level, Power }

        private static readonly HeroClass[] TabClasses =
        {
            HeroClass.InfantryCommander, HeroClass.Sniper, HeroClass.HeavyWeapons, HeroClass.Medic, HeroClass.Engineer, HeroClass.DroneOperator
        };

        private RectTransform gridRoot, gridContent;
        private ScrollRect gridScroll;
        private TMP_Text gridCount, gridEmpty, sortLabel, squadLabel, recruitLabel;
        private readonly List<Image> tabBackground = new List<Image>();
        private readonly List<Image> tabUnderline = new List<Image>();
        private readonly List<TMP_Text> tabLabel = new List<TMP_Text>();
        private readonly List<GameObject> tiles = new List<GameObject>();
        private GridSort gridSort = GridSort.Quality;
        private int gridFilter = -1; // -1 = all classes, otherwise an index into TabClasses

        private static readonly Color TabOn = Color.Lerp(UIColors.MilitaryGreen, UIColors.Gold, 0.32f);
        private static readonly Color TabOff = new Color(0.09f, 0.11f, 0.13f, 0.92f);

        private static RectTransform Box(string name, Transform parent, float ax0, float ay0, float ax1, float ay1, float left, float bottom, float right, float top)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(ax0, ay0);
            rt.anchorMax = new Vector2(ax1, ay1);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        private bool EnsureGrid()
        {
            if (w.listView == null) return false;
            if (gridRoot != null) return true;

            // the old template list and the old recruitment strip give way to the grid
            if (w.rowContainer != null && w.rowContainer.parent != null) w.rowContainer.parent.gameObject.SetActive(false);
            if (HasProgressionView && w.progression.recruitButton != null) w.progression.recruitButton.gameObject.SetActive(false);
            if (w.emptyText != null) w.emptyText.gameObject.SetActive(false);

            gridRoot = Box("HeroGrid", w.listView.transform, 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);

            // top bar: hero count (left) and sort button (right)
            RectTransform top = Box("TopBar", gridRoot, 0f, 1f, 1f, 1f, 0f, -60f, 0f, 0f);
            gridCount = MilitaryPanel.NewText(top, string.Empty, 28, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft);
            TextRect(gridCount, 0f, 0f, 0.55f, 1f, 8f);
            Button sort = MilitaryPanel.NewButton(top, string.Empty, CycleSort, 0, new Color(0.09f, 0.11f, 0.13f, 0.95f));
            var sortRt = (RectTransform)sort.transform;
            HeroCardTile.Anchor(sortRt, 0.62f, 0.08f, 1f, 0.92f);
            sortLabel = sort.GetComponentInChildren<TMP_Text>();
            MilitaryPanel.Stretch(sortLabel.rectTransform, 6, 2, 52, 2);
            Image chevron = MilitaryPanel.NewImage("Chevron", sort.transform, UIColors.Silver);
            chevron.sprite = HeroGridArt.ChevronDown;
            chevron.raycastTarget = false;
            var cr = chevron.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 0.5f);
            cr.pivot = new Vector2(1f, 0.5f);
            cr.sizeDelta = new Vector2(32f, 32f);
            cr.anchoredPosition = new Vector2(-14f, 0f);

            // class tabs
            RectTransform tabs = Box("Tabs", gridRoot, 0f, 1f, 1f, 1f, 0f, -132f, 0f, 68f);
            var tabLayout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 4;
            tabLayout.childControlWidth = true; tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = true; tabLayout.childForceExpandHeight = true;
            for (int i = -1; i < TabClasses.Length; i++)
            {
                int index = i;
                Button tab = MilitaryPanel.NewButton(tabs, string.Empty, () => SetFilter(index), 0, TabOff);
                tabBackground.Add(tab.GetComponent<Image>());
                TMP_Text label = tab.GetComponentInChildren<TMP_Text>();
                label.enableAutoSizing = true; label.fontSizeMin = 14; label.fontSizeMax = 26;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                tabLabel.Add(label);
                Image line = MilitaryPanel.NewImage("Underline", tab.transform, UIColors.Gold);
                line.raycastTarget = false;
                var lr = line.rectTransform;
                lr.anchorMin = Vector2.zero; lr.anchorMax = new Vector2(1f, 0f);
                lr.offsetMin = Vector2.zero; lr.offsetMax = new Vector2(0f, 5f);
                tabUnderline.Add(line);
            }

            // scrolling grid
            RectTransform scrollRt = Box("Scroll", gridRoot, 0f, 0f, 1f, 1f, 0f, 96f, 0f, 140f);
            var catcher = scrollRt.gameObject.AddComponent<Image>();
            catcher.color = new Color(0f, 0f, 0f, 0.01f);
            gridScroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            RectTransform viewport = Box("Viewport", scrollRt, 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            gridContent = Box("Content", viewport, 0f, 1f, 1f, 1f, 0f, 0f, 0f, 0f);
            gridContent.pivot = new Vector2(0.5f, 1f);
            gridContent.sizeDelta = Vector2.zero;
            var grid = gridContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(4, 4, 4, 12);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.cellSize = new Vector2(200f, 280f);
            gridContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            gridContent.gameObject.AddComponent<HeroGridCellFitter>().grid = grid;
            gridScroll.viewport = viewport;
            gridScroll.content = gridContent;
            gridScroll.horizontal = false;
            gridScroll.movementType = ScrollRect.MovementType.Elastic;
            gridScroll.scrollSensitivity = 40f;

            gridEmpty = MilitaryPanel.NewText(scrollRt, string.Empty, 32, UIColors.TextSecondary, TextAlignmentOptions.Center);
            MilitaryPanel.Stretch(gridEmpty.rectTransform, 24, 24, 24, 24);
            gridEmpty.raycastTarget = false;

            // footer: squad and recruitment
            RectTransform footer = Box("Footer", gridRoot, 0f, 0f, 1f, 0f, 0f, 0f, 0f, -84f);
            var footerLayout = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
            footerLayout.spacing = 14;
            footerLayout.childControlWidth = true; footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = true; footerLayout.childForceExpandHeight = true;
            Button squad = MilitaryPanel.NewButton(footer, string.Empty, OpenSquad, 0, UIColors.Silver);
            squadLabel = squad.GetComponentInChildren<TMP_Text>();
            squadLabel.color = UIColors.Background;
            Button recruit = MilitaryPanel.NewButton(footer, string.Empty, OpenRecruitment, 0, UIColors.Hex("#9BCB3C"));
            recruit.name = "RecruitButton";
            recruitLabel = recruit.GetComponentInChildren<TMP_Text>();
            recruitLabel.color = UIColors.Background;
            foreach (TMP_Text label in new[] { squadLabel, recruitLabel })
            {
                label.fontStyle = FontStyles.Bold;
                label.enableAutoSizing = true; label.fontSizeMin = 16; label.fontSizeMax = 32;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            // the recruitment button is only useful when the progression view exists in this prefab
            recruit.gameObject.SetActive(HasProgressionView);
            return true;
        }

        private static void TextRect(TMP_Text text, float x0, float y0, float x1, float y1, float inset)
        {
            HeroCardTile.Anchor(text.rectTransform, x0, y0, x1, y1);
            text.rectTransform.offsetMin = new Vector2(inset, 0f);
            text.rectTransform.offsetMax = new Vector2(-inset, 0f);
        }

        private void SetFilter(int index)
        {
            gridFilter = index;
            BuildGrid();
            if (gridScroll != null) gridScroll.verticalNormalizedPosition = 1f;
        }

        private void CycleSort()
        {
            gridSort = (GridSort)(((int)gridSort + 1) % 3);
            BuildGrid();
            if (gridScroll != null) gridScroll.verticalNormalizedPosition = 1f;
        }

        private void OpenSquad()
        {
            Hide();
            MilitaryPanel.Open(MilitaryPanel.Tab.Squad);
        }

        private struct GridEntry
        {
            public HeroDefinition definition;
            public HeroInstanceData hero;
            public long power;
        }

        /// <summary>Owned heroes first (by the chosen order), then the heroes that are not unlocked yet.</summary>
        private int CompareEntries(GridEntry a, GridEntry b)
        {
            bool ownedA = a.hero != null, ownedB = b.hero != null;
            if (ownedA != ownedB) return ownedA ? -1 : 1;
            int rank = (int)b.definition.rarity - (int)a.definition.rarity;
            if (ownedA && ownedB)
            {
                int levels = b.hero.level - a.hero.level;
                switch (gridSort)
                {
                    case GridSort.Level: if (levels != 0) return levels; if (rank != 0) return rank; break;
                    case GridSort.Power: if (a.power != b.power) return b.power.CompareTo(a.power); if (rank != 0) return rank; break;
                    default: if (rank != 0) return rank; if (levels != 0) return levels; break;
                }
            }
            else if (rank != 0) return rank;
            return string.CompareOrdinal(a.definition.heroId, b.definition.heroId);
        }

        private void BuildGrid()
        {
            if (!EnsureGrid()) return;
            foreach (GameObject tile in tiles)
            {
                tile.SetActive(false);
                Destroy(tile);
            }
            tiles.Clear();

            // texts that follow the language
            tabLabel[0].text = Loc.T("heroes.grid.all");
            for (int i = 0; i < TabClasses.Length; i++) tabLabel[i + 1].text = Loc.T("heroes.grid.cls." + (int)TabClasses[i]);
            for (int i = 0; i < tabBackground.Count; i++)
            {
                bool on = i - 1 == gridFilter;
                tabBackground[i].color = on ? TabOn : TabOff;
                tabUnderline[i].gameObject.SetActive(on);
                tabLabel[i].color = on ? UIColors.TextPrimary : UIColors.Silver;
            }
            sortLabel.text = Loc.T("heroes.grid.sort." + gridSort.ToString().ToLowerInvariant());
            squadLabel.text = Loc.T("heroes.grid.squad");
            recruitLabel.text = Loc.T("recruit.title");
            if (!Game.IsInitialized) return;

            var entries = new List<GridEntry>();
            int ownedCount = 0, total = 0;
            foreach (HeroDefinition definition in Game.HeroDb.definitions)
            {
                if (definition == null) continue;
                HeroInstanceData hero = Game.Heroes.Get(definition.heroId);
                if (hero == null && !HasProgressionView) continue; // without the progression view a locked hero cannot be opened
                total++;
                if (hero != null) ownedCount++;
                if (gridFilter >= 0 && definition.heroClass != TabClasses[gridFilter]) continue;
                entries.Add(new GridEntry { definition = definition, hero = hero, power = hero != null ? Game.Heroes.GetPower(definition.heroId) : 0 });
            }
            entries.Sort(CompareEntries);
            gridCount.text = string.Format(Loc.T("heroes.grid.count"), ownedCount, total);
            gridEmpty.text = Loc.T(total == 0 ? "heroes.empty" : "heroes.grid.empty");
            gridEmpty.gameObject.SetActive(entries.Count == 0);

            foreach (GridEntry entry in entries)
            {
                HeroDefinition definition = entry.definition;
                string heroId = definition.heroId;
                bool owned = entry.hero != null;
                bool max = owned && entry.hero.level >= HeroRules.MaxLevel;
                HeroCardTile tile = HeroCardTile.Create(gridContent, new HeroCardTile.Info
                {
                    definition = definition,
                    hero = entry.hero,
                    canLevelUp = owned && Game.Heroes.CanLevelUp(heroId) == HeroActionResult.Success,
                    hasBook = owned && !max && Game.Inventory.GetBestXpBook(heroId) != null,
                    shards = owned || !HasProgressionView ? 0 : Game.HeroProgression.Shards(heroId),
                    unlockCost = owned || !HasProgressionView ? 0 : Game.HeroProgression.UnlockCost(definition)
                });
                tile.Button.onClick.AddListener(() => OpenHero(heroId));
                tiles.Add(tile.gameObject);
            }
        }

        /// <summary>Opens the hero window on the equipment view of one slot (the Parts tab of the full-screen detail sends the player here).</summary>
        public static void OpenEquipmentFor(string heroId, Deadzone.Equipment.EquipmentSlot slot)
        {
            var panel = FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            if (panel == null || !Game.IsInitialized) return;
            FeatureRouter.Open(HudFeature.Heroes);
            panel.selectedId = heroId;
            panel.ShowDetail(heroId);
            panel.OpenEquipView(slot);
        }

        private void OpenHero(string heroId)
        {
            if (Game.Heroes.Get(heroId) != null)
            {
                // Owned heroes open the full-screen 3D detail; the old window is only the fallback when no model is available.
                selectedId = heroId;
                if (HeroPreviewScreen.Open(heroId) == null) ShowDetail(heroId);
            }
            else
            {
                selectedId = heroId;
                ShowProgression(ProgressionPage.Locked);
            }
        }
    }
}
