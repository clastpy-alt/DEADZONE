using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Heroes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>Squad tab: three saved squad layouts that can be saved and loaded in one tap (04.2.2). Display and button forwarding only.</summary>
    public sealed partial class MilitaryPanel
    {
        /// <summary>Position feedback under the capacity line: what is wrong or still free in the squad's formation (hints only).</summary>
        private void DrawFormationAdvice(SquadService squad)
        {
            foreach (FormationAdvice advice in squad.Advice())
            {
                string key;
                switch (advice.kind)
                {
                    case FormationAdviceKind.EmptySquad: key = "squad.advice.empty"; break;
                    case FormationAdviceKind.NoHeroes: key = "squad.advice.noheroes"; break;
                    case FormationAdviceKind.NoFrontline: key = "squad.advice.nofront"; break;
                    case FormationAdviceKind.ThinFrontline: key = "squad.advice.thinfront"; break;
                    case FormationAdviceKind.UnusedCapacity: key = "squad.advice.spare"; break;
                    default: key = "squad.advice.nosynergy"; break;
                }
                bool info = advice.kind == FormationAdviceKind.UnusedCapacity || advice.kind == FormationAdviceKind.NoSynergy || advice.kind == FormationAdviceKind.EmptySquad;
                bool hasNumber = advice.kind == FormationAdviceKind.ThinFrontline || advice.kind == FormationAdviceKind.UnusedCapacity;
                NewText(content, hasNumber ? L(key, NumberFormatter.Compact(advice.number)) : Loc.T(key), 23, info ? UIColors.TextSecondary : UIColors.Gold);
            }
        }

        /// <summary>What the chosen formation does, from the same numbers the battle uses, so the buttons are not a blind choice.</summary>
        private void DrawPresetEffect(SquadService squad)
        {
            FormationPreset preset = squad.Squad.preset;
            SquadService.PresetScales(preset, out double attack, out double defense);
            var parts = new System.Collections.Generic.List<string>();
            void Add(string key, double scale)
            {
                int percent = (int)System.Math.Round((scale - 1.0) * 100.0);
                if (percent == 0) return;
                string sign = percent > 0 ? "+" : "-";
                // Turkish writes the percent sign first ("+%20", like the synergy line), English after ("+20%").
                string value = Loc.Current == Language.Turkish ? sign + "%" + System.Math.Abs(percent) : sign + System.Math.Abs(percent) + "%";
                parts.Add(Loc.T(key) + " " + value);
            }
            Add("heroes.stat.attack", attack);
            Add("heroes.stat.defense", defense);
            Add("heroes.stat.health", SquadService.PresetHealthScale(preset));
            string effect = parts.Count == 0 ? Loc.T("combat.preset.neutral") : string.Join("  ·  ", parts);
            NewText(content, L("combat.preset.effect", Loc.T("combat.preset." + preset.ToString().ToLowerInvariant()), effect), 22, UIColors.TextSecondary);
        }

        private void DrawQuickAssembly(SquadService squad)
        {
            RectTransform card = NewCard(content, 100);
            NewText(card, Loc.T("squad.quick.hint"), 24, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            NewButton(card, Loc.T("squad.quick"), () => Act(QuickAssemble), 260, UIColors.Success);
        }

        private static void QuickAssemble()
        {
            SquadService.QuickAssembly result = Game.Squad.AutoAssemble();
            if (result.changed) ToastView.Show(L("squad.quick.done", result.heroes, NumberFormatter.Compact(result.troops)));
            else ToastView.Show(Loc.T("squad.quick.same"));
        }

        /// <summary>The hero's abilities on one line; the ones the current star level has not unlocked yet say how many stars they need.</summary>
        private static string HeroAbilityLine(HeroDefinition def, HeroInstanceData hero)
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (HeroAbility ability in def.abilities)
            {
                string name = Loc.T(ability.nameKey);
                parts.Add(ability.IsUnlocked(hero.stars) ? name : "<color=#8C97A3>" + L("squad.ability.locked", name, ability.requiredStars) + "</color>");
            }
            return string.Join("  ·  ", parts);
        }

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
