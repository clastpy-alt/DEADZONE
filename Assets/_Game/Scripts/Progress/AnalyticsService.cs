using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Deadzone.SaveSystem;
using UnityEngine;

namespace Deadzone.Progress
{
    /// <summary>Explicit values: never renumber (stored on the device).</summary>
    public enum AnalyticsConsent { Unknown = 0, Granted = 1, Denied = 2 }

    public interface IKeyValueStore
    {
        string Get(string key);
        void Set(string key, string value);
    }

    public sealed class PlayerPrefsStore : IKeyValueStore
    {
        public string Get(string key) => PlayerPrefs.GetString(key, "");
        public void Set(string key, string value) { PlayerPrefs.SetString(key, value); PlayerPrefs.Save(); }
    }

    public sealed class MemoryStore : IKeyValueStore
    {
        private readonly Dictionary<string, string> values = new Dictionary<string, string>();
        public string Get(string key) => values.TryGetValue(key, out string v) ? v : "";
        public void Set(string key, string value) => values[key] = value;
    }

    /// <summary>
    /// What belongs to the device, not to one save: the player's choice and a random install id. A new game on the same install keeps both,
    /// so the cohort (install day) does not restart. The id is random: no name, no device id, no location.
    /// </summary>
    public static class AnalyticsDevice
    {
        /// <summary>Tests replace this with a MemoryStore.</summary>
        public static IKeyValueStore Store = new PlayerPrefsStore();
        private const string KConsent = "dz_analytics_consent", KConsentUtc = "dz_analytics_consent_utc", KInstallId = "dz_analytics_install_id", KInstallUtc = "dz_analytics_install_utc";

        public static AnalyticsConsent Consent
        {
            get
            {
                int.TryParse(Store.Get(KConsent), out int v);
                return v == (int)AnalyticsConsent.Granted ? AnalyticsConsent.Granted : v == (int)AnalyticsConsent.Denied ? AnalyticsConsent.Denied : AnalyticsConsent.Unknown;
            }
        }

        public static long ConsentUtc => long.TryParse(Store.Get(KConsentUtc), out long v) ? v : 0;

        public static void SetConsent(AnalyticsConsent value, long utc)
        {
            Store.Set(KConsent, ((int)value).ToString());
            Store.Set(KConsentUtc, utc.ToString());
        }

        public static string InstallId()
        {
            string id = Store.Get(KInstallId);
            if (string.IsNullOrEmpty(id)) { id = Guid.NewGuid().ToString("N"); Store.Set(KInstallId, id); }
            return id;
        }

        /// <summary>First launch of this install (set once). Returns 'utc' when it is not stored yet.</summary>
        public static long InstallUtc(long utc)
        {
            if (long.TryParse(Store.Get(KInstallUtc), out long v) && v > 0) return v;
            Store.Set(KInstallUtc, utc.ToString());
            return utc;
        }
    }

    [Serializable]
    public sealed class AnalyticsEventData
    {
        public string name;
        public long utc;
        public string detail;  // one short value, meaning given by the catalogue (an id, a day offset, a count)
        public long seq;
    }

    /// <summary>One event run the player has met, so that leaving it can be located.</summary>
    [Serializable]
    public sealed class AnalyticsFollowData
    {
        public string instanceId;
        public int stage;        // 0 seen, 1 started, 2 reached a milestone, 3 claimed
        public int reached, claimed;
        public bool ended;
    }

    [Serializable]
    public sealed class AnalyticsSaveData
    {
        public long seq;
        public int sessions;
        public long lastSessionDay = -1;
        public long lastFlushUtc, lastObserveUtc;
        public long sent;
        public int dropped;
        public List<string> once = new List<string>();
        public List<AnalyticsEventData> queue = new List<AnalyticsEventData>();
        public List<AnalyticsFollowData> follows = new List<AnalyticsFollowData>();
    }

