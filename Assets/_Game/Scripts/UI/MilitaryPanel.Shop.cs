using System;
using System.Collections.Generic;
using System.Text;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>PHASE 07 tabs: VIP center, shop (mock store) and battle pass. Display and button forwarding only.</summary>
    public sealed partial class MilitaryPanel
    {
        private ProductCategory shopCategory = ProductCategory.DiamondPacks;
        private int passPage;
        private const int PassLevelsPerPage = 8;

        // ------------------------------------------------------------------ VIP

        private void DrawVip()
        {
            VipService vip = Game.Vip;
            NewText(content, L("vip.level", vip.Level), 40, UIColors.Gold);
            NewText(content, vip.Level >= VipService.MaxLevel ? Loc.T("vip.max") : L("vip.progress", vip.ExperienceIntoLevel, vip.ExperienceForNextLevel), 28, UIColors.TextPrimary);
            NewText(content, Loc.T("vip.sources"), 22, UIColors.TextSecondary);

            RectTransform chest = NewCard(content, 120);
            NewText(chest, Loc.T("vip.chest") + "\n<size=24><color=#8C97A3>" + RewardText(vip.ChestRewards()) + "</color></size>", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (vip.CanClaimChest)
                NewButton(chest, Loc.T("daily.claim"), () => Act(() => { if (Game.Vip.ClaimChest() == VipClaimResult.NoRoom) ToastView.Warn(Loc.T("res.reward.noroom")); }), 180, UIColors.Success);
            else NewText(chest, Loc.T(vip.Level < 1 ? "quest.locked" : "daily.done"), 24, UIColors.TextSecondary, TextAlignmentOptions.Center);

            NewText(content, Loc.T("vip.current"), 30, UIColors.Gold);
            bool any = false;
            foreach (VipBenefit b in vip.Current()) { any = true; NewText(content, "- " + Loc.T(b.key), 26, UIColors.TextPrimary); }
            if (!any) NewText(content, Loc.T("mil.none"), 24, UIColors.TextSecondary);
            NewText(content, Loc.T("vip.upcoming"), 30, UIColors.Gold);
            foreach (VipBenefit b in vip.Upcoming()) NewText(content, L("vip.from", b.level) + ": " + Loc.T(b.key), 24, UIColors.TextSecondary);

            // VIP 1–18 design table (2026-12-01 spec): cost and the bonus each level adds.
            NewText(content, Loc.T("vip.table.title"), 30, UIColors.Gold);
            for (int level = 1; level <= VipPlan.MaxLevel; level++)
            {
                string line = "VIP " + level + " · " + NumberFormatter.Compact(VipPlan.CostFor(level)) + " · " + VipBonusLine(level);
                NewText(content, line, 24, level <= vip.Level ? UIColors.Gold : UIColors.TextSecondary);
            }
        }

        /// <summary>One compact line with the bonuses this VIP level adds.</summary>
        private static string VipBonusLine(int level)
        {
            var parts = new List<string>();
            void Add(VipBonus kind, string key)
            {
                double delta = VipPlan.BonusDelta(level, kind);
                if (delta > 0) parts.Add(Loc.T(key) + " +%" + delta.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
            }
            Add(VipBonus.WoodProduction, "vip.bonus.wood");
            Add(VipBonus.EnergyProduction, "vip.bonus.energy");
            Add(VipBonus.OfficerSp, "vip.bonus.sp");
            Add(VipBonus.OfficerAttack, "vip.bonus.attack");
            Add(VipBonus.OfficerDefence, "vip.bonus.defence");
            Add(VipBonus.ResearchSpeed, "vip.bonus.research");
            Add(VipBonus.RecruitSpeed, "vip.bonus.recruit");
            return parts.Count == 0 ? Loc.T("vip.bonus.none") : string.Join(", ", parts);
        }

        // ------------------------------------------------------------------ shop

        private static string PriceText(ProductDefinition p)
        {
            if (p.IsRealMoney) return LocaleFormat.Money(p.priceUsdCents / 100m, "USD", Loc.Current);   // the language decides the decimal mark; the real store price replaces this later
            if (p.costAmount > 0) return p.costAmount + " " + ResName(p.costType);
            return Loc.T("shop.free");
        }

        private static string ContentText(ProductDefinition p)
        {
            var sb = new StringBuilder(RewardText(p.resources));
            foreach (ItemGrant item in p.items) sb.Append("  ").Append(item.amount).Append("x ").Append(item.itemId == "recruitment_ticket" ? Loc.T("recruit.ticket") : item.itemId);
            foreach (string c in p.cosmetics) sb.Append("  ").Append(Loc.T("frame." + c));
            if (p.membershipDays > 0) sb.Append("  ").Append(p.membershipDays).Append("d");
            return sb.ToString().Trim();
        }

        private void DrawShop()
        {
            PurchaseService shop = Game.Purchases;
            NewText(content, Loc.T("shop.test.note"), 22, UIColors.TextSecondary);

            var categories = (ProductCategory[])Enum.GetValues(typeof(ProductCategory));
            RectTransform rowA = NewRow(content, 70);
            RectTransform rowB = NewRow(content, 70);
            RectTransform rowC = NewRow(content, 70);
            for (int i = 0; i < categories.Length; i++)
            {
                ProductCategory c = categories[i];
                Choice(i < 4 ? rowA : i < 8 ? rowB : rowC, Loc.T("shop.cat." + (int)c), () => { shopCategory = c; Refresh(); }, shopCategory == c ? UIColors.Gold : UIColors.MilitaryGreen);
            }

            if (shopCategory == ProductCategory.Membership && shop.MembershipActive)
            {
                RectTransform m = NewCard(content, 110);
                NewText(m, L("shop.membership.active", Rem(shop.MembershipSecondsLeft)), 26, UIColors.Success).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                if (shop.CanClaimMembership) NewButton(m, Loc.T("shop.membership.claim"), () => Act(() => shop.ClaimMembership()), 330, UIColors.Success);
            }

            foreach (ProductDefinition p in ShopCatalog.All)
            {
                if (p.category != shopCategory) continue;
                PurchaseResult can = shop.CanBuy(p.id);
                var sb = new StringBuilder();
                sb.Append(Loc.T(p.nameKey)).Append("  ·  ").Append(PriceText(p)).Append("\n<size=24><color=#8C97A3>").Append(ContentText(p));
                if (p.requiredVip > 0) sb.Append("  ·  ").Append(L("shop.requires.vip", p.requiredVip));
                if (p.purchaseLimit > 0) sb.Append("  ·  ").Append(L("shop.limit", shop.Remaining(p)));
                sb.Append("</color></size>");

                RectTransform card = NewCard(content, 140);
                NewText(card, sb.ToString(), 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string id = p.id;
                NewButton(card, Loc.T("shop.buy"), () => Act(() => ShowPurchase(Game.Purchases.Buy(id))), 180,
                    can == PurchaseResult.Success ? UIColors.Success : UIColors.TextSecondary);
            }

            DrawMockStore(shop);
        }

        private static void ShowPurchase(PurchaseResult result) => ToastView.Show(Loc.T("shop.result." + result));

        private void DrawMockStore(PurchaseService shop)
        {
            NewText(content, L("shop.mock", Game.MockStore.NextStatus), 26, UIColors.Gold);
            RectTransform outcomes = NewRow(content, 70);
            foreach (ProviderStatus status in new[] { ProviderStatus.Success, ProviderStatus.Cancelled, ProviderStatus.Failed, ProviderStatus.Pending })
            {
                ProviderStatus captured = status;
                Choice(outcomes, status.ToString(), () => Act(() => Game.MockStore.NextStatus = captured), Game.MockStore.NextStatus == status ? UIColors.Gold : UIColors.MilitaryGreen);
            }
            RectTransform tools = NewRow(content, 70);
            Choice(tools, Loc.T("shop.restore"), () => Act(() => ToastView.Show(L("shop.restored", Game.Purchases.Restore()))), UIColors.Info);

            if (Game.Player.shop.refundDebtDiamonds > 0) NewText(content, L("shop.debt", Game.Player.shop.refundDebtDiamonds), 24, UIColors.Danger);

            int shown = 0;
            for (int i = shop.Ledger.Count - 1; i >= 0 && shown < 5; i--, shown++)
            {
                PurchaseRecord record = shop.Ledger[i];
                ProductDefinition p = ShopCatalog.Get(record.productId);
                RectTransform row = NewRow(content, 80);
                NewText(row, $"{(p != null ? Loc.T(p.nameKey) : record.productId)} · {record.state}", 22, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string tx = record.transactionId;
                if (record.state == PurchaseState.Pending)
                {
                    NewButton(row, "OK", () => Act(() => ShowPurchase(Game.Purchases.CompletePending(tx))), 90, UIColors.Success);
                    NewButton(row, "X", () => Act(() => Game.Purchases.CancelPending(tx)), 90, UIColors.Danger);
                }
                else if (record.state == PurchaseState.Completed && p != null && p.IsRealMoney)
                    NewButton(row, "Refund", () => Act(() => Game.Purchases.Refund(tx)), 150, UIColors.Danger);
            }
        }

        // ------------------------------------------------------------------ battle pass

        private void DrawPass()
        {
            BattlePassService pass = Game.Pass;
            pass.EnsureSeason();
            NewText(content, L("pass.season", pass.SeasonIndex + 1, Rem(pass.SecondsLeft)) + "\n" + L("pass.level", pass.Level, BattlePassService.MaxLevel) + "  ·  " + (pass.Premium ? Loc.T("pass.premium") : Loc.T("pass.free")), 28, UIColors.Gold);

            if (!pass.Premium)
            {
                ProductDefinition product = ShopCatalog.Get("battle_pass_premium");
                RectTransform buy = NewCard(content, 110);
                NewText(buy, Loc.T(product.nameKey) + "  ·  " + PriceText(product), 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(buy, Loc.T("shop.buy"), () => Act(() => ShowPurchase(Game.Purchases.Buy("battle_pass_premium"))), 180, UIColors.Success);
            }

            NewText(content, Loc.T("pass.missions"), 30, UIColors.Gold);
            foreach (SeasonMission m in BattlePassService.Missions)
            {
                long progress = pass.MissionProgress(m);
                bool claimed = pass.MissionClaimed(m);
                RectTransform card = NewCard(content, 100);
                NewText(card, $"{Loc.T(m.nameKey)}  {progress}/{m.target}  +{m.experience}", 26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string id = m.id;
                if (claimed) NewText(card, Loc.T("pass.claimed"), 22, UIColors.TextSecondary, TextAlignmentOptions.Center);
                else if (progress >= m.target) NewButton(card, Loc.T("pass.claim"), () => Act(() => Game.Pass.ClaimMission(id)), 170, UIColors.Success);
            }

            RectTransform pages = NewRow(content, 70);
            int maxPage = (BattlePassService.MaxLevel - 1) / PassLevelsPerPage;
            Choice(pages, "<", () => { passPage = Math.Max(0, passPage - 1); Refresh(); }, UIColors.MilitaryGreen);
            Choice(pages, ">", () => { passPage = Math.Min(maxPage, passPage + 1); Refresh(); }, UIColors.MilitaryGreen);

            for (int level = passPage * PassLevelsPerPage + 1; level <= Math.Min(BattlePassService.MaxLevel, (passPage + 1) * PassLevelsPerPage); level++)
            {
                int captured = level;
                bool reached = level <= pass.Level;
                string cosmetic = BattlePassService.PremiumCosmetic(level);
                RectTransform card = NewCard(content, 150);
                NewText(card, $"{level}\n<size=22><color=#8C97A3>{Loc.T("pass.free")}: {RewardText(BattlePassService.FreeRewards(level))}\n{Loc.T("pass.premium")}: {RewardText(BattlePassService.PremiumRewards(level))}{(cosmetic != null ? " · " + Loc.T("frame." + cosmetic) : "")}</color></size>",
                    26, reached ? UIColors.TextPrimary : UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                PassButton(card, pass, captured, false);
                PassButton(card, pass, captured, true);
            }
        }

        private void PassButton(RectTransform card, BattlePassService pass, int level, bool premium)
        {
            string label = premium ? "P" : "F";
            if (pass.IsClaimed(level, premium)) { NewText(card, label + "OK", 24, UIColors.TextSecondary, TextAlignmentOptions.Center); return; }
            bool can = level <= pass.Level && (!premium || pass.Premium);
            NewButton(card, label, () => Act(() =>
            {
                PassClaimResult r = Game.Pass.Claim(level, premium, Game.Profile.UnlockFrame);
                if (r == PassClaimResult.NoRoom) ToastView.Warn(Loc.T("res.reward.noroom"));
                else if (r == PassClaimResult.PremiumLocked) ToastView.Show(Loc.T("pass.locked"));
            }), 80, can ? UIColors.Success : UIColors.TextSecondary);
        }
    }
}
