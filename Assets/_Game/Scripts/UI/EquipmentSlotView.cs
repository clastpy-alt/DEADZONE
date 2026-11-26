using Deadzone.Core;
using Deadzone.Equipment;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>One of the six equipment slots on the hero detail screen: slot name, icon/letter and the piece's level (or "Empty").</summary>
    public sealed class EquipmentSlotView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Outline frame;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text letter;
        [SerializeField] private TMP_Text slotName;
        [SerializeField] private TMP_Text levelText;

        public Button Button => button;

        public void Bind(Button slotButton, Outline outline, Image iconImage, TMP_Text letterText, TMP_Text name, TMP_Text level)
        {
            button = slotButton;
            frame = outline;
            icon = iconImage;
            letter = letterText;
            slotName = name;
            levelText = level;
        }

        public void Set(EquipmentSlot slot, EquipmentDefinition definition, int level, int maxLevel)
        {
            slotName.text = Loc.T(EquipmentDefinition.SlotKeyOf(slot));
            if (definition == null)
            {
                EquipmentIcon.Apply(icon, letter, null);
                letter.text = "+";
                levelText.text = Loc.T("equip.empty");
                levelText.color = UIColors.TextSecondary;
                if (frame != null) frame.effectColor = UIColors.WithAlpha(UIColors.Silver, 0.5f);
                return;
            }
            Color rarity = RarityStyle.ColorOf(definition.rarity);
            EquipmentIcon.Apply(icon, letter, definition);
            levelText.text = string.Format(Loc.T("equip.level"), level, maxLevel);
            levelText.color = UIColors.TextPrimary;
            if (frame != null) frame.effectColor = UIColors.WithAlpha(rarity, 0.95f);
        }
    }
}
