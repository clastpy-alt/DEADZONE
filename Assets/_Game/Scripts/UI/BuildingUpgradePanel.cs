using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Inventory;
using Deadzone.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Deadzone.UI.BuildingUpgradeKit;

namespace Deadzone.UI
{
    /// <summary>
    /// Premium full-screen upgrade page for one building (built from code). Layout: header (close, name, level → next, info), 3D preview in a dark
    /// hangar, scrolling body (stat comparison, requirements with Go, resource costs or the running construction), and a fixed bottom bar
    /// (left: finish with diamonds, right: upgrade / speed-ups). All rules and payments go through BuildingUpgradeService; the panel only
    /// formats and forwards. Building-specific stats come from IBuildingUpgradeStats (today only the Headquarters has one).
    /// </summary>
    public sealed class BuildingUpgradePanel : MonoBehaviour
    {
        public const float HeaderHeight = 150f, PreviewHeight = 490f, BottomHeight = 240f;
        public static BuildingUpgradePanel Current { get; private set; }

        private IBuildingUpgradeStats stats;
        private BuildingSelectable selectable;
        private BuildingPreview preview;
        private RectTransform viewport, body, bottom, overlay;
        private BuildingLevelInformationTable table;
        private TMP_Text banner;
        private float timer, bannerUntil;

        public string BuildingId => stats?.BuildingId;
        public IBuildingUpgradeStats Stats => stats;
        public TMP_Text TitleText { get; private set; }
        public TMP_Text LevelText { get; private set; }
        public TMP_Text StatusText { get; private set; }
        public TMP_Text ProgressText { get; private set; }
        public Button UpgradeButton { get; private set; }
        public Button InstantButton { get; private set; }
        public Button SpeedButton { get; private set; }
        public Button InfoButton { get; private set; }
        public readonly List<Button> GoButtons = new List<Button>();
        public BuildingLevelInformationTable Table => TableOpen ? table : null;
        public bool TableOpen => overlay != null && overlay.name == "LevelTable";
        public bool ConfirmOpen => overlay != null && overlay.name == "Confirm";
        public bool BannerVisible => banner != null && banner.transform.parent.gameObject.activeSelf;
        public string LastMessage { get; private set; }

        // ------------------------------------------------------------------ open / close

        public static BuildingUpgradePanel Open(IBuildingUpgradeStats stats, BuildingSelectable building = null)
        {
            if (!Game.IsInitialized || stats == null || Game.Buildings.GetDefinition(stats.BuildingId) == null) return null;
            CloseCurrent(false);
            if (building == null)
                foreach (BuildingSelectable b in FindObjectsByType<BuildingSelectable>())
                    if (b.BuildingId == stats.BuildingId) { building = b; break; }

            var go = new GameObject("BuildingUpgradePanel_" + stats.BuildingId, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(BuildingUpgradePanel));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 540; // above panels and the guide, below the hero preview and the celebration effect
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            Current = go.GetComponent<BuildingUpgradePanel>();
            Current.Build(stats, building);
            return Current;
        }

        /// <summary>Closes the page; deselect = true also clears the building selection (so tapping the building again reopens it).</summary>
        public static void CloseCurrent(bool deselect = true)
        {
            if (Current == null) return;
            string id = Current.BuildingId;
            Destroy(Current.gameObject);
            Current = null;
            if (deselect && BuildingSelectionController.Current != null && BuildingSelectionController.Current.BuildingId == id) BuildingSelectionController.Deselect();
        }

        private void OnEnable()
        {
            GameEvents.ResourceChanged += OnResource;
            GameEvents.ConstructionChanged += Refresh;
            GameEvents.BuildingChanged += OnBuilding;
            GameEvents.LanguageChanged += Refresh;
            GameEvents.ConstructionCompleted += OnCompleted;
        }

        private void OnDisable()
        {
            GameEvents.ResourceChanged -= OnResource;
            GameEvents.ConstructionChanged -= Refresh;
            GameEvents.BuildingChanged -= OnBuilding;
            GameEvents.LanguageChanged -= Refresh;
            GameEvents.ConstructionCompleted -= OnCompleted;
        }

        private void OnDestroy() { if (Current == this) Current = null; }
        private void OnResource(ResourceType type, long amount) => Refresh();
        private void OnBuilding(string id) { if (id == BuildingId) Refresh(); }

