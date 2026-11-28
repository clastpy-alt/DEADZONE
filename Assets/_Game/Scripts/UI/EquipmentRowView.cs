using Deadzone.Core;
using Deadzone.Equipment;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>One candidate piece in the equipment list: icon, name, rank/level/power, bonus summary and where it is worn.</summary>
    public sealed class EquipmentRowView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Outline frame;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text letter;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private TMP_Text bonusText;

        public Button Button => button;

        public void Bind(Button rowButton, Image bg, Outline outline, Image iconImage, TMP_Text letterText, TMP_Text name, TMP_Text info, TMP_Text bonus)
        {
            button = rowButton;
            background = bg;
            frame = outline;
            icon = iconImage;
            letter = letterText;
            nameText = name;
            infoText = info;
            bonusText = bonus;
        }

        public void Set(EquipmentDefinition definition, EquipmentInstanceData piece, EquipmentService service, string wornBy, bool selected)
        {
            Color rarity = RarityStyle.ColorOf(definition.rarity);
            EquipmentIcon.Apply(icon, letter, definition);
            nameText.text = Loc.T(definition.nameKey);
            string code = RarityStyle.HeroCode(definition.rarity);
            string info = $"<color=#{ColorUtility.ToHtmlStringRGB(rarity)}><b>{code}</b></color>  "
                + string.Format(Loc.T("equip.level"), piece.level, service.MaxLevel)
                + "  " + string.Format(Loc.T("heroes.power"), NumberFormatter.Compact(service.GetPower(piece)));
            if (!string.IsNullOrEmpty(wornBy)) info += "  <color=#D4AF63>" + string.Format(Loc.T("equip.worn_by"), wornBy) + "</color>";
            if (piece.locked) info += "  <color=#8FEBFF>[" + Loc.T("equip.locked.tag") + "]</color>";
            infoText.text = info;
            bonusText.text = EquipmentText.StatsLine(service.GetStats(piece));
            EquipmentConfig.EquipmentSet set = service.Config.GetSet(definition.setId);
            if (set != null) bonusText.text += "  <color=#8FEBFF>[" + Loc.T(set.nameKey) + "]</color>";
            if (background != null) background.color = selected ? UIColors.MilitaryGreen : UIColors.Panel;
            if (frame != null) frame.effectColor = UIColors.WithAlpha(selected ? UIColors.Gold : rarity, selected ? 1f : 0.7f);
        }
    }
}
