using Deadzone.Combat;
using Deadzone.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>Squad tab: three saved squad layouts that can be saved and loaded in one tap (04.2.2). Display and button forwarding only.</summary>
    public sealed partial class MilitaryPanel
    {
        private void DrawSquadTemplates(SquadService squad)
        {
            NewText(content, Loc.T("squad.template.title"), 30, UIColors.Gold);
            for (int i = 0; i < SquadService.TemplateSlots; i++)
            {
                int index = i;
                SquadTemplateData template = squad.GetTemplate(i);
                string summary = template == null
                    ? Loc.T("squad.template.empty")
                    : L("squad.template.summary", template.heroIds.Count, NumberFormatter.Compact(SquadService.TemplateTroops(template)), Loc.T("combat.preset." + template.preset.ToString().ToLowerInvariant()));
                RectTransform card = NewCard(content, 100);
                NewText(card, L("squad.template.n", i + 1) + "\n<size=22><color=#8C97A3>" + summary + "</color></size>", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(card, Loc.T("squad.template.save"), () => Act(() => SaveSquadTemplate(index)), 170, UIColors.Info);
                NewButton(card, Loc.T("squad.template.load"), () => Act(() => LoadSquadTemplate(index)), 170, template == null ? UIColors.TextSecondary : UIColors.Success);
            }
        }

        private static void SaveSquadTemplate(int index)
        {
            SquadResult result = Game.Squad.SaveTemplate(index);
            if (result == SquadResult.Success) ToastView.Show(L("squad.template.saved", index + 1));
            else ToastView.Warn(Loc.T("squad.template.nothing"));
        }

        private static void LoadSquadTemplate(int index)
        {
            SquadService.TemplateLoad load = Game.Squad.LoadTemplate(index);
            if (load.result != SquadResult.Success) ToastView.Warn(Loc.T("squad.template.emptyslot"));
            else if (load.Adjusted) ToastView.Warn(L("squad.template.adjusted", index + 1));
            else ToastView.Show(L("squad.template.loaded", index + 1));
        }
    }
}
