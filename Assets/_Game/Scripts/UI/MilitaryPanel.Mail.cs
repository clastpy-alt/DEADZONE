using System;
using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>PHASE 06.4: in-game mail and notification settings. Display and button forwarding only; every rule lives in MailService and NotificationService.</summary>
    public sealed partial class MilitaryPanel
    {
        private string openMailId = "";

        // Quiet-hour presets the button cycles through: (start minute, end minute); the first entry means "off".
        private static readonly int[][] QuietPresets = { new[] { 0, 0 }, new[] { 22 * 60, 8 * 60 }, new[] { 23 * 60, 7 * 60 }, new[] { 0, 9 * 60 } };

        private void DrawMail()
        {
            MailService mail = Game.Mail;
            mail.Sync();
            List<MailData> list = mail.List();

            RectTransform head = NewRow(content, 70);
            NewText(head, L("mail.unread", mail.UnreadCount, mail.ClaimableCount), 26, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            RectTransform actions = NewRow(content, 70);
            Choice(actions, Loc.T("mail.claimall"), () => Act(() =>
            {
                mail.ClaimAll(out int skipped);
                if (skipped > 0) ToastView.Show(L("mail.claimall.skipped", skipped));
            }), mail.ClaimableCount > 0 ? UIColors.Success : UIColors.MilitaryGreen);
            Choice(actions, Loc.T("mail.deleteread"), () => Act(() => ToastView.Show(L("mail.deleted", mail.DeleteRead()))), UIColors.MilitaryGreen);

            if (list.Count == 0) NewText(content, Loc.T("mail.empty"), 28, UIColors.TextSecondary, TextAlignmentOptions.Center);

            foreach (MailData m in list)
            {
                string id = m.id;
                bool open = openMailId == id;
                RectTransform card = NewCard(content, 130);
                string marker = m.read ? "" : "<color=#F2B134>! </color>";
                string reward = m.HasReward ? "  ·  " + (m.claimed ? Loc.T("mail.claimed") : RewardText(EventService.RewardsOf(new EventMilestoneDef { rewards = m.rewards }))) : "";
                NewText(card, $"{marker}{MailService.Title(m)}\n<size=22><color=#8C97A3>{DateText(m.sentUtc)}  ·  {L("mail.expires", Rem(mail.SecondsLeft(m)))}{reward}</color></size>", 28,
                    m.read ? UIColors.TextSecondary : UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                NewButton(card, Loc.T(open ? "mail.close" : "mail.read"), () => Act(() =>
                {
                    openMailId = open ? "" : id;
                    if (!open) mail.MarkRead(id);
                }), 170, UIColors.MilitaryGreen);

                if (!open) continue;
                RectTransform body = NewCard(content, 190);
                NewText(body, MailService.Body(m), 26, UIColors.TextPrimary, TextAlignmentOptions.TopLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

                RectTransform row = NewRow(content, 70);
                if (m.HasUnclaimedReward)
                    Choice(row, Loc.T("mail.claim"), () => Act(() => { if (mail.Claim(id) == MailClaimResult.NoRoom) ToastView.Warn(Loc.T("res.reward.noroom")); }), UIColors.Success);
                Choice(row, Loc.T("mail.delete"), () => Act(() =>
                {
                    MailDeleteResult result = mail.Delete(id);
                    if (result == MailDeleteResult.UnclaimedReward) ToastView.Warn(Loc.T("mail.delete.blocked"));
                    else if (result == MailDeleteResult.Success) openMailId = "";
                }), UIColors.MilitaryGreen);
            }

            DrawNotificationSettings();
        }

        private void DrawNotificationSettings()
        {
            NotificationService notes = Game.Notifications;
            NotificationSettingsData s = notes.Settings;
            NewText(content, Loc.T("notif.title"), 32, UIColors.Gold, TextAlignmentOptions.MidlineLeft);

            string permission = notes.Permission == NotificationPermission.Granted ? "notif.permission.granted" : notes.Permission == NotificationPermission.Denied ? "notif.permission.denied" : "notif.permission.unknown";
            RectTransform card = NewCard(content, 130);
            NewText(card, $"{Loc.T("notif.enable")}: {Loc.T(s.enabled ? "notif.on" : "notif.off")}\n<size=22><color=#8C97A3>{Loc.T(permission)}</color></size>", 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft)
                .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            NewButton(card, Loc.T(s.enabled ? "notif.off" : "notif.on"), () => Act(() =>
            {
                notes.SetEnabled(!s.enabled);
                if (s.enabled && notes.Permission == NotificationPermission.Unknown) notes.RequestPermission();
            }), 170, s.enabled ? UIColors.MilitaryGreen : UIColors.Success);

            if (!notes.Scheduler.IsSupported)
                NewText(content, Loc.T("notif.unsupported"), 22, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft);
            else if (notes.Permission != NotificationPermission.Granted)
                Choice(NewRow(content, 70), Loc.T("notif.ask"), () => Act(() => notes.RequestPermission()), UIColors.Gold);

            RectTransform quiet = NewCard(content, 110);
            string range = s.quietEnabled && s.quietStartMinute != s.quietEndMinute ? L("notif.quiet.range", ClockText(s.quietStartMinute), ClockText(s.quietEndMinute)) : Loc.T("notif.quiet.off");
            NewText(quiet, range, 28, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            NewButton(quiet, Loc.T("notif.quiet.change"), () => Act(() =>
            {
                int next = (QuietPresetIndex(s) + 1) % QuietPresets.Length;
                int[] p = QuietPresets[next];
                notes.SetQuietHours(next != 0, p[0], p[1]);
            }), 230, UIColors.MilitaryGreen);

            var categories = (NotificationCategory[])Enum.GetValues(typeof(NotificationCategory));
            RectTransform rowA = NewRow(content, 70), rowB = NewRow(content, 70);
            for (int i = 0; i < categories.Length; i++)
            {
                NotificationCategory c = categories[i];
                bool on = notes.Planner.IsCategoryEnabled(c);
                Choice(i < 4 ? rowA : rowB, Loc.T("notif.cat." + c.ToString().ToLowerInvariant()), () => Act(() => notes.SetCategory(c, !on)), on ? UIColors.Success : UIColors.MilitaryGreen);
            }
        }

        private static int QuietPresetIndex(NotificationSettingsData s)
        {
            if (!s.quietEnabled || s.quietStartMinute == s.quietEndMinute) return 0;
            for (int i = 1; i < QuietPresets.Length; i++) if (QuietPresets[i][0] == s.quietStartMinute && QuietPresets[i][1] == s.quietEndMinute) return i;
            return 1;
        }

        /// <summary>A clock time of day (minutes after midnight) in the player's language.</summary>
        internal static string ClockText(int minuteOfDay)
        {
            int h = minuteOfDay / 60, m = minuteOfDay % 60;
            if (Loc.Current == Language.Turkish) return $"{h:00}:{m:00}";
            int h12 = h % 12 == 0 ? 12 : h % 12;
            return $"{h12}:{m:00} {(h < 12 ? "AM" : "PM")}";
        }
    }
}
