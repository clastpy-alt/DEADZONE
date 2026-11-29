using System;
using System.Collections.Generic;
using Deadzone.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>One line of the "current → next" comparison (values are raw numbers; the panel formats them).</summary>
    public struct BuildingStatRow
    {
        public string labelKey;
        public long current;
        public long? next;
        public BuildingStatRow(string labelKey, long current, long? next) { this.labelKey = labelKey; this.current = current; this.next = next; }
    }

    /// <summary>
    /// Building-specific data for the shared upgrade screen. Only the Headquarters implements it for now; every other building gets its own
    /// implementation once its stats are decided (no stats are invented here). Costs, timers, requirements and payments always come from
    /// BuildingUpgradeService, never from this interface.
    /// </summary>
    public interface IBuildingUpgradeStats
    {
        string BuildingId { get; }
        string TitleKey { get; }
        string StatsTitleKey { get; }
        /// <summary>Highest level new upgrades reach (the "max level" screen appears there).</summary>
        int MaxLevel { get; }
        IReadOnlyList<BuildingStatRow> Compare(int level, int nextLevel);
        /// <summary>Table columns (label keys); the first column is always the level.</summary>
        IReadOnlyList<string> TableColumns { get; }
        int TableLevels { get; }
        /// <summary>Raw values of one table row, in TableColumns order; durations are base seconds (the table scales them with the shared rule).</summary>
        long[] TableRow(int level);
        /// <summary>Index of the duration column in TableRow (-1 = none).</summary>
        int DurationColumn { get; }
    }

    /// <summary>Palette and code-built layout helpers of the premium building screens (1080-wide reference, coordinates measured from the top-left).</summary>
    public static class BuildingUpgradeKit
    {
        public static readonly Color Anthracite = new Color(0.075f, 0.082f, 0.09f, 1f);
        public static readonly Color AnthraciteLight = new Color(0.115f, 0.125f, 0.135f, 1f);
        public static readonly Color MilitaryGreen = new Color(0.29f, 0.36f, 0.17f, 1f);
        public static readonly Color MilitaryGreenDark = new Color(0.20f, 0.25f, 0.12f, 1f);
        public static readonly Color Metal = new Color(0.36f, 0.39f, 0.42f, 1f);
        public static readonly Color MetalDark = new Color(0.22f, 0.24f, 0.26f, 1f);
        public static readonly Color Gold = new Color(0.86f, 0.70f, 0.36f, 1f);
        public static readonly Color Up = new Color(0.45f, 0.85f, 0.40f, 1f);
        public static readonly Color Missing = new Color(0.92f, 0.33f, 0.30f, 1f);
        public static readonly Color PremiumBlue = new Color(0.14f, 0.42f, 0.74f, 1f);
        public static readonly Color Disabled = new Color(0.20f, 0.21f, 0.22f, 1f);

        public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Places a rect inside a parent by its top-left corner (parent must be at least x + w wide).</summary>
        public static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public static Image Panel(Transform parent, string name, Color color, float x, float y, float w, float h, bool blocksClicks = false)
        {
            Image image = MilitaryPanel.NewImage(name, parent, color);
            Place(image.rectTransform, x, y, w, h);
            image.raycastTarget = blocksClicks;
            return image;
        }

        public static TMP_Text Label(Transform parent, string text, float size, Color color, TextAlignmentOptions align, float x, float y, float w, float h, bool bold = false)
        {
            TMP_Text t = MilitaryPanel.NewText(parent, text, size, color, align);
            Place(t.rectTransform, x, y, w, h);
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }

        /// <summary>Single-line label that shrinks (down to minSize) instead of being cut.</summary>
        public static TMP_Text Fit(TMP_Text t, float minSize)
        {
            t.enableAutoSizing = true;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = minSize;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        public static Button MakeButton(Transform parent, string label, Action onClick, Color color, float x, float y, float w, float h, bool enabled = true, float fontSize = 28)
        {
            Button b = MilitaryPanel.NewButton(parent, label, onClick, 0f, color);
            Place((RectTransform)b.transform, x, y, w, h);
            TMP_Text text = b.GetComponentInChildren<TMP_Text>();
            if (text != null) text.fontSize = fontSize;
            SetEnabled(b, enabled, color);
            return b;
        }

        public static void SetEnabled(Button b, bool enabled, Color color)
        {
            b.interactable = enabled;
            b.GetComponent<Image>().color = enabled ? color : Disabled;
        }

        public static Image Icon(Transform parent, Sprite sprite, float x, float y, float size, Color? tint = null)
        {
            if (sprite == null) return null;
            Image image = MilitaryPanel.NewImage("Icon", parent, tint ?? Color.white);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            Place(image.rectTransform, x, y, size, size);
            return image;
        }

        /// <summary>Card with a green header strip; returns the y below the header.</summary>
        public static float Card(Transform parent, string name, string titleKey, float y, float height)
        {
            Panel(parent, name, AnthraciteLight, 30f, y, 1020f, height);
            Panel(parent, name + "Header", MilitaryGreenDark, 30f, y, 1020f, 60f);
            Panel(parent, name + "Accent", Gold, 30f, y, 8f, 60f);
            Label(parent, Loc.T(titleKey), 30, Color.white, TextAlignmentOptions.MidlineLeft, 56f, y + 2f, 960f, 56f, true);
            return y + 66f;
        }

        public static string Compact(long value) => NumberFormatter.Compact(value);
        public static string Full(long value) => LocaleFormat.Number(value, Loc.Current);
        public static string Duration(long seconds) => seconds <= 0 ? "-" : NumberFormatter.Duration(TimeSpan.FromSeconds(seconds));
    }
}