    public sealed class AnalyticsEventDef
    {
        public string name, category, detail;
        public string counter; // first_* milestones: the counter and the value that earns the event
        public long target;
        public bool Milestone => !string.IsNullOrEmpty(counter);
    }

    /// <summary>The only event names the game may send; a name that is not here is dropped (a typo never reaches a backend). ANALYTICS_PLAN.md lists the same names.</summary>
    public static class AnalyticsCatalog
    {
        private static AnalyticsEventDef E(string name, string category, string detail = "", string counter = null, long target = 0) =>
            new AnalyticsEventDef { name = name, category = category, detail = detail, counter = counter, target = target };

        public static readonly IReadOnlyList<AnalyticsEventDef> Events = new List<AnalyticsEventDef>
        {
            E("consent_granted", "privacy"),
            E("session_start", "return", "d<days since install>"),
            E("return_d1", "return", "d1"), E("return_d7", "return", "d7"), E("return_d30", "return", "d30"),
            E("return_brief", "return", "days away"), E("return_dismissed", "return"),
            E("tutorial_started", "ftue"), E("tutorial_auto_completed", "ftue"), E("tutorial_step", "ftue", "step id"), E("tutorial_completed", "ftue"),
            E("tutorial_skipped", "ftue", "step id"), E("tutorial_restarted", "ftue"),
            E("first_building_upgrade", "ftue", "m<minutes since install>", StatKeys.BuildingUpgrades, 1),
            E("first_troops_trained", "ftue", "m<minutes since install>", StatKeys.TroopsTrained, 1),
            E("first_battle_won", "ftue", "m<minutes since install>", StatKeys.BattlesWon, 1),
            E("first_research_completed", "ftue", "m<minutes since install>", StatKeys.ResearchCompleted, 1),
            E("first_march", "ftue", "m<minutes since install>", StatKeys.MarchesSent, 1),
            E("tip_shown", "tips", "tip id"), E("tip_dismissed", "tips", "tip id"), E("tips_on", "tips"), E("tips_off", "tips"),
            E("event_seen", "events", "instance id"), E("event_started", "events", "instance id"), E("event_reached", "events", "instance id"),
            E("event_claimed", "events", "instance id"), E("event_ended", "events", "instance id:stage"), E("event_missed", "events", "instance id"),
            E("event_unclaimed", "events", "instance id:count")
        };

        public static AnalyticsEventDef Get(string name)
        {
            foreach (AnalyticsEventDef e in Events) if (e.name == name) return e;
            return null;
        }

        public static bool Has(string name) => Get(name) != null;
    }

    /// <summary>Where events go. Returns true when the whole batch was taken (then it is removed from the queue).</summary>
    public interface IAnalyticsSink
    {
        bool Send(string installId, IReadOnlyList<AnalyticsEventData> batch);
    }

    /// <summary>
    /// Writes events to a local file (one JSON object per line). This is what the build does until a backend is chosen: nothing leaves the device.
    /// The file is rotated at 512 KB (one old copy kept).
    /// </summary>
    public sealed class JsonlFileSink : IAnalyticsSink
    {
        public const long MaxBytes = 512 * 1024;
        private readonly string path;
        public JsonlFileSink(string path) { this.path = path; }

