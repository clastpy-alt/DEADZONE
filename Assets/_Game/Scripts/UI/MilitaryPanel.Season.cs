using System;
using System.Collections.Generic;
using System.Linq;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Season;
using Deadzone.Troops;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>PHASE 11 tab: seasonal conquest. It is an OFFLINE SIMULATION and says so on screen. Display and button forwarding only.</summary>
    public sealed partial class MilitaryPanel
    {
        private static void ShowSeason(SeasonResult result)
        {
            if (result != SeasonResult.Success) ToastView.Show(Loc.T("season.result." + result));
        }

        private void DrawSeason()
        {
            SeasonalService season = Game.Season;
            season.Process();
            NewText(content, Loc.T("season.simulated"), 22, UIColors.Danger);
            NewText(content, L("season.header", season.SeasonIndex + 1, Rem(season.SecondsLeft), season.WeekInSeason + 1) + "\n<size=26>" + L("season.points", NumberFormatter.Compact(season.State.points)) + "  ·  "
                + L("season.crystals", season.State.crystals) + "</size>", 28, UIColors.Gold);

            // Operation Black Cargo
            NewText(content, Loc.T("season.cargo") + "  ·  " + L("season.cargo.left", season.ConvoysLeft), 30, UIColors.Gold);
            long squadPower = Game.Squad.GetPower();
            string[] names = { "season.cargo.low", "season.cargo.medium", "season.cargo.high" };
            for (int r = 0; r < 3; r++)
            {
                int risk = r;
                RectTransform row = NewCard(content, 110);
                NewText(row, Loc.T(names[r]) + "\n<size=22><color=#8C97A3>" + L("season.cargo.info", SeasonalService.ConvoyFuel[r], SeasonalService.ConvoyHours[r], (int)(SeasonalService.SuccessChance(r, squadPower) * 100)) + "</color></size>",
                    26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(row, Loc.T("season.cargo.send"), () => Act(() => ShowSeason(season.StartConvoy((ConvoyRisk)risk, SquadArmy()))), 230, UIColors.Success);
            }
            foreach (ConvoyData convoy in season.State.convoys)
                NewText(content, L("season.cargo.enroute", Loc.T(names[Math.Max(0, Math.Min(2, convoy.risk))]) + " " + Rem(convoy.endUtc - Game.Clock.UtcNowSeconds)), 22, UIColors.TextSecondary);

            // Weekly front
            NewText(content, Loc.T("season.front"), 30, UIColors.Gold);
            SeasonFrontData front = season.State.front;
            if (season.FrontOpen)
            {
                NewText(content, L("season.front.hp", NumberFormatter.Compact(front.hp), NumberFormatter.Compact(front.maxHp)) + "  ·  " + Rem(front.endUtc - Game.Clock.UtcNowSeconds), 26, UIColors.TextPrimary);
                RectTransform row = NewRow(content, 80);
                Choice(row, L("season.front.attack", season.FrontAttemptsLeft), () => Act(() =>
                {
                    SeasonResult r = season.AttackFront(out BattleReportData report);
                    ShowSeason(r);
                    if (r == SeasonResult.Success) lastReport = report;
                }), UIColors.Danger);
            }
            else NewText(content, Loc.T("season.front.closed"), 24, UIColors.TextSecondary);
            if (season.CanClaimFront)
            {
                RectTransform row = NewRow(content, 80);
                Choice(row, Loc.T("season.front.claim"), () => Act(() => ShowSeason(season.ClaimFront())), UIColors.Success);
            }

            // Quarantine zones
            NewText(content, Loc.T("season.quarantine") + "  ·  " + L("season.quarantine.hunt", season.HuntsLeft), 30, UIColors.Gold);
            foreach (QuarantineZone zone in SeasonalService.Quarantine)
            {
                string id = zone.id;
                RectTransform row = NewCard(content, 90);
                NewText(row, $"{id.ToUpperInvariant()} · {L("world.level", zone.level)} · {SeasonalService.HuntFuel} {ResName(ResourceType.Fuel)}", 26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(row, Loc.T("combat.fight"), () => Act(() =>
                {
                    SeasonResult r = season.HuntMutants(id, out BattleReportData report);
                    ShowSeason(r);
                    if (r == SeasonResult.Success) lastReport = report;
                }), 110, UIColors.Danger);
            }

            // Shop
            NewText(content, Loc.T("season.shop"), 30, UIColors.Gold);
            foreach (SeasonShopItem item in SeasonalService.Shop)
            {
                string id = item.id;
                RectTransform row = NewCard(content, 90);
                NewText(row, $"{Loc.T("season.shop." + id)} · {item.crystalCost} · {L("shop.limit", season.ShopLeft(item))}", 24, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(row, Loc.T("shop.buy"), () => Act(() => ShowSeason(season.Buy(id))), 170, season.ShopLeft(item) > 0 ? UIColors.Success : UIColors.TextSecondary);
            }

            // Milestones and ranking
            NewText(content, Loc.T("season.milestones"), 30, UIColors.Gold);
            for (int i = 0; i < SeasonalService.MilestonePoints.Length; i++)
            {
                int index = i;
                bool reached = season.MilestoneReached(i);
                RectTransform row = NewRow(content, 80);
                NewText(row, NumberFormatter.Compact(SeasonalService.MilestonePoints[i]) + "  ·  " + RewardText(SeasonalService.MilestoneRewards(i)), 24, reached ? UIColors.TextPrimary : UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                if (season.State.milestonesClaimed.Contains(i)) NewText(row, Loc.T("daily.done"), 22, UIColors.TextSecondary, TextAlignmentOptions.Center);
                else if (reached) NewButton(row, Loc.T("daily.claim"), () => Act(() => ShowSeason(season.ClaimMilestone(index))), 170, UIColors.Success);
            }

            NewText(content, Loc.T("season.ranking"), 30, UIColors.Gold);
            int place = 1;
            foreach (SeasonalService.ServerStanding s in season.Standings())
                NewText(content, $"{place++}. {s.name}  {NumberFormatter.Compact(s.score)}", 24, s.ours ? UIColors.Gold : UIColors.TextPrimary);
            if (season.CanClaimServerReward)
            {
                RectTransform row = NewRow(content, 80);
                Choice(row, L("season.ranking.claim", season.PreviousRank), () => Act(() => ShowSeason(season.ClaimServerReward())), UIColors.Success);
            }
        }
    }
}
