using System;
using System.Collections;
using System.Collections.Generic;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// Full-screen result of a fight: victory/defeat header with a pulsing emblem, own losses on the left, rewards counting up on the right,
    /// "Repeat" and "Close" at the bottom. Data: <see cref="BattleReportData"/> through <see cref="BattleResultSummary"/>.
    /// Shown above the military panel (sorting order 300) with a 0.3 s scale-in from zero (UIPanel).
    /// A prefab at Resources/UI/BattleResultScreen (Tools > DEADZONE > UI > Generate Battle Result Screen) overrides the built-in layout.
    /// </summary>
    public sealed class BattleResultScreen : MonoBehaviour
    {
        public const int SortingOrder = 300; // above the panels (60), below the celebration effect (400) and the loading overlay (450)
        public const float ScaleInSeconds = 0.3f;
        public const string ResourcePath = "UI/BattleResultScreen";

        private static BattleResultScreen instance;

        [SerializeField] private UIPanel panel;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform window;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private RectTransform emblem;
        [SerializeField] private Image emblemOuter;
        [SerializeField] private Image emblemInner;
        [SerializeField] private RectTransform lossList;
        [SerializeField] private RectTransform rewardList;
        [SerializeField] private TMP_Text lossHeader;
        [SerializeField] private TMP_Text rewardHeader;
        [SerializeField] private Button repeatButton;
        [SerializeField] private Button closeButton;

        private Action onRepeat;
        private Coroutine reveal;
        private readonly List<(AnimatedCounter counter, long amount)> pendingRewards = new List<(AnimatedCounter, long)>();

        public static bool IsOpen => instance != null && instance.panel != null && instance.panel.IsOpen;
        public static BattleResultScreen Current => instance;
        public bool CanRepeat => repeatButton != null && repeatButton.gameObject.activeSelf;

        // ------------------------------------------------------------------ public API

        /// <summary>Opens the screen for a finished fight. <paramref name="repeat"/> null = repeat the last queued fight, hidden when there is none.</summary>
        public static void Show(BattleReportData report, Action repeat = null)
        {
            if (report == null) return;
            AudioDirector.Play(report.victory ? Sfx.Victory : Sfx.Defeat);
            if (instance == null) instance = Build();
            instance.Present(BattleResultSummary.From(report), repeat ?? (CanRepeatLastFight ? (Action)RepeatLastFight : null));
        }

        public static void Hide()
        {
            if (instance != null && instance.panel != null && instance.panel.IsOpen) instance.panel.Hide();
        }

        public static bool CanRepeatLastFight => BattlePresentationSession.LastQueuedDefense || BattlePresentationSession.LastQueuedStage > 0;

        /// <summary>Starts the same stage or defense wave again (same checks as the battle tab). A blocked fight is reported in a toast and the screen stays.</summary>
        public static void RepeatLastFight()
        {
            if (!Game.IsInitialized || !CanRepeatLastFight) return;
            BattleService battles = Game.Battles;
            bool defense = BattlePresentationSession.LastQueuedDefense;
            int stage = BattlePresentationSession.LastQueuedStage;
            BattleBlockReason reason = defense ? battles.CanDefend() : battles.CanFightStage(stage);
            if (reason != BattleBlockReason.None)
            {
                ToastView.Warn(Loc.T("combat.block." + reason));
                return;
            }
            if (defense) BattlePresentationSession.QueueDefenseWave(); else BattlePresentationSession.QueueStageFight(stage);
            Hide();
            MilitaryPanel.Close();
            SceneLoader.Load(SceneNames.Battle);
        }

        // ------------------------------------------------------------------ content

        private void Present(BattleResultSummary summary, Action repeat)
        {
            Fill(summary, repeat);
            if (group != null) group.alpha = 1f;   // UIPanel would otherwise fade/scale from 0.92: this screen grows from zero
            if (window != null) window.localScale = Vector3.zero;
            gameObject.SetActive(true);
            if (panel != null) { panel.SetDuration(ScaleInSeconds); panel.Show(); }
            if (reveal != null) StopCoroutine(reveal); // not StopAllCoroutines: the panel's own scale-in runs on this object too
            reveal = StartCoroutine(RevealAfterScaleIn());
        }

        private IEnumerator RevealAfterScaleIn()
        {
            yield return new WaitForSecondsRealtime(ScaleInSeconds);
            reveal = null;
            RevealRewards();
        }

        /// <summary>Fills the screen from a summary. Reward numbers stay at 0 until <see cref="RevealRewards"/>.</summary>
        public void Fill(BattleResultSummary summary, Action repeat)
        {
            onRepeat = repeat;
            pendingRewards.Clear();
            Clear(lossList);
            Clear(rewardList);

            Color tone = summary.victory ? UIColors.Success : UIColors.Danger;
            titleText.text = Loc.T(summary.victory ? "combat.victory" : "combat.defeat");
            titleText.color = tone;
            emblemOuter.color = UIColors.WithAlpha(tone, 0.35f);
            emblemInner.color = tone;
            subtitleText.text = string.IsNullOrEmpty(summary.title)
                ? string.Format(Loc.T("combat.rounds"), summary.rounds)
                : summary.title + "  ·  " + string.Format(Loc.T("combat.rounds"), summary.rounds);
            lossHeader.text = Loc.T("ui.battleresult.losses");
            rewardHeader.text = Loc.T("ui.battleresult.rewards");
            SetLabel(repeatButton, Loc.T("ui.battleresult.repeat"));
            SetLabel(closeButton, Loc.T("ui.battleresult.close"));
            repeatButton.gameObject.SetActive(repeat != null);

            FillLosses(summary);
            FillRewards(summary);
        }

        private void FillLosses(BattleResultSummary summary)
        {
            int rows = 0;
            foreach (BattleResultSummary.Loss hero in summary.heroes)
            {
                RectTransform row = AddRow(lossList);
                AddPortrait(row, PortraitFor(hero.nameKey), UIColors.Gold);
                AddLabel(row, NameOf(hero.nameKey), 30, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, true);
                bool fallen = hero.lost > 0;
                AddLabel(row, Loc.T(fallen ? "ui.battleresult.hero.fallen" : "ui.battleresult.hero.alive"), 26, fallen ? UIColors.Danger : UIColors.Success, TextAlignmentOptions.MidlineRight, false);
                rows++;
            }

            int troopRows = Math.Min(summary.troopLosses.Count, Math.Max(0, BattleResultSummary.MaxLossRows - rows));
            for (int i = 0; i < troopRows; i++)
            {
                BattleResultSummary.Loss loss = summary.troopLosses[i];
                RectTransform row = AddRow(lossList);
                AddPortrait(row, null, UIColors.Silver);
                AddLabel(row, NameOf(loss.nameKey), 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, true);
                AddLabel(row, "-" + NumberFormatter.Compact(loss.lost) + " / " + NumberFormatter.Compact(loss.initial), 28, UIColors.Danger, TextAlignmentOptions.MidlineRight, false);
                rows++;
            }

            if (summary.HiddenTroopRows > 0)
                AddLabel(AddRow(lossList), string.Format(Loc.T("ui.battleresult.more"), summary.HiddenTroopRows), 24, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft, true);
            if (summary.troopsInjured > 0)
                AddLabel(AddRow(lossList), string.Format(Loc.T("ui.battleresult.injured"), NumberFormatter.Compact(summary.troopsInjured)), 26, UIColors.Gold, TextAlignmentOptions.MidlineLeft, true);
            if (summary.troopLosses.Count == 0 && summary.troopsInjured == 0 && summary.heroes.Count == 0)
                AddLabel(AddRow(lossList), Loc.T("ui.battleresult.nolosses"), 28, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft, true);
        }

        private void FillRewards(BattleResultSummary summary)
        {
            foreach (ResourceAmount reward in summary.rewards) AddRewardRow(ResName(reward.type), reward.amount);
            if (summary.heroExperience > 0) AddRewardRow(Loc.T("ui.battleresult.xp"), summary.heroExperience);
            if (summary.rewards.Count == 0 && summary.heroExperience <= 0)
                AddLabel(AddRow(rewardList), Loc.T("ui.battleresult.norewards"), 28, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft, true);
        }

        private void AddRewardRow(string name, long amount)
        {
            RectTransform row = AddRow(rewardList);
            AddPortrait(row, null, UIColors.Gold, "Icon_PH");
            AddLabel(row, name, 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, true);
            TMP_Text value = AddLabel(row, "+0", 32, UIColors.Gold, TextAlignmentOptions.MidlineRight, false);
            var counter = value.gameObject.AddComponent<AnimatedCounter>();
            counter.Bind(value, number => "+" + NumberFormatter.Compact(number));
            counter.SetValue(0, false);
            pendingRewards.Add((counter, amount));
        }

        /// <summary>Starts the reward numbers rolling up from 0 (called when the scale-in ended; tests call it directly).</summary>
        public void RevealRewards()
        {
            foreach ((AnimatedCounter counter, long amount) in pendingRewards)
                if (counter != null) counter.SetValue(amount, true);
            FlyRewardsToHud();
        }

        /// <summary>UI-004: each reward row sends an icon to the resource HUD once its number starts rolling.</summary>
        private void FlyRewardsToHud()
        {
            if (!Application.isPlaying || pendingRewards.Count == 0) return;
            FlyingRewardSystem system = FlyingRewardSystem.EnsureExists();
            Vector2 target = new Vector2(Screen.width * 0.5f, Screen.height * 0.92f);
            foreach ((AnimatedCounter counter, long amount) in pendingRewards)
            {
                if (counter == null || amount <= 0) continue;
                var rect = counter.transform as RectTransform;
                if (rect == null) continue;
                Vector2 from = RectTransformUtility.WorldToScreenPoint(null, rect.position);
                system.Fly(null, from, target, (int)System.Math.Min(amount, int.MaxValue));
            }
        }

        public IReadOnlyList<(AnimatedCounter counter, long amount)> PendingRewards => pendingRewards;
        public RectTransform LossList => lossList;
        public RectTransform RewardList => rewardList;
        public string TitleText => titleText != null ? titleText.text : null;

        private static string NameOf(string key) => key != null && Loc.Has(key) ? Loc.T(key) : key;
        private static string ResName(ResourceType type) => Loc.T("res." + type.ToString().ToLowerInvariant());

        private static Sprite PortraitFor(string nameKey)
        {
            if (!Game.IsInitialized || Game.HeroDb == null || nameKey == null) return null;
            foreach (HeroDefinition hero in Game.HeroDb.definitions)
                if (hero != null && hero.nameKey == nameKey) return hero.avatar != null ? hero.avatar : hero.portrait;
            return null;
        }

        // ------------------------------------------------------------------ buttons and motion

        private void OnEnable()
        {
            if (repeatButton != null) repeatButton.onClick.AddListener(OnRepeatClicked);
            if (closeButton != null) closeButton.onClick.AddListener(OnCloseClicked);
        }

        private void OnDisable()
        {
            if (repeatButton != null) repeatButton.onClick.RemoveListener(OnRepeatClicked);
            if (closeButton != null) closeButton.onClick.RemoveListener(OnCloseClicked);
        }

        private void OnRepeatClicked() => onRepeat?.Invoke();

        private void OnCloseClicked()
        {
            if (panel != null) panel.Hide(); else gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Update()
        {
            // The emblem breathes; AmbientTime is frozen (0) when the player chose reduced motion.
            if (emblem != null) emblem.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(AccessibilitySettings.AmbientTime * 3f));
        }

        // ------------------------------------------------------------------ construction

        private static BattleResultScreen Build()
        {
            BattleResultScreen screen = null;
            GameObject prefab = Resources.Load<GameObject>(ResourcePath);
            if (prefab != null)
            {
                GameObject made = Instantiate(prefab);
                made.name = "BattleResultScreen";
                screen = made.GetComponent<BattleResultScreen>();
                if (screen == null) Destroy(made);
            }
            if (screen == null) screen = CreateDetached();
            if (Application.isPlaying) DontDestroyOnLoad(screen.gameObject);
            screen.gameObject.SetActive(false);
            return screen;
        }

        /// <summary>Builds the screen hierarchy (empty content). Public for the editor tool that saves it as a prefab and for tests.</summary>
        public static BattleResultScreen CreateDetached()
        {
            var root = new GameObject("BattleResultScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            var screen = root.AddComponent<BattleResultScreen>();
            screen.BuildLayout();
            return screen;
        }

        private void BuildLayout()
        {
            group = GetComponent<CanvasGroup>();

            Image dim = MilitaryPanel.NewImage("Dim", transform, UIColors.WithAlpha(UIColors.Background, 0.94f));
            MilitaryPanel.Stretch(dim.rectTransform, 0, 0, 0, 0);

            Image windowImage = MilitaryPanel.NewImage("Window", transform, UIColors.Panel);
            window = windowImage.rectTransform;
            MilitaryPanel.Stretch(window, 40, 90, 40, 90);
            VerticalLayoutGroup column = window.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(32, 32, 32, 32);
            column.spacing = 20;
            column.childControlWidth = true; column.childControlHeight = true;
            column.childForceExpandWidth = true; column.childForceExpandHeight = false;

            panel = gameObject.AddComponent<UIPanel>();
            panel.Bind(group, window);

            BuildHeader(window);

            RectTransform columns = NewRect("Columns", window);
            var split = columns.gameObject.AddComponent<HorizontalLayoutGroup>();
            split.spacing = 20;
            split.childControlWidth = true; split.childControlHeight = true;
            split.childForceExpandWidth = false; split.childForceExpandHeight = true;
            columns.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            lossList = BuildColumn(columns, 1.25f, out lossHeader);
            rewardList = BuildColumn(columns, 1f, out rewardHeader);

            RectTransform buttons = MilitaryPanel.NewRow(window, 120);
            repeatButton = MilitaryPanel.NewButton(buttons, "", () => { }, 0, UIColors.Success);
            closeButton = MilitaryPanel.NewButton(buttons, "", () => { }, 0, UIColors.Info);
            foreach (Button button in new[] { repeatButton, closeButton })
            {
                button.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                button.GetComponentInChildren<TMP_Text>().fontSize = 38;
            }
        }

        private void BuildHeader(RectTransform parent)
        {
            RectTransform header = NewRect("Header", parent);
            var layout = header.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            LayoutElement size = header.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 400;

            RectTransform holder = NewRect("ResultIcon_PH", header);
            LayoutElement holderSize = holder.gameObject.AddComponent<LayoutElement>();
            holderSize.minHeight = holderSize.preferredHeight = 210;
            emblem = NewRect("Emblem", holder);
            emblem.anchorMin = emblem.anchorMax = new Vector2(0.5f, 0.5f);
            emblem.sizeDelta = new Vector2(190, 190);
            emblemOuter = MilitaryPanel.NewImage("Outer", emblem, UIColors.Gold);
            Center(emblemOuter.rectTransform, 170);
            emblemOuter.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            emblemInner = MilitaryPanel.NewImage("Inner", emblem, UIColors.Gold);
            Center(emblemInner.rectTransform, 96);
            emblemInner.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);

            titleText = MilitaryPanel.NewText(header, "", 84, UIColors.Gold, TextAlignmentOptions.Center);
            titleText.fontStyle = FontStyles.Bold;
            titleText.gameObject.AddComponent<LayoutElement>().minHeight = 100;
            subtitleText = MilitaryPanel.NewText(header, "", 28, UIColors.TextSecondary, TextAlignmentOptions.Center);
            subtitleText.gameObject.AddComponent<LayoutElement>().minHeight = 44;
        }

        private static RectTransform BuildColumn(RectTransform parent, float weight, out TMP_Text header)
        {
            Image background = MilitaryPanel.NewImage("Column", parent, UIColors.WithAlpha(UIColors.Background, 0.6f));
            var layout = background.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.spacing = 8;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            background.gameObject.AddComponent<LayoutElement>().flexibleWidth = weight;

            header = MilitaryPanel.NewText(background.transform, "", 34, UIColors.Gold, TextAlignmentOptions.MidlineLeft);
            header.fontStyle = FontStyles.Bold;
            header.gameObject.AddComponent<LayoutElement>().minHeight = 52;

            RectTransform list = NewRect("List", background.transform);
            var rows = list.gameObject.AddComponent<VerticalLayoutGroup>();
            rows.spacing = 8;
            rows.childControlWidth = true; rows.childControlHeight = true;
            rows.childForceExpandWidth = true; rows.childForceExpandHeight = false;
            list.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            return list;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Center(RectTransform rect, float size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size, size);
        }

        private static RectTransform AddRow(RectTransform list) => MilitaryPanel.NewRow(list, 76);

        private static void AddPortrait(RectTransform row, Sprite sprite, Color tint, string name = "Portrait_PH")
        {
            Image image = MilitaryPanel.NewImage(sprite != null ? "Portrait" : name, row, sprite != null ? Color.white : UIColors.WithAlpha(tint, 0.85f));
            image.sprite = sprite;
            image.preserveAspect = true;
            LayoutElement size = image.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 64;
            size.minHeight = size.preferredHeight = 64;
        }

        private static TMP_Text AddLabel(RectTransform row, string text, float size, Color color, TextAlignmentOptions align, bool flexible)
        {
            TMP_Text label = MilitaryPanel.NewText(row, text, size, color, align);
            label.overflowMode = TextOverflowModes.Ellipsis;
            if (flexible) label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            return label;
        }

        private static void SetLabel(Button button, string text)
        {
            TMP_Text label = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
            if (label != null) label.text = text;
        }

        private static void Clear(RectTransform list)
        {
            if (list == null) return;
            for (int i = list.childCount - 1; i >= 0; i--)
            {
                GameObject child = list.GetChild(i).gameObject;
                child.transform.SetParent(null, false); // leaves the layout at once; Destroy only runs at the end of the frame
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
        }
    }
}
