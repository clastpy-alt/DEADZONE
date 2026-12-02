using System;
using System.Collections.Generic;
using System.Text;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Visuals;
using Deadzone.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// The world tab as a full-screen map: the 3D diorama fills the screen, every revealed location carries a level badge pinned onto the
    /// model, a slim bar sits on top and a collapsible search sheet at the bottom (kind tabs, nearest matches, minimum level, "Ara").
    /// Selecting a location shows its card with the "send army" button. Display and forwarding only: WorldMap/MarchService own the rules.
    /// </summary>
    public sealed class WorldMapScreen : MonoBehaviour
    {
        private static readonly WorldNodeKind[] SearchKinds =
            { WorldNodeKind.ResourceNode, WorldNodeKind.Forest, WorldNodeKind.OilField, WorldNodeKind.ZombieHorde, WorldNodeKind.MutantBoss };

        private sealed class Badge
        {
            public string nodeId;            // null = the player base
            public Vector3 position;
            public RectTransform rect;
            public Image background;
            public TMP_Text level;
            public RectTransform pill;
        }

        public event Action Closed, MarchesRequested, ActionDone;
        public event Action<string> SelectionChanged;

        public WorldMapView View => view;
        public string SelectedId => selectedId;
        public int BadgeCount => badges.Count;
        public string PositionChipText => positionChip != null ? positionChip.text : string.Empty;
        public string OperationsText => opsText != null ? opsText.text : string.Empty;
        public bool HasMiniMap => miniTexture != null;
        public Texture2D MiniMapTexture => miniTexture;

        private WorldMapView view;
        private RectTransform badgeLayer;
        private readonly List<Badge> badges = new List<Badge>();
        private string badgeKey;
        private TMP_Text titleText, handleText, levelText, positionChip, opsText;
        private RawImage miniMap;
        private Texture2D miniTexture;
        private float chipTimer, miniTimer;
        private RectTransform body, detailHolder, cardsRow;
        private readonly List<Button> tabButtons = new List<Button>();
        private readonly List<TMP_Text> tabTexts = new List<TMP_Text>();
        private Slider slider;
        private WorldNodeKind kind = WorldNodeKind.Forest;
        private int minLevel = 1;
        private int searchIndex = -1;
        private string selectedId;
        private bool collapsed;
        private float infoTimer;

        // ------------------------------------------------------------------ creation

        /// <summary>Builds the screen under a parent (stretched). Returns null when the 3D view cannot be created so the caller can use the old tab.</summary>
        public static WorldMapScreen Create(Transform parent)
        {
            var go = new GameObject("WorldMapScreen", typeof(RectTransform), typeof(WorldMapScreen));
            go.transform.SetParent(parent, false);
            MilitaryPanel.Stretch((RectTransform)go.transform, 0, 0, 0, 0);
            var screen = go.GetComponent<WorldMapScreen>();
            WorldMapView view = WorldMapView.Create(go.transform, true);
            if (view == null) { Destroy(go); return null; }
            screen.view = view;
            view.NodeTapped += id => screen.Select(id, false);
            view.EmptyTapped += () => screen.Select(null, false);
            screen.Build();
            return screen;
        }

        private void Build()
        {
            var layer = new GameObject("Badges", typeof(RectTransform));
            layer.transform.SetParent(transform, false);
            badgeLayer = (RectTransform)layer.transform;
            MilitaryPanel.Stretch(badgeLayer, 0, 0, 0, 0);

            BuildTopBar();
            BuildSheet();
        }

        private void BuildTopBar()
        {
            Image bar = MilitaryPanel.NewImage("TopBar", transform, UIColors.WithAlpha(UIColors.Background, 0.88f));
            RectTransform r = bar.rectTransform;
            r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1);
            r.sizeDelta = new Vector2(0, 150); r.anchoredPosition = Vector2.zero;

            titleText = MilitaryPanel.NewText(r, "", 40, UIColors.Gold, TextAlignmentOptions.MidlineLeft);
            titleText.raycastTarget = false;
            MilitaryPanel.Stretch(titleText.rectTransform, 32, 30, 400, 0);

            Button close = MilitaryPanel.NewButton(r, "X", () => Closed?.Invoke(), 0, UIColors.Danger);
            Place(close, new Vector2(1, 0.5f), new Vector2(-24, -14), new Vector2(104, 104));
            Button marches = MilitaryPanel.NewButton(r, Loc.T("world.marches"), () => MarchesRequested?.Invoke(), 0, UIColors.MilitaryGreen);
            Place(marches, new Vector2(1, 0.5f), new Vector2(-144, -14), new Vector2(230, 104));
            marches.GetComponentInChildren<TMP_Text>().fontSize = 26;

            Image chip = MilitaryPanel.NewImage("PositionChip", transform, UIColors.WithAlpha(UIColors.Panel, 0.92f));
            var chipRect = chip.rectTransform;
            chipRect.anchorMin = chipRect.anchorMax = new Vector2(0, 1);
            chipRect.pivot = new Vector2(0, 1);
            chipRect.sizeDelta = new Vector2(470, 54);
            chipRect.anchoredPosition = new Vector2(24, -166);
            positionChip = MilitaryPanel.NewText(chipRect, "", 24, UIColors.Silver, TextAlignmentOptions.MidlineLeft);
            positionChip.raycastTarget = false;
            MilitaryPanel.Stretch(positionChip.rectTransform, 12f, 4f, 12f, 4f);
            RefreshPositionChip();

            Image mapFrame = MilitaryPanel.NewImage("MiniMapFrame", transform, UIColors.WithAlpha(UIColors.Background, 0.94f));
            var frameRect = mapFrame.rectTransform;
            frameRect.anchorMin = frameRect.anchorMax = new Vector2(0, 1);
            frameRect.pivot = new Vector2(0, 1);
            frameRect.sizeDelta = new Vector2(190, 190);
            frameRect.anchoredPosition = new Vector2(24, -232);
            var mapObject = new GameObject("MiniMap", typeof(RectTransform), typeof(RawImage));
            mapObject.transform.SetParent(frameRect, false);
            miniMap = mapObject.GetComponent<RawImage>();
            miniMap.raycastTarget = false;
            var mapRect = miniMap.rectTransform;
            mapRect.anchorMin = Vector2.zero; mapRect.anchorMax = Vector2.one;
            mapRect.offsetMin = new Vector2(6, 6); mapRect.offsetMax = new Vector2(-6, -6);
            RefreshMiniMap();

            Image opsPanel = MilitaryPanel.NewImage("Operations", transform, UIColors.WithAlpha(UIColors.Background, 0.9f));
            var opsRect = opsPanel.rectTransform;
            opsRect.anchorMin = opsRect.anchorMax = new Vector2(0, 1);
            opsRect.pivot = new Vector2(0, 1);
            opsRect.sizeDelta = new Vector2(620, 92);
            opsRect.anchoredPosition = new Vector2(24, -434);
            opsText = MilitaryPanel.NewText(opsRect, "", 22, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft);
            opsText.raycastTarget = false;
            MilitaryPanel.Stretch(opsText.rectTransform, 10f, 4f, 10f, 4f);
        }

        private void Update()
        {
            chipTimer -= Time.unscaledDeltaTime;
            if (chipTimer <= 0f)
            {
                chipTimer = 0.2f;
                RefreshPositionChip();
            }
            miniTimer -= Time.unscaledDeltaTime;
            if (miniTimer <= 0f)
            {
                miniTimer = 1f;
                RefreshMiniMap();
            }
        }

        private void RefreshMiniMap()
        {
            if (miniMap == null) return;
            int radius = Deadzone.Core.Game.IsInitialized ? Deadzone.Core.Game.Marches.ExploredRadius : WorldMap.StartRadius;
            Texture2D next = WorldMiniMap.Create(radius, selectedId);
            miniMap.texture = next;
            if (miniTexture != null) Destroy(miniTexture);
            miniTexture = next;
        }

        private void OnDestroy()
        {
            if (miniTexture != null) Destroy(miniTexture);
        }

        private void RefreshPositionChip()
        {
            if (positionChip == null || view == null) return;
            Vector2 focus = view.Focus;
            int x = Mathf.Clamp(Mathf.FloorToInt(focus.x), 0, WorldMap.Size - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(focus.y), 0, WorldMap.Size - 1);
            // The 32×32 home map is always Survivor Outskirts; convert to the large-world tile first rather than
            // feeding home coordinates into WorldRegions.BiomeAt (which painted the base as Desert Badlands).
            WorldBiome biome = WorldGrid.TryHomeToWorld(x, y, out Vector2Int world)
                ? WorldRegions.BiomeAt(world.x, world.y)
                : WorldBiome.SurvivorOutskirts;
            positionChip.text = MilitaryPanel.L("world.hud.position", x, y, Loc.T(WorldRegions.KeyOf(biome)));
        }

        private static void Place(Button b, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var r = (RectTransform)b.transform;
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.sizeDelta = size;
            r.anchoredPosition = position;
        }

        private void BuildSheet()
        {
            var sheetObject = new GameObject("Sheet", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            sheetObject.transform.SetParent(transform, false);
            var sheet = (RectTransform)sheetObject.transform;
            sheet.anchorMin = new Vector2(0, 0); sheet.anchorMax = new Vector2(1, 0); sheet.pivot = new Vector2(0.5f, 0);
            sheet.offsetMin = sheet.offsetMax = Vector2.zero;
            sheetObject.GetComponent<Image>().color = UIColors.WithAlpha(UIColors.Background, 0.95f);
            var column = sheetObject.GetComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(24, 24, 10, 28);
            column.spacing = 12;
            column.childControlWidth = true; column.childControlHeight = true;
            column.childForceExpandWidth = true; column.childForceExpandHeight = false;
            sheetObject.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Collapse handle.
            RectTransform handleRow = MilitaryPanel.NewRow(sheet, 88);
            Button handle = MilitaryPanel.NewButton(handleRow, "", () => { collapsed = !collapsed; body.gameObject.SetActive(!collapsed); RefreshTexts(); }, 0, UIColors.WithAlpha(UIColors.Panel, 0.9f));
            handle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            handleText = handle.GetComponentInChildren<TMP_Text>();
            handleText.fontSize = 28;
            handleText.color = UIColors.Gold;

            var bodyObject = new GameObject("Body", typeof(RectTransform), typeof(VerticalLayoutGroup));
            bodyObject.transform.SetParent(sheet, false);
            body = (RectTransform)bodyObject.transform;
            var bodyColumn = bodyObject.GetComponent<VerticalLayoutGroup>();
            bodyColumn.spacing = 12;
            bodyColumn.childControlWidth = true; bodyColumn.childControlHeight = true;
            bodyColumn.childForceExpandWidth = true; bodyColumn.childForceExpandHeight = false;

            var detailObject = new GameObject("Detail", typeof(RectTransform), typeof(VerticalLayoutGroup));
            detailObject.transform.SetParent(body, false);
            detailHolder = (RectTransform)detailObject.transform;
            var detailColumn = detailObject.GetComponent<VerticalLayoutGroup>();
            detailColumn.childControlWidth = true; detailColumn.childControlHeight = true;
            detailColumn.childForceExpandWidth = true; detailColumn.childForceExpandHeight = false;

            RectTransform tabs = MilitaryPanel.NewRow(body, 84);
            foreach (WorldNodeKind k in SearchKinds)
            {
                WorldNodeKind captured = k;
                Button b = MilitaryPanel.NewButton(tabs, "", () => { kind = captured; searchIndex = -1; RefreshAll(); }, 0, UIColors.MilitaryGreen);
                b.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                TMP_Text t = b.GetComponentInChildren<TMP_Text>();
                t.fontSize = 22;
                tabButtons.Add(b);
                tabTexts.Add(t);
            }

            cardsRow = MilitaryPanel.NewRow(body, 190);

            RectTransform levelRow = MilitaryPanel.NewRow(body, 90);
            levelText = MilitaryPanel.NewText(levelRow, "", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft);
            levelText.gameObject.AddComponent<LayoutElement>().preferredWidth = 250;
            Button minus = MilitaryPanel.NewButton(levelRow, "-", () => SetMinLevel(minLevel - 1), 90, UIColors.Panel);
            slider = BuildSlider(levelRow);
            Button plus = MilitaryPanel.NewButton(levelRow, "+", () => SetMinLevel(minLevel + 1), 90, UIColors.Panel);
            minus.GetComponentInChildren<TMP_Text>().fontSize = 44;
            plus.GetComponentInChildren<TMP_Text>().fontSize = 44;

            RectTransform searchRow = MilitaryPanel.NewRow(body, 110);
            Button search = MilitaryPanel.NewButton(searchRow, Loc.T("world.search.go"), RunSearch, 0, UIColors.Gold);
            search.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            search.GetComponentInChildren<TMP_Text>().fontSize = 40;
            search.GetComponentInChildren<TMP_Text>().color = UIColors.Background;
            search.GetComponentInChildren<TMP_Text>().gameObject.name = "Label";

            // Floating controls sit on the top edge of the sheet, so they follow it when it collapses.
            Button home = MilitaryPanel.NewButton(sheet, Loc.T("world.node.playerbase"), () => view.ToggleBaseOverview(), 0, UIColors.WithAlpha(UIColors.Background, 0.9f));
            Float(home, new Vector2(0, 1), new Vector2(24, 16), new Vector2(200, 96));
            home.GetComponentInChildren<TMP_Text>().color = UIColors.Gold;
            home.GetComponentInChildren<TMP_Text>().fontSize = 36;
            home.GetComponentInChildren<TMP_Text>().gameObject.name = "Label";
            Button zoomIn = MilitaryPanel.NewButton(sheet, "+", () => view.ZoomBy(0.78f), 0, UIColors.WithAlpha(UIColors.Background, 0.9f));
            Float(zoomIn, new Vector2(1, 1), new Vector2(-24, 128), new Vector2(96, 96));
            Button zoomOut = MilitaryPanel.NewButton(sheet, "-", () => view.ZoomBy(1.28f), 0, UIColors.WithAlpha(UIColors.Background, 0.9f));
            Float(zoomOut, new Vector2(1, 1), new Vector2(-24, 16), new Vector2(96, 96));
            foreach (Button b in new[] { zoomIn, zoomOut }) { b.GetComponentInChildren<TMP_Text>().fontSize = 48; b.GetComponentInChildren<TMP_Text>().color = UIColors.Gold; }
        }

        private static void Float(Button b, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var r = (RectTransform)b.transform;
            b.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = new Vector2(anchor.x, 0);
            r.sizeDelta = size;
            r.anchoredPosition = position;
        }

        private Slider BuildSlider(Transform parent)
        {
            var go = new GameObject("LevelSlider", typeof(RectTransform), typeof(Slider), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().flexibleWidth = 1;

            Image track = MilitaryPanel.NewImage("Track", go.transform, UIColors.Panel);
            track.rectTransform.anchorMin = new Vector2(0, 0.5f); track.rectTransform.anchorMax = new Vector2(1, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(0, 22);

            var fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(go.transform, false);
            fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f);
            fillArea.offsetMin = new Vector2(0, -11); fillArea.offsetMax = new Vector2(0, 11);
            Image fill = MilitaryPanel.NewImage("Fill", fillArea, UIColors.Gold);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0, 1);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            var slideArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            slideArea.SetParent(go.transform, false);
            MilitaryPanel.Stretch(slideArea, 22, 0, 22, 0);
            Image handle = MilitaryPanel.NewImage("Handle", slideArea, UIColors.TextPrimary);
            handle.rectTransform.sizeDelta = new Vector2(44, 64);

            var s = go.GetComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.wholeNumbers = true;
            s.minValue = 1;
            s.maxValue = Mathf.Max(2, MaxNodeLevel());
            s.value = 1;
            s.onValueChanged.AddListener(v => { if ((int)v != minLevel) SetMinLevel((int)v); });
            return s;
        }

        private static int MaxNodeLevel()
        {
            int max = 1;
            foreach (WorldNode n in WorldMap.Nodes) if (n.level > max) max = n.level;
            return max;
        }

        // ------------------------------------------------------------------ show / refresh

        public void Show(string selected)
        {
            gameObject.SetActive(true);
            selectedId = Visible(WorldMap.Get(selected)) ? selected : null;
            RefreshAll();
        }

        public void Hide() => gameObject.SetActive(false);

        private static bool Visible(WorldNode node) => node != null && node.kind != WorldNodeKind.PlayerBase && Game.IsInitialized && WorldMap.IsVisible(node.x, node.y, Game.Marches.ExploredRadius);

        private void RefreshAll()
        {
            if (!Game.IsInitialized || view == null) return;
            MarchService marches = Game.Marches;
            view.Sync(marches.ExploredRadius, selectedId, n => marches.IsCleared(n), n => marches.GetRemaining(n) <= 0);
            RebuildBadges(marches.ExploredRadius);
            RefreshTexts();
            RefreshMiniMap();
            RebuildCards();
            RebuildDetail();
        }

        private void RefreshTexts()
        {
            if (!Game.IsInitialized) return;
            MarchService marches = Game.Marches;
            titleText.text = Loc.T("world.title") + "\n<size=24><color=#8C97A3>" + MilitaryPanel.L("world.radius", marches.ExploredRadius) + "  ·  " + Loc.T("world.marches") + " " + marches.Marches.Count + "/" + marches.MaxMarches + "</color></size>";
            int found = Matches().Count;
            handleText.text = Loc.T("world.search.title") + "  ·  " + MilitaryPanel.L("world.search.found", found) + "   " + (collapsed ? "^" : "v");
            if (opsText != null)
            {
                string shield = Game.Shield != null && Game.Shield.IsActive
                    ? MilitaryPanel.L("world.ops.shield.active", NumberFormatter.Duration(TimeSpan.FromSeconds(Game.Shield.RemainingSeconds)))
                    : Loc.T("world.ops.shield.none");
                string scouts = Game.Scouts != null
                    ? MilitaryPanel.L("world.ops.scouts", Game.Scouts.Reports.Count, WorldScoutService.MaxScouts)
                    : string.Empty;
                string baseTile = Game.Relocation != null
                    ? MilitaryPanel.L("world.ops.base", Game.Relocation.BaseTile.x + ":" + Game.Relocation.BaseTile.y)
                    : string.Empty;
                opsText.text = shield + "\n" + scouts + "  ·  " + baseTile;
            }
            levelText.text = MilitaryPanel.L("world.search.minlevel", minLevel);
            if (slider != null && (int)slider.value != minLevel) slider.SetValueWithoutNotify(minLevel);
            for (int i = 0; i < tabButtons.Count; i++)
            {
                tabTexts[i].text = Loc.T("world.node." + SearchKinds[i].ToString().ToLowerInvariant());
                tabButtons[i].GetComponent<Image>().color = SearchKinds[i] == kind ? UIColors.Gold : UIColors.MilitaryGreen;
                tabTexts[i].color = SearchKinds[i] == kind ? UIColors.Background : UIColors.TextPrimary;
            }
        }

        private void SetMinLevel(int value)
        {
            minLevel = Mathf.Clamp(value, 1, (int)slider.maxValue);
            searchIndex = -1;
            RefreshTexts();
            RebuildCards();
        }

        private List<WorldNode> Matches()
        {
            List<WorldNode> list = WorldMap.Search(kind, Game.Marches.ExploredRadius);
            list.RemoveAll(n => n.level < minLevel);
            return list;
        }

        // ------------------------------------------------------------------ search sheet

        private void RebuildCards()
        {
            for (int i = cardsRow.childCount - 1; i >= 0; i--) Destroy(cardsRow.GetChild(i).gameObject);
            List<WorldNode> matches = Matches();
            if (matches.Count == 0)
            {
                TMP_Text none = MilitaryPanel.NewText(cardsRow, Loc.T("world.search.none"), 26, UIColors.TextSecondary, TextAlignmentOptions.Center);
                none.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                return;
            }
            for (int i = 0; i < Mathf.Min(4, matches.Count); i++)
            {
                WorldNode node = matches[i];
                string id = node.id;
                string label = "<b>" + Loc.T("world.node." + node.kind.ToString().ToLowerInvariant()) + "</b>\n<size=26>" + MilitaryPanel.L("world.level", node.level)
                    + "</size>\n<size=22><color=#C9D2DA>" + MilitaryPanel.L("world.search.distance", WorldMap.Distance(node.x, node.y)) + "</color></size>";
                Color tint = Color.Lerp(MilitaryPanel.KindColor(node.kind), UIColors.Background, 0.55f);
                Button card = MilitaryPanel.NewButton(cardsRow, label, () => Select(id, true), 0, id == selectedId ? Color.Lerp(tint, UIColors.Gold, 0.5f) : tint);
                card.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                card.GetComponentInChildren<TMP_Text>().fontSize = 28;
            }
        }

        private void RunSearch()
        {
            List<WorldNode> matches = Matches();
            if (matches.Count == 0) { ToastView.Show(Loc.T("world.search.none")); return; }
            searchIndex = (searchIndex + 1) % matches.Count;
            Select(matches[searchIndex].id, true);
        }

        /// <summary>Selects a location (null clears). focus flies the camera to it and zooms in on its model.</summary>
        public void Select(string id, bool focus)
        {
            WorldNode node = WorldMap.Get(id);
            selectedId = Visible(node) ? id : null;
            if (selectedId != null && focus) view.FocusOn(selectedId, true);
            if (selectedId != null && node.kind != kind && Array.IndexOf(SearchKinds, node.kind) >= 0) kind = node.kind;
            SelectionChanged?.Invoke(selectedId);
            RefreshAll();
        }

        private void RebuildDetail()
        {
            for (int i = detailHolder.childCount - 1; i >= 0; i--) Destroy(detailHolder.GetChild(i).gameObject);
            WorldNode node = WorldMap.Get(selectedId);
            detailHolder.gameObject.SetActive(node != null);
            if (node == null) return;

            MarchService marches = Game.Marches;
            var sb = new StringBuilder();
            sb.Append("<b>").Append(Loc.T("world.node." + node.kind.ToString().ToLowerInvariant())).Append("</b>  ").Append(MilitaryPanel.L("world.level", node.level))
              .Append("  ").Append(MilitaryPanel.L("world.coords", WorldMap.Coordinates(node)));
            sb.Append("\n<size=24><color=#8C97A3>");
            if (node.IsGatherable) sb.Append(node.resource).Append("  ").Append(MilitaryPanel.L("world.remaining", NumberFormatter.Compact(marches.GetRemaining(node))));
            else if (marches.IsCleared(node)) sb.Append(Loc.T("world.cleared"));
            else foreach (KeyValuePair<ResourceType, long> loot in WorldMap.Loot(node)) sb.Append(NumberFormatter.Compact(loot.Value)).Append(' ').Append(loot.Key).Append("  ");
            sb.Append("</color></size>");
            if (node.kind == WorldNodeKind.StrategicLocation)
            {
                string owner = WorldTerritory.OwnerText(node); // roadmap #7: alliance territory owner
                if (!string.IsNullOrEmpty(owner)) sb.Append("\n<size=24><color=#F2C94C>").Append(owner).Append("</color></size>");
            }
            if (!marches.IsTargeted(node.id)) sb.Append("\n<size=24><color=#8FEBFF>").Append(RoutePreviewText(node, marches)).Append("</color></size>");

            RectTransform card = MilitaryPanel.NewCard(detailHolder, 180);
            TMP_Text text = MilitaryPanel.NewText(card, sb.ToString(), 30, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            string id = node.id;
            MilitaryPanel.NewButton(card, Loc.T("world.send"), () => { MilitaryPanel.SendArmy(id); ActionDone?.Invoke(); }, 250, UIColors.Success);

            // WM.03: bookmark the selected home node at its large-world coordinates.
            UnityEngine.Vector2Int worldTile = WorldNavigation.HomeToWorld(new UnityEngine.Vector2Int(node.x, node.y));
            bool bookmarked = Game.IsInitialized && Game.Player != null
                && WorldBookmarks.Ensure(Game.Player).Exists(b => b.x == worldTile.x && b.y == worldTile.y);
            MilitaryPanel.NewButton(card, Loc.T(bookmarked ? "world.bookmark.remove" : "world.bookmark.add"), () =>
            {
                if (!Game.IsInitialized || Game.Player == null) return;
                bool ok = bookmarked
                    ? WorldBookmarks.Remove(Game.Player, worldTile.x, worldTile.y)
                    : WorldBookmarks.Add(Game.Player, Loc.T("world.node." + node.kind.ToString().ToLowerInvariant()), worldTile.x, worldTile.y);
                ToastView.Show(Loc.T(ok ? "world.bookmark.saved" : "world.bookmark.failed"));
                ActionDone?.Invoke();
            }, 170, UIColors.Gold);

            // Roadmap #3/#5: jump to a like-named target nearby or the most valuable one already explored.
            WorldNode nearest = WorldNodeFinder.Nearest(node, node.kind, marches.ExploredRadius);
            if (nearest != null)
                MilitaryPanel.NewButton(card, Loc.T("world.nearest"), () => Select(nearest.id, true), 170, UIColors.Info);
            WorldNode richest = WorldNodeFinder.Richest(node.kind, marches.ExploredRadius);
            if (richest != null && richest != nearest)
                MilitaryPanel.NewButton(card, Loc.T("world.richest"), () => Select(richest.id, true), 170, UIColors.Gold);
        }

        /// <summary>One line under the location card that matches the route drawn on the map: distance and one-way travel time of the squad. Read-only.</summary>
        private static string RoutePreviewText(WorldNode node, MarchService marches)
        {
            System.Collections.Generic.List<Deadzone.Troops.TroopStackData> army = MilitaryPanel.CurrentSquadArmy();
            if (army.Count == 0) return Loc.T("world.route.noarmy");
            MarchService.Estimate plan = marches.EstimateMarch(node, army);
            string oneWay = NumberFormatter.Duration(System.TimeSpan.FromSeconds(plan.travelSeconds));
            string total = NumberFormatter.Duration(System.TimeSpan.FromSeconds(plan.totalSeconds));
            return plan.gathers && plan.carried > 0
                ? MilitaryPanel.L("world.route.preview.gather", WorldMap.Distance(node.x, node.y), oneWay, total, NumberFormatter.Compact(plan.carried))
                : MilitaryPanel.L("world.route.preview", WorldMap.Distance(node.x, node.y), oneWay, total);
        }

        // ------------------------------------------------------------------ badges pinned onto the 3D models

        private void RebuildBadges(int radius)
        {
            string key = radius + ":" + view.Picks.Count + ":" + selectedId;
            if (key == badgeKey && badges.Count > 0) return;
            badgeKey = key;
            foreach (Badge old in badges) if (old.rect != null) Destroy(old.rect.gameObject);
            badges.Clear();
            if (view.Picks.Count == 0 && view.BasePosition == Vector3.zero) return;

            AddBadge(null, view.BasePosition + new Vector3(0, 0.2f, 0), null);
            foreach (MapPick pick in view.Picks)
            {
                WorldNode node = WorldMap.Get(pick.nodeId);
                if (node != null) AddBadge(pick.nodeId, pick.position, node);
            }
        }

        private void AddBadge(string nodeId, Vector3 position, WorldNode node)
        {
            var go = new GameObject("Badge", typeof(RectTransform));
            go.transform.SetParent(badgeLayer, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = node == null ? new Vector2(110, 52) : new Vector2(84, 52);
            bool selected = nodeId != null && nodeId == selectedId;
            Color color = node == null ? UIColors.Gold : Color.Lerp(MilitaryPanel.KindColor(node.kind), UIColors.Background, 0.5f);
            Image background = MilitaryPanel.NewImage("Bg", rect, selected ? UIColors.Gold : UIColors.WithAlpha(color, 0.95f));
            background.raycastTarget = false;
            MilitaryPanel.Stretch(background.rectTransform, 0, 0, 0, 0);
            TMP_Text level = MilitaryPanel.NewText(rect, node == null ? Loc.T("world.node.playerbase") : node.level.ToString(), node == null ? 28 : 32, selected ? UIColors.Background : (node == null ? UIColors.Background : UIColors.TextPrimary), TextAlignmentOptions.Center);
            level.raycastTarget = false;
            level.fontStyle = FontStyles.Bold;
            MilitaryPanel.Stretch(level.rectTransform, 0, 0, 0, 0);

            RectTransform pill = null;
            if (node != null)
            {
                Image pillImage = MilitaryPanel.NewImage("Pill", rect, UIColors.WithAlpha(UIColors.Background, 0.8f));
                pillImage.raycastTarget = false;
                pill = pillImage.rectTransform;
                pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 0);
                pill.pivot = new Vector2(0.5f, 1);
                pill.sizeDelta = new Vector2(240, 36);
                pill.anchoredPosition = new Vector2(0, -4);
                TMP_Text name = MilitaryPanel.NewText(pill, Loc.T("world.node." + node.kind.ToString().ToLowerInvariant()), 24, UIColors.TextPrimary, TextAlignmentOptions.Center);
                name.raycastTarget = false;
                MilitaryPanel.Stretch(name.rectTransform, 0, 0, 0, 0);
            }
            badges.Add(new Badge { nodeId = nodeId, position = position, rect = rect, background = background, level = level, pill = pill });
        }

        private void LateUpdate()
        {
            if (view == null) return;
            infoTimer -= Time.unscaledDeltaTime;
            if (infoTimer <= 0f) { infoTimer = 1f; RefreshTexts(); }

            Rect area = badgeLayer.rect;
            bool close = view.Zoom < 9f;
            foreach (Badge badge in badges)
            {
                bool ok = view.Project(badge.position + new Vector3(0, 0.95f, 0), out Vector2 vp) && vp.x > -0.05f && vp.x < 1.05f && vp.y > -0.05f && vp.y < 1.05f;
                if (badge.rect.gameObject.activeSelf != ok) badge.rect.gameObject.SetActive(ok);
                if (!ok) continue;
                badge.rect.anchoredPosition = new Vector2((vp.x - 0.5f) * area.width, (vp.y - 0.5f) * area.height);
                bool selected = badge.nodeId != null && badge.nodeId == selectedId;
                badge.rect.localScale = Vector3.one * (selected ? 1.25f : Mathf.Clamp(12f / Mathf.Max(view.Zoom, 6f), 0.8f, 1.15f));
                if (badge.pill != null && badge.pill.gameObject.activeSelf != (close || selected)) badge.pill.gameObject.SetActive(close || selected);
            }
        }
    }
}
