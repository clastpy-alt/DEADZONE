using System;
using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;

namespace Deadzone.Progress
{
    [Serializable]
    public sealed class MailData
    {
        public string id;
        public string dedupeKey;
        /// <summary>"system", "reward", "event" or "maintenance" (decides the icon and sort group, never the rules).</summary>
        public string kind;
        public string titleKey, bodyKey;
        /// <summary>Format arguments of the body. "@key" is a localization key and "#turkish|english" is a literal in both languages; both resolve when the mail is shown, so a language change updates old mail.</summary>
        public List<string> args = new List<string>();
        public long sentUtc, expiresUtc;
        public bool read, claimed;
        public List<EventRewardLine> rewards = new List<EventRewardLine>();

        public bool HasReward => rewards != null && rewards.Count > 0;
        public bool HasUnclaimedReward => HasReward && !claimed;
    }

    [Serializable]
    public sealed class MailSentKey
    {
        public string key;
        public long utc;
    }

    /// <summary>Save data of the mailbox. 'sentKeys' remembers what was sent so a mail is never repeated (resend rules).</summary>
    [Serializable]
    public sealed class MailSaveData
    {
        public List<MailData> inbox = new List<MailData>();
        public List<MailSentKey> sentKeys = new List<MailSentKey>();
        public long nextId = 1;
    }

    /// <summary>What a sender asks for. A sender never builds a MailData itself.</summary>
    public sealed class MailSpec
    {
        public string dedupeKey;
        public string kind = "system";
        public string titleKey, bodyKey;
        public List<string> args = new List<string>();
        public List<EventRewardLine> rewards = new List<EventRewardLine>();
        /// <summary>Lifetime in days; 0 = the default (30 days).</summary>
        public int expiryDays;
        /// <summary>Absolute expiry (UTC) when it must match another deadline, for example the end of an event's claim window. 0 = use expiryDays.</summary>
        public long expiresUtc;
        /// <summary>0 = a mail with this key is sent once, ever. Above 0 = it may be sent again after that many hours.</summary>
        public int resendAfterHours;
    }

    public enum MailSendResult { Sent, Duplicate, Invalid, InboxFull }
    public enum MailClaimResult { Success, Unknown, NoReward, AlreadyClaimed, NoRoom }
    public enum MailDeleteResult { Success, Unknown, UnclaimedReward }

    /// <summary>
    /// In-game mailbox. Rules: a mail has a lifetime and disappears at its expiry (an unclaimed reward in it is lost, which is why the screen shows the
    /// time left); a reward is paid once (the claim is recorded before paying); a mail with an unclaimed reward can never be deleted; the inbox is capped and
    /// makes room by dropping the oldest read mail that holds nothing to claim; a sender can send the same kind of mail again only when it allows it.
    /// </summary>
    public sealed class MailService
    {
        public const int MaxInbox = 50;
        public const int DefaultExpiryDays = 30;
        public const int MaxSentKeys = 300;
        private const long SyncIntervalSeconds = 30;
        public const string WelcomeKey = "welcome";

        private readonly PlayerData data;
        private readonly ProgressTracker tracker;
        private readonly Func<long> now;
        private readonly Action onChanged;
        private long lastSync = -1; // -1 = never synced (a subtraction from long.MinValue would overflow)

        /// <summary>Current events, set by Game. Used to remind about rewards that are waiting.</summary>
        public Func<List<EventInstance>> EventSource { get; set; }
        /// <summary>Live-operations data (maintenance windows), set by Game.</summary>
        public LiveOpsDef LiveOps { get; set; }

        public MailService(PlayerData data, ProgressTracker tracker, Func<long> utcNow, Action onChanged)
        {
            this.data = data;
            this.tracker = tracker;
            this.now = utcNow;
            this.onChanged = onChanged;
            Ensure(data);
        }

        public static void Ensure(PlayerData d)
        {
            if (d.progress == null) d.progress = new ProgressSaveData();
            if (d.progress.mail == null) d.progress.mail = new MailSaveData();
            MailSaveData m = d.progress.mail;
            if (m.inbox == null) m.inbox = new List<MailData>();
            if (m.sentKeys == null) m.sentKeys = new List<MailSentKey>();
            if (m.nextId < 1) m.nextId = 1;
            m.inbox.RemoveAll(x => x == null || string.IsNullOrEmpty(x.id));
            foreach (MailData x in m.inbox)
            {
                if (x.args == null) x.args = new List<string>();
                if (x.rewards == null) x.rewards = new List<EventRewardLine>();
            }
        }

