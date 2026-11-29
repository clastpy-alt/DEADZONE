using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Deadzone.UI.BuildingUpgradeKit;

namespace Deadzone.UI
{
    /// <summary>"Current → next (+gain)" table of a building's stats: current white, next and gain green, columns aligned.</summary>
    public static class BuildingStatComparison
    {
        public const float RowHeight = 58f;

        public static float Build(Transform parent, string titleKey, IReadOnlyList<BuildingStatRow> rows, float y)
        {
            float height = 66f + rows.Count * RowHeight + 10f;
            float rowY = Card(parent, "StatCard", titleKey, y, height);
            foreach (BuildingStatRow row in rows)
            {
                Label(parent, Loc.T(row.labelKey), 30, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft, 56f, rowY, 400f, RowHeight);
                bool grows = row.next.HasValue && row.next.Value != row.current;
                Fit(Label(parent, Compact(row.current), 30, Color.white, TextAlignmentOptions.MidlineRight, 460f, rowY, 190f, RowHeight), 22f);
                if (grows)
                {
                    Label(parent, "→", 30, UIColors.TextSecondary, TextAlignmentOptions.Center, 655f, rowY, 40f, RowHeight);
                    Fit(Label(parent, Compact(row.next.Value), 30, Up, TextAlignmentOptions.MidlineLeft, 700f, rowY, 160f, RowHeight, true), 22f);
                    Fit(Label(parent, "+" + Compact(row.next.Value - row.current), 26, Up, TextAlignmentOptions.MidlineRight, 860f, rowY, 160f, RowHeight), 20f);
                }
                rowY += RowHeight;
            }
            return y + height + 14f;
        }
    }

    /// <summary>Requirement rows: building icon, name, have/need (red when missing), a green check when met, and Go for a missing one.</summary>
    public static class BuildingRequirementsPanel
    {
        public const float RowHeight = 96f;

        public static float Build(Transform parent, BuildingDefinition definition, UpgradeCheck check, float y, Action<string> goTo, List<Button> goButtons)
        {
            List<BuildingRequirement> all = check.target == null ? new List<BuildingRequirement>() : Game.Upgrades.GetRequirements(definition, check.target);
            float height = 66f + Mathf.Max(1, all.Count) * RowHeight + 10f;
            float rowY = Card(parent, "RequirementsCard", "bi.requirements", y, height);
            if (all.Count == 0)
                Label(parent, Loc.T("bi.none"), 30, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft, 56f, rowY, 900f, RowHeight - 10f);
            foreach (BuildingRequirement requirement in all)
            {
                int have = Game.Buildings.GetLevel(requirement.buildingId);
                bool met = have >= requirement.level;
                BuildingDefinition required = Game.Buildings.GetDefinition(requirement.buildingId);
                Image frame = Panel(parent, "IconFrame", MetalDark, 50f, rowY + 8f, 76f, 76f);
                if (required != null)
                {
                    Image icon = MilitaryPanel.NewImage("BuildingIcon", frame.transform, Color.white);
                    Stretch(icon.rectTransform);
                    icon.raycastTarget = false;
                    TMP_Text code = MilitaryPanel.NewText(frame.transform, "", 22, Color.white, TextAlignmentOptions.Center);
                    Stretch(code.rectTransform);
                    BuildingInfoPanel.ApplyBuildingIcon(icon, code, required);
                }
                string name = required != null ? Loc.T(required.nameKey) : requirement.buildingId;
                Fit(Label(parent, name, 30, Color.white, TextAlignmentOptions.MidlineLeft, 142f, rowY, 430f, RowHeight - 6f), 22f);
                Label(parent, $"{have} / {requirement.level}", 32, met ? Up : Missing, TextAlignmentOptions.MidlineRight, 580f, rowY, 210f, RowHeight - 6f, true);
                if (met)
                {
                    Icon(parent, UiIcons.Get("hud_check"), 830f, rowY + 22f, 48f, Up);
                    Label(parent, Loc.T("up.req.done"), 26, Up, TextAlignmentOptions.MidlineLeft, 886f, rowY, 140f, RowHeight - 6f);
                }
                else
                {
                    string target = requirement.buildingId;
                    goButtons.Add(MakeButton(parent, Loc.T("hq.go"), () => goTo(target), MilitaryGreen, 830f, rowY + 8f, 190f, 80f, true, 30));
                }
                rowY += RowHeight;
            }
            return y + height + 14f;
        }
    }

