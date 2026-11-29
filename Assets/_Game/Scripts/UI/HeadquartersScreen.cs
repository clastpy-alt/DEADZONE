using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// HQ V1 premium upgrade screen (full screen, built from code). Everything shown comes from the runtime services:
    /// BuildingUpgradeService.CheckUpgrade (target row, unmet requirements, missing resources), HeadquartersProgression (V1 officer table) and the wallet.
    /// The screen only formats data and forwards clicks: Upgrade = TryStartUpgrade, Instant = TryInstantUpgrade, Speed up = TryInstantFinish.
    /// </summary>
    public sealed class HeadquartersScreen : MonoBehaviour
    {
        public const string HqId = "headquarters";
        public static HeadquartersScreen Current { get; private set; }

        private static readonly Color Bg = new Color(0.05f, 0.06f, 0.07f, 1f); // opaque: the base HUD must not show through
        private static readonly Color Card = new Color(0.10f, 0.12f, 0.13f, 0.97f);
        private static readonly Color Header = new Color(0.33f, 0.40f, 0.17f, 0.96f);
        private static readonly Color Go = new Color(0.30f, 0.36f, 0.16f, 1f);
        private static readonly Color Diamond = new Color(0.16f, 0.42f, 0.66f, 1f);
        private static readonly string GoodHex = ColorUtility.ToHtmlStringRGB(UIColors.Success);
        private static readonly string BadHex = ColorUtility.ToHtmlStringRGB(UIColors.Danger);
        private static readonly string DimHex = ColorUtility.ToHtmlStringRGB(UIColors.TextSecondary);

        private BuildingSelectable selectable;
        private BuildingPreview preview;
        private RectTransform body, bottom, overlay;
        private float timer;

        // Exposed for tests and the screenshot tour.
        public TMP_Text LevelText { get; private set; }
        public TMP_Text StatusText { get; private set; }
        public Button UpgradeButton { get; private set; }
        public Button InstantButton { get; private set; }
        public Button InfoButton { get; private set; }
        public bool TableOpen => overlay != null && overlay.gameObject.activeSelf && overlay.name == "LevelTable";
        public readonly List<Button> GoButtons = new List<Button>();
        public readonly List<TMP_Text> TableRows = new List<TMP_Text>();
        public string LastMessage { get; private set; }

        // ------------------------------------------------------------------ open / close

        public static HeadquartersScreen Open(BuildingSelectable building = null)
        {
            if (!Game.IsInitialized || Game.Buildings.GetDefinition(HqId) == null) return null;
            Close();
            if (building == null)
                foreach (BuildingSelectable b in FindObjectsByType<BuildingSelectable>())
                    if (b.Definition != null && b.Definition.IsHeadquarters) { building = b; break; }

            var go = new GameObject("HeadquartersScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(HeadquartersScreen));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 540; // above the panels and the guide, below the hero preview and the celebration effect
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            Current = go.GetComponent<HeadquartersScreen>();
            Current.Build(building);
            return Current;
        }

        public static void Close()
        {
            if (Current == null) return;
            Destroy(Current.gameObject);
            Current = null;
        }

        private void OnEnable()
        {
            GameEvents.ResourceChanged += OnResource;
            GameEvents.ConstructionChanged += Refresh;
            GameEvents.BuildingChanged += OnBuilding;
            GameEvents.LanguageChanged += Refresh;
        }

        private void OnDisable()
        {
            GameEvents.ResourceChanged -= OnResource;
            GameEvents.ConstructionChanged -= Refresh;
            GameEvents.BuildingChanged -= OnBuilding;
            GameEvents.LanguageChanged -= Refresh;
        }

        private void OnDestroy() { if (Current == this) Current = null; }

        private void OnResource(ResourceType type, long amount) => Refresh();
        private void OnBuilding(string id) => Refresh();

        private void Update()
        {
            if (!Game.IsInitialized || Game.Upgrades.GetJob(HqId) == null) return;
            timer += Time.unscaledDeltaTime;
            if (timer < 1f) return;
            timer = 0f;
            Refresh(); // the running timer and its diamond price change every second
        }

        // ------------------------------------------------------------------ layout helpers

        private static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Box anchored to the parent's top edge: y is the distance from the top.</summary>
        private static RectTransform Top(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x - 540f, -y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        private static Image Panel(Transform parent, string name, Color color, float x, float y, float w, float h)
        {
            Image image = MilitaryPanel.NewImage(name, parent, color);
            Top(image.rectTransform, x, y, w, h);
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Text(Transform parent, string text, float size, Color color, TextAlignmentOptions align, float x, float y, float w, float h)
        {
            TMP_Text t = MilitaryPanel.NewText(parent, text, size, color, align);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0f, 1f);
            t.rectTransform.pivot = new Vector2(0f, 1f);
            t.rectTransform.anchoredPosition = new Vector2(x, -y);
            t.rectTransform.sizeDelta = new Vector2(w, h);
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
            return t;
        }

        private static Button Btn(Transform parent, string label, Action onClick, Color color, float x, float y, float w, float h, bool enabled = true)
        {
            Button b = MilitaryPanel.NewButton(parent, label, onClick, 0f, color);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            b.interactable = enabled;
            if (!enabled) b.GetComponent<Image>().color = Color.Lerp(color, new Color(0.2f, 0.2f, 0.2f, 1f), 0.65f);
            return b;
        }

        private static void Icon(Transform parent, ResourceType type, float x, float y, float size)
        {
            Sprite sprite = UiIcons.Get(UiIcons.ForResource(type));
            if (sprite == null) return;
            Image image = MilitaryPanel.NewImage("Icon_" + type, parent, Color.white);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0f, 1f);
            image.rectTransform.pivot = new Vector2(0f, 1f);
            image.rectTransform.anchoredPosition = new Vector2(x, -y);
            image.rectTransform.sizeDelta = new Vector2(size, size);
        }

        // ------------------------------------------------------------------ build

        private void Build(BuildingSelectable building)
        {
            selectable = building;
            Image bg = MilitaryPanel.NewImage("Background", transform, Bg);
            bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;

            RectTransform top = Top(Node("TopBar", transform), 0f, 0f, 1080f, 140f);
            Image topBar = MilitaryPanel.NewImage("Bar", top, Header);
            topBar.rectTransform.anchorMin = Vector2.zero; topBar.rectTransform.anchorMax = Vector2.one;
            topBar.rectTransform.offsetMin = topBar.rectTransform.offsetMax = Vector2.zero;
            topBar.raycastTarget = false;
            Btn(top, Loc.T("hq.close"), Close, new Color(0.2f, 0.22f, 0.24f, 1f), 20f, 25f, 190f, 90f);
            LevelText = Text(top, "", 46, UIColors.TextPrimary, TextAlignmentOptions.Center, 220f, 20f, 640f, 100f);
            LevelText.fontStyle = FontStyles.Bold;
            LevelText.enableAutoSizing = true; // "Karargâh · Seviye 12 → 13" must fit in TR and EN
            LevelText.fontSizeMin = 28f;
            LevelText.fontSizeMax = 46f;
            LevelText.textWrappingMode = TextWrappingModes.NoWrap;
            InfoButton = Btn(top, Loc.T("hq.info"), ShowTable, new Color(0.2f, 0.22f, 0.24f, 1f), 870f, 25f, 190f, 90f);

            // 3D preview of the real HQ model (same visual tier as the base). Built far from the bottom-sheet preview so the two never overlap.
            var raw = new GameObject("Preview", typeof(RectTransform), typeof(RawImage));
            raw.transform.SetParent(transform, false);
            Top((RectTransform)raw.transform, 270f, 150f, 540f, 480f);
            var image = raw.GetComponent<RawImage>();
            image.raycastTarget = false;
            preview = raw.AddComponent<BuildingPreview>();
            preview.Origin = new Vector3(-6000f, 0f, 6000f);
            preview.Bind(image);
            if (building != null) preview.Show(building);

            body = Top(Node("Body", transform), 0f, 640f, 1080f, 1060f);
            bottom = Node("BottomBar", transform);
            bottom.anchorMin = new Vector2(0.5f, 0f); bottom.anchorMax = new Vector2(0.5f, 0f);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.anchoredPosition = Vector2.zero;
            bottom.sizeDelta = new Vector2(1080f, 210f);
            Refresh();
        }

        // ------------------------------------------------------------------ refresh

        private void Clear(RectTransform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
        }

        public void Refresh()
        {
            if (!Game.IsInitialized || body == null) return;
            Clear(body);
            Clear(bottom);
            GoButtons.Clear();
            UpgradeButton = null;
            InstantButton = null;

            BuildingDefinition definition = Game.Buildings.GetDefinition(HqId);
            int level = Game.Buildings.GetLevel(HqId);
            UpgradeCheck check = Game.Upgrades.CheckUpgrade(HqId);
            ConstructionJobData job = Game.Upgrades.GetJob(HqId);
            bool atMax = level >= HeadquartersProgressionConfig.MaxLevel;

            LevelText.text = atMax || job != null
                ? $"{Loc.T("hq.title")}  ·  {string.Format(Loc.T("hq.level"), level)}"
                : $"{Loc.T("hq.title")}  ·  {string.Format(Loc.T("hq.level"), level)} → {level + 1}";

            HeadquartersProgressionConfig.Level now = HeadquartersProgression.Row(level);
            HeadquartersProgressionConfig.Level next = atMax ? null : HeadquartersProgression.Row(level + 1);
            BuildOfficerCard(now, next, level);

            if (atMax)
            {
                BuildMaxCard(level);
                StatusText = Text(bottom, Loc.T("hq.max"), 34, UIColors.Gold, TextAlignmentOptions.Center, 40f, 60f, 1000f, 90f);
                return;
            }

            float y = 470f;
            y = BuildRequirements(definition, check, y);
            if (job == null) BuildResources(check, y); // while building, the cost is already paid
            BuildBottom(check, job);
        }

        private void BuildOfficerCard(HeadquartersProgressionConfig.Level now, HeadquartersProgressionConfig.Level next, int level)
        {
            Panel(body, "OfficerCard", Card, 30f, 0f, 1020f, 455f);
            Panel(body, "OfficerHeader", Header, 30f, 0f, 1020f, 62f);
            Text(body, Loc.T("hq.officer"), 32, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, 55f, 4f, 960f, 56f).fontStyle = FontStyles.Bold;
            if (now == null) return;
            Row("hq.stat.cap", now.officerLevelCap, next?.officerLevelCap, 72f);
            Row("hq.stat.attack", now.officerAttack, next?.officerAttack, 134f);
            Row("hq.stat.sp", now.officerSp, next?.officerSp, 196f);
            Row("hq.stat.defense", now.officerDefense, next?.officerDefense, 258f);
            Row("hq.stat.power", now.headquartersPower, next?.headquartersPower, 320f);
            Row("hq.stat.facility", now.facilityLevelCap, next?.facilityLevelCap, 382f);
            if (level > HeadquartersProgressionConfig.MaxLevel)
                Text(body, string.Format(Loc.T("hq.legacy"), level), 24, UIColors.TextSecondary, TextAlignmentOptions.MidlineRight, 55f, 420f, 970f, 34f);
        }

        private void Row(string key, long current, long? next, float y)
        {
            Text(body, Loc.T(key), 30, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft, 55f, y, 430f, 56f);
            string value = NumberFormatter.Compact(current);
            if (next.HasValue && next.Value != current)
                value += $"  →  <color=#{GoodHex}>{NumberFormatter.Compact(next.Value)} (+{NumberFormatter.Compact(next.Value - current)})</color>";
            Text(body, value, 30, UIColors.TextPrimary, TextAlignmentOptions.MidlineRight, 480f, y, 545f, 56f);
        }

        private void BuildMaxCard(int level)
        {
            Panel(body, "MaxCard", Card, 30f, 470f, 1020f, 300f);
            Text(body, Loc.T("hq.max"), 44, UIColors.Gold, TextAlignmentOptions.Center, 50f, 500f, 980f, 80f).fontStyle = FontStyles.Bold;
            Text(body, string.Format(Loc.T("hq.max.desc"), HeadquartersProgression.OfficerLevelCap(level)), 30, UIColors.TextPrimary, TextAlignmentOptions.Center, 70f, 590f, 940f, 150f);
        }

        private float BuildRequirements(BuildingDefinition definition, UpgradeCheck check, float y)
        {
            List<BuildingRequirement> all = check.target == null ? new List<BuildingRequirement>() : Game.Upgrades.GetRequirements(definition, check.target);
            float height = 62f + Mathf.Max(1, all.Count) * 92f + 10f;
            Panel(body, "RequirementsCard", Card, 30f, y, 1020f, height);
            Panel(body, "RequirementsHeader", Header, 30f, y, 1020f, 62f);
            Text(body, Loc.T("bi.requirements"), 32, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, 55f, y + 4f, 960f, 56f).fontStyle = FontStyles.Bold;
            float rowY = y + 72f;
            if (all.Count == 0)
                Text(body, Loc.T("bi.none"), 30, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft, 55f, rowY, 900f, 82f);
            foreach (BuildingRequirement requirement in all)
            {
                int have = Game.Buildings.GetLevel(requirement.buildingId);
                bool met = have >= requirement.level;
                BuildingDefinition required = Game.Buildings.GetDefinition(requirement.buildingId);
                string name = required != null ? Loc.T(required.nameKey) : requirement.buildingId;
                Text(body, $"<color=#{(met ? GoodHex : BadHex)}>{name}  {string.Format(Loc.T("hq.level"), requirement.level)}  ({have}/{requirement.level})</color>",
                    30, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, 55f, rowY, 760f, 82f);
                if (!met)
                {
                    string target = requirement.buildingId;
                    GoButtons.Add(Btn(body, Loc.T("hq.go"), () => GoTo(target), Go, 830f, rowY, 200f, 82f));
                }
                rowY += 92f;
            }
            return y + height + 12f;
        }

        private void BuildResources(UpgradeCheck check, float y)
        {
            if (check.target == null) return;
            int count = check.target.upgradeCost.Count;
            int rows = (count + 1) / 2;
            float height = 62f + Mathf.Max(1, rows) * 84f + 10f;
            Panel(body, "CostCard", Card, 30f, y, 1020f, height);
            Panel(body, "CostHeader", Header, 30f, y, 1020f, 62f);
            Text(body, Loc.T("bi.cost"), 32, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, 55f, y + 4f, 960f, 56f).fontStyle = FontStyles.Bold;
            for (int i = 0; i < count; i++)
            {
                ResourceAmount cost = check.target.upgradeCost[i];
                float x = 55f + (i % 2) * 500f;
                float rowY = y + 72f + (i / 2) * 84f;
                long have = Game.Wallet.Get(cost.type);
                bool enough = have >= cost.amount;
                Icon(body, cost.type, x, rowY + 8f, 60f);
                Text(body, $"{BuildingInfoPanel.ResourceName(cost.type)}  <color=#{(enough ? GoodHex : BadHex)}>{NumberFormatter.Compact(have)} / {NumberFormatter.Compact(cost.amount)}</color>",
                    30, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, x + 72f, rowY, 410f, 76f);
            }
        }

        private void BuildBottom(UpgradeCheck check, ConstructionJobData job)
        {
            Image bar = MilitaryPanel.NewImage("Bar", bottom, new Color(0.04f, 0.045f, 0.05f, 0.98f));
            bar.rectTransform.anchorMin = Vector2.zero; bar.rectTransform.anchorMax = Vector2.one;
            bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
            bar.raycastTarget = false;

            if (job != null)
            {
                long remaining = Game.Upgrades.RemainingSeconds(job);
                long cost = Game.Upgrades.GetInstantFinishCost(HqId);
                bool canPay = Game.Wallet.Get(ResourceType.Diamonds) >= cost;
                InstantButton = Btn(bottom, $"{Loc.T("bi.speedup")}\n{NumberFormatter.Compact(cost)}", OnSpeedUp, Diamond, 30f, 50f, 470f, 130f, canPay);
                Icon(InstantButton.transform, ResourceType.Diamonds, 24f, 40f, 50f);
                StatusText = Text(bottom, $"{Loc.T("cq.remaining")}: {NumberFormatter.Duration(TimeSpan.FromSeconds(remaining))}", 28, UIColors.Gold, TextAlignmentOptions.Center, 580f, 6f, 470f, 44f);
                UpgradeButton = Btn(bottom, Loc.T("hq.building"), () => { }, UIColors.MilitaryGreen, 580f, 50f, 470f, 130f, false);
                return;
            }

            long seconds = Game.Upgrades.UpgradeSeconds(check.target);
            long diamonds = Game.Upgrades.GetInstantUpgradeCost(HqId);
            bool instantOk = (check.CanUpgrade || check.reason == UpgradeBlockReason.QueueFull) && Game.Wallet.Get(ResourceType.Diamonds) >= diamonds;
            InstantButton = Btn(bottom, $"{Loc.T("hq.instant")}\n{NumberFormatter.Compact(diamonds)}", ConfirmInstant, Diamond, 30f, 50f, 470f, 130f, instantOk);
            Icon(InstantButton.transform, ResourceType.Diamonds, 24f, 40f, 50f);
            string reason = check.CanUpgrade ? "" : $"<color=#{BadHex}>{Loc.T(BuildingInfoPanel.ReasonKey(check.reason))}</color>   ";
            StatusText = Text(bottom, $"{reason}{Loc.T("hq.stat.time")}: {NumberFormatter.Duration(TimeSpan.FromSeconds(seconds))}", 26, UIColors.TextPrimary, TextAlignmentOptions.Center, 30f, 6f, 1020f, 44f);
            UpgradeButton = Btn(bottom, Loc.T("hq.upgrade"), OnUpgrade, UIColors.MilitaryGreen, 580f, 50f, 470f, 130f, check.CanUpgrade);
        }

        // ------------------------------------------------------------------ actions

        private void Message(string text)
        {
            LastMessage = text;
            ToastView.Show(text);
        }

        public void OnUpgrade()
        {
            UpgradeBlockReason reason = Game.Upgrades.TryStartUpgrade(HqId);
            Message(Loc.T(reason == UpgradeBlockReason.None ? "up.started" : BuildingInfoPanel.ReasonKey(reason)));
            Refresh();
        }

        public void ConfirmInstant()
        {
            long diamonds = Game.Upgrades.GetInstantUpgradeCost(HqId);
            ShowConfirm(string.Format(Loc.T("hq.instant.confirm"), NumberFormatter.Compact(diamonds)), DoInstant);
        }

        public void DoInstant()
        {
            UpgradeBlockReason reason = Game.Upgrades.TryInstantUpgrade(HqId);
            Message(reason == UpgradeBlockReason.None
                ? string.Format(Loc.T("hq.done"), Game.Buildings.GetLevel(HqId))
                : Loc.T(BuildingInfoPanel.ReasonKey(reason)));
            if (reason == UpgradeBlockReason.None && selectable != null) preview.Show(selectable);
            Refresh();
        }

        public void OnSpeedUp()
        {
            bool done = Game.Upgrades.TryInstantFinish(HqId);
            Message(done ? string.Format(Loc.T("hq.done"), Game.Buildings.GetLevel(HqId)) : Loc.T("cq.nodiamonds"));
            if (done && selectable != null) preview.Show(selectable);
            Refresh();
        }

        private void GoTo(string buildingId)
        {
            foreach (BuildingSelectable b in FindObjectsByType<BuildingSelectable>())
            {
                if (b.BuildingId != buildingId) continue;
                Close();
                var camera = FindAnyObjectByType<IsometricCameraController>();
                if (camera != null) camera.SelectBuilding(b);
                else GameEvents.RaiseBuildingSelected(b);
                return;
            }
            Message(Loc.T("herodetail.go.hint"));
        }

        // ------------------------------------------------------------------ overlays (own layer: the shared confirm dialog draws below this screen)

        private RectTransform NewOverlay(string name)
        {
            if (overlay != null) Destroy(overlay.gameObject);
            overlay = Node(name, transform);
            overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            Image dim = overlay.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.82f);
            // Fixed 1080-wide frame so every child uses the same top-left coordinates as the body, on any aspect ratio.
            return Top(Node("Frame", overlay), 0f, 0f, 1080f, 1920f);
        }

        public void CloseOverlay()
        {
            if (overlay != null) Destroy(overlay.gameObject);
            overlay = null;
        }

        private void ShowConfirm(string text, Action onYes)
        {
            RectTransform root = NewOverlay("Confirm");
            Panel(root, "Card", Card, 90f, 700f, 900f, 420f);
            Text(root, text, 34, UIColors.TextPrimary, TextAlignmentOptions.Center, 130f, 740f, 820f, 200f);
            Btn(root, Loc.T("hq.close"), CloseOverlay, new Color(0.25f, 0.27f, 0.3f, 1f), 130f, 970f, 380f, 110f);
            Btn(root, Loc.T("hq.instant"), () => { CloseOverlay(); onYes(); }, Diamond, 570f, 970f, 380f, 110f);
        }

        /// <summary>The full 1-30 table from the live V1 config (current level highlighted).</summary>
        public void ShowTable()
        {
            TableRows.Clear();
            RectTransform root = NewOverlay("LevelTable");
            Panel(root, "Card", Card, 20f, 30f, 1040f, 1870f);
            Text(root, Loc.T("hq.table"), 40, UIColors.Gold, TextAlignmentOptions.Center, 40f, 50f, 1000f, 70f).fontStyle = FontStyles.Bold;
            float[] cols = { 30f, 120f, 240f, 400f, 570f, 720f, 890f };
            string[] heads = { Loc.T("hq.col.level"), Loc.T("hq.col.cap"), Loc.T("hq.stat.attack"), Loc.T("hq.stat.sp"), Loc.T("hq.stat.defense"), Loc.T("hq.stat.power"), Loc.T("hq.stat.time") };
            for (int c = 0; c < cols.Length; c++)
                Text(root, heads[c], 22, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft, cols[c] + 20f, 130f, (c + 1 < cols.Length ? cols[c + 1] : 1040f) - cols[c] - 4f, 44f);

            int current = Game.Buildings.GetLevel(HqId);
            float y = 178f;
            foreach (HeadquartersProgressionConfig.Level row in HeadquartersProgression.Config.levels)
            {
                if (row == null) continue;
                if (row.level == current) Panel(root, "Current", Header, 30f, y, 1020f, 52f);
                string[] cells =
                {
                    row.level.ToString(), row.officerLevelCap.ToString(), NumberFormatter.Compact(row.officerAttack), NumberFormatter.Compact(row.officerSp),
                    NumberFormatter.Compact(row.officerDefense), NumberFormatter.Compact(row.headquartersPower),
                    row.durationSeconds <= 0 ? "-" : NumberFormatter.Duration(TimeSpan.FromSeconds(row.durationSeconds))
                };
                TMP_Text first = null;
                for (int c = 0; c < cols.Length; c++)
                {
                    TMP_Text t = Text(root, cells[c], 24, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, cols[c] + 20f, y, (c + 1 < cols.Length ? cols[c + 1] : 1040f) - cols[c] - 4f, 52f);
                    if (c == 0) first = t;
                }
                TableRows.Add(first);
                y += 54f;
            }
            Btn(root, Loc.T("hq.close"), CloseOverlay, new Color(0.25f, 0.27f, 0.3f, 1f), 390f, 1800f, 300f, 90f);
        }
    }
}
