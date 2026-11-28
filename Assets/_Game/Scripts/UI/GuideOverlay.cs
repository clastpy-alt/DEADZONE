using System;
using System.Collections.Generic;
using System.Text;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// PHASE 06.5 display for the player guide, on its own overlay canvas: the tutorial coach card (a slim strip while the command centre is open),
    /// a contextual tip card and the welcome-back screen. It only shows what GuideService decides and forwards the buttons; priority is
    /// welcome-back, then tutorial, then tip. Placeholder look (plain panels), no art.
    /// </summary>
    public sealed class GuideOverlay : MonoBehaviour
    {
        private const float PollSeconds = 0.25f;

        private static GuideOverlay instance;

        private RectTransform coach, tip;
        private TMP_Text coachTitle, coachBody, coachProgress, tipTitle, tipBody;
        private GameObject coachOpen, coachNext, coachSkip, coachButtons;
        private RectTransform returnRoot, consentRoot;
        private TMP_Text consentTitle, consentBody;
        private TMP_Text returnTitle, returnBody;
        private GameObject returnClaim;
        private readonly List<KeyValuePair<TMP_Text, string>> labels = new List<KeyValuePair<TMP_Text, string>>();
        private float nextPoll;
        private TutorialState lastState = TutorialState.NotStarted;
        private bool stateKnown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("GuideOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(GuideOverlay));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 390; // above the panels, below the power-gain celebration
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            instance = go.GetComponent<GuideOverlay>();
            instance.Build();
        }

        private void Build()
        {
            Transform root = transform;

            coach = NewCardRoot("Coach", root, 1000, 324);
            coachProgress = null;
            coachTitle = NewText(coach, "", 30, UIColors.Gold, TextAlignmentOptions.MidlineLeft); Fixed(coachTitle, 46);
            coachBody = NewText(coach, "", 26, UIColors.TextPrimary, TextAlignmentOptions.TopLeft); coachBody.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            coachProgress = NewText(coach, "", 24, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft); Fixed(coachProgress, 34);
            RectTransform coachRow = MilitaryPanel.NewRow(coach, 88);
            coachButtons = coachRow.gameObject;
            coachOpen = Btn(coachRow, "guide.open", OnCoachOpen, UIColors.MilitaryGreen).gameObject;
            coachNext = Btn(coachRow, "guide.next", OnCoachNext, UIColors.Success).gameObject;
            coachSkip = Btn(coachRow, "guide.skip", OnCoachSkip, UIColors.MilitaryGreen).gameObject;

            tip = NewCardRoot("Tip", root, 1000, 324);
            tipTitle = NewText(tip, "", 30, UIColors.Gold, TextAlignmentOptions.MidlineLeft); Fixed(tipTitle, 46);
            tipBody = NewText(tip, "", 26, UIColors.TextPrimary, TextAlignmentOptions.TopLeft); tipBody.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            RectTransform tipRow = MilitaryPanel.NewRow(tip, 88);
            Btn(tipRow, "guide.tip.gotit", () => Game.Guide?.DismissTip(), UIColors.Success);
            Btn(tipRow, "guide.tip.off", () => Game.Guide?.SetTipsEnabled(false), UIColors.MilitaryGreen);

            // Welcome-back screen: a dimmed full-screen layer (it blocks the base behind it) with a centred card.
            Image dim = MilitaryPanel.NewImage("ReturnDim", root, new Color(0, 0, 0, 0.72f));
            returnRoot = dim.rectTransform;
            MilitaryPanel.Stretch(returnRoot, 0, 0, 0, 0);
            RectTransform card = NewCardRoot("ReturnCard", returnRoot, 900, 498);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f); card.pivot = new Vector2(0.5f, 0.5f); card.anchoredPosition = Vector2.zero;
            returnTitle = NewText(card, "", 38, UIColors.Gold, TextAlignmentOptions.Center); Fixed(returnTitle, 70);
            returnBody = NewText(card, "", 28, UIColors.TextPrimary, TextAlignmentOptions.TopLeft); returnBody.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            RectTransform row = MilitaryPanel.NewRow(card, 88);
            returnClaim = Btn(row, "return.claim", OnReturnClaim, UIColors.Success).gameObject;
            Btn(row, "return.help", OnReturnHelp, UIColors.MilitaryGreen);
            Btn(row, "return.continue", () => Game.Guide?.DismissReturn(), UIColors.MilitaryGreen);

            // First-run consent for anonymous measurement (PHASE 06.6): the tutorial waits until the player has answered.
            Image consentDim = MilitaryPanel.NewImage("ConsentDim", root, new Color(0, 0, 0, 0.8f));
            consentRoot = consentDim.rectTransform;
            MilitaryPanel.Stretch(consentRoot, 0, 0, 0, 0);
            RectTransform consentCard = NewCardRoot("ConsentCard", consentRoot, 900, 558);
            consentCard.anchorMin = consentCard.anchorMax = new Vector2(0.5f, 0.5f); consentCard.pivot = new Vector2(0.5f, 0.5f); consentCard.anchoredPosition = Vector2.zero;
            consentTitle = NewText(consentCard, "", 38, UIColors.Gold, TextAlignmentOptions.Center); Fixed(consentTitle, 70);
            consentBody = NewText(consentCard, "", 28, UIColors.TextPrimary, TextAlignmentOptions.TopLeft); consentBody.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            RectTransform consentRow = MilitaryPanel.NewRow(consentCard, 88);
            Btn(consentRow, "analytics.consent.yes", () => Game.Analytics?.SetConsent(true), UIColors.Success);
            Btn(consentRow, "analytics.consent.no", () => Game.Analytics?.SetConsent(false), UIColors.MilitaryGreen);

            coach.gameObject.SetActive(false);
            tip.gameObject.SetActive(false);
            returnRoot.gameObject.SetActive(false);
            consentRoot.gameObject.SetActive(false);
        }

        /// <summary>A button whose label follows the chosen language (the labels are refreshed with every poll).</summary>
        private Button Btn(Transform parent, string key, Action onClick, Color color)
        {
            Button b = MilitaryPanel.NewButton(parent, Loc.T(key), onClick, 0, color);
            b.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            labels.Add(new KeyValuePair<TMP_Text, string>(b.GetComponentInChildren<TMP_Text>(), key));
            return b;
        }

        private static RectTransform NewCardRoot(string name, Transform parent, float width, float height)
        {
            Image image = MilitaryPanel.NewImage(name, parent, UIColors.WithAlpha(UIColors.Background, 0.96f));
            RectTransform rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(width, height);
            var layout = image.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 14, 14); layout.spacing = 8;
            layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            Outline(rt);
            return rt;
        }

        private static void Outline(RectTransform rt)
        {
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = UIColors.Gold; o.effectDistance = new Vector2(3, -3);
        }

        private static void Fixed(TMP_Text text, float height)
        {
            var le = text.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height; le.flexibleHeight = 0;
        }

        private static TMP_Text NewText(Transform parent, string text, float size, Color color, TextAlignmentOptions align) => MilitaryPanel.NewText(parent, text, size, color, align);

        // ------------------------------------------------------------------ buttons

        private void OnCoachOpen()
        {
            TutorialStepDef step = Game.Guide?.CurrentStep;
            if (step != null && Enum.TryParse(step.tab, out MilitaryPanel.Tab tab)) MilitaryPanel.Open(tab);
        }

        private void OnCoachNext() => Game.Guide?.Advance();

        private void OnCoachSkip()
        {
            if (Game.Guide != null && Game.Guide.Skip()) ToastView.Show(Loc.T("guide.skipped"));
        }

        private void OnReturnClaim()
        {
            if (Game.Daily != null && Game.Daily.ClaimReturn() == DailyClaimResult.NoRoom) ToastView.Warn(Loc.T("res.reward.noroom"));
        }

        private void OnReturnHelp()
        {
            Game.Guide?.DismissReturn();
            MilitaryPanel.Open(MilitaryPanel.Tab.Help);
        }

        // ------------------------------------------------------------------ update

        private void Update()
        {
            if (Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + PollSeconds;

            if (!Game.IsInitialized || Game.Guide == null) { HideAll(); stateKnown = false; return; }
            if (!ShowsInScene(SceneManager.GetActiveScene().name)) { HideAll(); return; }
            foreach (KeyValuePair<TMP_Text, string> label in labels) label.Key.text = Loc.T(label.Value);
            GuideService guide = Game.Guide;
            bool panelOpen = MilitaryPanel.IsOpen;

            if (stateKnown && lastState == TutorialState.Active && guide.State == TutorialState.Completed) ToastView.Show(Loc.T("guide.done"));
            lastState = guide.State; stateKnown = true;

            if (Game.Analytics != null && Game.Analytics.Consent == AnalyticsConsent.Unknown)
            {
                consentTitle.text = Loc.T("analytics.consent.title");
                consentBody.text = Loc.T("analytics.consent.body");
                coach.gameObject.SetActive(false); tip.gameObject.SetActive(false); returnRoot.gameObject.SetActive(false);
                consentRoot.gameObject.SetActive(true);
                return;
            }
            consentRoot.gameObject.SetActive(false);

            // The welcome-back screen is a dimmed layer above everything, panels included, so a button in Help can raise it without closing the panel.
            if (guide.ReturnPending) { ShowReturn(guide); return; }
            returnRoot.gameObject.SetActive(false);

            // A building's info sheet sits where the coach card would be and holds the Upgrade button: stay out of its way.
            if (BuildingSelectionController.Current != null) { coach.gameObject.SetActive(false); tip.gameObject.SetActive(false); return; }

            TutorialStepDef step = guide.CurrentStep;
            if (step != null) { ShowCoach(guide, step, panelOpen); tip.gameObject.SetActive(false); return; }
            coach.gameObject.SetActive(false);

            TipDef activeTip = panelOpen ? null : guide.ActiveTip;
            if (activeTip == null) { tip.gameObject.SetActive(false); return; }
            tipTitle.text = Loc.T("guide.tip.label") + ": " + Loc.T(activeTip.TitleKey);
            tipBody.text = Loc.T(activeTip.BodyKey);
            Place(tip, 300, 190);
            tip.gameObject.SetActive(true);
        }

        /// <summary>The guide only speaks while the commander is looking at the base or the world map: never over the main menu, the loading scene or a battle.</summary>
        public static bool ShowsInScene(string sceneName) => sceneName == SceneNames.Base || sceneName == SceneNames.WorldMap;

        private void HideAll()
        {
            if (coach == null) return;
            coach.gameObject.SetActive(false);
            tip.gameObject.SetActive(false);
            returnRoot.gameObject.SetActive(false);
            consentRoot.gameObject.SetActive(false);
        }

        private static void Place(RectTransform rt, float height, float bottom)
        {
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
            rt.anchoredPosition = new Vector2(0, bottom);
        }

        private void ShowCoach(GuideService guide, TutorialStepDef step, bool compact)
        {
            guide.StepProgress(out long value, out long target);
            string title = MilitaryPanel.L("guide.step", guide.StepIndex + 1, guide.StepCount) + "  ·  " + Loc.T(step.TitleKey);
            coachTitle.text = title;
            coachProgress.text = target > 0 ? MilitaryPanel.L("guide.progress", value, target) : "";
            coachBody.text = Loc.T(step.BodyKey);

            coachBody.gameObject.SetActive(!compact);
            coachProgress.gameObject.SetActive(!compact && target > 0);
            coachButtons.SetActive(!compact);
            coachOpen.SetActive(!string.IsNullOrEmpty(step.tab));
            coachNext.SetActive(step.IsInfo);
            coachSkip.SetActive(true);
            if (compact) coachTitle.text = title + (target > 0 ? "  ·  " + coachProgress.text : "");
            Place(coach, compact ? 84 : target > 0 ? 310 : 270, compact ? 16 : 190);
            coach.gameObject.SetActive(true);
        }

        private void ShowReturn(GuideService guide)
        {
            ReturnBrief brief = guide.Brief();
            var sb = new StringBuilder();
            sb.AppendLine(MilitaryPanel.L("return.away", brief.awayDays)).AppendLine();
            if (brief.returnPackReady) sb.AppendLine(Loc.T("return.pack"));
            if (brief.runningEvents > 0) sb.AppendLine(MilitaryPanel.L("return.events", brief.runningEvents));
            if (brief.unreadMail > 0) sb.AppendLine(MilitaryPanel.L("return.mail", brief.unreadMail));
            if (brief.tutorialUnfinished) sb.AppendLine().AppendLine(Loc.T("return.guide"));
            returnTitle.text = Loc.T("return.title");
            returnBody.text = sb.ToString().TrimEnd();
            returnClaim.SetActive(brief.returnPackReady);
            coach.gameObject.SetActive(false);
            tip.gameObject.SetActive(false);
            returnRoot.gameObject.SetActive(true);
        }
    }
}
