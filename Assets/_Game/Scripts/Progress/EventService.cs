using System;
using Deadzone.Shop;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;
using UnityEngine;

namespace Deadzone.Progress
{
    [Serializable]
    public sealed class EventRewardLine
    {
        public string resource;
        public long amount;
    }

    [Serializable]
    public sealed class EventMilestoneDef
    {
        public long points;
        public List<EventRewardLine> rewards = new List<EventRewardLine>();
    }

    /// <summary>One event definition, read from Resources/Events.json. New events need data only, no code.</summary>
    [Serializable]
    public sealed class EventDefinition
    {
        public string id;
        public string kind;
        public string nameTr, nameEn, descTr, descEn, rulesTr, rulesEn;
        public string banner;
        /// <summary>Counter (see StatKeys) that earns points.</summary>
        public string counter;
        public long pointsPerUnit = 1;
        public long anchorUtc;
        public int durationHours = 48;
        public int claimHours = 24;
        /// <summary>0 = one single run; otherwise a new run starts every N days from the anchor.</summary>
        public int repeatDays;
        public List<EventMilestoneDef> milestones = new List<EventMilestoneDef>();

        public string Name(Language language) => language == Language.Turkish ? nameTr : nameEn;
        public string Description(Language language) => language == Language.Turkish ? descTr : descEn;
        public string Rules(Language language) => language == Language.Turkish ? rulesTr : rulesEn;
    }

    [Serializable]
    internal sealed class EventFile { public List<EventDefinition> events = new List<EventDefinition>(); }

    public static class EventCatalog
    {
        public const string ResourcesName = "Events";

        public static List<EventDefinition> Parse(string json)
        {
            var list = new List<EventDefinition>();
            if (string.IsNullOrWhiteSpace(json)) return list;
            EventFile file = JsonUtility.FromJson<EventFile>(json);
            if (file?.events == null) return list;
            var ids = new HashSet<string>();
            foreach (EventDefinition d in file.events)
            {
                if (d == null || string.IsNullOrEmpty(d.id) || string.IsNullOrEmpty(d.counter) || d.durationHours <= 0 || !ids.Add(d.id)) continue;
                if (d.repeatDays > 0 && d.repeatDays * 24 < d.durationHours) continue; // runs would overlap
                d.milestones.RemoveAll(m => m == null || m.points <= 0 || m.rewards == null || m.rewards.Count == 0);
                d.milestones.Sort((a, b) => a.points.CompareTo(b.points));
                list.Add(d);
            }
            return list;
        }

