using System;
using System.Collections.Generic;
using System.Text;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>PHASE 06 tabs: quests, daily rewards, events, calendar and the commander profile. Display and button forwarding only.</summary>
    public sealed partial class MilitaryPanel
    {
        private QuestCategory questCategory = QuestCategory.Tutorial;
        private int eventFilter;
        private int calendarDays = 7;

        private static string RewardText(IEnumerable<ResourceAmount> rewards)
        {
            var sb = new StringBuilder();
            foreach (ResourceAmount r in rewards) sb.Append(NumberFormatter.Compact(r.amount)).Append(' ').Append(ResName(r.type)).Append("  ");
            return sb.ToString().TrimEnd();
        }

        internal static string ResName(ResourceType type) => Loc.T("res." + type.ToString().ToLowerInvariant());

        private static string Rem(long seconds) => NumberFormatter.Duration(TimeSpan.FromSeconds(Math.Max(0, seconds)));

        /// <summary>Date and time in the device's own time zone and the chosen language (the zone is shown once, in the calendar header).</summary>
        private static string DateText(long utc) => LocaleFormat.ShortDateTime(utc, LocaleFormat.LocalOffsetMinutes(utc), Loc.Current);

        private static string MaintenanceLine(LiveOpsDef liveOps, long now)
        {
            MaintenanceSpan? span = LiveOpsPlan.NextOrCurrent(liveOps, now);
            if (span == null) return string.Empty;
            return "\n" + (now >= span.Value.start ? L("liveops.maintenance.now", DateText(span.Value.end))
                : L("liveops.maintenance.next", DateText(span.Value.start), (span.Value.end - span.Value.start) / 60));
        }

        private void Choice(RectTransform row, string label, Action action, Color color)
        {
            Button b = NewButton(row, label, action, 0, color);
            b.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            b.GetComponentInChildren<TMP_Text>().fontSize = 22;
        }

        // ------------------------------------------------------------------ quests

        private void DrawQuests()
        {
            QuestService quests = Game.Quests;
            quests.Refresh();
            var categories = (QuestCategory[])Enum.GetValues(typeof(QuestCategory));
            RectTransform rowA = NewRow(content, 70);
            RectTransform rowB = NewRow(content, 70);
            for (int i = 0; i < categories.Length; i++)
            {
                QuestCategory c = categories[i];
                Choice(i < 4 ? rowA : rowB, Loc.T(CategoryKey(c)), () => { questCategory = c; Refresh(); }, questCategory == c ? UIColors.Gold : UIColors.MilitaryGreen);
            }

            foreach (QuestView view in quests.List(questCategory))
            {
                RectTransform card = NewCard(content, 130);
                string state = view.claimed ? Loc.T("quest.claimed") : view.locked ? Loc.T("quest.locked") : L("quest.progress", NumberFormatter.Compact(view.progress), NumberFormatter.Compact(view.definition.target));
                int books = QuestService.AbilityBooksFor(view.definition);
                string bookReward = books > 0 ? " · " + books + " " + Loc.T("item.name.ability_book") : string.Empty;
                NewText(card, $"{Loc.T(view.definition.nameKey)}\n<size=24><color=#8C97A3>{state} · {RewardText(view.definition.rewards)}{bookReward}</color></size>", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                string id = view.definition.id;
                if (view.Claimable)
                    NewButton(card, Loc.T("quest.claim"), () => Act(() => ShowQuestResult(Game.Quests.Claim(id))), 200, UIColors.Success);
            }
        }

        private static string CategoryKey(QuestCategory c)
        {
            switch (c)
            {
                case QuestCategory.MainStory: return "quest.cat.maincat";
                case QuestCategory.ChapterMission: return "quest.cat.chapter";
                case QuestCategory.Daily: return "quest.cat.daily";
                case QuestCategory.Weekly: return "quest.cat.weekly";
                case QuestCategory.Side: return "quest.cat.side";
                case QuestCategory.Achievement: return "quest.cat.achievement";
                default: return "quest.cat.tutorial";
            }
        }

        private static void ShowQuestResult(QuestClaimResult result)
        {
            if (result == QuestClaimResult.NoRoom) ToastView.Warn(Loc.T("res.reward.noroom"));
        }

        // ------------------------------------------------------------------ daily rewards

        private void DrawDaily()
        {
            DailyRewardService daily = Game.Daily;
            DailyCard(L("daily.login", daily.NextLoginDay), RewardText(DailyRewardService.LoginRewards(daily.NextLoginDay)), daily.CanClaimLogin, () => daily.ClaimLogin());
            DailyCard(Loc.T("daily.chest"), RewardText(DailyRewardService.ChestRewards()), daily.CanClaimChest, () => daily.ClaimChest());
            DailyCard(L("daily.weekly", daily.WeeklyLogins, DailyRewardService.WeeklyLoginsRequired), RewardText(DailyRewardService.WeeklyRewards()), daily.CanClaimWeekly, () => daily.ClaimWeekly());
            if (daily.CanClaimNewPlayer) DailyCard(Loc.T("daily.newplayer"), RewardText(DailyRewardService.NewPlayerRewards()), true, () => daily.ClaimNewPlayer());
            if (daily.CanClaimReturn) DailyCard(Loc.T("daily.return"), RewardText(DailyRewardService.ReturnRewards()), true, () => daily.ClaimReturn());
        }

        private void DailyCard(string title, string rewards, bool canClaim, Func<DailyClaimResult> claim)
        {
            RectTransform card = NewCard(content, 130);
            NewText(card, $"{title}\n<size=24><color=#8C97A3>{rewards}</color></size>", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (canClaim) NewButton(card, Loc.T("daily.claim"), () => Act(() => { if (claim() == DailyClaimResult.NoRoom) ToastView.Warn(Loc.T("res.reward.noroom")); }), 180, UIColors.Success);
            else NewText(card, Loc.T("daily.done"), 24, UIColors.TextSecondary, TextAlignmentOptions.Center);
        }

        // ------------------------------------------------------------------ events and calendar

        private void DrawEvents()
        {
            EventService events = Game.Events;
            DrawArmsRace();
            RectTransform filters = NewRow(content, 70);
            string[] keys = { "events.active", "events.upcoming", "events.completed" };
            for (int i = 0; i < keys.Length; i++)
            {
                int captured = i;
                Choice(filters, Loc.T(keys[i]), () => { eventFilter = captured; Refresh(); }, eventFilter == i ? UIColors.Gold : UIColors.MilitaryGreen);
            }

            List<EventInstance> list = eventFilter == 0 ? events.GetByStatus(EventStatus.Active, EventStatus.RewardAvailable)
                : eventFilter == 1 ? events.GetByStatus(EventStatus.Upcoming) : events.GetByStatus(EventStatus.Completed, EventStatus.Expired);
            if (list.Count == 0) NewText(content, Loc.T("mil.none"), 26, UIColors.TextSecondary);

            foreach (EventInstance e in list)
            {
                EventDefinition d = e.definition;
                var sb = new StringBuilder();
                sb.Append("<color=#D4AF63>").Append(d.Name(Loc.Current)).Append("</color>  ").Append(Loc.T("events.status." + (int)e.status)).Append('\n');
                sb.Append("<size=24><color=#8C97A3>").Append(d.Description(Loc.Current)).Append('\n')
                  .Append(DateText(e.start)).Append(" → ").Append(DateText(e.end));
                if (e.status != EventStatus.Completed && e.status != EventStatus.Expired) sb.Append("  ·  ").Append(L("events.countdown", Rem(events.SecondsUntil(e))));
                sb.Append('\n').Append(L("events.points", NumberFormatter.Compact(e.points))).Append("</color></size>");
                RectTransform eventCard = NewCard(content, 200);
                NewText(eventCard, sb.ToString(), 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                if (d.id == RedAlertService.EventId && e.status == EventStatus.Active)
                    NewButton(eventCard, L("redalert.wave", Game.RedAlert.CurrentWave) + "\n" + Loc.T("redalert.defend"), () => Act(() =>
                    {
                        RedAlertResult r = Game.RedAlert.Defend(out BattleReportData report);
                        if (r == RedAlertResult.Started) { lastReport = report; ToastView.Show(Loc.T(report.victory ? "redalert.won" : "redalert.lost")); }
                        else ToastView.Warn(Loc.T(r == RedAlertResult.NoActiveAlert ? "redalert.inactive" : "combat.block.EmptySquad"));
                    }), 230, UIColors.Danger);

                for (int i = 0; i < d.milestones.Count; i++)
                {
                    EventMilestoneDef m = d.milestones[i];
                    bool reached = e.points >= m.points;
                    bool claimed = events.IsMilestoneClaimed(e, i);
                    RectTransform row = NewRow(content, 80);
                    NewText(row, $"{NumberFormatter.Compact(m.points)}  ·  {RewardText(EventService.RewardsOf(m))}", 24, reached ? UIColors.TextPrimary : UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft)
                        .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    string instanceId = e.instanceId;
                    int index = i;
                    if (claimed) NewText(row, Loc.T("daily.done"), 22, UIColors.TextSecondary, TextAlignmentOptions.Center);
                    else if (reached && e.status != EventStatus.Upcoming && e.status != EventStatus.Expired)
                        NewButton(row, Loc.T("daily.claim"), () => Act(() => { if (Game.Events.Claim(instanceId, index) == EventClaimResult.NoRoom) ToastView.Warn(Loc.T("res.reward.noroom")); }), 170, UIColors.Success);
                }
                NewText(content, Loc.T("events.rankings"), 20, UIColors.TextSecondary);
            }
        }

        private void DrawArmsRace()
        {
            ArmsRaceService arms = Game.ArmsRace;
            if (!arms.Enabled) return;
            long total = arms.TotalPoints;
            string theme = Loc.T("armsrace.theme." + arms.CurrentTheme.themeKey);
            NewText(content, Loc.T("armsrace.title") + "\n<size=24><color=#8C97A3>" + L("armsrace.slice", arms.CurrentSlice + 1, arms.SliceCount, theme) + " · " + L("armsrace.next", Rem(arms.SecondsToSliceEnd))
                + "\n" + L("armsrace.points", NumberFormatter.Compact(total)) + "</color></size>", 30, UIColors.Gold);
            for (int i = 0; i < arms.Definition.milestones.Count; i++)
            {
                EventMilestoneDef m = arms.Definition.milestones[i];
                bool reached = total >= m.points;
                RectTransform row = NewRow(content, 80);
                NewText(row, NumberFormatter.Compact(m.points) + "  ·  " + RewardText(EventService.RewardsOf(m)), 24, reached ? UIColors.TextPrimary : UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft)
                    .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                int index = i;
                if (arms.IsClaimed(i)) NewText(row, Loc.T("daily.done"), 22, UIColors.TextSecondary, TextAlignmentOptions.Center);
                else if (reached) NewButton(row, Loc.T("daily.claim"), () => Act(() => { if (Game.ArmsRace.Claim(index) == ArmsClaimResult.NoRoom) ToastView.Warn(Loc.T("res.reward.noroom")); }), 170, UIColors.Success);
            }
        }

        private void DrawCalendar()
        {
            RectTransform range = NewRow(content, 70);
            Choice(range, Loc.T("calendar.daily"), () => { calendarDays = 1; Refresh(); }, calendarDays == 1 ? UIColors.Gold : UIColors.MilitaryGreen);
            Choice(range, Loc.T("calendar.weekly"), () => { calendarDays = 7; Refresh(); }, calendarDays == 7 ? UIColors.Gold : UIColors.MilitaryGreen);
            Choice(range, Loc.T("calendar.monthly"), () => { calendarDays = 30; Refresh(); }, calendarDays == 30 ? UIColors.Gold : UIColors.MilitaryGreen);

            long now = Game.Clock.UtcNowSeconds;
            LiveOpsDef liveOps = LiveOpsDef.Current;
            NewText(content, L("liveops.timezone", LocaleFormat.OffsetLabel(LocaleFormat.LocalOffsetMinutes(now))) + MaintenanceLine(liveOps, now), 22, UIColors.TextSecondary);

            List<EventInstance> list = Game.Events.GetCalendar(now, now + calendarDays * 86400L);
            if (list.Count == 0) NewText(content, Loc.T("mil.none"), 26, UIColors.TextSecondary);
            foreach (EventInstance e in list)
            {
                bool hitsMaintenance = LiveOpsPlan.MaintenanceSpans(liveOps, e.start, e.end).Exists(s => LiveOpsPlan.Overlap(e.start, e.end, s.start, s.end) > 0);
                string note = hitsMaintenance ? "\n<color=#D4AF63>" + Loc.T("liveops.maintenance.hits") + "</color>" : string.Empty;
                NewText(NewCard(content, hitsMaintenance ? 130 : 100), $"{e.definition.Name(Loc.Current)}  ·  {Loc.T("events.status." + (int)e.status)}\n<size=24><color=#8C97A3>{DateText(e.start)} → {DateText(e.end)}</color></size><size=22>{note}</size>",
                    26, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }
        }

        // ------------------------------------------------------------------ profile

        private void DrawProfile()
        {
            ProfileService profile = Game.Profile;
            profile.Refresh();
            NewText(content, $"{profile.Name}\n<size=24><color=#8C97A3>{L("profile.level", profile.Level)} · {L("profile.vip", profile.Vip)} · {NumberFormatter.Compact(Game.Player.combatPower)} {Loc.T("hud.power")}</color></size>", 32, UIColors.Gold);

            ProfilePower p = profile.GetPower();
            NewText(content, Loc.T("profile.power") + "\n<size=24><color=#8C97A3>"
                + Loc.T("profile.power.buildings") + ": " + NumberFormatter.Compact(p.buildings) + "\n" + Loc.T("profile.power.heroes") + ": " + NumberFormatter.Compact(p.heroes) + "\n"
                + Loc.T("profile.power.troops") + ": " + NumberFormatter.Compact(p.troops) + "\n" + Loc.T("profile.power.equipment") + ": " + NumberFormatter.Compact(p.equipment) + "\n"
                + Loc.T("profile.power.research") + ": " + NumberFormatter.Compact(p.research) + "</color></size>", 28, UIColors.TextPrimary);

            ProfileStats s = profile.GetStats();
            NewText(content, Loc.T("profile.stats") + "\n<size=24><color=#8C97A3>" + L("profile.stat.battles", s.battlesWon) + "\n" + L("profile.stat.zombies", s.zombiesKilled) + "\n"
                + L("profile.stat.troops", s.troopsTrained) + "\n" + L("profile.stat.days", s.loginDays) + "</color></size>", 28, UIColors.TextPrimary);

            NewText(content, Loc.T("profile.titles"), 30, UIColors.Gold);
            RectTransform titles = NewRow(content, 70);
            Choice(titles, Loc.T("profile.none"), () => Act(() => profile.SetTitle("")), string.IsNullOrEmpty(profile.Title) ? UIColors.Gold : UIColors.MilitaryGreen);
            foreach (string title in profile.UnlockedTitles)
            {
                string t = title;
                Choice(titles, Loc.T("title." + title), () => Act(() => profile.SetTitle(t)), profile.Title == title ? UIColors.Gold : UIColors.MilitaryGreen);
            }

            NewText(content, Loc.T("profile.frames"), 30, UIColors.Gold);
            RectTransform frames = NewRow(content, 70);
            foreach (string frame in profile.UnlockedFrames)
            {
                string f = frame;
                Choice(frames, Loc.T("frame." + frame), () => Act(() => profile.SetFrame(f)), profile.Frame == frame ? UIColors.Gold : UIColors.MilitaryGreen);
            }

            NewText(content, Loc.T("profile.settings"), 30, UIColors.Gold);
            RectTransform quality = NewRow(content, 70);
            foreach (Deadzone.Visuals.GraphicsQuality q in Enum.GetValues(typeof(Deadzone.Visuals.GraphicsQuality)))
            {
                Deadzone.Visuals.GraphicsQuality captured = q;
                Choice(quality, Loc.T("profile.quality." + q.ToString().ToLowerInvariant()), () => Act(() => Deadzone.Visuals.GraphicsSettingsService.Set(captured, true)),
                    Deadzone.Visuals.GraphicsSettingsService.Current == q ? UIColors.Gold : UIColors.MilitaryGreen);
            }
            RectTransform fps = NewRow(content, 70);
            foreach (int option in new[] { 0, 30, 60 })
            {
                int captured = option;
                Choice(fps, option == 0 ? Loc.T("profile.fps.auto") : option + " FPS", () => Act(() => Deadzone.Visuals.GraphicsSettingsService.SetFrameRate(captured)),
                    Deadzone.Visuals.GraphicsSettingsService.FrameRateChoice == option ? UIColors.Gold : UIColors.MilitaryGreen);
            }
            NewText(content, Loc.T("profile.fps.note"), 20, UIColors.TextSecondary);

            NewText(content, Loc.T("profile.language"), 30, UIColors.Gold);
            RectTransform languages = NewRow(content, 70);
            Choice(languages, "Türkçe", () => Act(() => Game.SetLanguage(Deadzone.Data.Language.Turkish)), Loc.ActivePack == null && Loc.Current == Deadzone.Data.Language.Turkish ? UIColors.Gold : UIColors.MilitaryGreen);
            Choice(languages, "English", () => Act(() => Game.SetLanguage(Deadzone.Data.Language.English)), Loc.ActivePack == null && Loc.Current == Deadzone.Data.Language.English ? UIColors.Gold : UIColors.MilitaryGreen);
            foreach (LanguagePack pack in Loc.InstalledPacks())
            {
                LanguagePack captured = pack;
                Choice(languages, pack.name, () => Act(() => Loc.SetPack(captured)), Loc.ActivePack != null && Loc.ActivePack.code == pack.code ? UIColors.Gold : UIColors.MilitaryGreen);
            }

            RectTransform audio = NewRow(content, 70);
            Choice(audio, Loc.T("profile.music") + ": " + Loc.T(AudioDirector.MusicVolume > 0f ? "profile.on" : "profile.off"), () => Act(() => AudioDirector.MusicVolume = AudioDirector.MusicVolume > 0f ? 0f : AudioDirector.DefaultMusic), UIColors.Info);
            Choice(audio, Loc.T("profile.sfx") + ": " + Loc.T(AudioDirector.SfxVolume > 0f ? "profile.on" : "profile.off"), () => Act(() => AudioDirector.SfxVolume = AudioDirector.SfxVolume > 0f ? 0f : AudioDirector.DefaultSfx), UIColors.Info);
            NewText(content, Loc.T("profile.audio.note"), 20, UIColors.TextSecondary);

            RectTransform motion = NewRow(content, 70);
            Choice(motion, Loc.T("access.motion") + ": " + Loc.T(AccessibilitySettings.ReduceMotion ? "access.motion.reduced" : "access.motion.normal"),
                () => Act(() => AccessibilitySettings.ReduceMotion = !AccessibilitySettings.ReduceMotion), AccessibilitySettings.ReduceMotion ? UIColors.Gold : UIColors.MilitaryGreen);
            NewText(content, Loc.T("access.motion.note"), 20, UIColors.TextSecondary);
        }
    }
}