        private void OnCompleted(string id, int level)
        {
            if (id != BuildingId) return;
            // Visual notice here (the shared AudioService already plays the completion sound for every construction).
            banner.text = string.Format(Loc.T("hq.done"), level);
            banner.transform.parent.gameObject.SetActive(true);
            bannerUntil = Time.unscaledTime + 2.5f;
            if (selectable != null) preview.Show(selectable);
            Refresh();
        }

        private void Update()
        {
            if (BannerVisible && Time.unscaledTime > bannerUntil) banner.transform.parent.gameObject.SetActive(false);
            if (!Game.IsInitialized || Game.Upgrades.GetJob(BuildingId) == null || overlay != null) return;
            timer += Time.unscaledDeltaTime;
            if (timer < 1f) return;
            timer = 0f;
            Refresh(); // remaining time, percentage and the diamond price change every second
        }

        // ------------------------------------------------------------------ build

        private void Build(IBuildingUpgradeStats source, BuildingSelectable building)
        {
            stats = source;
            selectable = building;
            Image background = MilitaryPanel.NewImage("Background", transform, Anthracite); // opaque, catches every click: nothing behind is reachable
            Stretch(background.rectTransform);

            // Header: close | name + level → next | info
            RectTransform header = PlaceCentered(Node("Header", transform), 0f, 1080f, HeaderHeight);
            Image headerBg = MilitaryPanel.NewImage("Bar", header, AnthraciteLight);
            Stretch(headerBg.rectTransform);
            headerBg.raycastTarget = false;
            Panel(header, "GreenLine", MilitaryGreen, 0f, HeaderHeight - 6f, 1080f, 6f);
            MakeButton(header, Loc.T("hq.close"), () => CloseCurrent(), MetalDark, 20f, 25f, 190f, 100f, true, 30);
            TitleText = Fit(Label(header, "", 40, Gold, TextAlignmentOptions.Center, 230f, 14f, 620f, 60f, true), 28f);
            LevelText = Fit(Label(header, "", 34, Color.white, TextAlignmentOptions.Center, 230f, 74f, 620f, 56f, true), 24f);
            InfoButton = MakeButton(header, Loc.T("hq.info"), ShowTable, MetalDark, 870f, 25f, 190f, 100f, true, 30);

            BuildHangarPreview(building);

            viewport = Node("Viewport", transform);
            viewport.anchorMin = new Vector2(0.5f, 0f); viewport.anchorMax = new Vector2(0.5f, 1f); viewport.pivot = new Vector2(0.5f, 1f);
            viewport.offsetMin = new Vector2(-540f, BottomHeight); viewport.offsetMax = new Vector2(540f, -(HeaderHeight + PreviewHeight));
            Image catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = Anthracite;
            viewport.gameObject.AddComponent<RectMask2D>();
            body = Place(Node("Body", viewport), 0f, 0f, 1080f, 100f);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = body; scroll.viewport = viewport;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            bottom = Node("BottomBar", transform); // fixed at the bottom of the screen
            bottom.anchorMin = bottom.anchorMax = new Vector2(0.5f, 0f);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.anchoredPosition = Vector2.zero;
            bottom.sizeDelta = new Vector2(1080f, BottomHeight);

            // Completion notice: a green plate with a gold edge over the preview (plate first, text on top).
            Image plate = MilitaryPanel.NewImage("CompletionBanner", transform, MilitaryGreen);
            plate.raycastTarget = false;
            RectTransform plateRect = PlaceCentered(plate.rectTransform, HeaderHeight + PreviewHeight - 150f, 900f, 110f);
            Panel(plateRect, "Edge", Gold, 0f, 0f, 900f, 6f);
            banner = Label(plateRect, "", 40, Color.white, TextAlignmentOptions.Center, 0f, 6f, 900f, 104f, true);
            plate.gameObject.SetActive(false);

            Refresh();
        }