    /// <summary>Cost lines: the existing resource icon + name + have / need, green when enough and red when short. Rebuilt on every wallet change.</summary>
    public static class ResourceCostPanel
    {
        public const float RowHeight = 84f;

        public static float Build(Transform parent, IReadOnlyList<ResourceAmount> costs, float y)
        {
            int rows = (costs.Count + 1) / 2;
            float height = 66f + Mathf.Max(1, rows) * RowHeight + 10f;
            float rowY = Card(parent, "CostCard", "bi.cost", y, height);
            for (int i = 0; i < costs.Count; i++)
            {
                ResourceAmount cost = costs[i];
                float x = 56f + (i % 2) * 500f;
                float lineY = rowY + (i / 2) * RowHeight;
                long have = Game.Wallet.Get(cost.type);
                bool enough = have >= cost.amount;
                Icon(parent, UiIcons.Get(UiIcons.ForResource(cost.type)), x, lineY + 10f, 60f);
                Fit(Label(parent, $"{BuildingInfoPanel.ResourceName(cost.type)}  <color=#{Hex(enough ? Up : Missing)}>{Compact(have)} / {Compact(cost.amount)}</color>",
                    30, Color.white, TextAlignmentOptions.MidlineLeft, x + 72f, lineY, 410f, RowHeight - 4f), 22f);
            }
            return y + height + 14f;
        }
    }

    /// <summary>Running construction: status, real remaining time and a percentage bar (values from BuildingUpgradeService, so a reload continues exactly).</summary>
    public static class ConstructionTimer
    {
        public static float Build(Transform parent, ConstructionJobData job, float y, out TMP_Text percentText)
        {
            float height = 66f + 150f;
            float rowY = Card(parent, "ConstructionCard", "up.status.building", y, height);
            float progress = Game.Upgrades.Progress01(job);
            long remaining = Game.Upgrades.RemainingSeconds(job);
            Icon(parent, UiIcons.Get("hud_clock"), 56f, rowY + 8f, 52f, Gold);
            Label(parent, $"{Loc.T("cq.remaining")}: {Duration(remaining)}", 32, Gold, TextAlignmentOptions.MidlineLeft, 120f, rowY, 600f, 64f, true);
            Label(parent, string.Format(Loc.T("hq.level"), job.fromLevel) + " → " + job.targetLevel, 28, Color.white, TextAlignmentOptions.MidlineRight, 640f, rowY, 380f, 64f);
            Panel(parent, "BarBack", MetalDark, 56f, rowY + 78f, 964f, 48f);
            Panel(parent, "BarFill", MilitaryGreen, 56f, rowY + 78f, Mathf.Max(4f, 964f * progress), 48f);
            percentText = Label(parent, string.Format(Loc.T("up.status.progress"), Mathf.FloorToInt(progress * 100f)), 28, Color.white, TextAlignmentOptions.Center, 56f, rowY + 78f, 964f, 48f, true);
            return y + height + 14f;
        }
    }

    /// <summary>Big two-line bottom action button with an icon (equal sizes left and right).</summary>
    public static class BuildingActionButton
    {
        public const float Width = 490f, Height = 150f;

        public static Button Create(Transform parent, Sprite icon, string title, string subtitle, Color color, Action onClick, bool enabled, float x, float y)
        {
            Button b = MakeButton(parent, "", onClick, color, x, y, Width, Height, enabled);
            Icon(b.transform, icon, 22f, 39f, 72f);
            Fit(Label(b.transform, title, 32, Color.white, TextAlignmentOptions.MidlineLeft, 110f, 18f, Width - 126f, 56f, true), 22f);
            Fit(Label(b.transform, subtitle, 28, enabled ? new Color(1f, 1f, 1f, 0.9f) : UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft, 110f, 76f, Width - 126f, 52f), 20f);
            return b;
        }
    }

    /// <summary>Premium blue "finish now" button: diamond icon, price and the player's balance (balance red when short). Never starts a real-money purchase.</summary>
    public static class InstantCompletionButton
    {
        public static Button Create(Transform parent, string titleKey, long diamonds, Action onClick, bool enabled, float x, float y)
        {
            long balance = Game.Wallet.Get(ResourceType.Diamonds);
            string balanceText = $"<color=#{Hex(balance >= diamonds ? Color.white : Missing)}>{Compact(balance)}</color>";
            return BuildingActionButton.Create(parent, UiIcons.Get("res_diamond"), Loc.T(titleKey),
                string.Format(Loc.T("up.instant.cost"), Compact(diamonds), balanceText), PremiumBlue, onClick, enabled, x, y);
        }
    }
}