        public static List<EventDefinition> Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcesName);
            if (asset == null)
            {
                Debug.LogWarning("[EventCatalog] Resources/Events.json not found: no events.");
                return new List<EventDefinition>();
            }
            return Parse(asset.text);
        }
    }

    /// <summary>Explicit values: never renumber.</summary>
    public enum EventStatus { Upcoming = 0, Active = 1, Completed = 2, RewardAvailable = 3, Expired = 4 }

    public sealed class EventInstance
    {
        public EventDefinition definition;
        public string instanceId;
        public long start, end, claimEnd;
        public EventStatus status;
        public long points;
        public int reachedMilestones;
        public int claimedMilestones;
    }

    public enum EventClaimResult { Success, UnknownEvent, UnknownMilestone, NotReached, AlreadyClaimed, NotClaimable, NoRoom }

    /// <summary>
    /// Time-boxed events from data. Points come from real counters since the run started; milestone rewards are claimable once, during the
    /// run and the claim window. Ranking rewards need a server and are not part of the offline game.
    /// </summary>
    public sealed class EventService
    {
        private readonly PlayerData data;
        private readonly ProgressTracker tracker;
        private readonly Func<long> now;
        private readonly Action onChanged;
        public const long MaxCalendarSpanSeconds = 400 * 86400L;

        private readonly List<EventDefinition> definitions;

        public EventService(PlayerData data, ProgressTracker tracker, IEnumerable<EventDefinition> definitions, Func<long> utcNow, Action onChanged)
        {
            this.data = data;
            this.tracker = tracker;
            this.definitions = new List<EventDefinition>(definitions);
            this.now = utcNow;
            this.onChanged = onChanged;
        }

        /// <summary>Event point factor from research (EventPoints). Set by Game; null = 1.</summary>
        public Func<double> PointMultiplier { get; set; }

        public IReadOnlyList<EventDefinition> Definitions => definitions;

        // ------------------------------------------------------------------ time windows

        private static long Period(EventDefinition d) => d.repeatDays > 0 ? d.repeatDays * 86400L : 0;

        private EventInstance Build(EventDefinition d, long cycle)
        {
            long start = d.anchorUtc + cycle * Period(d);
            long end = start + d.durationHours * 3600L;
            var instance = new EventInstance
            {
                definition = d, instanceId = d.id + "#" + cycle, start = start, end = end, claimEnd = end + d.claimHours * 3600L
            };
            Fill(instance);
            return instance;
        }

        private void Fill(EventInstance e)
        {
            long t = now();
            EventProgressData saved = data.progress.events.Find(x => x.instanceId == e.instanceId);
            long baseline = saved?.baseline ?? 0;
            long counterNow = saved == null ? 0 : (t < e.end ? Math.Max(saved.lastCounter, tracker.Get(e.definition.counter)) : saved.lastCounter);
            e.points = saved == null ? 0 : (long)(Math.Max(0, counterNow - baseline) * e.definition.pointsPerUnit * Math.Max(1.0, PointMultiplier?.Invoke() ?? 1.0));
            e.claimedMilestones = saved?.claimedMilestones.Count ?? 0;
            e.reachedMilestones = 0;
            foreach (EventMilestoneDef m in e.definition.milestones) if (e.points >= m.points) e.reachedMilestones++;

            if (t < e.start) e.status = EventStatus.Upcoming;
            else if (t < e.end) e.status = EventStatus.Active;
            else if (t < e.claimEnd) e.status = e.reachedMilestones > e.claimedMilestones ? EventStatus.RewardAvailable : EventStatus.Completed;
            else e.status = EventStatus.Expired;
        }

        /// <summary>Records the start value of every running event and the latest counter value (so points freeze at the end).</summary>
        public void Observe()
        {
            long t = now();
            bool changed = false;
            foreach (EventDefinition d in definitions)
            {
                long cycle = CurrentCycle(d, t);
                if (cycle < 0) continue;
                EventInstance e = Build(d, cycle);
                if (e.status != EventStatus.Active) continue;
                EventProgressData saved = data.progress.events.Find(x => x.instanceId == e.instanceId);
                long counter = tracker.Get(d.counter);
                if (saved == null)
                {
                    saved = new EventProgressData { instanceId = e.instanceId, baseline = counter, lastCounter = counter };
                    data.progress.events.Add(saved);
                    changed = true;
                }
                else if (counter > saved.lastCounter) { saved.lastCounter = counter; changed = true; }
            }
            PruneOld(t);
            if (changed) onChanged?.Invoke();
        }

        private void PruneOld(long t)
        {
            // Keeps the save small: progress of runs whose claim window ended long ago is dropped.
            data.progress.events.RemoveAll(p =>
            {
                int hash = p.instanceId.LastIndexOf('#');
                if (hash < 0) return true;
                EventDefinition d = definitions.Find(x => x.id == p.instanceId.Substring(0, hash));
                if (d == null) return false;
                if (!long.TryParse(p.instanceId.Substring(hash + 1), out long cycle)) return true;
                return d.anchorUtc + cycle * Period(d) + (d.durationHours + d.claimHours) * 3600L + 30 * 86400L < t;
            });
        }

        /// <summary>Index of the run that is current (or the next one when between runs); -1 before the anchor does not exist: cycle 0 then.</summary>
        private static long CurrentCycle(EventDefinition d, long t)
        {
            if (Period(d) == 0) return 0;
            if (t < d.anchorUtc) return 0;
            return (t - d.anchorUtc) / Period(d);
        }

        // ------------------------------------------------------------------ queries

        /// <summary>All runs that matter now: the previous run (while it can still be claimed), the current one and the next one.</summary>
        public List<EventInstance> GetInstances()
        {
            Observe();
            long t = now();
            var list = new List<EventInstance>();
            foreach (EventDefinition d in definitions)
            {
                long cycle = CurrentCycle(d, t);
                if (Period(d) == 0)
                {
                    list.Add(Build(d, 0));
                    continue;
                }
                if (cycle > 0)
                {
                    EventInstance previous = Build(d, cycle - 1);
                    if (previous.status != EventStatus.Expired) list.Add(previous);
                }
                EventInstance current = Build(d, cycle);
                list.Add(current);
                if (current.status != EventStatus.Upcoming && t >= current.end) list.Add(Build(d, cycle + 1));
                else if (current.status == EventStatus.Active) list.Add(Build(d, cycle + 1));
            }
            list.Sort((a, b) => a.start.CompareTo(b.start));
            return list;
        }

        public List<EventInstance> GetByStatus(params EventStatus[] statuses)
        {
            var wanted = new HashSet<EventStatus>(statuses);
            return GetInstances().FindAll(e => wanted.Contains(e.status));
        }

        /// <summary>Runs starting within a time window (calendar view), including old completed runs of repeating events.</summary>
        public List<EventInstance> GetCalendar(long fromUtc, long toUtc)
        {
            Observe();
            toUtc = Math.Min(toUtc, fromUtc + MaxCalendarSpanSeconds); // a huge window must not loop for ever
            var list = new List<EventInstance>();
            foreach (EventDefinition d in definitions)
            {
                if (Period(d) == 0)
                {
                    EventInstance only = Build(d, 0);
                    if (only.end >= fromUtc && only.start <= toUtc) list.Add(only);
                    continue;
                }
                long first = Math.Max(0, (fromUtc - d.anchorUtc) / Period(d) - 1);
                for (long c = first; ; c++)
                {
                    EventInstance e = Build(d, c);
                    if (e.start > toUtc) break;
                    if (e.end >= fromUtc) list.Add(e);
                }
            }
            list.Sort((a, b) => a.start.CompareTo(b.start));
            return list;
        }

        public int ClaimableCount()
        {
            int n = 0;
            foreach (EventInstance e in GetInstances()) if (e.reachedMilestones > e.claimedMilestones && e.status != EventStatus.Expired) n++;
            return n;
        }

        public long SecondsUntil(EventInstance e) =>
            e.status == EventStatus.Upcoming ? e.start - now() : e.status == EventStatus.Active ? e.end - now() : e.status == EventStatus.RewardAvailable ? e.claimEnd - now() : 0;

        // ------------------------------------------------------------------ claiming

        public static List<ResourceAmount> RewardsOf(EventMilestoneDef milestone)
        {
            var list = new List<ResourceAmount>();
            foreach (EventRewardLine line in milestone.rewards)
            {
                if (Enum.TryParse(line.resource, out ResourceType type) && line.amount > 0) list.Add(new ResourceAmount { type = type, amount = line.amount });
            }
            return list;
        }

        public EventClaimResult Claim(string instanceId, int milestoneIndex)
        {
            int hash = instanceId == null ? -1 : instanceId.LastIndexOf('#');
            if (hash < 0) return EventClaimResult.UnknownEvent;
            EventDefinition d = definitions.Find(x => x.id == instanceId.Substring(0, hash));
            if (d == null || !long.TryParse(instanceId.Substring(hash + 1), out long cycle) || cycle < 0) return EventClaimResult.UnknownEvent;
            if (milestoneIndex < 0 || milestoneIndex >= d.milestones.Count) return EventClaimResult.UnknownMilestone;

            Observe();
            EventInstance e = Build(d, cycle);
            if (e.status != EventStatus.Active && e.status != EventStatus.RewardAvailable && e.status != EventStatus.Completed) return EventClaimResult.NotClaimable;
            EventProgressData saved = data.progress.events.Find(x => x.instanceId == instanceId);
            if (saved == null) return EventClaimResult.NotReached;
            if (saved.claimedMilestones.Contains(milestoneIndex)) return EventClaimResult.AlreadyClaimed;
            if (e.points < d.milestones[milestoneIndex].points) return EventClaimResult.NotReached;

            List<ResourceAmount> rewards = RewardsOf(d.milestones[milestoneIndex]);
            if (rewards.Count == 0 || !tracker.CanReceive(rewards)) return EventClaimResult.NoRoom;
            saved.claimedMilestones.Add(milestoneIndex); // recorded before paying
            tracker.Grant(rewards);
            GameStats.Add(VipService.ExperienceStat, 20);
            onChanged?.Invoke();
            return EventClaimResult.Success;
        }

        public bool IsMilestoneClaimed(EventInstance e, int index) =>
            data.progress.events.Find(x => x.instanceId == e.instanceId)?.claimedMilestones.Contains(index) ?? false;
    }
}
