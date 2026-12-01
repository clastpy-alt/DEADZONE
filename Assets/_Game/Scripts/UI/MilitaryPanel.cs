using System;
using System.Collections.Generic;
using System.Text;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// PHASE 04 screen (HUD "Birlikler"): training, squad, battle/base defense and hospital. Built from code on first use so it needs
    /// no scene edits. It only shows state and forwards button presses; all rules live in TroopService, SquadService, BattleService
    /// and HospitalService.
    /// </summary>
    public sealed partial class MilitaryPanel : MonoBehaviour
    {
        public enum Tab { Troops, Squad, Battle, Hospital, Drones, Map, Marches, Radar, Research, Quests, Daily, Events, Calendar, Profile, Mail, Help, Vip, Shop, Pass, Alliance, Season, Convoy }

        private static MilitaryPanel instance;

        private Tab tab = Tab.Troops;
        private int tier = 1;
        private RectTransform content;
        private TMP_Text header;
        private float refreshTimer;
        private BattleReportData replayReport;
        private float replayTime;
        private int replayShownRound = -1;
        private const float ReplaySecondsPerRound = 0.6f;
        private BattleReportData lastReport;
        private readonly Dictionary<Tab, Image> tabImages = new Dictionary<Tab, Image>();
        private readonly Dictionary<Tab, GameObject> tabDots = new Dictionary<Tab, GameObject>();
        private readonly Dictionary<Tab, TMP_Text> tabLabels = new Dictionary<Tab, TMP_Text>();
        private readonly List<Image> groupImages = new List<Image>();
        private readonly List<TMP_Text> groupLabels = new List<TMP_Text>();
        private readonly List<GameObject> groupDots = new List<GameObject>();
        private readonly List<GameObject> subRows = new List<GameObject>();

        /// <summary>Two-level navigation: four groups on top, the tabs of the active group below (instead of twenty buttons at once).</summary>
        private static readonly KeyValuePair<string, Tab[]>[] Groups =
        {
            new KeyValuePair<string, Tab[]>("nav.group.army", new[] { Tab.Troops, Tab.Squad, Tab.Battle, Tab.Hospital, Tab.Drones }),
            new KeyValuePair<string, Tab[]>("nav.group.world", new[] { Tab.Map, Tab.Marches, Tab.Radar, Tab.Convoy, Tab.Alliance, Tab.Season }),
            new KeyValuePair<string, Tab[]>("nav.group.growth", new[] { Tab.Research, Tab.Quests, Tab.Daily, Tab.Events, Tab.Calendar, Tab.Pass }),
            new KeyValuePair<string, Tab[]>("nav.group.account", new[] { Tab.Profile, Tab.Mail, Tab.Help, Tab.Vip, Tab.Shop })
        };

        private static int GroupOf(Tab t)
        {
            for (int i = 0; i < Groups.Length; i++) if (Array.IndexOf(Groups[i].Value, t) >= 0) return i;
            return 0;
        }

        public static void Open(Tab start = Tab.Troops)
        {
            if (!Game.IsInitialized) return;
            if (instance == null) instance = Build();
            instance.tab = start;
            instance.gameObject.SetActive(true);
            instance.Refresh();
        }

        /// <summary>True while the command centre covers the base view (overlays that sit on the base hide themselves then).</summary>
        public static bool IsOpen => instance != null && instance.gameObject.activeSelf;

        public static void Close()
        {
            if (instance != null) instance.gameObject.SetActive(false);
        }

        private void OnDestroy() { if (instance == this) instance = null; }

        private void OnEnable()
        {
            GameEvents.LanguageChanged += Refresh;
            GameEvents.ResourceChanged += OnResource;
        }

        private void OnDisable()
        {
            GameEvents.LanguageChanged -= Refresh;
            GameEvents.ResourceChanged -= OnResource;
        }

        private void OnResource(ResourceType type, long amount) => refreshTimer = 0f;

        private void Update()
        {
            if (replayReport != null && tab == Tab.Battle)
            {
                replayTime += Time.unscaledDeltaTime;
                int round = Mathf.Min((int)(replayTime / ReplaySecondsPerRound), replayReport.timeline.Count - 1);
                if (round != replayShownRound) { replayShownRound = round; Refresh(); }
                if (replayTime > (replayReport.timeline.Count + 2) * ReplaySecondsPerRound) { replayReport = null; replayShownRound = -1; Refresh(); }
            }
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = HasLiveTimers(tab) ? 1f : 5f; // tabs without countdowns are redrawn less often
            Game.Tick();
            if (tab != Tab.Map) Refresh(); // the map has many tiles: it redraws only on actions
        }

        private static bool HasLiveTimers(Tab t) =>
            t == Tab.Troops || t == Tab.Hospital || t == Tab.Marches || t == Tab.Research || t == Tab.Events || t == Tab.Alliance || t == Tab.Season || t == Tab.Radar || t == Tab.Convoy;

        // ------------------------------------------------------------------ construction

        private static MilitaryPanel Build()
        {
            var root = new GameObject("MilitaryPanel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            DontDestroyOnLoad(root);
            var panel = root.AddComponent<MilitaryPanel>();
            panel.BuildLayout();
            return panel;
        }

        private void BuildLayout()
        {
            Image background = NewImage("Background", transform, UIColors.Background);
            Stretch(background.rectTransform, 0, 0, 0, 0);

            var safe = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>();
            safe.SetParent(transform, false);
            Stretch(safe, 24, 60, 24, 24);
            var column = safe.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 12;
            column.childControlHeight = true; column.childControlWidth = true;
            column.childForceExpandHeight = false; column.childForceExpandWidth = true;

            RectTransform top = NewRow(safe, 90);
            header = NewText(top, "", 40, UIColors.Gold, TextAlignmentOptions.MidlineLeft);
            header.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            NewButton(top, "X", Close, 90, UIColors.Danger);

            BuildNavigation(safe);

            var scroll = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
            scroll.transform.SetParent(safe, false);
            scroll.GetComponent<Image>().color = UIColors.WithAlpha(UIColors.Panel, 0.6f);
            scroll.AddComponent<LayoutElement>().flexibleHeight = 1;
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(scroll.transform, false);
            Stretch(viewport, 8, 8, 8, 8);
            content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var list = content.GetComponent<VerticalLayoutGroup>();
            list.spacing = 10; list.childControlHeight = true; list.childControlWidth = true; list.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var rect = scroll.GetComponent<ScrollRect>();
            rect.viewport = viewport; rect.content = content; rect.horizontal = false; rect.movementType = ScrollRect.MovementType.Elastic;
        }

        private void BuildNavigation(RectTransform safe)
        {
            RectTransform groupRow = NewRow(safe, 96);
            for (int g = 0; g < Groups.Length; g++)
            {
                int index = g;
                string key = Groups[g].Key;
                Button chip = NewButton(groupRow, Loc.T(key), () => { tab = Groups[index].Value[0]; Refresh(); }, 0, UIColors.MilitaryGreen);
                chip.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                TMP_Text label = chip.GetComponentInChildren<TMP_Text>();
                label.fontSize = 32; label.fontStyle = FontStyles.Bold;
                label.gameObject.AddComponent<LocalizedText>().SetKey(key);
                groupImages.Add(chip.GetComponent<Image>());
                groupLabels.Add(label);
                groupDots.Add(AddDot(chip.transform));
            }

            for (int g = 0; g < Groups.Length; g++)
            {
                RectTransform row = NewRow(safe, 88);
                row.gameObject.SetActive(false);
                subRows.Add(row.gameObject);
                foreach (Tab t in Groups[g].Value) AddTab(row, t, TabKey(t));
            }
        }

        private static string TabKey(Tab t)
        {
            switch (t)
            {
                case Tab.Troops: return "troop.title";
                case Tab.Squad: return "combat.squad";
                case Tab.Battle: return "combat.title";
                case Tab.Hospital: return "combat.hospital";
                case Tab.Drones: return "drone.title";
                case Tab.Map: return "world.title";
                case Tab.Marches: return "world.marches";
                case Tab.Radar: return "radar.title";
                case Tab.Convoy: return "fuelrun.title";
                case Tab.Research: return "research.title";
                case Tab.Quests: return "quests.title";
                case Tab.Daily: return "daily.title";
                case Tab.Events: return "events.title";
                case Tab.Calendar: return "calendar.title";
                case Tab.Profile: return "profile.title";
                case Tab.Mail: return "mail.title";
                case Tab.Help: return "help.title";
                case Tab.Vip: return "vip.title";
                case Tab.Shop: return "shop.title";
                case Tab.Pass: return "pass.title";
                case Tab.Alliance: return "alliance.title";
                default: return "season.title";
            }
        }

        private static GameObject AddDot(Transform parent)
        {
            // Red dot: something is waiting to be claimed here.
            Image dot = NewImage("Dot", parent, UIColors.Danger);
            dot.raycastTarget = false;
            RectTransform dotRect = dot.rectTransform;
            dotRect.anchorMin = dotRect.anchorMax = new Vector2(1f, 1f);
            dotRect.pivot = new Vector2(1f, 1f);
            dotRect.anchoredPosition = new Vector2(-6f, -6f);
            dotRect.sizeDelta = new Vector2(20f, 20f);
            dot.gameObject.SetActive(false);
            return dot.gameObject;
        }

        private void AddTab(RectTransform parent, Tab value, string key)
        {
            Button button = NewButton(parent, Loc.T(key), () => { tab = value; Refresh(); }, 0, UIColors.MilitaryGreen);
            button.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            tabImages[value] = button.GetComponent<Image>();
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            label.fontSize = 26;
            label.enableAutoSizing = true; label.fontSizeMin = 18; label.fontSizeMax = 26;
            label.gameObject.AddComponent<LocalizedText>().SetKey(key);
            tabLabels[value] = label;
            tabDots[value] = AddDot(button.transform);
        }

        /// <summary>True when the tab has a reward waiting. Cheap checks only: it runs on every refresh.</summary>
        private static bool HasClaimable(Tab t)
        {
            switch (t)
            {
                case Tab.Quests: return Game.Quests.ClaimableCount() > 0;
                case Tab.Daily: return Game.Daily.CanClaimLogin || Game.Daily.CanClaimChest || Game.Daily.CanClaimWeekly || Game.Daily.CanClaimNewPlayer || Game.Daily.CanClaimReturn;
                case Tab.Events: return Game.Events.ClaimableCount() > 0 || Game.ArmsRace.ClaimableCount() > 0;
                case Tab.Mail: return Game.Mail.HasAttention;
                case Tab.Vip: return Game.Vip.CanClaimChest;
                case Tab.Shop: return Game.Purchases.CanClaimMembership;
                case Tab.Alliance: return Game.Alliance.Joined && (Game.Alliance.CanClaimTitan || Game.Alliance.CanClaimCompetition || Game.Territory.CanClaimWeekly);
                case Tab.Season: return Game.Season.CanClaimFront || Game.Season.CanClaimServerReward;
                case Tab.Convoy: return ConvoyNeedsAttention();
                default: return false;
            }
        }

        // ------------------------------------------------------------------ refresh

        private void Refresh()
        {
            if (content == null || !Game.IsInitialized) return;
            ApplyBattleSceneResult();
            header.text = Loc.T("panel.command") + "  ·  " + Loc.T("hud.power") + " " + NumberFormatter.Compact(Game.Player.combatPower);
            Progress.QuestView? goal = Game.Quests.NextGoal();
            if (goal.HasValue)
                header.text += "\n<size=22><color=#D4AF63>" + Loc.T("goal.next") + ": " + Loc.T(goal.Value.definition.nameKey) + " (" + NumberFormatter.Compact(goal.Value.progress) + "/" + NumberFormatter.Compact(goal.Value.definition.target) + ")" + (goal.Value.Claimable ? " OK" : "") + "</color></size>";
            int group = GroupOf(tab);
            for (int g = 0; g < Groups.Length; g++)
            {
                bool active = g == group;
                groupImages[g].color = active ? UIColors.Gold : UIColors.MilitaryGreen;
                groupLabels[g].color = active ? UIColors.Background : UIColors.TextPrimary;
                subRows[g].SetActive(active);
                bool pending = false;
                foreach (Tab t in Groups[g].Value) pending |= HasClaimable(t);
                groupDots[g].SetActive(pending && !active);
            }
            foreach (KeyValuePair<Tab, Image> pair in tabImages)
            {
                bool selected = pair.Key == tab;
                pair.Value.color = selected ? UIColors.WithAlpha(UIColors.Gold, 0.22f) : UIColors.WithAlpha(UIColors.MilitaryGreen, 0.55f);
                tabLabels[pair.Key].color = selected ? UIColors.Gold : UIColors.TextPrimary;
                tabLabels[pair.Key].fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            }
            foreach (KeyValuePair<Tab, GameObject> pair in tabDots) pair.Value.SetActive(HasClaimable(pair.Key));

            if (tab == Tab.Map && ShowMapScreen()) return;   // the world tab is the full-screen map
            if (mapScreen != null) mapScreen.Hide();
            if (tab == Tab.Research && ShowTechScreen()) return;   // the research tab is the full-screen technology honeycomb
            if (techScreen != null) techScreen.Hide();

            DetachMapView(); // the 3D map keeps its camera state: parked before the content is cleared
            ReleaseTiles(); // pooled map tiles go back before their parent is destroyed
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            switch (tab)
            {
                case Tab.Troops: DrawTroops(); break;
                case Tab.Squad: DrawSquad(); break;
                case Tab.Battle: DrawBattle(); break;
                case Tab.Drones: DrawDrones(); break;
                case Tab.Map: DrawMap(); break;
                case Tab.Marches: DrawMarches(); break;
                case Tab.Radar: DrawRadar(); break;
                case Tab.Research: DrawResearch(); break;
                case Tab.Quests: DrawQuests(); break;
                case Tab.Daily: DrawDaily(); break;
                case Tab.Events: DrawEvents(); break;
                case Tab.Calendar: DrawCalendar(); break;
                case Tab.Profile: DrawProfile(); break;
                case Tab.Mail: DrawMail(); break;
                case Tab.Help: DrawHelp(); break;
                case Tab.Vip: DrawVip(); break;
                case Tab.Shop: DrawShop(); break;
                case Tab.Pass: DrawPass(); break;
                case Tab.Alliance: DrawAlliance(); break;
                case Tab.Season: DrawSeason(); break;
                case Tab.Convoy: DrawConvoy(); break;
                case Tab.Hospital: DrawHospital(); break;
                default: NewText(content, "?", 28, UIColors.TextSecondary); break;
            }
        }

        internal static string L(string key, params object[] args) => string.Format(Loc.T(key), args);

        private void Act(Action action) { action(); refreshTimer = 0f; Refresh(); }

        private void Block(TrainBlockReason reason) { if (reason != TrainBlockReason.None) ToastView.Warn(Loc.T("troop.block." + reason)); }

        private static string CostText(TroopDefinition d, int quantity)
        {
            var sb = new StringBuilder();
            foreach (ResourceAmount c in d.cost) sb.Append(NumberFormatter.Compact(c.amount * quantity)).Append(' ').Append(ResName(c.type)).Append("  ");
            return sb.ToString().TrimEnd();
        }

        // ------------------------------------------------------------------ troops tab

        private void DrawTroops()
        {
            RectTransform tiers = NewRow(content, 80);
            for (int t = 1; t <= TroopCatalog.ActiveTiers; t++)
            {
                int captured = t;
                Button b = NewButton(tiers, L("troop.tier", t), () => { tier = captured; Refresh(); }, 0, tier == t ? UIColors.Gold : UIColors.MilitaryGreen);
                b.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            NewText(content, Loc.T("troop.queue"), 34, UIColors.Gold);
            bool any = false;
            foreach (TrainingJobData job in new List<TrainingJobData>(Game.Troops.Queue))
            {
                any = true;
                TroopDefinition d = TroopCatalog.Get(job.troopId);
                RectTransform row = NewRow(content, 90);
                var label = NewText(row, $"{Loc.T(d.nameKey)} T{d.tier} x{job.quantity}  {NumberFormatter.Duration(TimeSpan.FromSeconds(Game.Troops.RemainingSeconds(job)))}", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft);
                label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string id = job.jobId;
                long gem = Game.Troops.GetInstantFinishCost(id);
                NewButton(row, gem + " " + Loc.T("res.diamonds"), () => Act(() => { if (!Game.Troops.TryInstantFinish(id)) ToastView.Warn(Loc.T("troop.block.CannotAfford")); }), 150, UIColors.Info);
                NewButton(row, Loc.T("inventory.summary"), () => SpeedupPickerDialog.Open(Deadzone.Inventory.ItemTargetKind.Training, id), 190, UIColors.Gold);
                NewButton(row, Loc.T("mil.cancel"), () => Act(() => Game.Troops.Cancel(id)), 170, UIColors.Danger);
            }
            if (!any) NewText(content, Loc.T("troop.queue.empty"), 26, UIColors.TextSecondary);

            foreach (TroopDefinition d in TroopCatalog.All)
            {
                if (d.tier != tier || !d.active) continue;
                long count = Game.Troops.GetCount(d.troopId);
                TrainBlockReason locked = Game.Troops.UnlockReason(d);
                string lockText = locked == TrainBlockReason.None ? "" : "\n<size=22><color=#D94B4B>" + Loc.T("troop.block." + locked) + " (HQ " + d.requiredHeadquarters + " · " + d.requiredBuildingLevel + (string.IsNullOrEmpty(d.requiredResearchId) ? "" : " · " + Loc.T("research." + d.requiredResearchId) + " " + d.requiredResearchLevel) + ")</color></size>";
                RectTransform card = NewCard(content, locked == TrainBlockReason.None ? 150 : 190);
                NewText(card, $"{Loc.T(d.nameKey)}  {L("troop.count", count)}\n<size=24><color=#8C97A3>{Loc.T("troop.stat.attack")} {d.attack} · {Loc.T("troop.stat.defense")} {d.defense} · {Loc.T("troop.stat.health")} {d.health}\n{CostText(d, 1)} · {NumberFormatter.Duration(TimeSpan.FromSeconds(d.trainSeconds))}</color></size>{lockText}", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string troopId = d.troopId;
                bool ok = Game.Troops.CanTrain(troopId, 1) == TrainBlockReason.None;
                NewButton(card, "x1", () => Act(() => Block(Game.Troops.Train(troopId, 1))), 100, ok ? UIColors.Success : UIColors.TextSecondary);
                NewButton(card, "x10", () => Act(() => Block(Game.Troops.Train(troopId, 10))), 110, UIColors.Success);
                if (d.tier > 1)
                {
                    string lower = TroopCatalog.IdFor(d.unitId, d.tier - 1);
                    NewButton(card, "UP", () => Act(() => Block(Game.Troops.Promote(lower, 1))), 80, UIColors.Gold);
                }
            }
        }

        // ------------------------------------------------------------------ squad tab

        private void DrawSquad()
        {
            SquadService squad = Game.Squad;
            NewText(content, $"{L("combat.capacity", squad.TroopCount, squad.Capacity)} · {Loc.T("hud.power")} {NumberFormatter.Compact(squad.GetPower())} · {L("combat.synergy", LocaleFormat.Decimal(squad.SynergyPercent, "0.#", Loc.Current))}", 28, UIColors.TextPrimary);

            RectTransform presets = NewRow(content, 80);
            foreach (FormationPreset p in Enum.GetValues(typeof(FormationPreset)))
            {
                FormationPreset captured = p;
                Button b = NewButton(presets, Loc.T("combat.preset." + p.ToString().ToLowerInvariant()), () => Act(() => squad.SetPreset(captured)), 0, squad.Squad.preset == p ? UIColors.Gold : UIColors.MilitaryGreen);
                b.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }
            DrawFormationAdvice(squad);
            DrawQuickAssembly(squad);
            DrawPresetEffect(squad);
            DrawSquadTemplates(squad);

            foreach (HeroInstanceData hero in Game.Heroes.Owned)
            {
                HeroDefinition def = Game.Heroes.GetDefinition(hero.heroId);
                if (def == null) continue;
                bool inSquad = squad.Squad.heroIds.Contains(hero.heroId);
                RectTransform card = NewCard(content, 100);
                NewText(card, $"{Loc.T(def.nameKey)}  Lv.{hero.level}  *{hero.stars}\n<size=21>{HeroAbilityLine(def, hero)}</size>", 30, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string id = hero.heroId;
                NewButton(card, Loc.T(inSquad ? "mil.hero.remove" : "mil.hero.add"), () => Act(() => { if (inSquad) squad.RemoveHero(id); else if (squad.AddHero(id) != SquadResult.Success) ToastView.Warn(Loc.T("combat.block.EmptySquad")); }), 220, inSquad ? UIColors.Danger : UIColors.Success);
            }

            foreach (TroopStackData stack in Game.Troops.Stock)
            {
                TroopDefinition d = TroopCatalog.Get(stack.troopId);
                if (d == null || stack.count <= 0) continue;
                SquadSlotData slot = squad.Squad.slots.Find(s => s.troopId == stack.troopId);
                long inSquad = slot?.count ?? 0;
                CombatRow row = slot?.row ?? SquadService.DefaultRow(d.branch);
                RectTransform card = NewCard(content, 110);
                NewText(card, $"{Loc.T(d.nameKey)} T{d.tier}  {inSquad}/{stack.count}", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string id = stack.troopId;
                long total = stack.count;
                NewButton(card, row == CombatRow.Front ? Loc.T("combat.front") : Loc.T("combat.back"), () => Act(() => squad.SetTroops(id, inSquad, row == CombatRow.Front ? CombatRow.Back : CombatRow.Front)), 150, UIColors.Info);
                NewButton(card, "-10", () => Act(() => squad.SetTroops(id, Math.Max(0, inSquad - 10), row)), 90, UIColors.Danger);
                NewButton(card, "+10", () => Act(() => { if (squad.SetTroops(id, Math.Min(total, inSquad + 10), row) == SquadResult.OverCapacity) ToastView.Warn(Loc.T("troop.block.QuantityTooHigh")); }), 90, UIColors.Success);
            }
        }

        /// <summary>DZ-023: a blocked fight is reported here (no pointless scene trip); otherwise the panel closes and Battle.unity runs the fight.</summary>
        private void GoToBattle(BattleBlockReason precheck, Action queue)
        {
            if (precheck != BattleBlockReason.None) { ShowResult(precheck); return; }
            queue();
            tab = Tab.Battle;
            Close();
            SceneLoader.Load(SceneNames.Battle);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void HookBattleReturn()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>Back on Base after Battle.unity: reopen the battle tab so the report (or block reason) is shown.</summary>
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == SceneNames.Base && BattlePresentationSession.HasResult && Game.IsInitialized) Open(Tab.Battle);
        }

        private void ApplyBattleSceneResult()
        {
            if (BattlePresentationSession.LastBlockReason == BattleBlockReason.None && BattlePresentationSession.LastReport == null) return;
            ShowResult(BattlePresentationSession.LastBlockReason);
            if (BattlePresentationSession.LastReport != null)
            {
                lastReport = BattlePresentationSession.LastReport;
                BattleResultScreen.Show(lastReport); // full-screen result above this panel; the report card below stays for later
            }
            tab = Tab.Battle;
            BattlePresentationSession.ConsumeResult();
        }

        // ------------------------------------------------------------------ battle tab

        private void DrawBattle()
        {
            BattleService battles = Game.Battles;
            NewText(content, L("combat.energy", Game.Wallet.Get(ResourceType.Energy)), 28, UIColors.TextSecondary);

            int start = Math.Max(1, battles.NextStage - 2);
            for (int stage = battles.NextStage; stage >= start; stage--)
            {
                int captured = stage;
                StageDefinition def = StageCatalog.Get(stage);
                RectTransform card = NewCard(content, 110);
                NewText(card, $"{L("combat.stage", stage)}{(def.isBoss ? "  [B]" : "")}  ·  {L("combat.energy", def.energyCost)}", 30, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(card, Loc.T("combat.fight"), () => GoToBattle(battles.CanFightStage(captured), () => BattlePresentationSession.QueueStageFight(captured)), 200, UIColors.Success);
            }

            RectTransform defense = NewCard(content, 140);
            NewText(defense, $"{L("combat.wave", battles.Progress.defenseWave)}\n<size=24><color=#8C97A3>{L("combat.basehealth", battles.BaseHealth, battles.MaxBaseHealth)}</color></size>", 30, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            NewButton(defense, Loc.T("combat.defend"), () => GoToBattle(battles.CanDefend(), BattlePresentationSession.QueueDefenseWave), 190, UIColors.Success);
            NewButton(defense, Loc.T("combat.repair"), () => Act(() => battles.RepairBase()), 150, UIColors.Info);

            if (lastReport != null) DrawReport(lastReport, Loc.T("combat.reports"));
            for (int i = 0; i < battles.Reports.Count && i < 5; i++)
            {
                if (battles.Reports[i] == lastReport) continue;
                DrawReport(battles.Reports[i], battles.Reports[i].title);
            }
        }

        private void ShowResult(BattleBlockReason reason)
        {
            if (reason != BattleBlockReason.None) { lastReport = null; ToastView.Warn(Loc.T("combat.block." + reason)); }
        }

        private static string Bar(long alive, long initial)
        {
            const int width = 14;
            int filled = initial <= 0 ? 0 : (int)System.Math.Ceiling(width * (double)alive / initial);
            filled = Mathf.Clamp(filled, alive > 0 ? 1 : 0, width);
            return new string('#', filled) + new string('-', width - filled);
        }

        /// <summary>Replay of a fight: one bar per group, advancing round by round.</summary>
        private void DrawReplay(BattleReportData report)
        {
            int round = Mathf.Clamp(replayShownRound, 0, report.timeline.Count - 1);
            long[] alive = report.timeline[round];
            var sb = new System.Text.StringBuilder();
            sb.Append(L("battle.round", round, report.timeline.Count - 1)).Append('\n');
            for (int i = 0; i < report.lines.Count && i < alive.Length; i++)
            {
                BattleReportLine line = report.lines[i];
                string color = line.side == CombatSide.Player ? "#4CAF72" : "#D94B4B";
                string name = line.nameKey != null && Loc.Has(line.nameKey) ? Loc.T(line.nameKey) : line.nameKey;
                sb.Append("<color=").Append(color).Append('>').Append(Bar(alive[i], line.initial)).Append("</color> ").Append(name).Append(' ').Append(alive[i]).Append('/').Append(line.initial).Append('\n');
            }
            NewText(NewCard(content, 60 + 34 * report.lines.Count), sb.ToString().TrimEnd(), 22, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        private void DrawReport(BattleReportData report, string title)
        {
            var sb = new StringBuilder();
            sb.Append(report.victory ? "<color=#4CAF72>" + Loc.T("combat.victory") : "<color=#D94B4B>" + Loc.T("combat.defeat")).Append("</color>  ")
              .Append(title).Append("  ").Append(L("combat.rounds", report.rounds)).Append('\n');
            sb.Append("<size=24><color=#8C97A3>");
            long lost = 0; foreach (TroopStackData c in report.casualties) lost += c.count;
            long hurt = 0; foreach (TroopStackData c in report.injured) hurt += c.count;
            sb.Append(Loc.T("combat.casualties")).Append(": ").Append(lost).Append(" · ").Append(Loc.T("combat.injured")).Append(": ").Append(hurt);
            if (report.rewards.Count > 0)
            {
                sb.Append('\n').Append(Loc.T("combat.rewards")).Append(": ");
                foreach (ResourceAmount r in report.rewards) sb.Append(NumberFormatter.Compact(r.amount)).Append(' ').Append(ResName(r.type)).Append("  ");
            }
            sb.Append("</color></size>");
            RectTransform reportCard = NewCard(content, 130);
            NewText(reportCard, sb.ToString(), 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            BattleAdvice advice = BattleAdvisor.Analyze(report);
            if (advice.kind != BattleAdviceKind.None) DrawAdvice(report, advice);
            if (report.timeline != null && report.timeline.Count > 1)
            {
                NewButton(reportCard, Loc.T("battle.replay"), () => { replayReport = report; replayTime = 0f; replayShownRound = 0; Refresh(); }, 190, UIColors.Info);
                if (replayReport == report) DrawReplay(report);
            }
        }

        // ------------------------------------------------------------------ hospital tab

        private void DrawHospital()
        {
            HospitalService hospital = Game.Hospital;
            NewText(content, $"{Loc.T("combat.injured")}: {hospital.TotalInjured} / {hospital.Capacity}", 32, UIColors.Gold);

            foreach (HealingJobData job in new List<HealingJobData>(hospital.Queue))
            {
                TroopDefinition d = TroopCatalog.Get(job.troopId);
                RectTransform row = NewRow(content, 90);
                NewText(row, $"{Loc.T(d.nameKey)} T{d.tier} x{job.quantity}  {NumberFormatter.Duration(TimeSpan.FromSeconds(hospital.RemainingSeconds(job)))}", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string id = job.jobId;
                NewButton(row, hospital.GetInstantFinishCost(id) + " " + Loc.T("res.diamonds"), () => Act(() => hospital.TryInstantFinish(id)), 150, UIColors.Info);
                NewButton(row, Loc.T("mil.cancel"), () => Act(() => hospital.Cancel(id)), 170, UIColors.Danger);
            }

            if (hospital.TotalInjured == 0) NewText(content, Loc.T("mil.none"), 26, UIColors.TextSecondary);
            foreach (TroopStackData stack in new List<TroopStackData>(hospital.Injured))
            {
                TroopDefinition d = TroopCatalog.Get(stack.troopId);
                if (d == null) continue;
                RectTransform card = NewCard(content, 110);
                NewText(card, $"{Loc.T(d.nameKey)} T{d.tier}  x{stack.count}", 30, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string id = stack.troopId;
                long n = stack.count;
                NewButton(card, Loc.T("combat.heal"), () => Act(() =>
                {
                    HealResult r = hospital.Heal(id, n);
                    if (r != HealResult.Success) ToastView.Warn(Loc.T(r == HealResult.CannotAfford ? "troop.block.CannotAfford" : "troop.block.QueueBusy"));
                }), 200, UIColors.Success);
            }
        }

        // ------------------------------------------------------------------ small uGUI helpers

        internal static void Stretch(RectTransform rt, float left, float top, float right, float bottom)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
        }

        internal static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        internal static RectTransform NewRow(Transform parent, float height)
        {
            var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 10; layout.childControlHeight = true; layout.childControlWidth = true;
            layout.childForceExpandWidth = false; layout.childForceExpandHeight = true; layout.childAlignment = TextAnchor.MiddleCenter;
            go.GetComponent<LayoutElement>().minHeight = height;
            go.GetComponent<LayoutElement>().preferredHeight = height;
            go.GetComponent<LayoutElement>().flexibleHeight = 0; // a layout group would otherwise ask for all free height (its children force-expand)
            return (RectTransform)go.transform;
        }

        internal static RectTransform NewCard(Transform parent, float height)
        {
            RectTransform row = NewRow(parent, height);
            row.gameObject.AddComponent<Image>().color = UIColors.WithAlpha(UIColors.Panel, 0.95f);
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(16, 16, 8, 8);
            return row;
        }

        internal static TMP_Text NewText(Transform parent, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text; tmp.fontSize = size; tmp.color = color; tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal; tmp.overflowMode = TextOverflowModes.Truncate; tmp.richText = true;
            return tmp;
        }

        internal static Button NewButton(Transform parent, string label, Action onClick, float width, Color color)
        {
            var go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            if (width > 0)
            {
                var layout = go.AddComponent<LayoutElement>();
                layout.minWidth = width; layout.preferredWidth = width;
            }
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(() => onClick());
            TMP_Text text = NewText(go.transform, label, 28, UIColors.TextPrimary, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, 4, 4, 4, 4);
            return button;
        }
    }
}