        private MailSaveData Box => data.progress.mail;

        // ------------------------------------------------------------------ sending

        public MailSendResult Send(MailSpec spec)
        {
            if (spec == null || string.IsNullOrEmpty(spec.dedupeKey) || string.IsNullOrEmpty(spec.titleKey) || string.IsNullOrEmpty(spec.bodyKey)) return MailSendResult.Invalid;
            foreach (EventRewardLine line in spec.rewards) if (line == null || line.amount <= 0 || !Enum.TryParse(line.resource, out ResourceType _)) return MailSendResult.Invalid;
            long t = now();

            MailSentKey known = Box.sentKeys.Find(k => k.key == spec.dedupeKey);
            if (known != null && (spec.resendAfterHours <= 0 || t - known.utc < spec.resendAfterHours * 3600L)) return MailSendResult.Duplicate;

            if (Box.inbox.Count >= MaxInbox && !MakeRoom()) return MailSendResult.InboxFull;

            long expires = spec.expiresUtc > t ? spec.expiresUtc : t + (spec.expiryDays > 0 ? spec.expiryDays : DefaultExpiryDays) * 86400L;
            Box.inbox.Add(new MailData
            {
                id = "m" + Box.nextId++, dedupeKey = spec.dedupeKey, kind = spec.kind ?? "system", titleKey = spec.titleKey, bodyKey = spec.bodyKey,
                args = new List<string>(spec.args), rewards = new List<EventRewardLine>(spec.rewards), sentUtc = t, expiresUtc = expires
            });

            if (known == null) { known = new MailSentKey { key = spec.dedupeKey }; Box.sentKeys.Add(known); }
            known.utc = t;
            if (Box.sentKeys.Count > MaxSentKeys) Box.sentKeys.RemoveRange(0, Box.sentKeys.Count - MaxSentKeys);
            onChanged?.Invoke();
            return MailSendResult.Sent;
        }

        private bool MakeRoom()
        {
            MailData oldest = null;
            foreach (MailData m in Box.inbox) if (m.read && !m.HasUnclaimedReward && (oldest == null || m.sentUtc < oldest.sentUtc)) oldest = m;
            if (oldest == null) return false;
            Box.inbox.Remove(oldest);
            return true;
        }

        // ------------------------------------------------------------------ reading

        /// <summary>Removes expired mail and returns how many went. Called before every read.</summary>
        public int Refresh()
        {
            long t = now();
            int removed = Box.inbox.RemoveAll(m => m.expiresUtc <= t);
            if (removed > 0) onChanged?.Invoke();
            return removed;
        }

        /// <summary>Newest first; unclaimed rewards do not jump the queue.</summary>
        public List<MailData> List()
        {
            Refresh();
            var list = new List<MailData>(Box.inbox);
            list.Sort((a, b) => b.sentUtc != a.sentUtc ? b.sentUtc.CompareTo(a.sentUtc) : string.CompareOrdinal(b.id, a.id));
            return list;
        }

        public int Count => Box.inbox.Count;

        public int UnreadCount { get { Refresh(); return Box.inbox.FindAll(m => !m.read).Count; } }

        public int ClaimableCount { get { Refresh(); return Box.inbox.FindAll(m => m.HasUnclaimedReward).Count; } }

        /// <summary>Red-dot rule: something unread or something to claim.</summary>
        public bool HasAttention => UnreadCount > 0 || ClaimableCount > 0;

        public MailData Get(string id) => Box.inbox.Find(m => m.id == id);

        public long SecondsLeft(MailData m) => Math.Max(0, m.expiresUtc - now());

        public bool MarkRead(string id)
        {
            MailData m = Get(id);
            if (m == null || m.read) return false;
            m.read = true;
            onChanged?.Invoke();
            return true;
        }

        // ------------------------------------------------------------------ rewards and deleting

