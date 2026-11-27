using Deadzone.Combat;
using Deadzone.Core;
using TMPro;
using UnityEngine;

namespace Deadzone.UI
{
    /// <summary>04.4.6: one plain-language reason under a battle report, with a jump to the replay round (fresh fights) and to the squad screen.</summary>
    public sealed partial class MilitaryPanel
    {
        private static string AdviceKey(BattleAdviceKind kind) => "advice." + kind.ToString().ToLowerInvariant();

        private void DrawAdvice(BattleReportData report, BattleAdvice advice)
        {
            object argument = advice.kind == BattleAdviceKind.FrontCollapse ? advice.round : advice.percent;
            RectTransform card = NewCard(content, 150);
            NewText(card, "<color=#D4AF63>" + Loc.T("advice.title") + "</color> " + L(AdviceKey(advice.kind), argument), 24, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                .gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1;

            bool canReplay = advice.kind == BattleAdviceKind.FrontCollapse && report.timeline != null && advice.round < report.timeline.Count;
            if (canReplay)
            {
                int round = advice.round;
                NewButton(card, L("advice.replay", round), () =>
                {
                    replayReport = report;
                    replayShownRound = round;
                    replayTime = round * ReplaySecondsPerRound;
                    Refresh();
                }, 220, UIColors.Info);
            }
            if (!report.victory) NewButton(card, Loc.T("advice.squad"), () => { tab = Tab.Squad; Refresh(); }, 220, UIColors.Success);
        }
    }
}
