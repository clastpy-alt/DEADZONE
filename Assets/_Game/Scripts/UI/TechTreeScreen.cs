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
            new KeyValuePair<ResearchCategory, Vector2Int>(ResearchCategory.AllianceCompetition, new Vector2Int(0, 6))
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
            { ResearchCategory.AllianceCompetition, new Color32(0x3A, 0xA8, 0xA0, 255) }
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
        private RectTransform gridRoot, listRoot, queueHolder, infoOverlay;
        private TMP_Text titleText, subtitleText, labText, powerText;
        private TMP_Text timerText, jobNameText;
        private RectTransform barFill;
        private ResearchCategory? selected;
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

            BuildScroll();
            BuildTopBar();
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

        private void BuildScroll()
        {
            var scrollObject = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
            scrollObject.transform.SetParent(transform, false);
            var scrollRect = (RectTransform)scrollObject.transform;
            scrollRect.anchorMin = Vector2.zero; scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(0, BottomBar); scrollRect.offsetMax = new Vector2(0, -TopBar);

            var viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            viewportObject.transform.SetParent(scrollRect, false);
            var viewport = (RectTransform)viewportObject.transform;
            MilitaryPanel.Stretch(viewport, 0, 0, 0, 0);
            viewportObject.GetComponent<Image>().color = new Color(0, 0, 0, 0);

            gridRoot = NewContent("Grid", viewport, FirstRow + 6 * RowStep + HexH * 0.5f + 40f);

            var listObject = new GameObject("List", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            listObject.transform.SetParent(viewport, false);
            listRoot = (RectTransform)listObject.transform;
            listRoot.anchorMin = new Vector2(0, 1); listRoot.anchorMax = new Vector2(1, 1); listRoot.pivot = new Vector2(0.5f, 1);
            listRoot.offsetMin = listRoot.offsetMax = Vector2.zero;
            var column = listObject.GetComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(32, 32, 16, 40);
            column.spacing = 14;
            column.childControlWidth = true; column.childControlHeight = true;
            column.childForceExpandWidth = true; column.childForceExpandHeight = false;
            listObject.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            listObject.SetActive(false);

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
            RebuildAll();
        }

        private void OnBack()
        {
            if (selected.HasValue) BackToGrid();
            else Closed?.Invoke();
        }

        private void RebuildAll()
        {
            if (!Game.IsInitialized) return;
            stateKey = StateKey();
            bool list = selected.HasValue;
            gridRoot.gameObject.SetActive(!list);
            listRoot.gameObject.SetActive(list);
            scroll.content = list ? listRoot : gridRoot;
            scroll.verticalNormalizedPosition = 1f;
            if (list) BuildList(selected.Value); else BuildGrid();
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
            if (StateKey() != stateKey) { RebuildAll(); return; }
            UpdateQueueValues();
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

        // ------------------------------------------------------------------ category list

        private void BuildList(ResearchCategory category)
        {
            for (int i = listRoot.childCount - 1; i >= 0; i--) Destroy(listRoot.GetChild(i).gameObject);
            ResearchService research = Game.Research;
            Color accent = Accents[category];
            foreach (ResearchDefinition d in ResearchCatalog.Definitions)
            {
                if (d.category != category) continue;
                int level = research.GetLevel(d.techId);
                ResearchBlockReason reason = research.CanStart(d.techId);
                string id = d.techId;

                RectTransform card = MilitaryPanel.NewCard(listRoot, 250);
                Image bar = MilitaryPanel.NewImage("Accent", card, accent);
                bar.gameObject.AddComponent<LayoutElement>().preferredWidth = 10;

                var column = new GameObject("Info", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
                column.transform.SetParent(card, false);
                column.GetComponent<LayoutElement>().flexibleWidth = 1;
                var layout = column.GetComponent<VerticalLayoutGroup>();
                layout.spacing = 6; layout.padding = new RectOffset(10, 0, 0, 0);
                layout.childControlWidth = true; layout.childControlHeight = true;
                layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
                layout.childAlignment = TextAnchor.MiddleLeft;

                TMP_Text name = MilitaryPanel.NewText(column.transform, "<b>" + Loc.T(d.nameKey) + "</b>   <size=26><color=#D4AF63>" + MilitaryPanel.L("research.level", level, d.maxLevel) + "</color></size>", 34, UIColors.TextPrimary);
                name.gameObject.AddComponent<LayoutElement>().preferredHeight = 44;

                RectTransform pips = MilitaryPanel.NewRow(column.transform, 14);
                pips.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
                pips.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
                for (int i = 0; i < d.maxLevel; i++)
                {
                    Image pip = MilitaryPanel.NewImage("Pip", pips, i < level ? UIColors.Gold : UIColors.WithAlpha(UIColors.Silver, 0.25f));
                    var pe = pip.gameObject.AddComponent<LayoutElement>();
                    pe.preferredWidth = 46; pe.preferredHeight = 12;
                }

                var sb = new StringBuilder();
                sb.Append(Loc.T("research.effect." + d.effect.ToString().ToLowerInvariant())).Append(" +").Append(FormatPercent(d.percentPerLevel * level)).Append('%');
                if (level < d.maxLevel)
                {
                    sb.Append("  →  +").Append(FormatPercent(d.percentPerLevel * (level + 1))).Append("%\n");
                    foreach (ResourceAmount c in research.NextCost(id)) sb.Append(NumberFormatter.Compact(c.amount)).Append(' ').Append(Loc.T("res." + c.type.ToString().ToLowerInvariant())).Append("  ");
                    sb.Append("· ").Append(NumberFormatter.Duration(TimeSpan.FromSeconds(research.NextDurationSeconds(id))));
                }
                if (reason == ResearchBlockReason.PrerequisiteMissing || reason == ResearchBlockReason.LabLevelTooLow || reason == ResearchBlockReason.LabMissing)
                {
                    ResearchDefinition need = ResearchCatalog.Get(d.prerequisiteId);
                    string detail = reason == ResearchBlockReason.PrerequisiteMissing && need != null ? ": " + Loc.T(need.nameKey) + " " + d.prerequisiteLevel
                        : reason == ResearchBlockReason.LabLevelTooLow ? ": " + ResearchCatalog.RequiredLabLevel(level + 1) : "";
                    sb.Append("\n<color=#D94B4B>").Append(Loc.T("research.block." + reason)).Append(detail).Append("</color>");
                }
                TMP_Text info = MilitaryPanel.NewText(column.transform, "<size=24><color=#C9D2DA>" + sb + "</color></size>", 24, UIColors.TextSecondary);
                info.gameObject.AddComponent<LayoutElement>().preferredHeight = 110;

                if (level < d.maxLevel)
                {
                    Button start = MilitaryPanel.NewButton(card, Loc.T("research.start"), () => StartResearch(id), 190, reason == ResearchBlockReason.None ? UIColors.Success : UIColors.TextSecondary);
                    start.GetComponentInChildren<TMP_Text>().fontSize = 30;
                }
            }
        }

        private static string FormatPercent(float value) => Math.Abs(value - Mathf.Round(value)) < 0.001f ? ((int)Mathf.Round(value)).ToString() : value.ToString("0.#");

        private void StartResearch(string techId)
        {
            ResearchBlockReason reason = Game.Research.Start(techId);
            if (reason != ResearchBlockReason.None) { ToastView.Show(Loc.T("research.block." + reason)); return; }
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
                if (!Game.Research.TryInstantFinish()) ToastView.Show(Loc.T("research.block.CannotAfford"));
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
