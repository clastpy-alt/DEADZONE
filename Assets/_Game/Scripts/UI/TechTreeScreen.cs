using Deadzone.Audio;
using System;
using System.Collections.Generic;
using System.Text;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// The research tab as a full-screen honeycomb: one hexagon per category (progress percent, lock, running-research badge), a category view with
    /// the technologies and their upgrade cards, the running research with timer and speed-up at the bottom, and a boost summary.
    /// Display and button forwarding only: ResearchService owns every rule.
    /// </summary>
    public sealed class TechTreeScreen : MonoBehaviour
    {
        private const float HexW = 360f, HexH = 416f, ColStep = 184f, RowStep = 322f, FirstRow = 235f;
        private const float TopBar = 150f, BottomBar = 340f;

        /// <summary>Honeycomb order (column -1/0/1, row): the order also follows how techs unlock each other.</summary>
        private static readonly KeyValuePair<ResearchCategory, Vector2Int>[] Layout =
        {
            new KeyValuePair<ResearchCategory, Vector2Int>(ResearchCategory.Foundations, new Vector2Int(0, 0)),
            new KeyValuePair<ResearchCategory, Vector2Int>(ResearchCategory.Economy, new Vector2Int(-1, 1)),
            new KeyValuePair<ResearchCategory, Vector2Int>(ResearchCategory.MilitaryTech, new Vector2Int(1, 1)),
            new KeyValuePair<ResearchCategory, Vector2Int>(ResearchCategory.TacticalSuperiority, new Vector2Int(0, 2)),
            new KeyValuePair<ResearchCategory, Vector2Int>(ResearchCategory.ArmoredForces, new Vector2Int(-1, 3)),
            new KeyValuePair<ResearchCategory, Vector2Int>(ResearchCategory.Infantry, new Vector2Int(1, 3)),
            new KeyValuePair<ResearchCategory, Vector2Int>(ResearchCategory.AirAndArtillery, new Vector2Int(0, 4)),
            new KeyValuePair<ResearchCategory, Vector2Int>(ResearchCategory.BiologicalDefense, new Vector2Int(-1, 5)),
            new KeyValuePair<ResearchCategory, Vector2Int>(ResearchCategory.SpecialOperations, new Vector2Int(1, 5)),
            new KeyValuePair<ResearchCategory, Vector2Int>(ResearchCategory.AllianceCompetition, new Vector2Int(0, 6)),
            new KeyValuePair<ResearchCategory, Vector2Int>(ResearchCategory.Seasonal, new Vector2Int(0, 7))
        };

        private static readonly Dictionary<ResearchCategory, Color> Accents = new Dictionary<ResearchCategory, Color>
        {
            { ResearchCategory.Foundations, new Color32(0x7C, 0x9A, 0x62, 255) },
            { ResearchCategory.Economy, new Color32(0xD4, 0xAF, 0x63, 255) },
            { ResearchCategory.MilitaryTech, new Color32(0xC0, 0x5A, 0x3E, 255) },
            { ResearchCategory.BiologicalDefense, new Color32(0x4C, 0xAF, 0x72, 255) },
            { ResearchCategory.SpecialOperations, new Color32(0x8E, 0x6B, 0xC4, 255) },
            { ResearchCategory.TacticalSuperiority, new Color32(0x4C, 0x9F, 0xE8, 255) },
            { ResearchCategory.ArmoredForces, new Color32(0x9A, 0x9C, 0x4E, 255) },
            { ResearchCategory.Infantry, new Color32(0xD9, 0x8B, 0x3A, 255) },
            { ResearchCategory.AirAndArtillery, new Color32(0x7F, 0xB3, 0xC8, 255) },
            { ResearchCategory.AllianceCompetition, new Color32(0x3A, 0xA8, 0xA0, 255) },
            { ResearchCategory.Seasonal, new Color32(0x8B, 0x5C, 0xD6, 255) }
        };

        public event Action Closed, ActionDone;

        public int TileCount => tiles.Count;
        public bool ShowingCategory => selected.HasValue;
        public ResearchCategory? SelectedCategory => selected;

        private sealed class Tile
        {
            public ResearchCategory category;
            public RectTransform root;
            public Button button;
            public bool locked;
        }

        private readonly List<Tile> tiles = new List<Tile>();
        private ScrollRect scroll;
        private RectTransform gridRoot, treeRoot, queueHolder, infoOverlay, sheet;
        private Image wash;
        private string selectedTech;
        private Sprite washSprite;
        private TMP_Text titleText, subtitleText, labText, powerText;
        private TMP_Text timerText, jobNameText;
        private RectTransform barFill;
        private ResearchCategory? selected;
        private ResearchBranch? branchFilter;
        private string lastJobTech;
        private int lastTargetLevel;
        private string stateKey;
        private float tickTimer;
        private Sprite backgroundSprite;

        // ------------------------------------------------------------------ creation

        public static TechTreeScreen Create(Transform parent)
        {
            var go = new GameObject("TechTreeScreen", typeof(RectTransform), typeof(TechTreeScreen));
            go.transform.SetParent(parent, false);
            MilitaryPanel.Stretch((RectTransform)go.transform, 0, 0, 0, 0);
            var screen = go.GetComponent<TechTreeScreen>();
            screen.Build();
            go.SetActive(false); // Show() activates and fills it
            return screen;
        }

        private void Build()
        {
            Image background = MilitaryPanel.NewImage("Background", transform, Color.white);
            background.sprite = Gradient();
            background.raycastTarget = true;
            MilitaryPanel.Stretch(background.rectTransform, 0, 0, 0, 0);

            wash = MilitaryPanel.NewImage("Wash", transform, new Color(1, 1, 1, 0f));
            wash.sprite = WashSprite();
            wash.raycastTarget = false;
            wash.rectTransform.anchorMin = new Vector2(0, 1); wash.rectTransform.anchorMax = new Vector2(1, 1); wash.rectTransform.pivot = new Vector2(0.5f, 1);
            wash.rectTransform.sizeDelta = new Vector2(0, 560); wash.rectTransform.anchoredPosition = Vector2.zero;

            BuildScroll();
            BuildTopBar();
            BuildBranchBar();
            BuildBottomBar();
        }

        /// <summary>Dark green-grey vertical wash, as in the reference style.</summary>
        private Sprite Gradient()
        {
            if (backgroundSprite != null) return backgroundSprite;
            var tex = new Texture2D(4, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "TechBackground_PH" };
            Color top = new Color32(0x1C, 0x25, 0x20, 255), mid = new Color32(0x14, 0x1B, 0x19, 255), bottom = new Color32(0x0C, 0x10, 0x12, 255);
            for (int y = 0; y < 128; y++)
            {
                float t = y / 127f; // 0 = bottom
                Color c = t > 0.5f ? Color.Lerp(mid, top, (t - 0.5f) * 2f) : Color.Lerp(bottom, mid, t * 2f);
                for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply(false, true);
            backgroundSprite = Sprite.Create(tex, new Rect(0, 0, 4, 128), new Vector2(0.5f, 0.5f), 100f);
            return backgroundSprite;
        }

        /// <summary>White-to-transparent vertical ramp, tinted per category as the banner behind the tree.</summary>
        private Sprite WashSprite()
        {
            if (washSprite != null) return washSprite;
            var tex = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "TechWash_PH" };
            for (int y = 0; y < 64; y++)
            {
                float a = Mathf.SmoothStep(0f, 1f, y / 63f); // y = 63 is the top
                for (int x = 0; x < 4; x++) tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            tex.Apply(false, true);
            washSprite = Sprite.Create(tex, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f), 100f);
            return washSprite;
        }

        private const float BranchBar = 112f;

        /// <summary>2026-12-01 spec: five large branch cards (Ekonomi/Askerî/İnşaat/Savunma/Sezon) above the tree.</summary>
        private void BuildBranchBar()
        {
            var bar = new GameObject("BranchBar", typeof(RectTransform));
            bar.transform.SetParent(transform, false);
            var rect = (RectTransform)bar.transform;
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1); rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = new Vector2(0, BranchBar); rect.anchoredPosition = new Vector2(0, -TopBar);

            ResearchService research = Game.Research;
            ResearchBranch[] branches = { ResearchBranch.Economy, ResearchBranch.Military, ResearchBranch.Construction, ResearchBranch.Defense, ResearchBranch.Seasonal };
            Color[] colors = { new Color32(0x5F, 0xB1, 0x5A, 255), new Color32(0xD1, 0x5B, 0x3A, 255), new Color32(0xD9, 0xA4, 0x41, 255), new Color32(0x4C, 0x9F, 0xE8, 255), new Color32(0x8B, 0x5C, 0xD6, 255) };
            for (int i = 0; i < branches.Length; i++)
            {
                ResearchBranch branch = branches[i];
                bool active = branchFilter == branch;
                Button button = MilitaryPanel.NewButton(rect, "", () =>
                {
                    branchFilter = active ? (ResearchBranch?)null : branch;
                    SoundService.PlayUi("ui.click");
                    RebuildAll();
                }, 0, active ? colors[i] : UIColors.WithAlpha(colors[i], 0.45f));
                var buttonRect = (RectTransform)button.transform;
                buttonRect.anchorMin = new Vector2(0.01f + i * 0.198f, 0.12f);
                buttonRect.anchorMax = new Vector2(0.01f + i * 0.198f + 0.188f, 0.9f);
                buttonRect.offsetMin = buttonRect.offsetMax = Vector2.zero;

                var label = MilitaryPanel.NewText(buttonRect, Loc.T(ResearchBranches.KeyOf(branch)) + "\n<size=20><color=#E8E8E8>%" + research.GetBranchProgressPercent(branch) + "</color></size>",
                    22, Color.white, TextAlignmentOptions.Center);
                label.raycastTarget = false;
                MilitaryPanel.Stretch(label.rectTransform, 2, 2, 2, 2);
            }
        }

        private void BuildScroll()
        {
            var scrollObject = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
            scrollObject.transform.SetParent(transform, false);
            var scrollRect = (RectTransform)scrollObject.transform;
            scrollRect.anchorMin = Vector2.zero; scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(0, BottomBar); scrollRect.offsetMax = new Vector2(0, -(TopBar + BranchBar));

            var viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            viewportObject.transform.SetParent(scrollRect, false);
            var viewport = (RectTransform)viewportObject.transform;
            MilitaryPanel.Stretch(viewport, 0, 0, 0, 0);
            viewportObject.GetComponent<Image>().color = new Color(0, 0, 0, 0);

            gridRoot = NewContent("Grid", viewport, FirstRow + 6 * RowStep + HexH * 0.5f + 40f);

            treeRoot = NewContent("Tree", viewport, 1500f);
            treeRoot.gameObject.SetActive(false);

            scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = gridRoot;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 60f;
        }

        private static RectTransform NewContent(string name, Transform parent, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1); rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = new Vector2(0, height);
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private void BuildTopBar()
        {
            var bar = new GameObject("TopBar", typeof(RectTransform));
            bar.transform.SetParent(transform, false);
            var rect = (RectTransform)bar.transform;
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1); rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = new Vector2(0, TopBar); rect.anchoredPosition = Vector2.zero;

            titleText = MilitaryPanel.NewText(rect, "", 64, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft);
            titleText.fontStyle = FontStyles.Bold;
            titleText.raycastTarget = false;
            MilitaryPanel.Stretch(titleText.rectTransform, 36, 24, 280, 36);
            subtitleText = MilitaryPanel.NewText(rect, "", 26, UIColors.TextSecondary, TextAlignmentOptions.BottomLeft);
            subtitleText.raycastTarget = false;
            MilitaryPanel.Stretch(subtitleText.rectTransform, 40, 100, 280, 8);

            Button info = MilitaryPanel.NewButton(rect, Loc.T("tech.info"), ToggleInfo, 0, UIColors.WithAlpha(UIColors.MilitaryGreen, 0.8f));
            var r = (RectTransform)info.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 0.5f);
            r.sizeDelta = new Vector2(230, 104); r.anchoredPosition = new Vector2(-28, -6);
            info.GetComponentInChildren<TMP_Text>().fontSize = 24;
            info.GetComponentInChildren<TMP_Text>().color = UIColors.Gold;
        }

        private void BuildBottomBar()
        {
            var panelObject = new GameObject("BottomBar", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            panelObject.transform.SetParent(transform, false);
            var panel = (RectTransform)panelObject.transform;
            panel.anchorMin = new Vector2(0, 0); panel.anchorMax = new Vector2(1, 0); panel.pivot = new Vector2(0.5f, 0);
            panel.sizeDelta = new Vector2(0, BottomBar); panel.anchoredPosition = Vector2.zero;
            panelObject.GetComponent<Image>().color = UIColors.WithAlpha(UIColors.Background, 0.94f);
            var column = panelObject.GetComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(24, 24, 20, 28);
            column.spacing = 14;
            column.childControlWidth = true; column.childControlHeight = true;
            column.childForceExpandWidth = true; column.childForceExpandHeight = false;

            var holder = new GameObject("Queue", typeof(RectTransform), typeof(LayoutElement));
            holder.transform.SetParent(panel, false);
            queueHolder = (RectTransform)holder.transform;
            var le = holder.GetComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 160; le.flexibleHeight = 0;

            RectTransform row = MilitaryPanel.NewRow(panel, 120);
            Button back = MilitaryPanel.NewButton(row, "<", OnBack, 150, UIColors.MilitaryGreen);
            back.GetComponentInChildren<TMP_Text>().fontSize = 64;
            labText = AddInfoCard(row);
            powerText = AddInfoCard(row);
        }

        private static TMP_Text AddInfoCard(Transform row)
        {
            Image card = MilitaryPanel.NewImage("Info", row, UIColors.WithAlpha(UIColors.Panel, 0.95f));
            card.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TMP_Text text = MilitaryPanel.NewText(card.transform, "", 28, UIColors.TextPrimary, TextAlignmentOptions.Center);
            text.raycastTarget = false;
            MilitaryPanel.Stretch(text.rectTransform, 10, 6, 10, 6);
            return text;
        }

        // ------------------------------------------------------------------ show / refresh

        public void Show()
        {
            if (gameObject.activeSelf) return;   // the panel refreshes periodically: keep the open category and scroll position
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            selected = null;
            RebuildAll();
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Opens a category (list view) unless it is locked; returns false for a locked one.</summary>
        public bool SelectCategory(ResearchCategory category)
        {
            if (!Game.IsInitialized) return false;
            string needed = LockedBy(category);
            if (needed != null) { ToastView.Show(needed); return false; }
            selected = category;
            RebuildAll();
            return true;
        }

        public void BackToGrid()
        {
            selected = null;
            selectedTech = null;
            RebuildAll();
        }

        private void OnBack()
        {
            if (selectedTech != null) { selectedTech = null; BuildSheet(); return; }
            if (selected.HasValue) BackToGrid();
            else Closed?.Invoke();
        }

        private void RebuildAll()
        {
            if (!Game.IsInitialized) return;
            stateKey = StateKey();
            bool list = selected.HasValue;
            gridRoot.gameObject.SetActive(!list);
            treeRoot.gameObject.SetActive(list);
            scroll.content = list ? treeRoot : gridRoot;
            scroll.verticalNormalizedPosition = 1f;
            if (list) BuildTree(selected.Value); else BuildGrid();
            Color tint = list ? Accents[selected.Value] : new Color(0.35f, 0.45f, 0.3f);
            wash.color = new Color(tint.r, tint.g, tint.b, list ? 0.26f : 0.14f);
            BuildSheet();
            BuildQueue();
            RefreshTexts();
        }

        private static string StateKey()
        {
            ResearchService research = Game.Research;
            int sum = 0;
            foreach (ResearchDefinition d in ResearchCatalog.Definitions) sum += research.GetLevel(d.techId);
            return sum + ":" + research.HasJob + ":" + (research.Job != null ? research.Job.techId + research.Job.targetLevel : "") + ":" + LabLevel() + ":" + Loc.Current;
        }

        private void Update()
        {
            if (!Game.IsInitialized) return;
            tickTimer -= Time.unscaledDeltaTime;
            if (tickTimer > 0f) return;
            tickTimer = 0.5f;
            DetectCompletion();
            if (StateKey() != stateKey) { RebuildAll(); return; }
            UpdateQueueValues();
        }

        /// <summary>Shows the completion popup and plays the cue when the active research was finished.</summary>
        private void DetectCompletion()
        {
            ResearchService research = Game.Research;
            if (research.HasJob)
            {
                lastJobTech = research.Job.techId;
                lastTargetLevel = research.Job.targetLevel;
                return;
            }
            if (string.IsNullOrEmpty(lastJobTech)) return;
            string tech = lastJobTech;
            int target = lastTargetLevel;
            lastJobTech = null;
            if (research.GetLevel(tech) < target) return;

            ResearchDefinition definition = ResearchCatalog.Get(tech);
            SoundService.PlayUi("research.complete");
            ResearchCompletionPopup.Show(definition, target);
            ActionDone?.Invoke();
        }

        private void RefreshTexts()
        {
            ResearchService research = Game.Research;
            if (selected.HasValue)
            {
                titleText.text = Loc.T(CategoryKey(selected.Value));
                subtitleText.text = Loc.T("tech.title") + "  ·  " + Percent(selected.Value);
            }
            else
            {
                titleText.text = Loc.T("tech.title");
                subtitleText.text = Loc.T("tech.hint");
            }
            int lab = LabLevel();
            labText.text = lab > 0 ? MilitaryPanel.L("tech.lab", lab) : Loc.T("tech.lab.none");
            powerText.text = MilitaryPanel.L("tech.power", NumberFormatter.Compact(research.GetPower()));
        }

        // ------------------------------------------------------------------ honeycomb

        private static string CategoryKey(ResearchCategory category) => "research.cat." + category.ToString().ToLowerInvariant();

        private static int LabLevel()
        {
            int best = 0;
            if (Game.Buildings == null) return 0;
            foreach (var instance in Game.Buildings.Instances)
            {
                BuildingDefinition definition = Game.Buildings.GetDefinition(instance.buildingId);
                if (definition != null && definition.type == BuildingType.ResearchLaboratory && instance.level > best) best = instance.level;
            }
            return best;
        }

        private static void Totals(ResearchCategory category, out int done, out int total)
        {
            done = 0; total = 0;
            foreach (ResearchDefinition d in ResearchCatalog.Definitions)
            {
                if (d.category != category) continue;
                total += d.maxLevel;
                done += Mathf.Min(d.maxLevel, Game.Research.GetLevel(d.techId));
            }
        }

        public static int PercentValue(ResearchCategory category)
        {
            Totals(category, out int done, out int total);
            return total <= 0 ? 0 : Mathf.RoundToInt(100f * done / total);
        }

        private static string Percent(ResearchCategory category) => MilitaryPanel.L("tech.percent", PercentValue(category));

        /// <summary>Null when the category can be opened; otherwise the toast text naming the technology that must be researched first.</summary>
        public static string LockedBy(ResearchCategory category)
        {
            ResearchDefinition firstMissing = null;
            foreach (ResearchDefinition d in ResearchCatalog.Definitions)
            {
                if (d.category != category) continue;
                if (string.IsNullOrEmpty(d.prerequisiteId) || Game.Research.GetLevel(d.prerequisiteId) >= d.prerequisiteLevel) return null;
                if (firstMissing == null) firstMissing = d;
            }
            if (firstMissing == null) return null;
            ResearchDefinition need = ResearchCatalog.Get(firstMissing.prerequisiteId);
            return MilitaryPanel.L("tech.locked", need != null ? Loc.T(need.nameKey) : firstMissing.prerequisiteId, firstMissing.prerequisiteLevel);
        }

        private void BuildGrid()
        {
            for (int i = gridRoot.childCount - 1; i >= 0; i--) Destroy(gridRoot.GetChild(i).gameObject);
            tiles.Clear();
            ResearchService research = Game.Research;
            ResearchCategory? running = research.HasJob ? ResearchCatalog.Get(research.Job.techId)?.category : (ResearchCategory?)null;
            Sprite glowSprite = HexArt.Glow();
            foreach (KeyValuePair<ResearchCategory, Vector2Int> cell in Layout)
            {
                ResearchCategory category = cell.Key;
                if (branchFilter.HasValue && ResearchBranches.BranchOf(category) != branchFilter.Value) continue;
                bool locked = LockedBy(category) != null;
                bool active = running.HasValue && running.Value == category;
                Color accent = Accents[category];

                var tileObject = new GameObject("Hex_" + category, typeof(RectTransform));
                tileObject.transform.SetParent(gridRoot, false);
                var tile = (RectTransform)tileObject.transform;
                tile.anchorMin = tile.anchorMax = tile.pivot = new Vector2(0.5f, 1f);
                tile.sizeDelta = new Vector2(HexW, HexH);
                tile.anchoredPosition = new Vector2(cell.Value.x * ColStep, -(FirstRow + cell.Value.y * RowStep - HexH * 0.5f));

                if (active)
                {
                    Image glow = MilitaryPanel.NewImage("Glow", tile, UIColors.WithAlpha(UIColors.Gold, 0.9f));
                    glow.sprite = glowSprite; glow.raycastTarget = false;
                    glow.rectTransform.anchorMin = Vector2.zero; glow.rectTransform.anchorMax = Vector2.one;
                    glow.rectTransform.offsetMin = glow.rectTransform.offsetMax = Vector2.zero;
                    glow.rectTransform.localScale = Vector3.one * 1.12f;
                }

                Image fill = MilitaryPanel.NewImage("Fill", tile, locked ? new Color(0.5f, 0.52f, 0.52f, 1f) : Color.white);
                fill.sprite = HexArt.Fill((int)category, accent);
                MilitaryPanel.Stretch(fill.rectTransform, 0, 0, 0, 0);
                var button = tileObject.AddComponent<Button>();
                button.targetGraphic = fill;
                ResearchCategory captured = category;
                button.onClick.AddListener(() => SelectCategory(captured));

                TMP_Text name = MilitaryPanel.NewText(tile, Loc.T(CategoryKey(category)), 36, locked ? UIColors.TextSecondary : UIColors.TextPrimary, TextAlignmentOptions.Center);
                name.fontStyle = FontStyles.Bold; name.raycastTarget = false;
                name.enableAutoSizing = true; name.fontSizeMin = 22; name.fontSizeMax = 36;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.rectTransform.anchorMin = new Vector2(0.12f, 0); name.rectTransform.anchorMax = new Vector2(0.88f, 0);
                name.rectTransform.pivot = new Vector2(0.5f, 0);
                name.rectTransform.sizeDelta = new Vector2(0, 52); name.rectTransform.anchoredPosition = new Vector2(0, 92);

                if (locked)
                {
                    Sprite lockSprite = UiIcons.Get("hud_lock");
                    if (lockSprite != null)
                    {
                        Image icon = MilitaryPanel.NewImage("Lock", tile, UIColors.TextSecondary);
                        icon.sprite = lockSprite; icon.raycastTarget = false; icon.preserveAspect = true;
                        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(0.5f, 0);
                        icon.rectTransform.sizeDelta = new Vector2(64, 64); icon.rectTransform.anchoredPosition = new Vector2(0, 34);
                    }
                    else AddSmallText(tile, Loc.T("tech.lockedshort"), UIColors.TextSecondary, 34);
                }
                else AddSmallText(tile, Percent(category), UIColors.Silver, 40);

                if (active)
                {
                    Image badge = MilitaryPanel.NewImage("Badge", tile, UIColors.Gold);
                    badge.raycastTarget = false;
                    badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = badge.rectTransform.pivot = new Vector2(0.86f, 0.80f);
                    badge.rectTransform.sizeDelta = new Vector2(58, 58);
                    TMP_Text one = MilitaryPanel.NewText(badge.transform, "1", 38, UIColors.Background, TextAlignmentOptions.Center);
                    one.fontStyle = FontStyles.Bold; one.raycastTarget = false;
                    MilitaryPanel.Stretch(one.rectTransform, 0, 0, 0, 0);
                }
                tiles.Add(new Tile { category = category, root = tile, button = button, locked = locked });
            }
        }

        private static void AddSmallText(RectTransform tile, string text, Color color, float bottom)
        {
            TMP_Text t = MilitaryPanel.NewText(tile, text, 30, color, TextAlignmentOptions.Center);
            t.raycastTarget = false;
            t.rectTransform.anchorMin = new Vector2(0.15f, 0); t.rectTransform.anchorMax = new Vector2(0.85f, 0);
            t.rectTransform.pivot = new Vector2(0.5f, 0);
            t.rectTransform.sizeDelta = new Vector2(0, 46); t.rectTransform.anchoredPosition = new Vector2(0, bottom);
        }

        // ------------------------------------------------------------------ technology tree

        private const float NodeW = 200f, NodeH = 231f, TierPitch = 440f, TreeTop = 190f;

        private static int GlyphFor(ResearchEffect effect)
        {
            switch (effect)
            {
                case ResearchEffect.GatherSpeed: case ResearchEffect.RewardBonus: return 1;
                case ResearchEffect.TroopAttack: case ResearchEffect.InfantryAttack: case ResearchEffect.CriticalChance: return 4;
                case ResearchEffect.TroopDefense: return 5;
                case ResearchEffect.TroopHealth: case ResearchEffect.HealingSpeed: case ResearchEffect.BioDefense: return 3;
                case ResearchEffect.CarryCapacity: case ResearchEffect.StorageCapacity: return 7;
                case ResearchEffect.MarchSpeed: case ResearchEffect.AirAttack: return 8;
                case ResearchEffect.TrainingSpeed: return 2;
                case ResearchEffect.ArmorAttack: return 6;
                case ResearchEffect.EventPoints: return 9;
                default: return 0; // research / production / construction speed: gear
            }
        }

        private void BuildTree(ResearchCategory category)
        {
            for (int i = treeRoot.childCount - 1; i >= 0; i--) Destroy(treeRoot.GetChild(i).gameObject);
            ResearchService research = Game.Research;
            Color accent = Accents[category];

            var defs = new List<ResearchDefinition>();
            foreach (ResearchDefinition d in ResearchCatalog.Definitions) if (d.category == category) defs.Add(d);
            var tiers = new SortedDictionary<int, List<ResearchDefinition>>();
            foreach (ResearchDefinition d in defs)
            {
                if (!tiers.TryGetValue(d.tier, out List<ResearchDefinition> row)) tiers[d.tier] = row = new List<ResearchDefinition>();
                row.Add(d);
            }

            // Layout: one row per tier, nodes spread evenly around the centre line.
            var centres = new Dictionary<string, Vector2>();
            int rowIndex = 0;
            foreach (KeyValuePair<int, List<ResearchDefinition>> row in tiers)
            {
                int n = row.Value.Count;
                float spacing = n <= 1 ? 0f : Mathf.Min(490f, 700f / (n - 1));
                for (int i = 0; i < n; i++)
                    centres[row.Value[i].techId] = new Vector2((i - (n - 1) * 0.5f) * spacing, TreeTop + NodeH * 0.5f + rowIndex * TierPitch);
                rowIndex++;
            }
            treeRoot.sizeDelta = new Vector2(0, Mathf.Max(900f, TreeTop + rowIndex * TierPitch + 120f));

            // Connectors first so the nodes sit on top of them.
            foreach (ResearchDefinition d in defs)
            {
                if (string.IsNullOrEmpty(d.prerequisiteId) || !centres.TryGetValue(d.prerequisiteId, out Vector2 from)) continue;
                Vector2 to = centres[d.techId];
                if (from.y >= to.y) continue;
                bool lit = research.GetLevel(d.prerequisiteId) >= d.prerequisiteLevel;
                Color color = lit ? Color.Lerp(accent, Color.white, 0.45f) : UIColors.WithAlpha(UIColors.Silver, 0.28f);
                float startY = from.y + NodeH * 0.5f + 84f, endY = to.y - NodeH * 0.5f - 8f, midY = (startY + endY) * 0.5f;
                AddLine(new Vector2(from.x, startY), new Vector2(from.x, midY), color);
                if (!Mathf.Approximately(from.x, to.x)) AddLine(new Vector2(from.x, midY), new Vector2(to.x, midY), color);
                AddLine(new Vector2(to.x, midY), new Vector2(to.x, endY), color);
            }

            // A prerequisite from another category shows as a short stub above the node (the detail sheet names it).
            foreach (ResearchDefinition d in defs)
            {
                if (string.IsNullOrEmpty(d.prerequisiteId) || centres.ContainsKey(d.prerequisiteId)) continue;
                Vector2 c = centres[d.techId];
                bool lit = research.GetLevel(d.prerequisiteId) >= d.prerequisiteLevel;
                AddLine(new Vector2(c.x, c.y - NodeH * 0.5f - 70f), new Vector2(c.x, c.y - NodeH * 0.5f - 8f), lit ? Color.Lerp(accent, Color.white, 0.45f) : UIColors.WithAlpha(UIColors.Silver, 0.28f));
            }

            ResearchJobData job = research.Job;
            foreach (ResearchDefinition d in defs) AddNode(d, centres[d.techId], accent, job != null && job.techId == d.techId);
        }

        private void AddLine(Vector2 a, Vector2 b, Color color)
        {
            const float thickness = 6f;
            Image line = MilitaryPanel.NewImage("Line", treeRoot, color);
            line.raycastTarget = false;
            RectTransform r = line.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f);
            Vector2 mid = (a + b) * 0.5f;
            r.anchoredPosition = new Vector2(mid.x, -mid.y);
            r.sizeDelta = new Vector2(Mathf.Abs(b.x - a.x) + (Mathf.Approximately(a.x, b.x) ? thickness : 0f), Mathf.Abs(b.y - a.y) + (Mathf.Approximately(a.y, b.y) ? thickness : 0f));
        }

        private void AddNode(ResearchDefinition d, Vector2 centre, Color accent, bool running)
        {
            ResearchService research = Game.Research;
            int level = research.GetLevel(d.techId);
            bool maxed = level >= d.maxLevel;
            bool locked = !string.IsNullOrEmpty(d.prerequisiteId) && research.GetLevel(d.prerequisiteId) < d.prerequisiteLevel;
            string id = d.techId;

            var nodeObject = new GameObject("Node_" + id, typeof(RectTransform));
            nodeObject.transform.SetParent(treeRoot, false);
            var node = (RectTransform)nodeObject.transform;
            node.anchorMin = node.anchorMax = new Vector2(0.5f, 1f); node.pivot = new Vector2(0.5f, 0.5f);
            node.sizeDelta = new Vector2(NodeW, NodeH);
            node.anchoredPosition = new Vector2(centre.x, -centre.y);

            if (maxed || running || selectedTech == id)
            {
                Image glow = MilitaryPanel.NewImage("Glow", node, selectedTech == id ? Color.white : UIColors.WithAlpha(UIColors.Gold, running ? 1f : 0.7f));
                glow.sprite = HexArt.Glow(); glow.raycastTarget = false;
                MilitaryPanel.Stretch(glow.rectTransform, 0, 0, 0, 0);
                glow.rectTransform.localScale = Vector3.one * 1.14f;
            }

            Image fill = MilitaryPanel.NewImage("Fill", node, locked ? new Color(0.5f, 0.52f, 0.52f, 1f) : Color.white);
            fill.sprite = HexArt.Fill(GlyphFor(d.effect), accent);
            MilitaryPanel.Stretch(fill.rectTransform, 0, 0, 0, 0);
            var button = nodeObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.onClick.AddListener(() => SelectTech(id));

            if (locked)
            {
                Sprite lockSprite = UiIcons.Get("hud_lock");
                if (lockSprite != null)
                {
                    Image icon = MilitaryPanel.NewImage("Lock", node, UIColors.TextSecondary);
                    icon.sprite = lockSprite; icon.raycastTarget = false; icon.preserveAspect = true;
                    icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    icon.rectTransform.sizeDelta = new Vector2(48, 48); icon.rectTransform.anchoredPosition = new Vector2(0, 22);
                }
            }

            // Status chip over the lower edge of the hexagon: "Maksimum" or level/max.
            Image chip = MilitaryPanel.NewImage("Chip", node, UIColors.WithAlpha(UIColors.Background, 0.9f));
            chip.raycastTarget = false;
            chip.rectTransform.anchorMin = chip.rectTransform.anchorMax = chip.rectTransform.pivot = new Vector2(0.5f, 0f);
            chip.rectTransform.sizeDelta = new Vector2(maxed ? 150 : 112, 38); chip.rectTransform.anchoredPosition = new Vector2(0, 28);
            TMP_Text chipText = MilitaryPanel.NewText(chip.transform, maxed ? Loc.T("tech.max") : level + "/" + d.maxLevel, 26, maxed || level > 0 ? UIColors.Gold : UIColors.TextSecondary, TextAlignmentOptions.Center);
            chipText.fontStyle = FontStyles.Bold; chipText.raycastTarget = false;
            MilitaryPanel.Stretch(chipText.rectTransform, 0, 0, 0, 0);

            TMP_Text label = MilitaryPanel.NewText(node, Loc.T(d.nameKey), 28, locked ? UIColors.TextSecondary : UIColors.TextPrimary, TextAlignmentOptions.Top);
            label.raycastTarget = false;
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.sizeDelta = new Vector2(330, 76); label.rectTransform.anchoredPosition = new Vector2(0, -NodeH - 2);

            if (running)
            {
                Image badge = MilitaryPanel.NewImage("Running", node, UIColors.Gold);
                badge.raycastTarget = false;
                badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = badge.rectTransform.pivot = new Vector2(0.9f, 0.88f);
                badge.rectTransform.sizeDelta = new Vector2(46, 46);
                TMP_Text one = MilitaryPanel.NewText(badge.transform, "1", 30, UIColors.Background, TextAlignmentOptions.Center);
                one.fontStyle = FontStyles.Bold; one.raycastTarget = false;
                MilitaryPanel.Stretch(one.rectTransform, 0, 0, 0, 0);
            }
        }

        private void SelectTech(string techId)
        {
            SoundService.PlayUi("ui.click");
            selectedTech = selectedTech == techId ? null : techId;
            if (selected.HasValue) BuildTree(selected.Value);
            BuildSheet();
        }

        /// <summary>Detail sheet above the bottom bar for the tapped technology: effect, cost, time, block reason and the start button.</summary>
        private void BuildSheet()
        {
            if (sheet != null) { Destroy(sheet.gameObject); sheet = null; }
            ResearchDefinition d = selectedTech != null ? ResearchCatalog.Get(selectedTech) : null;
            if (d == null || !selected.HasValue) return;
            ResearchService research = Game.Research;
            int level = research.GetLevel(d.techId);
            ResearchBlockReason reason = research.CanStart(d.techId);

            Image panel = MilitaryPanel.NewImage("Sheet", transform, UIColors.WithAlpha(UIColors.Panel, 0.985f));
            sheet = panel.rectTransform;
            sheet.anchorMin = new Vector2(0, 0); sheet.anchorMax = new Vector2(1, 0); sheet.pivot = new Vector2(0.5f, 0);
            sheet.offsetMin = new Vector2(24, BottomBar + 6); sheet.offsetMax = new Vector2(-24, BottomBar + 6 + 330);
            Image edge = MilitaryPanel.NewImage("Edge", sheet, Accents[selected.Value]);
            edge.raycastTarget = false;
            edge.rectTransform.anchorMin = new Vector2(0, 1); edge.rectTransform.anchorMax = new Vector2(1, 1); edge.rectTransform.pivot = new Vector2(0.5f, 1);
            edge.rectTransform.sizeDelta = new Vector2(0, 6);

            var column = new GameObject("Column", typeof(RectTransform), typeof(VerticalLayoutGroup));
            column.transform.SetParent(sheet, false);
            MilitaryPanel.Stretch((RectTransform)column.transform, 26, 20, 26, 18);
            var layout = column.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8; layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;

            TMP_Text title = MilitaryPanel.NewText(column.transform, "<b>" + Loc.T(d.nameKey) + "</b>   <size=28><color=#D4AF63>" + MilitaryPanel.L("research.level", level, d.maxLevel) + "</color></size>", 38, UIColors.TextPrimary);
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 50;

            var sb = new StringBuilder();
            sb.Append(Loc.T("research.effect." + d.effect.ToString().ToLowerInvariant())).Append(" +").Append(FormatPercent(d.percentPerLevel * level)).Append('%');
            if (level < d.maxLevel) sb.Append("  →  +").Append(FormatPercent(d.percentPerLevel * (level + 1))).Append('%');
            TMP_Text effect = MilitaryPanel.NewText(column.transform, sb.ToString(), 30, UIColors.Success);
            effect.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;

            if (level < d.maxLevel)
            {
                var cost = new StringBuilder();
                foreach (ResourceAmount c in research.NextCost(d.techId)) cost.Append(NumberFormatter.Compact(c.amount)).Append(' ').Append(Loc.T("res." + c.type.ToString().ToLowerInvariant())).Append("   ");
                cost.Append("· ").Append(NumberFormatter.Duration(TimeSpan.FromSeconds(research.NextDurationSeconds(d.techId))));
                TMP_Text costText = MilitaryPanel.NewText(column.transform, cost.ToString(), 28, UIColors.TextSecondary);
                costText.gameObject.AddComponent<LayoutElement>().preferredHeight = 38;
            }

            if (reason == ResearchBlockReason.PrerequisiteMissing || reason == ResearchBlockReason.LabLevelTooLow || reason == ResearchBlockReason.LabMissing)
            {
                ResearchDefinition need = ResearchCatalog.Get(d.prerequisiteId);
                string detail = reason == ResearchBlockReason.PrerequisiteMissing && need != null ? ": " + Loc.T(need.nameKey) + " " + d.prerequisiteLevel
                    : reason == ResearchBlockReason.LabLevelTooLow ? ": " + ResearchCatalog.RequiredLabLevel(level + 1) : "";
                TMP_Text block = MilitaryPanel.NewText(column.transform, "<color=#D94B4B>" + Loc.T("research.block." + reason) + detail + "</color>", 26, UIColors.Danger);
                block.gameObject.AddComponent<LayoutElement>().preferredHeight = 36;
            }

            RectTransform row = MilitaryPanel.NewRow(column.transform, 92);
            string id = d.techId;
            if (level < d.maxLevel)
            {
                Button start = MilitaryPanel.NewButton(row, Loc.T("research.start"), () => StartResearch(id), 0, reason == ResearchBlockReason.None ? UIColors.Success : UIColors.TextSecondary);
                start.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                start.GetComponentInChildren<TMP_Text>().fontSize = 34;
            }
            Button close = MilitaryPanel.NewButton(row, Loc.T("tech.close"), () => { selectedTech = null; BuildTree(selected.Value); BuildSheet(); }, 220, UIColors.MilitaryGreen);
            close.GetComponentInChildren<TMP_Text>().fontSize = 30;
        }

        private static string FormatPercent(float value) => Math.Abs(value - Mathf.Round(value)) < 0.001f ? ((int)Mathf.Round(value)).ToString() : LocaleFormat.Decimal(value, "0.#", Loc.Current);

        private void StartResearch(string techId)
        {
            ResearchBlockReason reason = Game.Research.Start(techId);
            if (reason != ResearchBlockReason.None) { ToastView.Warn(Loc.T("research.block." + reason)); return; }
            SoundService.PlayUi("research.start");
            selectedTech = null;
            RebuildAll();
            ActionDone?.Invoke();
        }

        // ------------------------------------------------------------------ running research

        private void BuildQueue()
        {
            for (int i = queueHolder.childCount - 1; i >= 0; i--) Destroy(queueHolder.GetChild(i).gameObject);
            timerText = null; jobNameText = null; barFill = null;
            ResearchService research = Game.Research;
            RectTransform card = MilitaryPanel.NewCard(queueHolder, 160);
            MilitaryPanel.Stretch(card, 0, 0, 0, 0);

            if (research.Queue.Count > 0)
            {
                var queued = new StringBuilder(Loc.T("research.queue.title") + ": ");
                foreach (ResearchJobData entry in research.Queue)
                {
                    ResearchDefinition qd = ResearchCatalog.Get(entry.techId);
                    queued.Append(Loc.T(qd != null ? qd.nameKey : entry.techId)).Append(" → Sv.").Append(entry.targetLevel).Append("   ");
                }
                MilitaryPanel.NewText(queueHolder, queued.ToString(), 22, UIColors.Gold);
            }

            if (!research.HasJob)
            {
                Image mini = MilitaryPanel.NewImage("Mini", card, new Color(0.35f, 0.38f, 0.38f, 1f));
                mini.sprite = HexArt.Fill(10, Color.gray);
                var miniLayout = mini.gameObject.AddComponent<LayoutElement>();
                miniLayout.preferredWidth = 90; miniLayout.preferredHeight = 104;
                var column0 = new GameObject("Idle", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
                column0.transform.SetParent(card, false);
                column0.GetComponent<LayoutElement>().flexibleWidth = 1;
                var vl = column0.GetComponent<VerticalLayoutGroup>();
                vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false; vl.childAlignment = TextAnchor.MiddleLeft; vl.padding = new RectOffset(14, 0, 0, 0);
                MilitaryPanel.NewText(column0.transform, "<b>" + Loc.T("tech.idle") + "</b>", 36, UIColors.TextPrimary).gameObject.AddComponent<LayoutElement>().preferredHeight = 46;
                MilitaryPanel.NewText(column0.transform, Loc.T("tech.idle.hint"), 24, UIColors.TextSecondary).gameObject.AddComponent<LayoutElement>().preferredHeight = 34;
                return;
            }

            ResearchDefinition def = ResearchCatalog.Get(research.Job.techId);
            Image icon = MilitaryPanel.NewImage("Mini", card, Color.white);
            icon.sprite = HexArt.Fill(def != null ? (int)def.category : 0, def != null ? Accents[def.category] : Color.gray);
            var iconLayout = icon.gameObject.AddComponent<LayoutElement>();
            iconLayout.preferredWidth = 90; iconLayout.preferredHeight = 104;

            var column = new GameObject("Job", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            column.transform.SetParent(card, false);
            column.GetComponent<LayoutElement>().flexibleWidth = 1;
            var layout = column.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 4; layout.padding = new RectOffset(14, 0, 0, 0);
            layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandHeight = false; layout.childAlignment = TextAnchor.MiddleLeft;

            jobNameText = MilitaryPanel.NewText(column.transform, "", 26, UIColors.TextSecondary);
            jobNameText.gameObject.AddComponent<LayoutElement>().preferredHeight = 34;
            timerText = MilitaryPanel.NewText(column.transform, "", 42, UIColors.Gold);
            timerText.fontStyle = FontStyles.Bold;
            timerText.gameObject.AddComponent<LayoutElement>().preferredHeight = 52;
            Image barBg = MilitaryPanel.NewImage("Bar", column.transform, UIColors.WithAlpha(UIColors.Silver, 0.2f));
            barBg.gameObject.AddComponent<LayoutElement>().preferredHeight = 16;
            Image fill = MilitaryPanel.NewImage("Fill", barBg.transform, UIColors.Gold);
            barFill = fill.rectTransform;
            barFill.anchorMin = Vector2.zero; barFill.anchorMax = new Vector2(0, 1);
            barFill.offsetMin = barFill.offsetMax = Vector2.zero;

            Button speed = MilitaryPanel.NewButton(card, research.GetInstantFinishCost() + " " + Loc.T("res.diamonds"), () =>
            {
                if (!Game.Research.TryInstantFinish()) ToastView.Warn(Loc.T("research.block.CannotAfford"));
                RebuildAll(); ActionDone?.Invoke();
            }, 190, UIColors.Info);
            speed.GetComponentInChildren<TMP_Text>().fontSize = 26;
            Button cancel = MilitaryPanel.NewButton(card, "X", () => { Game.Research.Cancel(); RebuildAll(); ActionDone?.Invoke(); }, 76, UIColors.Danger);
            cancel.GetComponentInChildren<TMP_Text>().fontSize = 34;
            UpdateQueueValues();
        }

        private void UpdateQueueValues()
        {
            ResearchService research = Game.Research;
            if (!research.HasJob || timerText == null) return;
            ResearchDefinition def = ResearchCatalog.Get(research.Job.techId);
            long remaining = research.RemainingSeconds;
            long total = Math.Max(1, research.Job.endUtc - research.Job.startUtc);
            jobNameText.text = def != null ? Loc.T(def.nameKey) + " → " + MilitaryPanel.L("research.level", research.Job.targetLevel, def.maxLevel) : research.Job.techId;
            timerText.text = NumberFormatter.Duration(TimeSpan.FromSeconds(remaining));
            barFill.anchorMax = new Vector2(Mathf.Clamp01(1f - remaining / (float)total), 1);
        }

        // ------------------------------------------------------------------ boost summary

        private void ToggleInfo()
        {
            if (infoOverlay != null) { Destroy(infoOverlay.gameObject); infoOverlay = null; return; }
            Image dim = MilitaryPanel.NewImage("InfoOverlay", transform, UIColors.WithAlpha(UIColors.Background, 0.99f));
            infoOverlay = dim.rectTransform;
            MilitaryPanel.Stretch(infoOverlay, 0, 0, 0, 0);
            var column = new GameObject("Column", typeof(RectTransform), typeof(VerticalLayoutGroup));
            column.transform.SetParent(infoOverlay, false);
            var rect = (RectTransform)column.transform;
            MilitaryPanel.Stretch(rect, 40, 160, 40, 220);
            var layout = column.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8; layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            TMP_Text head = MilitaryPanel.NewText(rect, Loc.T("tech.info"), 52, UIColors.Gold, TextAlignmentOptions.MidlineLeft);
            head.fontStyle = FontStyles.Bold;
            head.gameObject.AddComponent<LayoutElement>().preferredHeight = 80;

            int shown = 0;
            foreach (ResearchEffect effect in Enum.GetValues(typeof(ResearchEffect)))
            {
                double bonus = Game.Research.GetBonusPercent(effect);
                if (bonus <= 0.0001) continue;
                RectTransform row = MilitaryPanel.NewRow(rect, 64);
                TMP_Text label = MilitaryPanel.NewText(row, Loc.T("research.effect." + effect.ToString().ToLowerInvariant()), 32, UIColors.TextPrimary);
                label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                TMP_Text value = MilitaryPanel.NewText(row, "+" + FormatPercent((float)bonus) + "%", 32, UIColors.Success, TextAlignmentOptions.MidlineRight);
                value.gameObject.AddComponent<LayoutElement>().preferredWidth = 200;
                shown++;
            }
            if (shown == 0)
            {
                TMP_Text none = MilitaryPanel.NewText(rect, Loc.T("tech.info.none"), 30, UIColors.TextSecondary);
                none.gameObject.AddComponent<LayoutElement>().preferredHeight = 60;
            }
            Button close = MilitaryPanel.NewButton(infoOverlay, Loc.T("tech.close"), ToggleInfo, 0, UIColors.MilitaryGreen);
            var cr = (RectTransform)close.transform;
            cr.anchorMin = new Vector2(0, 0); cr.anchorMax = new Vector2(1, 0); cr.pivot = new Vector2(0.5f, 0);
            cr.offsetMin = new Vector2(40, 60); cr.offsetMax = new Vector2(-40, 170);
        }
    }
}
