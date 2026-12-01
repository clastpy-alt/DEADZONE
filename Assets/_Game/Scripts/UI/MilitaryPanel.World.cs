using System;
using System.Collections.Generic;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>PHASE 05 tabs of the military screen: world map, marches, radar and research. Display and button forwarding only.</summary>
    public sealed partial class MilitaryPanel
    {
        private const float TileSize = 30f;

        // The map has 1024 tiles and is redrawn on every selection: tiles are pooled instead of destroyed and created again.
        private ObjectPool<Image> tilePool;
        private Transform tilePoolRoot;
        private readonly List<Image> activeTiles = new List<Image>();

        private Image GetTile(Transform parent, Color color)
        {
            if (tilePool == null)
            {
                var root = new GameObject("TilePool", typeof(RectTransform));
                root.transform.SetParent(transform, false);
                root.SetActive(false);
                tilePoolRoot = root.transform;
                tilePool = new ObjectPool<Image>(() => NewImage("Tile", tilePoolRoot, Color.clear), null, ResetTile, tile => Destroy(tile.gameObject));
            }
            Image image = tilePool.Get();
            image.transform.SetParent(parent, false);
            image.color = color;
            activeTiles.Add(image);
            return image;
        }

        private void ResetTile(Image tile)
        {
            tile.transform.SetParent(tilePoolRoot, false);
            Button button = tile.GetComponent<Button>();
            if (button != null) { button.onClick.RemoveAllListeners(); button.enabled = false; }
        }

        private void ReleaseTiles()
        {
            foreach (Image tile in activeTiles) if (tile != null) tilePool.Release(tile);
            activeTiles.Clear();
        }
        private string selectedNodeId;
        private WorldNodeKind? lastSearchKind;
        private int searchIndex = -1;

        // ------------------------------------------------------------------ map

        private static Color NodeColor(WorldNode node) => KindColor(node.kind);

        internal static Color KindColor(WorldNodeKind kind)
        {
            switch (kind)
            {
                case WorldNodeKind.PlayerBase: return UIColors.Gold;
                case WorldNodeKind.ResourceNode: return UIColors.Success;
                case WorldNodeKind.Forest: return UIColors.Hex("#2E7D4F");
                case WorldNodeKind.OilField: return UIColors.Hex("#7A5C2E");
                case WorldNodeKind.ZombieHorde: return UIColors.Danger;
                case WorldNodeKind.MutantBoss: return UIColors.Hex("#A020A0");
                case WorldNodeKind.StrategicLocation: return UIColors.Info;
                default: return UIColors.Silver;
            }
        }

        private void DrawMap()
        {
            MarchService marches = Game.Marches;
            int radius = marches.ExploredRadius;
            NewText(content, L("world.radius", radius) + "  ·  " + L("world.marches") + " " + marches.Marches.Count + "/" + marches.MaxMarches, 26, UIColors.TextSecondary);

            RectTransform search = NewRow(content, 70);
            foreach (WorldNodeKind kind in new[] { WorldNodeKind.Forest, WorldNodeKind.OilField, WorldNodeKind.ZombieHorde, WorldNodeKind.MutantBoss })
            {
                WorldNodeKind captured = kind;
                Button b = NewButton(search, Loc.T("world.node." + kind.ToString().ToLowerInvariant()), () =>
                {
                    // Nearest first; pressing the same button again flies to the next one of that kind and zooms in on its model.
                    List<WorldNode> found = WorldMap.Search(captured, marches.ExploredRadius);
                    if (found.Count == 0) { ToastView.Show(Loc.T("world.fog")); return; }
                    searchIndex = lastSearchKind == captured ? (searchIndex + 1) % found.Count : 0;
                    lastSearchKind = captured;
                    selectedNodeId = found[searchIndex].id;
                    mapView?.FocusOn(selectedNodeId, true);
                    Refresh();
                }, 0, UIColors.MilitaryGreen);
                b.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                b.GetComponentInChildren<TMP_Text>().fontSize = 20;
            }

            if (DrawMapView(marches, radius)) DrawMapLegend();
            else DrawMapGrid(radius);

            WorldNode selected = WorldMap.Get(selectedNodeId);
            if (selected == null || !WorldMap.IsVisible(selected.x, selected.y, radius))
            {
                NewText(content, Loc.T("world.fog"), 26, UIColors.TextSecondary);
                return;
            }
            DrawNodeDetail(selected, marches);
        }

        // ------------------------------------------------------------------ 3D map view (persistent across redraws)

        private WorldMapView mapView;
        private bool mapViewFailed;
        private Transform mapHolder;

        /// <summary>The 3D viewport keeps its camera, zoom and drag state between redraws: it is parked under a hidden holder before the content is cleared.</summary>
        private void DetachMapView()
        {
            if (mapView == null) return;
            if (mapHolder == null)
            {
                var holder = new GameObject("MapHolder", typeof(RectTransform));
                holder.transform.SetParent(transform, false);
                holder.SetActive(false);
                mapHolder = holder.transform;
            }
            mapView.Root.SetParent(mapHolder, false);
        }

        private bool DrawMapView(MarchService marches, int radius)
        {
            if (mapView == null && !mapViewFailed)
            {
                mapView = WorldMapView.Create(content);
                if (mapView == null) mapViewFailed = true;
                else mapView.NodeTapped += id => { selectedNodeId = id; Refresh(); };
            }
            if (mapView == null) return false;
            mapView.Root.SetParent(content, false);
            mapView.RefreshLabels();
            mapView.Sync(radius, selectedNodeId, n => marches.IsCleared(n), n => marches.GetRemaining(n) <= 0);
            return true;
        }

        private void DrawMapLegend()
        {
            var sb = new System.Text.StringBuilder();
            foreach (WorldNodeKind kind in new[] { WorldNodeKind.PlayerBase, WorldNodeKind.ResourceNode, WorldNodeKind.Forest, WorldNodeKind.OilField,
                         WorldNodeKind.ZombieHorde, WorldNodeKind.MutantBoss, WorldNodeKind.StrategicLocation })
                sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(Color.Lerp(KindColor(kind), Color.white, 0.3f))).Append(">")
                  .Append(Loc.T("world.node." + kind.ToString().ToLowerInvariant())).Append("</color>    ");
            sb.Append("<color=#7F8FA0>").Append(Loc.T("world.fog")).Append("</color>");
            NewText(content, sb.ToString(), 21, UIColors.TextSecondary);
        }

        /// <summary>Fallback when the 3D view cannot be created: the original flat tile grid.</summary>
        private void DrawMapGrid(int radius)
        {
            var gridObject = new GameObject("Grid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(LayoutElement));
            gridObject.transform.SetParent(content, false);
            var grid = gridObject.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(TileSize, TileSize);
            grid.spacing = new Vector2(1, 1);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = WorldMap.Size;
            grid.childAlignment = TextAnchor.UpperCenter;
            var element = gridObject.GetComponent<LayoutElement>();
            element.preferredHeight = WorldMap.Size * (TileSize + 1);
            element.minHeight = element.preferredHeight;

            for (int y = WorldMap.Size - 1; y >= 0; y--)
            {
                for (int x = 0; x < WorldMap.Size; x++)
                {
                    WorldNode node = WorldMap.At(x, y);
                    bool visible = WorldMap.IsVisible(x, y, radius);
                    Color color = !visible ? UIColors.WithAlpha(UIColors.Background, 0.9f)
                        : node == null ? UIColors.WithAlpha(UIColors.Panel, 1f) : NodeColor(node);
                    if (node != null && visible && node.id == selectedNodeId) color = Color.white;

                    Image tile = GetTile(gridObject.transform, color);
                    if (node != null && visible && node.kind != WorldNodeKind.PlayerBase)
                    {
                        string id = node.id;
                        Button tileButton = tile.GetComponent<Button>() ?? tile.gameObject.AddComponent<Button>();
                        tileButton.enabled = true;
                        tileButton.onClick.AddListener(() => { selectedNodeId = id; Refresh(); });
                    }
                }
            }

        }

        /// <summary>Sends the current squad to a location (shared by the old detail card and the full-screen map).</summary>
        internal static void SendArmy(string nodeId)
        {
            List<TroopStackData> army = CurrentSquadArmy();
            MarchBlockReason reason = Game.Marches.Dispatch(nodeId, army, out _);
            if (reason != MarchBlockReason.None) ToastView.Warn(Loc.T("world.block." + reason));
        }

        /// <summary>The troops the squad would send (read-only: nothing is taken from the stock until Dispatch).</summary>
        internal static List<TroopStackData> CurrentSquadArmy()
        {
            var army = new List<TroopStackData>();
            foreach (SquadSlotData slot in Game.Squad.Squad.slots)
            {
                long n = Math.Min(slot.count, Game.Troops.GetCount(slot.troopId));
                if (n > 0) army.Add(new TroopStackData { troopId = slot.troopId, count = n });
            }
            return army;
        }

        // ------------------------------------------------------------------ full-screen map

        private WorldMapScreen mapScreen;

        /// <summary>The world tab is a full-screen map with its own search sheet. Returns false when the 3D view cannot be built (the flat grid is used then).</summary>
        private bool ShowMapScreen()
        {
            if (mapScreen == null && !mapViewFailed)
            {
                mapScreen = WorldMapScreen.Create(transform);
                if (mapScreen == null) mapViewFailed = true;
                else
                {
                    mapScreen.Closed += Close;
                    mapScreen.MarchesRequested += () => { tab = Tab.Marches; Refresh(); };
                    mapScreen.SelectionChanged += id => selectedNodeId = id;
                    mapScreen.ActionDone += () => { refreshTimer = 0f; Refresh(); };
                }
            }
            if (mapScreen == null) return false;
            mapScreen.Show(selectedNodeId);
            return true;
        }

        private TechTreeScreen techScreen;

        /// <summary>The research tab is the full-screen technology honeycomb (TechTreeScreen).</summary>
        private bool ShowTechScreen()
        {
            if (techScreen == null)
            {
                techScreen = TechTreeScreen.Create(transform);
                techScreen.Closed += () => { techScreen.Hide(); Close(); };
                techScreen.ActionDone += () => { refreshTimer = 0f; };
            }
            techScreen.Show();
            return true;
        }

        private void DrawNodeDetail(WorldNode node, MarchService marches)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(Loc.T("world.node." + node.kind.ToString().ToLowerInvariant())).Append("  ").Append(L("world.level", node.level))
              .Append("  ").Append(L("world.coords", WorldMap.Coordinates(node)));
            sb.Append("\n<size=24><color=#8C97A3>");
            if (node.IsGatherable) sb.Append(node.resource).Append("  ").Append(L("world.remaining", NumberFormatter.Compact(marches.GetRemaining(node))));
            else if (marches.IsCleared(node)) sb.Append(Loc.T("world.cleared"));
            else foreach (KeyValuePair<ResourceType, long> loot in WorldMap.Loot(node)) sb.Append(NumberFormatter.Compact(loot.Value)).Append(' ').Append(loot.Key).Append("  ");
            sb.Append("</color></size>");

            RectTransform card = NewCard(content, 150);
            NewText(card, sb.ToString(), 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            string id = node.id;
            NewButton(card, Loc.T("world.send"), () => Act(() => SendArmy(id)), 230, UIColors.Success);
            NewText(content, Loc.T("world.use.squad"), 22, UIColors.TextSecondary);
        }

        // ------------------------------------------------------------------ marches

        private void DrawMarches()
        {
            MarchService marches = Game.Marches;
            if (marches.Marches.Count == 0) NewText(content, Loc.T("world.marches.empty"), 28, UIColors.TextSecondary);
            foreach (MarchData march in new List<MarchData>(marches.Marches))
            {
                WorldNode node = WorldMap.Get(march.nodeId);
                RectTransform card = NewCard(content, 120);
                string name = node == null ? march.nodeId : Loc.T("world.node." + node.kind.ToString().ToLowerInvariant()) + " " + WorldMap.Coordinates(node);
                long army = 0;
                foreach (TroopStackData t in march.troops) army += t.count;
                NewText(card, $"{name}\n<size=24><color=#8C97A3>{Loc.T("world.phase." + (int)march.phase)} · {NumberFormatter.Duration(TimeSpan.FromSeconds(marches.RemainingSeconds(march)))} · {army}</color></size>",
                    28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string id = march.marchId;
                NewButton(card, Loc.T("inventory.summary"), () => SpeedupPickerDialog.Open(Deadzone.Inventory.ItemTargetKind.March, id), 190, UIColors.Gold);
                if (march.phase == MarchPhase.Outbound) NewButton(card, Loc.T("world.recall"), () => Act(() => marches.Recall(id)), 200, UIColors.Danger);
            }
        }

        // ------------------------------------------------------------------ radar

        private void DrawRadar()
        {
            RadarService radar = Game.Radar;
            if (radar.Level <= 0) { NewText(content, Loc.T("radar.none"), 28, UIColors.TextSecondary); return; }
            radar.EnsureMissions();
            if (Game.FuelRuns != null && Game.FuelRuns.CurrentDepot().available) NewText(content, Loc.T("radar.depot.hint"), 24, UIColors.Gold);

            RectTransform top = NewRow(content, 90);
            NewText(top, L("radar.level", radar.Level) + "  ·  " + NumberFormatter.Duration(TimeSpan.FromSeconds(radar.SecondsToRefresh)), 28, UIColors.Gold).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            NewButton(top, Loc.T("radar.refresh") + " " + RadarService.RefreshEnergyCost, () => Act(() =>
            {
                RadarBlockReason r = radar.Refresh(true);
                if (r != RadarBlockReason.None) ToastView.Warn(Loc.T("radar.block." + r));
            }), 260, UIColors.Info);

            foreach (RadarMissionData mission in new List<RadarMissionData>(radar.Missions))
            {
                var kind = (RadarMissionKind)mission.kind;
                RectTransform card = NewCard(content, 120);
                NewText(card, $"{Loc.T("radar.kind." + kind)}\n<size=24><color=#8C97A3>{L("radar.diff", mission.difficulty)} · {L("combat.energy", RadarService.EnergyCost(mission.difficulty))}</color></size>",
                    28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string id = mission.missionId;
                if (mission.done) NewText(card, Loc.T("radar.done"), 26, UIColors.Success, TextAlignmentOptions.Center);
                else NewButton(card, Loc.T("radar.run"), () => Act(() =>
                {
                    RadarBlockReason r = radar.Run(id, out lastReport);
                    if (r != RadarBlockReason.None) { lastReport = null; ToastView.Warn(Loc.T("radar.block." + r)); }
                    else ToastView.Show(Loc.T(lastReport.victory ? "combat.victory" : "combat.defeat"));
                }), 220, UIColors.Success);
            }
        }

        // ------------------------------------------------------------------ research

        private void DrawResearch()
        {
            ResearchService research = Game.Research;
            if (research.HasJob)
            {
                ResearchDefinition job = ResearchCatalog.Get(research.Job.techId);
                RectTransform card = NewCard(content, 110);
                NewText(card, $"{Loc.T(job.nameKey)} → {research.Job.targetLevel}  {NumberFormatter.Duration(TimeSpan.FromSeconds(research.RemainingSeconds))}", 28, UIColors.Gold, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(card, research.GetInstantFinishCost() + " " + Loc.T("res.diamonds"), () => Act(() => research.TryInstantFinish()), 150, UIColors.Info);
                NewButton(card, Loc.T("inventory.summary"), () => SpeedupPickerDialog.Open(Deadzone.Inventory.ItemTargetKind.Research, "research"), 190, UIColors.Gold);
                NewButton(card, Loc.T("mil.cancel"), () => Act(() => research.Cancel()), 170, UIColors.Danger);
            }

            ResearchCategory? current = null;
            foreach (ResearchDefinition d in ResearchCatalog.Definitions)
            {
                if (current != d.category)
                {
                    current = d.category;
                    NewText(content, Loc.T("research.cat." + d.category.ToString().ToLowerInvariant()), 30, UIColors.Gold);
                }
                int level = research.GetLevel(d.techId);
                ResearchBlockReason reason = research.CanStart(d.techId);
                var sb = new System.Text.StringBuilder();
                sb.Append(Loc.T(d.nameKey)).Append("  ").Append(L("research.level", level, d.maxLevel)).Append("\n<size=24><color=#8C97A3>+")
                  .Append(d.percentPerLevel * level).Append('%');
                if (level < d.maxLevel)
                {
                    foreach (ResourceAmount c in research.NextCost(d.techId)) sb.Append(" · ").Append(NumberFormatter.Compact(c.amount)).Append(' ').Append(ResName(c.type));
                    sb.Append(" · ").Append(NumberFormatter.Duration(TimeSpan.FromSeconds(research.NextDurationSeconds(d.techId))));
                }
                if (reason == ResearchBlockReason.PrerequisiteMissing || reason == ResearchBlockReason.LabLevelTooLow || reason == ResearchBlockReason.LabMissing)
                {
                    string detail = reason == ResearchBlockReason.PrerequisiteMissing && ResearchCatalog.Get(d.prerequisiteId) != null ? ": " + Loc.T(ResearchCatalog.Get(d.prerequisiteId).nameKey) + " " + d.prerequisiteLevel : reason == ResearchBlockReason.LabLevelTooLow ? ": " + ResearchCatalog.RequiredLabLevel(level + 1) : "";
                    sb.Append("\n<color=#D94B4B>").Append(Loc.T("research.block." + reason)).Append(detail).Append("</color>");
                }
                sb.Append("</color></size>");

                RectTransform card = NewCard(content, 130);
                NewText(card, sb.ToString(), 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string id = d.techId;
                if (level < d.maxLevel)
                    NewButton(card, Loc.T("research.start"), () => Act(() =>
                    {
                        ResearchBlockReason r = research.Start(id);
                        if (r != ResearchBlockReason.None) ToastView.Warn(Loc.T("research.block." + r));
                    }), 200, reason == ResearchBlockReason.None ? UIColors.Success : UIColors.TextSecondary);
            }
        }
    }
}
