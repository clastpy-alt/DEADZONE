using System;
using System.Collections.Generic;
using System.Linq;
using Deadzone.Alliance;
using Deadzone.Buildings;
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
    /// <summary>PHASE 08 tab: the alliance screen. It is an OFFLINE SIMULATION and says so on screen. Display and button forwarding only.</summary>
    public sealed partial class MilitaryPanel
    {
        private int allianceSection;

        private static void ShowAlliance(AllianceResult result)
        {
            if (result != AllianceResult.Success) ToastView.Show(Loc.T("alliance.result." + result));
        }

        private List<TroopStackData> SquadArmy()
        {
            var army = new List<TroopStackData>();
            foreach (SquadSlotData slot in Game.Squad.Squad.slots)
            {
                long n = Math.Min(slot.count, Game.Troops.GetCount(slot.troopId));
                if (n > 0) army.Add(new TroopStackData { troopId = slot.troopId, count = n });
            }
            return army;
        }

        private void DrawAlliance()
        {
            AllianceService alliance = Game.Alliance;
            NewText(content, Loc.T("alliance.simulated"), 22, UIColors.Danger);

            if (!alliance.Joined)
            {
                NewText(content, Loc.T("alliance.none"), 28, UIColors.TextPrimary);
                RectTransform create = NewCard(content, 100);
                NewText(create, Loc.T("alliance.create"), 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(create, "OK", () => Act(() => ShowAlliance(alliance.Create("DEADZONE " + (Game.Player.playerName ?? ""), "DZN"))), 120, UIColors.Success);
                foreach ((string id, string name, string tag) in AllianceService.Directory())
                {
                    RectTransform row = NewCard(content, 100);
                    string allianceId = id;
                    NewText(row, $"[{tag}] {name}", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    NewButton(row, Loc.T("alliance.join"), () => Act(() => ShowAlliance(alliance.Join(allianceId))), 170, UIColors.Success);
                }
                return;
            }

            RectTransform header = NewRow(content, 88);
            Image emblem = NewImage("AllianceEmblem", header, Color.white);
            emblem.sprite = AllianceEmblemArt.Get(alliance.EmblemShape, alliance.EmblemColor);
            emblem.preserveAspect = true;
            emblem.raycastTarget = false;
            var emblemLayout = emblem.gameObject.AddComponent<LayoutElement>();
            emblemLayout.preferredWidth = 64; emblemLayout.preferredHeight = 64;
            NewText(header, $"[{alliance.State.tag}] {alliance.State.name}  ·  " + L("alliance.rank", (int)alliance.PlayerRank), 32, UIColors.Gold)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            if (alliance.PlayerCan(AllianceAction.EditNotice))
            {
                NewText(content, Loc.T("alliance.emblem"), 26, UIColors.TextSecondary);
                RectTransform shapes = NewRow(content, 60);
                for (int i = 0; i < AllianceService.EmblemShapeCount; i++)
                {
                    int captured = i;
                    Choice(shapes, Loc.T("alliance.emblem.shape." + i), () => Act(() => ShowAlliance(alliance.SetEmblem(captured, alliance.EmblemColor))),
                        alliance.EmblemShape == i ? UIColors.Gold : UIColors.MilitaryGreen);
                }
                RectTransform colors = NewRow(content, 60);
                for (int i = 0; i < AllianceService.EmblemColorCount; i++)
                {
                    int captured = i;
                    Choice(colors, Loc.T("alliance.emblem.color." + i), () => Act(() => ShowAlliance(alliance.SetEmblem(alliance.EmblemShape, captured))),
                        alliance.EmblemColor == i ? UIColors.Gold : UIColors.MilitaryGreen);
                }
            }
            string[] sections = { "alliance.members", "alliance.aid", "alliance.shop", "alliance.rally", "alliance.titan", "alliance.competition", "territory.title" };
            RectTransform rowA = NewRow(content, 70);
            RectTransform rowB = NewRow(content, 70);
            for (int i = 0; i < sections.Length; i++)
            {
                int captured = i;
                Choice(i < 4 ? rowA : rowB, Loc.T(sections[i]), () => { allianceSection = captured; Refresh(); }, allianceSection == i ? UIColors.Gold : UIColors.MilitaryGreen);
            }

            switch (allianceSection)
            {
                case 0: DrawAllianceMembers(alliance); break;
                case 1: DrawAllianceAid(alliance); break;
                case 2: DrawAllianceShop(alliance); break;
                case 3: DrawAllianceRally(alliance); break;
                case 4: DrawAllianceTitan(alliance); break;
                case 5: DrawAllianceCompetition(alliance); break;
                default: DrawTerritory(alliance); break;
            }
        }

        private void DrawAllianceMembers(AllianceService alliance)
        {
            foreach (AllianceMemberData m in alliance.State.members.OrderByDescending(x => x.rank).ThenByDescending(x => x.power))
            {
                RectTransform row = NewCard(content, 100);
                NewText(row, $"{L("alliance.rank", m.rank)}  {m.name}{(m.isPlayer ? " *" : "")}\n<size=22><color=#8C97A3>{NumberFormatter.Compact(m.power)} {Loc.T("hud.power")} · {NumberFormatter.Compact(m.contribution)}</color></size>", 26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                if (m.isPlayer) continue;
                string id = m.memberId;
                if (alliance.PlayerCan(AllianceAction.Promote) && m.rank < (int)alliance.PlayerRank)
                {
                    NewButton(row, "+", () => Act(() => ShowAlliance(alliance.Promote(id))), 70, UIColors.Success);
                    NewButton(row, "-", () => Act(() => ShowAlliance(alliance.Demote(id))), 70, UIColors.Info);
                    NewButton(row, "X", () => Act(() => ShowAlliance(alliance.Kick(id))), 70, UIColors.Danger);
                }
                if (alliance.PlayerCan(AllianceAction.TransferLeader)) NewButton(row, "R5", () => Act(() => ShowAlliance(alliance.TransferLeadership(id))), 90, UIColors.Gold);
            }
            RectTransform bottom = NewRow(content, 80);
            Choice(bottom, Loc.T("alliance.leave"), () => Act(() => ShowAlliance(alliance.Leave())), UIColors.Danger);
        }

        private void DrawAllianceAid(AllianceService alliance)
        {
            NewText(content, Loc.T("alliance.aid"), 30, UIColors.Gold);
            foreach (ConstructionJobData job in Game.Player.constructionQueue.ToList())
            {
                AidRequestData request = alliance.State.aidRequests.Find(r => r.kind == 0 && r.targetId == job.buildingId);
                string id = job.buildingId;
                RectTransform row = NewCard(content, 90);
                NewText(row, request != null ? L("alliance.aid.progress", id, request.helps, request.maxHelps) : L("alliance.aid.request", id), 26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                if (request == null) NewButton(row, "?", () => Act(() => ShowAlliance(alliance.RequestAid(0, id))), 90, UIColors.Info);
            }
            if (Game.Research.HasJob)
            {
                string tech = Game.Research.Job.techId;
                AidRequestData request = alliance.State.aidRequests.Find(r => r.kind == 1 && r.targetId == tech);
                RectTransform row = NewCard(content, 90);
                NewText(row, request != null ? L("alliance.aid.progress", tech, request.helps, request.maxHelps) : L("alliance.aid.request", tech), 26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                if (request == null) NewButton(row, "?", () => Act(() => ShowAlliance(alliance.RequestAid(1, tech))), 90, UIColors.Info);
            }

            NewText(content, Loc.T("alliance.aid.others"), 30, UIColors.Gold);
            foreach (string requestId in alliance.OtherRequests())
            {
                string id = requestId;
                RectTransform row = NewCard(content, 80);
                NewText(row, id, 22, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(row, Loc.T("alliance.aid.help"), () => Act(() => ShowAlliance(alliance.HelpOther(id))), 170, UIColors.Success);
            }

            NewText(content, Loc.T("alliance.tech") + "  ·  " + L("alliance.donations", alliance.DonationsLeft), 30, UIColors.Gold);
            foreach (AllianceTechDef tech in AllianceService.Techs)
            {
                string id = tech.id;
                AllianceTechData data = alliance.State.techs.Find(t => t.techId == id);
                long exp = data?.exp ?? 0;
                int level = alliance.TechLevel(id);
                RectTransform row = NewCard(content, 100);
                NewText(row, $"{Loc.T("alliance.tech." + id)} {level}/{AllianceService.MaxTechLevel}{(alliance.State.recommendedTech == id ? "  *" : "")}\n<size=22><color=#8C97A3>{exp}/{AllianceService.ExpForNext(level)}</color></size>", 26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(row, Loc.T("alliance.tech.donate"), () => Act(() => ShowAlliance(alliance.Donate(id, ResourceType.Gold, 1000))), 170, UIColors.Success);
                if (alliance.PlayerCan(AllianceAction.SetRecommendedTech)) NewButton(row, "*", () => Act(() => ShowAlliance(alliance.SetRecommendedTech(id))), 70, UIColors.Gold);
            }
        }

        private void DrawAllianceShop(AllianceService alliance)
        {
            NewText(content, Loc.T("alliance.shop") + "  ·  " + Game.Wallet.Get(ResourceType.AllianceCredits) + " " + ResName(ResourceType.AllianceCredits), 30, UIColors.Gold);
            foreach (AllianceShopItem item in AllianceService.ShopItems)
            {
                string id = item.id;
                RectTransform row = NewCard(content, 100);
                NewText(row, $"{Loc.T("alliance.shop." + id)}\n<size=22><color=#8C97A3>{item.creditCost} · {L("shop.limit", alliance.ShopLeft(item))}</color></size>", 26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(row, Loc.T("shop.buy"), () => Act(() => ShowAlliance(alliance.Buy(id))), 170, alliance.ShopLeft(item) > 0 ? UIColors.Success : UIColors.TextSecondary);
            }
            if (alliance.PlayerCan(AllianceAction.Restock))
            {
                RectTransform tools = NewRow(content, 70);
                Choice(tools, Loc.T("alliance.shop.restock"), () => Act(() => ShowAlliance(alliance.Restock())), UIColors.Info);
            }
        }

        private void DrawAllianceRally(AllianceService alliance)
        {
            NewText(content, Loc.T("alliance.rally"), 30, UIColors.Gold);
            RallyData rally = alliance.State.rally;
            if (alliance.RallyActive)
            {
                WorldNode node = WorldMap.Get(rally.targetNodeId);
                NewText(content, L("alliance.rally.active", node == null ? rally.targetNodeId : Loc.T("world.node." + node.kind.ToString().ToLowerInvariant()) + " " + WorldMap.Coordinates(node)) + "  " + Rem(rally.joinEndUtc - Game.Clock.UtcNowSeconds), 26, UIColors.TextPrimary);
                RectTransform row = NewRow(content, 80);
                Choice(row, Loc.T("alliance.rally.join"), () => Act(() => ShowAlliance(alliance.JoinRally(SquadArmy()))), UIColors.Success);
            }
            else
            {
                if (alliance.State.hasRally) NewText(content, L("alliance.rally.result", Loc.T(rally.victory ? "combat.victory" : "combat.defeat")), 26, UIColors.TextSecondary);
                foreach (WorldNode node in WorldMap.Nodes.Where(n => n.IsFightable && WorldMap.IsVisible(n.x, n.y, Game.Marches.ExploredRadius)).OrderBy(n => WorldMap.Distance(n.x, n.y)).Take(4))
                {
                    string id = node.id;
                    RectTransform row = NewCard(content, 90);
                    NewText(row, $"{Loc.T("world.node." + node.kind.ToString().ToLowerInvariant())} {L("world.level", node.level)} · {WorldMap.Coordinates(node)}", 24, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                        .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    NewButton(row, Loc.T("alliance.rally.start"), () => Act(() => ShowAlliance(alliance.StartRally(id))), 200, alliance.PlayerCan(AllianceAction.StartRally) ? UIColors.Success : UIColors.TextSecondary);
                }
            }

            NewText(content, L("alliance.garrison", alliance.GarrisonCount, alliance.GarrisonCapacity), 28, UIColors.Gold);
            RectTransform garrison = NewRow(content, 80);
            Choice(garrison, Loc.T("alliance.garrison.send"), () => Act(() => ShowAlliance(alliance.Garrison(SquadArmy()))), UIColors.Success);
            Choice(garrison, Loc.T("alliance.garrison.recall"), () => Act(() => { alliance.RecallGarrison(); }), UIColors.Info);
            AllianceMemberData ally = alliance.State.members.FirstOrDefault(m => !m.isPlayer);
            if (ally != null)
            {
                RectTransform reinforce = NewRow(content, 80);
                string id = ally.memberId;
                Choice(reinforce, Loc.T("alliance.reinforce") + " → " + ally.name, () => Act(() => ShowAlliance(alliance.Reinforce(id, SquadArmy()))), UIColors.Info);
            }
        }

        private void DrawAllianceTitan(AllianceService alliance)
        {
            TitanHuntData titan = alliance.State.titan;
            NewText(content, Loc.T("alliance.titan"), 30, UIColors.Gold);
            if (alliance.TitanActive)
            {
                NewText(content, L("alliance.titan.hp", NumberFormatter.Compact(titan.hp), NumberFormatter.Compact(titan.maxHp)) + "  ·  " + Rem(titan.endUtc - Game.Clock.UtcNowSeconds), 28, UIColors.TextPrimary);
                RectTransform row = NewRow(content, 80);
                Choice(row, L("alliance.titan.attack", alliance.TitanAttemptsLeft), () => Act(() =>
                {
                    AllianceResult r = alliance.AttackTitan(out BattleReportData report);
                    ShowAlliance(r);
                    if (r == AllianceResult.Success) lastReport = report;
                }), UIColors.Danger);
            }
            else
            {
                if (alliance.CanClaimTitan)
                {
                    RectTransform row = NewRow(content, 80);
                    Choice(row, Loc.T("alliance.titan.claim"), () => Act(() => ShowAlliance(alliance.ClaimTitan())), UIColors.Success);
                }
                else if (titan.huntNumber > 0) NewText(content, Loc.T("alliance.titan.over"), 24, UIColors.TextSecondary);
                RectTransform start = NewRow(content, 80);
                Choice(start, Loc.T("alliance.titan.start"), () => Act(() => ShowAlliance(alliance.StartTitanHunt())), alliance.PlayerCan(AllianceAction.StartTitanHunt) ? UIColors.Success : UIColors.TextSecondary);
            }

            foreach (TitanDamageData d in titan.damage.OrderByDescending(x => x.damage).Take(5))
            {
                AllianceMemberData m = alliance.Member(d.memberId);
                NewText(content, $"{(m != null ? m.name : d.memberId)}: {NumberFormatter.Compact(d.damage)}", 22, UIColors.TextSecondary);
            }
        }

        private static void ShowTerritory(TerritoryResult result)
        {
            if (result != TerritoryResult.Success) ToastView.Show(Loc.T("territory.result." + result));
        }

        private void DrawTerritory(AllianceService alliance)
        {
            TerritoryService territory = Game.Territory;
            territory.Process();
            NewText(content, L("territory.points", NumberFormatter.Compact(territory.State.weekPoints), territory.PointsPerHour()), 28, UIColors.Gold);
            if (territory.CanClaimWeekly)
            {
                RectTransform claim = NewRow(content, 80);
                Choice(claim, L("territory.weekly.claim", territory.PreviousRank), () => Act(() => ShowTerritory(territory.ClaimWeekly())), UIColors.Success);
            }

            foreach (TerritoryZoneData zone in territory.State.zones)
            {
                int level = TerritoryService.Level(zone.zoneId);
                string id = zone.zoneId;
                bool ours = zone.owner == TerritoryService.Ours;
                string owner = ours ? Loc.T("territory.owner.ours") : zone.owner == "" ? Loc.T("territory.owner.none") : zone.owner;
                var sb = new System.Text.StringBuilder();
                sb.Append(L("territory.zone", TerritoryService.Index(id) + 1, level)).Append("  ·  ").Append(owner);
                if (territory.IsShielded(zone)) sb.Append("  ·  ").Append(L("territory.shield", Rem(zone.shieldUntil - Game.Clock.UtcNowSeconds)));
                FobData fob = territory.Fob(id);
                if (fob != null) sb.Append("\n<size=22><color=#8C97A3>").Append(Loc.T("territory.fob")).Append(": ").Append(L("territory.fob.progress", NumberFormatter.Compact(fob.progress), NumberFormatter.Compact(fob.required))).Append("</color></size>");
                if (ours) sb.Append("\n<size=22><color=#8C97A3>").Append(L("territory.garrison", territory.GarrisonCount(id), territory.GarrisonCapacity(id))).Append("</color></size>");

                RectTransform card = NewCard(content, ours ? 150 : 110);
                NewText(card, sb.ToString(), 24, ours ? UIColors.Gold : UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                if (!ours)
                {
                    NewButton(card, Loc.T("territory.occupy"), () => Act(() =>
                    {
                        TerritoryResult r = territory.Occupy(id, out BattleReportData report);
                        if (report != null) lastReport = report;
                        ShowTerritory(r);
                    }), 190, territory.CanReach(id) ? UIColors.Success : UIColors.TextSecondary);
                    continue;
                }
                NewButton(card, "G", () => Act(() => ShowTerritory(territory.Station(id, SquadArmy()))), 70, UIColors.Info);
                NewButton(card, "R", () => Act(() => { territory.Recall(id); }), 70, UIColors.Info);
                if (fob == null) NewButton(card, "FOB", () => Act(() => ShowTerritory(territory.BuildFob(id))), 100, UIColors.Gold);
                else if (!fob.completed) NewButton(card, "+", () => Act(() => ShowTerritory(territory.Contribute(id, ResourceType.Steel, 1000))), 80, UIColors.Success);
            }
        }

        private void DrawAllianceCompetition(AllianceService alliance)
        {
            NewText(content, Loc.T("alliance.competition"), 30, UIColors.Gold);
            int place = 1;
            foreach (AllianceService.Standing s in alliance.Standings())
            {
                NewText(content, $"{place++}. {s.name}  {NumberFormatter.Compact(s.score)}", 26, s.ours ? UIColors.Gold : UIColors.TextPrimary);
            }
            if (alliance.CanClaimCompetition)
            {
                RectTransform row = NewRow(content, 80);
                Choice(row, L("alliance.competition.claim", alliance.PreviousRank), () => Act(() => ShowAlliance(alliance.ClaimCompetition())), UIColors.Success);
            }

            NewText(content, Loc.T("alliance.reports"), 30, UIColors.Gold);
            foreach (AllianceReportData r in alliance.State.reports.Take(8))
                NewText(content, $"{DateText(r.utc)}  {Loc.T(r.title)}  {(r.value != 0 ? r.value.ToString() : "")}", 22, r.victory ? UIColors.TextSecondary : UIColors.Danger);
        }
    }
}