        public bool Send(string installId, IReadOnlyList<AnalyticsEventData> batch)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                if (File.Exists(path) && new FileInfo(path).Length > MaxBytes)
                {
                    if (File.Exists(path + ".old")) File.Delete(path + ".old");
                    File.Move(path, path + ".old");
                }
                var sb = new StringBuilder();
                foreach (AnalyticsEventData e in batch)
                    sb.Append("{\"u\":\"").Append(Esc(installId)).Append("\",\"n\":\"").Append(Esc(e.name)).Append("\",\"t\":").Append(e.utc)
                      .Append(",\"d\":\"").Append(Esc(e.detail)).Append("\",\"s\":").Append(e.seq).Append("}\n");
                File.AppendAllText(path, sb.ToString());
                return true;
            }
            catch (Exception) { return false; }
        }

        private static string Esc(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ");
    }

    /// <summary>One player's visits: the install day and every UTC day with a session. The input of the retention maths.</summary>
    public sealed class PlayerDays
    {
        public long installDay;
        public List<long> sessionDays = new List<long>();
    }

    /// <summary>
    /// Retention as the plan defines it. Classic: the player has a session exactly N days after the install day (UTC days). Rolling: on day N or later.
    /// Only players old enough to have had day N count (younger ones are not "lost", they are not yet measurable).
    /// </summary>
    public static class RetentionMath
    {
        public struct Result
        {
            public int eligible, returned;
            public double Rate => eligible == 0 ? 0 : (double)returned / eligible;
        }

        public static Result Classic(IEnumerable<PlayerDays> players, int day, long today) => Measure(players, day, today, rolling: false);
        public static Result Rolling(IEnumerable<PlayerDays> players, int day, long today) => Measure(players, day, today, rolling: true);

        private static Result Measure(IEnumerable<PlayerDays> players, int day, long today, bool rolling)
        {
            var r = new Result();
            foreach (PlayerDays p in players)
            {
                long target = p.installDay + day;
                if (target > today) continue;
                r.eligible++;
                bool hit = false;
                foreach (long d in p.sessionDays)
                {
                    if (rolling ? d >= target : d == target) { hit = true; break; }
                }
                if (hit) r.returned++;
            }
            return r;
        }

        /// <summary>Half-width of the 95% interval of a rate measured on n players (normal approximation; rough for tiny n or rates near 0).</summary>
        public static double MarginOfError(double rate, int n) => n <= 0 ? 1 : 1.96 * Math.Sqrt(rate * (1 - rate) / n);

        /// <summary>Players needed to read a rate near 'rate' within +/- 'margin' (both as fractions).</summary>
        public static int CohortFor(double rate, double margin) => (int)Math.Ceiling(1.96 * 1.96 * rate * (1 - rate) / (margin * margin));
    }

    /// <summary>
    /// Measurement (PHASE 06.6). Records the few events that answer "where do players stop?": the tutorial, first steps, returns on day 1/7/30 and where an event is left.
    /// Nothing is recorded until the player says yes (AnalyticsDevice.Consent); saying no or withdrawing deletes what was not yet delivered.
    /// Events wait in a bounded queue in the save and go to the sink in batches.
    /// </summary>
    public sealed class AnalyticsService
    {
        public const int MaxQueue = 200;
        public const int BatchSize = 50;
        public const int FlushAt = 20;
        public const long FlushSeconds = 60;
        public const long ObserveSeconds = 5;
        public const int MaxFollows = 40;
        public const int MaxDetail = 64;

        private readonly PlayerData data;
        private readonly ProgressTracker tracker;
        private readonly Func<long> now;
        private readonly Action onChanged;

        public IAnalyticsSink Sink { get; set; }
        /// <summary>Called right after the player says yes: the game replays what is still true (a tutorial that has just started).</summary>
        public Action Granted { get; set; }

        public AnalyticsService(PlayerData data, ProgressTracker tracker, Func<long> utcNow, Action onChanged)
        {
            this.data = data;
            this.tracker = tracker;
            now = utcNow;
            this.onChanged = onChanged;
            Ensure(data);
        }

        public static void Ensure(PlayerData d)
        {
            if (d.progress == null) d.progress = new ProgressSaveData();
            if (d.progress.analytics == null) d.progress.analytics = new AnalyticsSaveData();
            AnalyticsSaveData a = d.progress.analytics;
            if (a.once == null) a.once = new List<string>();
            if (a.queue == null) a.queue = new List<AnalyticsEventData>();
            if (a.follows == null) a.follows = new List<AnalyticsFollowData>();
            a.queue.RemoveAll(e => e == null || !AnalyticsCatalog.Has(e.name));
            while (a.queue.Count > MaxQueue) a.queue.RemoveAt(0);
            while (a.follows.Count > MaxFollows) a.follows.RemoveAt(0);
        }

        private AnalyticsSaveData A => data.progress.analytics;
        private void Changed() => onChanged?.Invoke();

        // ------------------------------------------------------------------ consent

        public AnalyticsConsent Consent => AnalyticsDevice.Consent;
        public bool Enabled => Consent == AnalyticsConsent.Granted;
        public int Pending => A.queue.Count;
        public long Sent => A.sent;
        public int Dropped => A.dropped;

        /// <summary>Yes: from now on events are recorded (what the player already did is not sent). No or withdrawal: the undelivered queue is erased.</summary>
        public void SetConsent(bool granted)
        {
            bool was = Enabled;
            if (granted && was) return;
            AnalyticsDevice.SetConsent(granted ? AnalyticsConsent.Granted : AnalyticsConsent.Denied, now());
            if (!granted) { A.queue.Clear(); Changed(); return; }
            AnalyticsDevice.InstallUtc(now());
            AnalyticsDevice.InstallId();
            // What was already done before the answer is not reported afterwards: it would carry the wrong time.
            foreach (AnalyticsEventDef def in AnalyticsCatalog.Events)
                if (def.Milestone && tracker.Get(def.counter) >= def.target && !A.once.Contains(def.name)) A.once.Add(def.name);
            Track("consent_granted");
            if (A.sessions > 0) RecordSession(); // this session began before the answer
            Granted?.Invoke();
            Changed();
        }

        // ------------------------------------------------------------------ recording

        public bool Track(string name, string detail = "")
        {
            if (!Enabled || !AnalyticsCatalog.Has(name)) return false;
            if (detail == null) detail = "";
            if (detail.Length > MaxDetail) detail = detail.Substring(0, MaxDetail);
            A.queue.Add(new AnalyticsEventData { name = name, utc = now(), detail = detail, seq = ++A.seq });
            while (A.queue.Count > MaxQueue) { A.queue.RemoveAt(0); A.dropped++; }
            Changed();
            return true;
        }

        public bool TrackOnce(string name, string detail = "")
        {
            if (A.once.Contains(name) || !Track(name, detail)) return false;
            A.once.Add(name);
            return true;
        }

        private long InstallUtc => AnalyticsDevice.InstallUtc(now());
        private long InstallDay => ProgressTracker.DayIndex(InstallUtc);
        public int DayOffset(long utc) => (int)Math.Max(0, ProgressTracker.DayIndex(utc) - InstallDay);

        /// <summary>Call once when the game starts. Counts the session and fires return_d1/d7/d30 on exactly that day after the install.</summary>
        public void StartSession()
        {
            long t = now();
            long day = ProgressTracker.DayIndex(t);
            long installUtc = InstallUtc; // reading it fixes the install time on the first launch, consent or not
            if (installUtc <= 0) return;
            A.sessions++;
            A.lastSessionDay = day;
            if (Enabled) RecordSession();
        }

        private void RecordSession()
        {
            int offset = DayOffset(now());
            Track("session_start", "d" + offset);
            if (offset == 1 || offset == 7 || offset == 30) TrackOnce("return_d" + offset, "d" + offset);
        }

        /// <summary>The "first time" milestones, from the same counters the quests use.</summary>
        private void ObserveMilestones()
        {
            long minutes = Math.Max(0, (now() - InstallUtc) / 60);
            foreach (AnalyticsEventDef def in AnalyticsCatalog.Events)
            {
                if (!def.Milestone || A.once.Contains(def.name)) continue;
                if (tracker.Get(def.counter) >= def.target) TrackOnce(def.name, "m" + minutes);
            }
        }

        /// <summary>
        /// Follows every event run the player meets: seen, started (points), reached a milestone, claimed; and where it was left: never started, no
        /// milestone, or milestones left unclaimed when the claim window closed. A run that ended before the player ever saw it is "missed".
        /// </summary>
        public void ObserveEvents(IReadOnlyList<EventInstance> instances)
        {
            if (!Enabled || instances == null) return;
            long consentUtc = AnalyticsDevice.ConsentUtc;
            var present = new HashSet<string>();
            foreach (EventInstance e in instances)
            {
                if (e.status == EventStatus.Upcoming || e.status == EventStatus.Expired) continue; // an expired run is closed below
                present.Add(e.instanceId);
                AnalyticsFollowData f = A.follows.Find(x => x.instanceId == e.instanceId);
                bool active = e.status == EventStatus.Active;
                if (f == null)
                {
                    if (!active && e.start < consentUtc) continue; // a run from before the player's yes: not ours to report
                    f = new AnalyticsFollowData { instanceId = e.instanceId, ended = !active };
                    A.follows.Add(f);
                    Track(active ? "event_seen" : "event_missed", e.instanceId);
                    while (A.follows.Count > MaxFollows) A.follows.RemoveAt(0);
                }
                int claimed = CountClaimed(e);
                int stage = claimed > 0 ? 3 : e.reachedMilestones > 0 ? 2 : e.points > 0 ? 1 : 0;
                for (int s = f.stage + 1; s <= stage; s++) Track(s == 1 ? "event_started" : s == 2 ? "event_reached" : "event_claimed", e.instanceId);
                if (stage > f.stage) f.stage = stage;
                f.reached = Math.Max(f.reached, e.reachedMilestones);
                f.claimed = Math.Max(f.claimed, claimed);
                if (!active && !f.ended) { f.ended = true; Track("event_ended", e.instanceId + ":" + f.stage); }
            }
            // A followed run that is no longer listed (or has expired) has closed: its claim window is over.
            for (int i = A.follows.Count - 1; i >= 0; i--)
            {
                AnalyticsFollowData f = A.follows[i];
                if (present.Contains(f.instanceId)) continue;
                if (!f.ended) Track("event_ended", f.instanceId + ":" + f.stage);
                int unclaimed = f.reached - f.claimed;
                if (unclaimed > 0) Track("event_unclaimed", f.instanceId + ":" + unclaimed);
                A.follows.RemoveAt(i);
            }
        }

        private static int CountClaimed(EventInstance e) => e.claimedMilestones;

        // ------------------------------------------------------------------ delivery

        /// <summary>Called from the game tick. Cheap when nothing is due.</summary>
        public void Tick(Func<IReadOnlyList<EventInstance>> eventSource = null)
        {
            if (!Enabled) return;
            long t = now();
            if (t - A.lastObserveUtc >= ObserveSeconds)
            {
                A.lastObserveUtc = t;
                ObserveMilestones();
                if (eventSource != null) ObserveEvents(eventSource());
            }
            Flush();
        }

        /// <summary>Hands the queue to the sink in batches. Without 'force' only when 20 events wait or a minute has passed.</summary>
        public int Flush(bool force = false)
        {
            if (Sink == null || A.queue.Count == 0) return 0;
            long t = now();
            if (!force && A.queue.Count < FlushAt && t - A.lastFlushUtc < FlushSeconds) return 0;
            A.lastFlushUtc = t;
            string id = AnalyticsDevice.InstallId();
            int total = 0;
            while (A.queue.Count > 0)
            {
                int n = Math.Min(BatchSize, A.queue.Count);
                List<AnalyticsEventData> batch = A.queue.GetRange(0, n);
                bool ok;
                try { ok = Sink.Send(id, batch); } catch (Exception) { ok = false; }
                if (!ok) break;
                A.queue.RemoveRange(0, n);
                A.sent += n;
                total += n;
            }
            if (total > 0) Changed();
            return total;
        }
    }
}