        public MailClaimResult Claim(string id)
        {
            Refresh();
            MailData m = Get(id);
            if (m == null) return MailClaimResult.Unknown;
            if (!m.HasReward) return MailClaimResult.NoReward;
            if (m.claimed) return MailClaimResult.AlreadyClaimed;
            List<ResourceAmount> rewards = EventService.RewardsOf(new EventMilestoneDef { rewards = m.rewards });
            if (rewards.Count == 0 || !tracker.CanReceive(rewards)) return MailClaimResult.NoRoom;
            m.claimed = true; // recorded before paying, so a repeated call never pays twice
            m.read = true;
            tracker.Grant(rewards);
            onChanged?.Invoke();
            return MailClaimResult.Success;
        }

        /// <summary>Claims every reward that fits. 'skipped' counts the ones left because the storage was full.</summary>
        public int ClaimAll(out int skipped)
        {
            skipped = 0;
            int claimed = 0;
            foreach (MailData m in List())
            {
                if (!m.HasUnclaimedReward) continue;
                MailClaimResult r = Claim(m.id);
                if (r == MailClaimResult.Success) claimed++;
                else if (r == MailClaimResult.NoRoom) skipped++;
            }
            return claimed;
        }

        public MailDeleteResult Delete(string id)
        {
            MailData m = Get(id);
            if (m == null) return MailDeleteResult.Unknown;
            if (m.HasUnclaimedReward) return MailDeleteResult.UnclaimedReward;
            Box.inbox.Remove(m);
            onChanged?.Invoke();
            return MailDeleteResult.Success;
        }

        /// <summary>Deletes every read mail that holds nothing to claim.</summary>
        public int DeleteRead()
        {
            int removed = Box.inbox.RemoveAll(m => m.read && !m.HasUnclaimedReward);
            if (removed > 0) onChanged?.Invoke();
            return removed;
        }

        // ------------------------------------------------------------------ automatic mail

        /// <summary>
        /// Sends the mail that game state calls for: the welcome mail (once), a reminder for every event run whose reward is waiting (once per run,
        /// until its claim window ends) and a notice before planned maintenance (once per window). Cheap to call: it works at most every 30 seconds.
        /// </summary>
        public void Sync(bool force = false)
        {
            long t = now();
            if (!force && lastSync >= 0 && t - lastSync < SyncIntervalSeconds) return;
            lastSync = t;

            Send(new MailSpec { dedupeKey = WelcomeKey, titleKey = "mail.welcome.title", bodyKey = "mail.welcome.body", expiryDays = 90 });

            if (EventSource != null)
            {
                foreach (EventInstance e in EventSource())
                {
                    if (e.status != EventStatus.RewardAvailable) continue;
                    Send(new MailSpec
                    {
                        dedupeKey = "evreward:" + e.instanceId, kind = "event", titleKey = "mail.eventreward.title", bodyKey = "mail.eventreward.body",
                        args = new List<string> { "#" + e.definition.nameTr + "|" + e.definition.nameEn }, expiresUtc = e.claimEnd
                    });
                }
            }

            if (LiveOps != null)
            {
                MaintenanceSpan? span = LiveOpsPlan.NextOrCurrent(LiveOps, t, 2);
                if (span.HasValue && t < span.Value.start && span.Value.start - t <= LiveOps.noticeHours * 3600L)
                {
                    Send(new MailSpec
                    {
                        dedupeKey = "maint:" + span.Value.id + "@" + span.Value.start, kind = "maintenance", titleKey = "mail.maintenance.title", bodyKey = "mail.maintenance.body",
                        args = new List<string> { ((span.Value.end - span.Value.start) / 60).ToString() }, expiresUtc = span.Value.end + 3600
                    });
                }
            }
        }

        // ------------------------------------------------------------------ text

        public static string ResolveArg(string arg)
        {
            if (string.IsNullOrEmpty(arg)) return string.Empty;
            if (arg[0] == '@') return Loc.T(arg.Substring(1));
            if (arg[0] != '#') return arg;
            string[] parts = arg.Substring(1).Split('|');
            int index = (int)Loc.Current;
            return index < parts.Length && !string.IsNullOrEmpty(parts[index]) ? parts[index] : parts[0];
        }

        public static string Title(MailData m) => Loc.T(m.titleKey);

        public static string Body(MailData m)
        {
            var args = new object[m.args.Count];
            for (int i = 0; i < args.Length; i++) args[i] = ResolveArg(m.args[i]);
            return args.Length == 0 ? Loc.T(m.bodyKey) : string.Format(Loc.T(m.bodyKey), args);
        }
    }
}
