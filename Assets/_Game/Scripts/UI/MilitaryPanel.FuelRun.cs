using System;
using System.Text;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>05.08 / 02.11 / 04.3.4 / 02.12 tab: fuel depot found by the radar, route + vehicle choice with a full quote, the convoy on its way,
    /// the radar warning and base defense it can cause, and the scrap workshop. Display and button forwarding only.</summary>
    public sealed partial class MilitaryPanel
    {
        private string convoyRoute = "safe";
        private string convoyVehicle = "jeep";

        private static string RiskWord(int percent) => Loc.T(percent < 20 ? "fuelrun.risk.low" : percent < 40 ? "fuelrun.risk.mid" : "fuelrun.risk.high");

        private static bool ConvoyNeedsAttention()
        {
            FuelRunService service = Game.FuelRuns;
            if (service == null) return false;
            if (service.HasThreat && !service.Threat.resolved && service.SecondsToArrival == 0) return true;
            FuelRunResultData result = service.LastResult;
            return result != null && !result.seen;
        }

        private void DrawConvoy()
        {
            FuelRunService service = Game.FuelRuns;
            service.Process();
            NewText(content, L("fuelrun.garage", service.GarageLevel, service.RadarLevel), 26, UIColors.TextSecondary);

            DrawConvoyThreat(service);
            DrawConvoyStatus(service);

            if (service.RadarLevel <= 0) { NewText(content, Loc.T("fuelrun.noradar"), 28, UIColors.Danger); DrawWorkshop(service); return; }
            if (service.GarageLevel <= 0) { NewText(content, Loc.T("fuelrun.nogarage"), 28, UIColors.Danger); DrawWorkshop(service); return; }

            FuelRunQuote quote = service.Quote(convoyRoute, convoyVehicle);
            RectTransform depotCard = NewCard(content, 100);
            NewText(depotCard, quote.depot.available
                ? L("fuelrun.depot", quote.depot.difficulty, NumberFormatter.Compact(quote.depot.pool))
                : L("fuelrun.depot.none", NumberFormatter.Duration(TimeSpan.FromSeconds(service.SecondsToNextDepot))),
                28, quote.depot.available ? UIColors.Gold : UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            NewText(content, Loc.T("fuelrun.route"), 30, UIColors.Gold);
            RectTransform routes = NewRow(content, 90);
            foreach (FuelRouteDef route in FuelRunCatalog.Routes)
            {
                string id = route.id;
                Button b = NewButton(routes, Loc.T(route.nameKey), () => { convoyRoute = id; Refresh(); }, 0, convoyRoute == id ? UIColors.Gold : UIColors.MilitaryGreen);
                b.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                b.GetComponentInChildren<TMP_Text>().fontSize = 24;
            }

            NewText(content, Loc.T("fuelrun.vehicle"), 30, UIColors.Gold);
            foreach (FuelVehicleDef vehicle in FuelRunCatalog.Vehicles)
            {
                string id = vehicle.id;
                bool unlocked = service.IsUnlocked(vehicle);
                RectTransform card = NewCard(content, 110);
                string stats = L("fuelrun.vehicle.stats", LocaleFormat.Decimal(service.SpeedOf(vehicle), "0.00", Loc.Current), NumberFormatter.Compact(service.CapacityOf(vehicle)), service.PartsInstalled(id), FuelRunCatalog.MaxPartsPerVehicle);
                NewText(card, Loc.T(vehicle.nameKey) + (unlocked ? "" : "  <color=#D94B4B>" + L("fuelrun.vehicle.locked", vehicle.garageLevel) + "</color>") + "\n<size=22><color=#8C97A3>" + stats + "</color></size>",
                    28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(card, convoyVehicle == id ? "OK" : "...", () => { convoyVehicle = id; Refresh(); }, 120, !unlocked ? UIColors.TextSecondary : convoyVehicle == id ? UIColors.Gold : UIColors.MilitaryGreen);
            }

            // The quote: the very numbers the launch will use.
            var sb = new StringBuilder();
            sb.Append(L("fuelrun.summary", NumberFormatter.Duration(TimeSpan.FromSeconds(quote.seconds)), NumberFormatter.Compact(quote.capacity), NumberFormatter.Compact(quote.fuelOnSuccess),
                quote.scrapOnSuccess, quote.riskPercent, RiskWord(quote.riskPercent)));
            sb.Append("\n<size=24><color=#D94B4B>").Append(L("fuelrun.summary.ambush", NumberFormatter.Compact(quote.fuelOnAmbush))).Append("</color></size>");
            RectTransform summary = NewCard(content, 190);
            NewText(summary, sb.ToString(), 26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            bool canSend = quote.block == FuelRunBlockReason.None;
            RectTransform sendRow = NewRow(content, 100);
            if (!canSend) NewText(sendRow, Loc.T("fuelrun.block." + quote.block), 26, UIColors.TextSecondary).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            NewButton(sendRow, Loc.T("fuelrun.send"), () => Act(() =>
            {
                FuelRunBlockReason reason = service.Launch(convoyRoute, convoyVehicle, out _);
                if (reason != FuelRunBlockReason.None) ToastView.Warn(Loc.T("fuelrun.block." + reason));
            }), 320, canSend ? UIColors.Success : UIColors.TextSecondary);

            DrawWorkshop(service);
        }

        private void DrawConvoyStatus(FuelRunService service)
        {
            if (service.HasRun)
            {
                FuelRunData run = service.Run;
                RectTransform card = NewCard(content, 100);
                NewText(card, L("fuelrun.active", Loc.T(FuelRunCatalog.Route(run.routeId).nameKey) + " / " + Loc.T(FuelRunCatalog.Vehicle(run.vehicleId).nameKey),
                    NumberFormatter.Duration(TimeSpan.FromSeconds(service.RunRemainingSeconds))), 26, UIColors.Gold, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }
            FuelRunResultData result = service.LastResult;
            if (result != null)
            {
                NewText(content, result.ambushed ? L("fuelrun.result.ambush", NumberFormatter.Compact(result.fuel), result.scrap) : L("fuelrun.result", NumberFormatter.Compact(result.fuel), result.scrap),
                    26, result.ambushed ? UIColors.Danger : UIColors.Success);
                service.MarkResultSeen();
            }
        }

        private void DrawConvoyThreat(FuelRunService service)
        {
            if (!service.HasThreat) return;
            FuelThreatData threat = service.Threat;
            RectTransform card = NewCard(content, 170);
            var sb = new StringBuilder();
            sb.Append("<color=#D94B4B>").Append(Loc.T("fuelrun.threat.title")).Append("</color>\n");
            if (threat.resolved) sb.Append(Loc.T("fuelrun.threat.outcome." + threat.outcome));
            else if (service.SecondsToArrival > 0) sb.Append(L("fuelrun.threat.incoming", NumberFormatter.Duration(TimeSpan.FromSeconds(service.SecondsToArrival)), threat.wave));
            else sb.Append(L("fuelrun.threat.arrived", NumberFormatter.Duration(TimeSpan.FromSeconds(service.SecondsToExpiry)), threat.wave));
            if (!threat.resolved)
            {
                var intel = new StringBuilder();
                foreach (var pair in FuelRunService.ThreatDefinition(threat).zombies)
                    intel.Append(Loc.T(ZombieCatalog.Get(pair.Key).nameKey)).Append(" x").Append(pair.Value).Append("  ");
                sb.Append("\n<size=22><color=#8C97A3>").Append(L("fuelrun.threat.intel", intel.ToString().Trim())).Append("</color></size>");
                if (threat.reinforced) sb.Append("\n<size=22><color=#4FBF7F>").Append(Loc.T("fuelrun.threat.reinforced")).Append("</color></size>");
            }
            NewText(card, sb.ToString(), 26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (threat.resolved) return;

            RectTransform choices = NewRow(content, 90);
            Button keep = NewButton(choices, Loc.T("fuelrun.threat.production"), () => Act(() => service.SetDecision(1)), 0, threat.decision == 1 ? UIColors.Gold : UIColors.MilitaryGreen);
            Button reinforce = NewButton(choices, L("fuelrun.threat.reinforce", FuelRunService.ReinforceSteelCost(threat.wave)), () => Act(() =>
            {
                FuelThreatBlockReason reason = service.Reinforce();
                if (reason != FuelThreatBlockReason.None) ToastView.Warn(Loc.T("fuelrun.threat.block." + reason));
            }), 0, threat.reinforced ? UIColors.Gold : UIColors.MilitaryGreen);
            Button heal = NewButton(choices, Loc.T("fuelrun.threat.heal"), () => { service.SetDecision(3); tab = Tab.Hospital; Refresh(); }, 0, threat.decision == 3 ? UIColors.Gold : UIColors.MilitaryGreen);
            foreach (Button b in new[] { keep, reinforce, heal })
            {
                b.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                b.GetComponentInChildren<TMP_Text>().fontSize = 20;
            }

            bool arrived = service.SecondsToArrival == 0;
            RectTransform defendRow = NewRow(content, 100);
            NewButton(defendRow, Loc.T("fuelrun.threat.defend"), () => Act(() =>
            {
                FuelThreatBlockReason reason = service.Defend(out lastReport);
                if (reason != FuelThreatBlockReason.None) { lastReport = null; ToastView.Warn(Loc.T("fuelrun.threat.block." + reason)); }
                else ToastView.Show(Loc.T(lastReport.victory ? "combat.victory" : "combat.defeat"));
            }), 360, arrived ? UIColors.Danger : UIColors.TextSecondary);
        }

        private void DrawWorkshop(FuelRunService service)
        {
            NewText(content, Loc.T("fuelrun.workshop.title"), 30, UIColors.Gold);
            RectTransform card = NewCard(content, 150);
            NewText(card, L("fuelrun.workshop.recipe", FuelRunCatalog.ScrapPerPart, FuelRunCatalog.SteelPerPart) + "\n<size=24><color=#8C97A3>" + L("fuelrun.workshop.stock", service.ScrapInStock, service.PartsInStock) + "</color></size>",
                26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            NewButton(card, Loc.T("fuelrun.workshop.craft"), () => Act(() => ToastWorkshop(service.CraftPart())), 240, service.CanCraftPart() ? UIColors.Success : UIColors.TextSecondary);

            foreach (FuelVehicleDef vehicle in FuelRunCatalog.Vehicles)
            {
                string id = vehicle.id;
                RectTransform row = NewRow(content, 80);
                NewText(row, Loc.T(vehicle.nameKey) + "  " + service.PartsInstalled(id) + "/" + FuelRunCatalog.MaxPartsPerVehicle, 26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(row, L("fuelrun.workshop.install", Loc.T(vehicle.nameKey)), () => Act(() => ToastWorkshop(service.InstallPart(id))), 420,
                    service.PartsInStock > 0 && service.PartsInstalled(id) < FuelRunCatalog.MaxPartsPerVehicle ? UIColors.Info : UIColors.TextSecondary).GetComponentInChildren<TMP_Text>().fontSize = 20;
            }
        }

        private static void ToastWorkshop(WorkshopResult result) => ToastView.Show(Loc.T("fuelrun.workshop." + result));
    }
}
