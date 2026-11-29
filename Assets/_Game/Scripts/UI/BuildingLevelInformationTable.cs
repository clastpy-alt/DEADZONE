using System;
using System.Collections.Generic;
using System.Text;
using Deadzone.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Deadzone.UI.BuildingUpgradeKit;

namespace Deadzone.UI
{
    /// <summary>
    /// Full level table of a building (opaque page): a fixed column header, vertically scrolling rows (current level green, next level gold),
    /// compact K/M values in the cells and the full values of the tapped row in a detail strip. Durations use the shared real-time rule.
    /// </summary>
    public sealed class BuildingLevelInformationTable
    {
        public const float RowHeight = 68f;
        private static readonly float[] Widths = { 90f, 140f, 150f, 170f, 150f, 170f, 170f };

        private readonly IBuildingUpgradeStats stats;
        private TMP_Text detail;

        public readonly List<TMP_Text> LevelCells = new List<TMP_Text>();
        public readonly List<Button> Rows = new List<Button>();
        public ScrollRect Scroll { get; private set; }
        public int SelectedLevel { get; private set; }
        public string DetailText => detail != null ? detail.text : "";

        private BuildingLevelInformationTable(IBuildingUpgradeStats stats) { this.stats = stats; }

        private float[] ColumnWidths()
        {
            int count = stats.TableColumns.Count;
            var result = new float[count];
            float total = 0f;
            for (int i = 0; i < count; i++) { result[i] = i < Widths.Length ? Widths[i] : 150f; total += result[i]; }
            float scale = 1040f / total;
            for (int i = 0; i < count; i++) result[i] *= scale;
            return result;
        }

        private string Cell(long[] row, int column, bool full)
        {
            if (column == 0) return row[0].ToString();
            if (column == stats.DurationColumn) return Duration(Game.Upgrades.ScaleSeconds(row[column]));
            return full ? Full(row[column]) : Compact(row[column]);
        }

        /// <summary>Builds the table into a 1080 × 1920 frame (the caller owns the opaque layer and its lifetime).</summary>
        public static BuildingLevelInformationTable Build(RectTransform frame, IBuildingUpgradeStats stats, int currentLevel, Action close)
        {
            var table = new BuildingLevelInformationTable(stats);
            table.BuildInto(frame, currentLevel, close);
            return table;
        }

        private void BuildInto(RectTransform frame, int currentLevel, Action close)
        {
            float[] widths = ColumnWidths();

            Panel(frame, "TitleBar", Anthracite, 0f, 0f, 1080f, 190f, true);
            Fit(Label(frame, Loc.T("hq.table"), 40, Gold, TextAlignmentOptions.Center, 220f, 20f, 640f, 80f, true), 28f);
            Label(frame, Loc.T("up.table.hint"), 24, UIColors.TextSecondary, TextAlignmentOptions.Center, 220f, 100f, 640f, 40f);
            MakeButton(frame, Loc.T("hq.close"), close, MetalDark, 870f, 30f, 190f, 100f);

            // Fixed column header (outside the scroll view).
            Panel(frame, "ColumnHeader", MilitaryGreenDark, 20f, 140f, 1040f, 60f);
            float x = 20f;
            for (int c = 0; c < widths.Length; c++)
            {
                Fit(Label(frame, Loc.T(stats.TableColumns[c]), 24, Color.white, TextAlignmentOptions.MidlineLeft, x + 10f, 140f, widths[c] - 12f, 60f, true), 18f);
                x += widths[c];
            }

            // Scrolling rows between the header and the detail strip.
            RectTransform viewport = Node("Viewport", frame);
            viewport.anchorMin = new Vector2(0.5f, 0f); viewport.anchorMax = new Vector2(0.5f, 1f); viewport.pivot = new Vector2(0.5f, 1f);
            viewport.offsetMin = new Vector2(-540f, 230f); viewport.offsetMax = new Vector2(540f, -200f);
            Image catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = Anthracite; // opaque: nothing behind the table shows through
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Place(Node("Content", viewport), 0f, 0f, 1080f, stats.TableLevels * RowHeight);
            Scroll = viewport.gameObject.AddComponent<ScrollRect>();
            Scroll.content = content; Scroll.viewport = viewport;
            Scroll.horizontal = false; Scroll.vertical = true;
            Scroll.movementType = ScrollRect.MovementType.Clamped;
            Scroll.scrollSensitivity = 40f;

            for (int level = 1; level <= stats.TableLevels; level++)
            {
                long[] values = stats.TableRow(level);
                bool isCurrent = level == currentLevel, isNext = level == currentLevel + 1;
                Color background = isCurrent ? MilitaryGreen : isNext ? MetalDark : (level % 2 == 0 ? AnthraciteLight : Anthracite);
                Color ink = isNext ? Gold : Color.white;
                int captured = level;
                Button row = MakeButton(content, "", () => Select(captured), background, 20f, (level - 1) * RowHeight, 1040f, RowHeight - 4f);
                Rows.Add(row);
                x = 0f;
                for (int c = 0; c < widths.Length; c++)
                {
                    TMP_Text cell = Fit(Label(row.transform, Cell(values, c, false), 28, ink, TextAlignmentOptions.MidlineLeft, x + 10f, 0f, widths[c] - 12f, RowHeight - 4f, isCurrent || isNext), 20f);
                    if (c == 0) LevelCells.Add(cell);
                    x += widths[c];
                }
            }

            // Detail strip: full (unabbreviated) values of the selected level.
            RectTransform strip = Node("DetailStrip", frame);
            strip.anchorMin = new Vector2(0.5f, 0f); strip.anchorMax = new Vector2(0.5f, 0f); strip.pivot = new Vector2(0.5f, 0f);
            strip.anchoredPosition = new Vector2(0f, 10f); strip.sizeDelta = new Vector2(1040f, 210f);
            Image stripBg = strip.gameObject.AddComponent<Image>();
            stripBg.color = AnthraciteLight;
            Panel(strip, "Accent", Gold, 0f, 0f, 8f, 210f);
            detail = MilitaryPanel.NewText(strip, "", 26, Color.white, TextAlignmentOptions.TopLeft);
            Place(detail.rectTransform, 26f, 14f, 1000f, 186f);
            detail.raycastTarget = false;

            Select(Mathf.Clamp(currentLevel, 1, stats.TableLevels));
            float target = Mathf.Max(0f, (currentLevel - 3) * RowHeight);
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, target); // current level visible on open
        }

        public void Select(int level)
        {
            SelectedLevel = level;
            long[] values = stats.TableRow(level);
            var sb = new StringBuilder();
            sb.Append("<color=#").Append(Hex(Gold)).Append("><b>").Append(string.Format(Loc.T("up.table.detail"), level)).Append("</b></color>\n");
            for (int c = 1; c < values.Length; c++)
            {
                if (c > 1) sb.Append(c % 3 == 1 ? "\n" : "   ·   ");
                sb.Append(Loc.T(stats.TableColumns[c])).Append(": <b>").Append(Cell(values, c, true)).Append("</b>");
            }
            detail.text = sb.ToString();
        }
    }
}
