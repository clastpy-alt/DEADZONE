using Deadzone.Core;
using Deadzone.Equipment;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>Icon lookup for equipment: own sprite, else a rarity-coloured letter (temporary, no art yet).</summary>
    public static class EquipmentIcon
    {
        public static void Apply(Image image, TMP_Text letter, EquipmentDefinition definition)
        {
            Sprite sprite = definition != null ? definition.icon : null;
            if (image != null) { image.sprite = sprite; image.enabled = sprite != null; image.preserveAspect = true; }
            if (letter == null) return;
            letter.gameObject.SetActive(sprite == null);
            string name = definition == null ? string.Empty : Loc.T(definition.nameKey);
            letter.text = string.IsNullOrEmpty(name) ? "+" : name.Substring(0, 1).ToUpperInvariant();
            letter.color = definition == null ? UIColors.TextSecondary : UIColors.WithAlpha(RarityStyle.ColorOf(definition.rarity), 0.95f);
        }
    }

    public static class EquipmentText
    {
        /// <summary>"Saldırı +30  Savunma +12 ..." for the non-zero bonuses of a piece.</summary>
        public static string StatsLine(Deadzone.Heroes.HeroStats stats)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (stats.attack != 0) parts.Add(Loc.T("heroes.stat.attack") + " +" + stats.attack);
            if (stats.defense != 0) parts.Add(Loc.T("heroes.stat.defense") + " +" + stats.defense);
            if (stats.health != 0) parts.Add(Loc.T("heroes.stat.health") + " +" + stats.health);
            if (stats.leadership != 0) parts.Add(Loc.T("heroes.stat.leadership") + " +" + stats.leadership);
            return string.Join("  ", parts);
        }
    }
}
