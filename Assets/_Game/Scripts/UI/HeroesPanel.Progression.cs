using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Deadzone.Core;
using Deadzone.Heroes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    public sealed partial class HeroesPanel
    {
        [Serializable]
        public sealed class ProgressionWidgets
        {
            public GameObject view;
            public Button recruitButton, progressionButton, backButton, actionTemplate;
            public TMP_Text title, summary, textTemplate;
            public RectTransform content;
            public ScrollRect scroll;
            public ProgressBarView progress;
        }

        private enum ProgressionPage { Recruit, Results, Locked, Stars, Skills }
        private ProgressionPage progressionPage;
        private IReadOnlyList<RecruitReward> lastRecruit = Array.Empty<RecruitReward>();
        private readonly List<GameObject> progressionRows = new List<GameObject>();
        public bool HasProgressionView => w.progression?.view != null;
        private bool ProgressionViewActive => HasProgressionView && w.progression.view.activeSelf;

        public void BindProgression(ProgressionWidgets widgets) => w.progression = widgets;

        private void ProgressionOnEnable()
        {
            if (!HasProgressionView) return;
            w.progression.recruitButton.onClick.AddListener(OpenRecruitment);
            w.progression.progressionButton.onClick.AddListener(OpenStars);
            w.progression.backButton.onClick.AddListener(ProgressionBack);
        }

        private void ProgressionOnDisable()
        {
            if (!HasProgressionView) return;
            w.progression.recruitButton.onClick.RemoveListener(OpenRecruitment);
            w.progression.progressionButton.onClick.RemoveListener(OpenStars);
            w.progression.backButton.onClick.RemoveListener(ProgressionBack);
        }

        private void OpenRecruitment() => ShowProgression(ProgressionPage.Recruit);
        private void OpenStars() => ShowProgression(ProgressionPage.Stars);

        private void HideProgression()
        {
            if (HasProgressionView) w.progression.view.SetActive(false);
        }

        private void ShowProgression(ProgressionPage page)
        {
            progressionPage = page;
            HideEquipView();
            w.listView.SetActive(false);
            w.detailView.SetActive(false);
            w.progression.view.SetActive(true);
            RefreshProgression();
            w.progression.scroll.verticalNormalizedPosition = 1f;
        }

        private void ProgressionBack()
        {
            switch (progressionPage)
            {
                case ProgressionPage.Results: OpenRecruitment(); break;
                case ProgressionPage.Skills: OpenStars(); break;
                case ProgressionPage.Stars: ShowDetail(selectedId); break;
                default: ShowList(); break;
            }
        }

        private void RefreshProgression()
        {
            if (!Game.IsInitialized) return;
            foreach (GameObject row in progressionRows)
            {
                row.SetActive(false);
                Destroy(row);
            }
            progressionRows.Clear();
            w.progression.progress.gameObject.SetActive(false);

            HeroProgressionService service = Game.HeroProgression;
            switch (progressionPage)
            {
                case ProgressionPage.Recruit: ShowRecruitChoices(service); return;
                case ProgressionPage.Results: ShowRecruitResults(service); return;
            }

            HeroDefinition definition = Game.Heroes.GetDefinition(selectedId);
            HeroInstanceData hero = Game.Heroes.Get(selectedId);
            if (definition == null) { ShowList(); return; }
            if (progressionPage == ProgressionPage.Locked && hero == null) ShowLocked(service, definition);
            else if (hero == null) ShowList();
            else if (progressionPage == ProgressionPage.Skills) ShowSkills(service, definition, hero);
            else ShowStars(service, definition, hero);
        }

        private void Header(string key, string summary)
        {
            w.progression.title.text = Loc.T(key);
            w.progression.summary.text = summary;
        }

        private void ShowRecruitChoices(HeroProgressionService service)
        {
            Header("recruit.title", string.Format(Loc.T("recruit.ticket.count"), service.Tickets));
            var probabilities = service.Config.ranks;
            double total = probabilities.Sum(rank => (double)Math.Max(0, rank.weight));
            TextRow(Loc.T("recruit.odds") + "\n" + string.Join("   ", probabilities.Select(rank =>
                RankText(rank.rarity) + " " + (total > 0 ? LocaleFormat.Percent(rank.weight / total, 2, Loc.Current) : "0%"))), 100f);
            string dailyText = Loc.T("recruit.daily.reset");
            if (service.Config.dailyTicketReward > 0)
                dailyText += "\n" + string.Format(Loc.T("recruit.daily.reward"), service.Config.dailyTicketReward);
            if (service.Config.dailyLockedHeroShards > 0)
                dailyText += "\n" + string.Format(Loc.T("recruit.daily.shards"), service.Config.dailyLockedHeroShards);
            TextRow(dailyText, 148f);
            ActionRow(service.DailyAvailable ? "recruit.daily" : "recruit.daily.used", service.DailyAvailable, () => Draw(1, true), true);
            ActionRow("recruit.single", service.Tickets >= 1, () => Draw(1, false));
            ActionRow("recruit.ten", service.Tickets >= 10, () => Draw(10, false));
        }

        private void Draw(int count, bool daily)
        {
            if (progressionPage != ProgressionPage.Recruit) return;
            HeroProgressionResult result = Game.HeroProgression.TryRecruit(count, daily, out var rewards);
            if (result != HeroProgressionResult.Success) { ProgressionFailure(result); return; }
            lastRecruit = rewards;
            ShowProgression(ProgressionPage.Results);
        }

        private void ShowRecruitResults(HeroProgressionService service)
        {
            Header("recruit.results", string.Format(Loc.T("recruit.ticket.count"), service.Tickets));
            foreach (RecruitReward reward in lastRecruit)
            {
                string outcome = reward.shards == 0 ? Loc.T("recruit.new") : string.Format(Loc.T("recruit.duplicate"), reward.shards);
                TextRow(RankText(reward.hero.rarity) + "   <b>" + Loc.T(reward.hero.nameKey) + "</b>    " + outcome, 60f);
            }
        }

        private void ShowLocked(HeroProgressionService service, HeroDefinition definition)
        {
            Header("recruit.unlock", RankText(definition.rarity) + "   " + Loc.T(definition.nameKey));
            string id = definition.heroId;
            int cost = service.UnlockCost(definition);
            Progress(service.Shards(id), cost);
            TextRow(Loc.T(definition.descKey), 125f);
            ActionRow("recruit.unlock", cost > 0 && service.Shards(id) >= cost, () =>
            {
                HeroProgressionResult result = service.TryUnlock(id);
                if (result != HeroProgressionResult.Success) { ProgressionFailure(result); return; }
                ToastView.Show(string.Format(Loc.T("recruit.unlocked"), Loc.T(definition.nameKey)));
                ShowDetail(id);
            }, true);
            ActionRow("recruit.title", true, OpenRecruitment);
        }

        private void ShowStars(HeroProgressionService service, HeroDefinition definition, HeroInstanceData hero)
        {
            Header("hero.star", Loc.T(definition.nameKey) + "   ·   " + string.Format(Loc.T("hero.star.rank"), hero.stars, HeroRules.MaxStars));
            if (hero.stars < HeroRules.MaxStars)
            {
                int stars = hero.stars;
                int cost = service.Config.StarCost(stars);
                Progress(service.Shards(hero.heroId), cost);
                HeroStats now = Game.Heroes.GetStats(hero.heroId);
                HeroStats bonus = Game.Equipment != null ? Game.Equipment.GetBonusStats(hero.heroId) : default;
                HeroStats next = HeroRules.Add(Game.Heroes.GetStatsAt(definition, hero.level, stars + 1), bonus);
                var stats = new StringBuilder();
                AppendStat(stats, "heroes.stat.attack", now.attack, next.attack);
                AppendStat(stats, "heroes.stat.defense", now.defense, next.defense);
                AppendStat(stats, "heroes.stat.health", now.health, next.health);
                AppendStat(stats, "heroes.stat.leadership", now.leadership, next.leadership);
                long power = Game.Heroes.GetPower(hero.heroId);
                long nextPower = power + HeroRules.PowerOf(next) - HeroRules.PowerOf(now);
                stats.Append(Loc.T("hud.power")).Append(": ").Append(power).Append("  →  ").Append(nextPower);
                TextRow(stats.ToString(), 235f);
                ActionRow("hero.star.raise", service.CheckStar(hero.heroId) == HeroProgressionResult.Success,
                    () => CompleteProgression(service.TryRaiseStar(hero.heroId, stars)), true);
            }
            else TextRow(Loc.T("hero.progression.max_stars"), 86f);
            ActionRow("hero.skill", true, () => ShowProgression(ProgressionPage.Skills));
        }

        private void ShowSkills(HeroProgressionService service, HeroDefinition definition, HeroInstanceData hero)
        {
            Header("hero.skill", Loc.T(definition.nameKey));
            foreach (HeroAbility ability in definition.abilities)
            {
                int level = hero.SkillLevel(ability.abilityId);
                string name = string.Format(Loc.T("hero.skill.level"), Loc.T(ability.nameKey), level, HeroProgressionConfig.MaxSkillLevel);
                string kind = Loc.T(ability.kind == HeroAbilityKind.Active ? "heroes.ability.active" : "heroes.ability.passive");
                string effect = LocaleFormat.Decimal(service.Config.SkillValue(ability, level), "0.#", Loc.Current);
                if (level < HeroProgressionConfig.MaxSkillLevel)
                    effect += " → " + LocaleFormat.Decimal(service.Config.SkillValue(ability, level + 1), "0.#", Loc.Current);
                string text = $"<b>{name}</b>   ·   {kind}\n" + string.Format(Loc.T(ability.descKey), effect);
                HeroProgressionResult check = service.CheckSkill(hero.heroId, ability.abilityId);
                if (check == HeroProgressionResult.SkillLocked)
                    text += "\n" + string.Format(Loc.T("heroes.ability.locked"), ability.requiredStars);
                else if (check == HeroProgressionResult.MaxSkill)
                    text += "\n" + Loc.T("hero.progression.max_skill");
                else
                {
                    text += "\n" + string.Format(Loc.T("hero.skill.cost"), FormatCost(service.Config.SkillCost(level + 1)));
                    text += "\n" + string.Format(Loc.T("hero.skill.requirement"), service.Config.RequiredHeroLevel(level + 1));
                }
                TextRow(text, 170f);
                ActionRow("hero.skill.raise", check == HeroProgressionResult.Success,
                    () => CompleteProgression(service.TryRaiseSkill(hero.heroId, ability.abilityId, level)), true);
            }
        }

        private void Progress(int current, int goal)
        {
            TextRow(string.Format(Loc.T("recruit.shards"), current, goal), 62f);
            w.progression.progress.SetProgress(current, Math.Max(1, goal));
            w.progression.progress.gameObject.SetActive(true);
        }

        private void TextRow(string text, float height)
        {
            TMP_Text row = Instantiate(w.progression.textTemplate, w.progression.content);
            row.text = text;
            row.GetComponent<LayoutElement>().preferredHeight = height;
            row.gameObject.SetActive(true);
            progressionRows.Add(row.gameObject);
        }

        private void ActionRow(string key, bool enabled, Action click, bool primary = false)
        {
            Button row = Instantiate(w.progression.actionTemplate, w.progression.content);
            row.GetComponentInChildren<TMP_Text>(true).text = Loc.T(key);
            row.image.color = primary ? UIColors.MilitaryGreen : UIColors.Panel;
            row.interactable = enabled;
            row.onClick.AddListener(() => click());
            row.gameObject.SetActive(true);
            progressionRows.Add(row.gameObject);
        }

        private static string RankText(Data.Rarity rarity) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(RarityStyle.ColorOf(rarity))}><b>{RarityStyle.HeroCode(rarity)}</b></color>";

        private void CompleteProgression(HeroProgressionResult result)
        {
            if (result != HeroProgressionResult.Success) ProgressionFailure(result);
        }

        private void ProgressionFailure(HeroProgressionResult result)
        {
            string key = result switch
            {
                HeroProgressionResult.NoTickets => "hero.progression.no_tickets",
                HeroProgressionResult.NoShards => "hero.progression.no_shards",
                HeroProgressionResult.MaxStars => "hero.progression.max_stars",
                HeroProgressionResult.MaxSkill => "hero.progression.max_skill",
                HeroProgressionResult.DailyUsed => "recruit.daily.used",
                HeroProgressionResult.InventoryFull => "hero.progression.full",
                HeroProgressionResult.NoResources => "heroes.reason.resources",
                _ => "hero.progression.refresh"
            };
            ToastView.Show(Loc.T(key));
            RefreshProgression();
        }
    }
}
