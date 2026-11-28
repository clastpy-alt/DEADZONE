using Deadzone.Core;
using Deadzone.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>PHASE 06.5: the Help tab. The guide can be watched again, tips can be switched off or shown again, topics can be re-read, the welcome-back summary can be re-opened.</summary>
    public sealed partial class MilitaryPanel
    {
        private string openHelpTopic = "";

        private void DrawHelp()
        {
            GuideService guide = Game.Guide;

            NewText(content, Loc.T("help.tutorial"), 32, UIColors.Gold, TextAlignmentOptions.MidlineLeft);
            string status;
            switch (guide.State)
            {
                case TutorialState.Active: status = L("help.tutorial.active", guide.StepIndex + 1, guide.StepCount); break;
                case TutorialState.Skipped: status = Loc.T("help.tutorial.skipped"); break;
                case TutorialState.Completed: status = Loc.T("help.tutorial.completed"); break;
                default: status = Loc.T("help.tutorial.notstarted"); break;
            }
            RectTransform tutorial = NewCard(content, 120);
            NewText(tutorial, status, 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            NewButton(tutorial, Loc.T("help.tutorial.restart"), () => Act(() => guide.Restart()), 260, UIColors.MilitaryGreen);
            if (guide.State == TutorialState.Active)
                Choice(NewRow(content, 70), Loc.T("help.tutorial.skip"), () => Act(() => guide.Skip()), UIColors.MilitaryGreen);

            NewText(content, Loc.T("help.tips"), 32, UIColors.Gold, TextAlignmentOptions.MidlineLeft);
            RectTransform tips = NewCard(content, 110);
            NewText(tips, $"{Loc.T(guide.TipsEnabled ? "help.tips.on" : "help.tips.off")}\n<size=22><color=#8C97A3>{L("help.tips.seen", guide.SeenTips.Count)}</color></size>", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            NewButton(tips, Loc.T("help.tips.toggle"), () => Act(() => guide.SetTipsEnabled(!guide.TipsEnabled)), 200, UIColors.MilitaryGreen);
            RectTransform tipRow = NewRow(content, 70);
            Choice(tipRow, Loc.T("help.tips.reset"), () => Act(() => guide.ResetTips()), UIColors.MilitaryGreen);
            Choice(tipRow, Loc.T("help.welcomeback"), () => guide.ShowReturnBrief(), UIColors.MilitaryGreen);

            AnalyticsService analytics = Game.Analytics;
            NewText(content, Loc.T("help.analytics"), 32, UIColors.Gold, TextAlignmentOptions.MidlineLeft);
            RectTransform measure = NewCard(content, 120);
            string consentKey = analytics.Consent == AnalyticsConsent.Granted ? "help.analytics.on" : analytics.Consent == AnalyticsConsent.Denied ? "help.analytics.off" : "help.analytics.unknown";
            NewText(measure, $"{Loc.T(consentKey)}\n<size=22><color=#8C97A3>{L("help.analytics.queue", analytics.Pending, analytics.Sent)}</color></size>", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            NewButton(measure, Loc.T("help.analytics.toggle"), () => Act(() => analytics.SetConsent(!analytics.Enabled)), 200, UIColors.MilitaryGreen);
            NewText(content, Loc.T("help.analytics.note"), 22, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft);

            NewText(content, Loc.T("help.topics"), 32, UIColors.Gold, TextAlignmentOptions.MidlineLeft);
            foreach (HelpTopicDef topic in GuideCatalog.Topics)
            {
                string id = topic.id;
                bool open = openHelpTopic == id;
                RectTransform card = NewCard(content, 90);
                NewText(card, Loc.T(topic.TitleKey), 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(card, Loc.T(open ? "mail.close" : "mail.read"), () => Act(() => openHelpTopic = open ? "" : id), 170, UIColors.MilitaryGreen);
                if (!open) continue;
                RectTransform body = NewCard(content, 230);
                NewText(body, Loc.T(topic.BodyKey), 26, UIColors.TextPrimary, TextAlignmentOptions.TopLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }
        }
    }
}