        /// <summary>Top-centred box (children use top-left coordinates on any aspect ratio).</summary>
        private static RectTransform PlaceCentered(RectTransform rt, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private void BuildHangarPreview(BuildingSelectable building)
        {
            // Dark military hangar: wall panels with metal ribs, a light strip and a concrete floor band.
            RectTransform hangar = PlaceCentered(Node("Hangar", transform), HeaderHeight, 1080f, PreviewHeight);
            Image wall = MilitaryPanel.NewImage("Wall", hangar, new Color(0.06f, 0.07f, 0.075f, 1f));
            Stretch(wall.rectTransform);
            wall.raycastTarget = false;
            for (int i = 0; i < 9; i++) Panel(hangar, "Rib", new Color(0.36f, 0.39f, 0.42f, 0.22f), 60f + i * 120f, 0f, 8f, PreviewHeight - 90f);
            Panel(hangar, "LightStrip", new Color(0.86f, 0.70f, 0.36f, 0.35f), 0f, 18f, 1080f, 4f);
            Panel(hangar, "Floor", new Color(0.13f, 0.14f, 0.15f, 1f), 0f, PreviewHeight - 90f, 1080f, 90f);
            Panel(hangar, "FloorLine", new Color(0.29f, 0.36f, 0.17f, 0.8f), 0f, PreviewHeight - 92f, 1080f, 4f);

            Panel(hangar, "PreviewFrame", Metal, 292f, 2f, 496f, 496f);          // deliberate metal frame around the render
            Panel(hangar, "PreviewInset", new Color(0.04f, 0.045f, 0.05f, 1f), 298f, 8f, 484f, 484f);
            var raw = new GameObject("Preview", typeof(RectTransform), typeof(RawImage));
            raw.transform.SetParent(hangar, false);
            Place((RectTransform)raw.transform, 300f, 10f, 480f, 480f); // square: the render texture is square, so the model is never stretched
            var image = raw.GetComponent<RawImage>();
            image.raycastTarget = false;
            preview = raw.AddComponent<BuildingPreview>();
            preview.Origin = new Vector3(-6000f, 0f, 6000f); // never sees (or is seen by) the bottom-sheet preview
            preview.TextureSize = 512;
            preview.FrameMargin = 1.12f;
            preview.StudioLights = true;
            preview.Background = new Color(0.06f, 0.07f, 0.075f, 1f);
            preview.Bind(image);
            if (building != null) preview.Show(building);
        }

        // ------------------------------------------------------------------ refresh

        private static void Clear(RectTransform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
        }

        public void Refresh()
        {
            if (!Game.IsInitialized || body == null) return;
            Clear(body);
            Clear(bottom);
            GoButtons.Clear();
            UpgradeButton = InstantButton = SpeedButton = null;
            StatusText = ProgressText = null;

            BuildingDefinition definition = Game.Buildings.GetDefinition(BuildingId);
            int level = Game.Buildings.GetLevel(BuildingId);
            UpgradeCheck check = Game.Upgrades.CheckUpgrade(BuildingId);
            ConstructionJobData job = Game.Upgrades.GetJob(BuildingId);
            bool atMax = level >= stats.MaxLevel;

            TitleText.text = Loc.T(stats.TitleKey);
            LevelText.text = atMax || job != null ? string.Format(Loc.T("hq.level"), level) : $"{string.Format(Loc.T("hq.level"), level)}  →  {level + 1}";

            float y = 14f;
            y = BuildingStatComparison.Build(body, stats.StatsTitleKey, stats.Compare(level, atMax ? level : level + 1), y);
            if (atMax)
            {
                y = BuildMaxCard(level, y);
            }
            else if (job != null)
            {
                y = ConstructionTimer.Build(body, job, y, out TMP_Text percent);
                ProgressText = percent;
            }
            else
            {
                y = BuildingRequirementsPanel.Build(body, definition, check, y, GoTo, GoButtons);
                if (check.target != null) y = ResourceCostPanel.Build(body, check.target.upgradeCost, y);
            }
            body.sizeDelta = new Vector2(1080f, y + 20f);
            BuildBottom(check, job, atMax);
        }

        private float BuildMaxCard(int level, float y)
        {
            float top = Card(body, "MaxCard", "hq.max", y, 230f);
            Label(body, string.Format(Loc.T("hq.max.desc"), HeadquartersProgression.OfficerLevelCap(level)), 30, Color.white, TextAlignmentOptions.Center, 70f, top + 10f, 940f, 140f);
            if (level > stats.MaxLevel) Label(body, string.Format(Loc.T("hq.legacy"), level), 24, UIColors.TextSecondary, TextAlignmentOptions.Center, 70f, top + 150f, 940f, 40f);
            return y + 244f;
        }

        private void BuildBottom(UpgradeCheck check, ConstructionJobData job, bool atMax)
        {
            Image bar = MilitaryPanel.NewImage("Bar", bottom, AnthraciteLight);
            Stretch(bar.rectTransform);
            Panel(bottom, "GreenLine", MilitaryGreen, 0f, 0f, 1080f, 4f);

            if (atMax)
            {
                StatusText = Label(bottom, Loc.T("hq.max"), 36, Gold, TextAlignmentOptions.Center, 40f, 70f, 1000f, 100f, true);
                return;
            }

            float left = 30f, right = 1080f - 30f - BuildingActionButton.Width, buttonY = 70f;
            if (job != null)
            {
                long cost = Game.Upgrades.GetInstantFinishCost(BuildingId);
                bool canPay = Game.Wallet.Get(ResourceType.Diamonds) >= cost;
                InstantButton = InstantCompletionButton.Create(bottom, "up.finish.title", cost, OnSpeedUp, canPay, left, buttonY);
                int items = SpeedupCount();
                SpeedButton = BuildingActionButton.Create(bottom, UiIcons.Get("hud_speed"), Loc.T("up.speed.title"),
                    items > 0 ? string.Format(Loc.T("up.speed.count"), items) : Loc.T("up.speed.none"), Metal, OnUseSpeedup, items > 0, right, buttonY);
                StatusText = Label(bottom, canPay ? $"{Loc.T("up.status.building")}  ·  {Duration(Game.Upgrades.RemainingSeconds(job))}" : $"<color=#{Hex(Missing)}>{Loc.T("up.err.diamonds")}</color>",
                    28, Gold, TextAlignmentOptions.Center, 30f, 14f, 1020f, 48f);
                return;
            }

            long seconds = Game.Upgrades.UpgradeSeconds(check.target);
            long diamonds = Game.Upgrades.GetInstantUpgradeCost(BuildingId);
            bool requirementsOk = check.CanUpgrade || check.reason == UpgradeBlockReason.QueueFull;
            bool diamondsOk = Game.Wallet.Get(ResourceType.Diamonds) >= diamonds;
            InstantButton = InstantCompletionButton.Create(bottom, "up.instant.title", diamonds, ConfirmInstant, requirementsOk && diamondsOk, left, buttonY);
            string duration = check.target != null ? BuildingInfoPanel.DurationText(check.target.upgradeDurationSeconds) : "-";
            UpgradeButton = BuildingActionButton.Create(bottom, UiIcons.Get("hud_clock"), Loc.T("up.upgrade.title"), duration, MilitaryGreen, OnUpgrade, check.CanUpgrade, right, buttonY);

            string reason = !check.CanUpgrade ? Loc.T(BuildingInfoPanel.ReasonKey(check.reason)) : !diamondsOk ? Loc.T("up.err.diamonds") : "";
            StatusText = Label(bottom, string.IsNullOrEmpty(reason) ? $"{Loc.T("hq.stat.time")}: {Duration(seconds)}" : $"<color=#{Hex(Missing)}>{reason}</color>",
                28, Color.white, TextAlignmentOptions.Center, 30f, 14f, 1020f, 48f);
        }

        // ------------------------------------------------------------------ actions

        private void Message(string text)
        {
            LastMessage = text;
            ToastView.Show(text);
        }

        private void HideBanner()
        {
            if (BannerVisible) banner.transform.parent.gameObject.SetActive(false);
        }

        public void OnUpgrade()
        {
            HideBanner(); // a new action replaces an older completion notice
            UpgradeBlockReason reason = Game.Upgrades.TryStartUpgrade(BuildingId); // the service re-checks: a disabled or double tap charges nothing
            Message(Loc.T(reason == UpgradeBlockReason.None ? "up.started" : BuildingInfoPanel.ReasonKey(reason)));
            Refresh();
        }

        public void ConfirmInstant()
        {
            long diamonds = Game.Upgrades.GetInstantUpgradeCost(BuildingId);
            ShowConfirm(string.Format(Loc.T("hq.instant.confirm"), Compact(diamonds)), DoInstant);
        }

        public void DoInstant()
        {
            UpgradeBlockReason reason = Game.Upgrades.TryInstantUpgrade(BuildingId);
            Message(reason == UpgradeBlockReason.None ? string.Format(Loc.T("hq.done"), Game.Buildings.GetLevel(BuildingId)) : Loc.T(BuildingInfoPanel.ReasonKey(reason)));
            Refresh();
        }

        /// <summary>Finishes the running construction with diamonds (wallet only; never a real-money purchase).</summary>
        public void OnSpeedUp()
        {
            bool done = Game.Upgrades.TryInstantFinish(BuildingId);
            if (!done) Message(Loc.T("cq.nodiamonds"));
            Refresh();
        }

        private static List<ItemDefinition> SpeedupItems()
        {
            var list = new List<ItemDefinition>();
            if (Game.ItemDb == null || Game.Inventory == null) return list;
            foreach (ItemDefinition item in Game.ItemDb.definitions)
                if (item != null && item.effect == ItemEffect.ConstructionSpeedup && Game.Inventory.Count(item.itemId) > 0) list.Add(item);
            list.Sort((a, b) => a.effectValue.CompareTo(b.effectValue));
            return list;
        }

        private static int SpeedupCount()
        {
            int total = 0;
            foreach (ItemDefinition item in SpeedupItems()) total += Game.Inventory.Count(item.itemId);
            return total;
        }

        /// <summary>Uses ONE speed-up item from the inventory: the biggest that does not overshoot the remaining time, else the smallest.</summary>
        public void OnUseSpeedup()
        {
            ConstructionJobData job = Game.Upgrades.GetJob(BuildingId);
            List<ItemDefinition> items = SpeedupItems();
            if (job == null || items.Count == 0) { Message(Loc.T("up.speed.none")); return; }
            long remaining = Game.Upgrades.RemainingSeconds(job);
            ItemDefinition pick = items[0];
            foreach (ItemDefinition item in items) if (item.effectValue <= remaining) pick = item;
            ItemUseOutcome outcome = Game.Inventory.TryUse(pick.itemId, 1, BuildingId);
            Message(outcome.Success ? string.Format(Loc.T("up.speed.used"), Duration(pick.effectValue)) : Loc.T("up.speed.none"));
            Refresh();
        }

        private void GoTo(string buildingId)
        {
            foreach (BuildingSelectable b in FindObjectsByType<BuildingSelectable>())
            {
                if (b.BuildingId != buildingId) continue;
                CloseCurrent(false);
                var camera = FindAnyObjectByType<IsometricCameraController>();
                if (camera != null) camera.SelectBuilding(b); // focuses the camera and opens that building's own panel
                else GameEvents.RaiseBuildingSelected(b);
                return;
            }
            Message(Loc.T("herodetail.go.hint"));
        }

        // ------------------------------------------------------------------ modal layers (opaque, own canvas order: the shared dialogs draw below this page)

        private RectTransform NewOverlay(string name)
        {
            CloseOverlay();
            overlay = Node(name, transform);
            Stretch(overlay);
            Image blocker = overlay.gameObject.AddComponent<Image>(); // opaque and raycast target: the page behind cannot be seen or clicked
            blocker.color = name == "Confirm" ? new Color(0f, 0f, 0f, 0.86f) : Anthracite;
            RectTransform frame = Node("Frame", overlay);
            frame.anchorMin = new Vector2(0.5f, 0f); frame.anchorMax = new Vector2(0.5f, 1f); frame.pivot = new Vector2(0.5f, 1f);
            frame.offsetMin = new Vector2(-540f, 0f); frame.offsetMax = new Vector2(540f, 0f);
            return frame;
        }

        public void CloseOverlay()
        {
            if (overlay != null) Destroy(overlay.gameObject);
            overlay = null;
            table = null;
        }

        private void ShowConfirm(string text, Action onYes)
        {
            RectTransform frame = NewOverlay("Confirm");
            Panel(frame, "Card", AnthraciteLight, 90f, 680f, 900f, 460f, true);
            Panel(frame, "Accent", PremiumBlue, 90f, 680f, 900f, 8f);
            Label(frame, text, 34, Color.white, TextAlignmentOptions.Center, 130f, 720f, 820f, 220f);
            MakeButton(frame, Loc.T("hq.close"), CloseOverlay, MetalDark, 130f, 980f, 380f, 120f, true, 30);
            MakeButton(frame, Loc.T("hq.instant"), () => { CloseOverlay(); onYes(); }, PremiumBlue, 570f, 980f, 380f, 120f, true, 30);
        }

        /// <summary>The level table of this building from the live config (opaque page with its own scroll).</summary>
        public void ShowTable()
        {
            RectTransform frame = NewOverlay("LevelTable");
            table = BuildingLevelInformationTable.Build(frame, stats, Game.Buildings.GetLevel(BuildingId), CloseOverlay);
        }
    }
}
