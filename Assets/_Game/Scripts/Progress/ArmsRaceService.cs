using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;
using UnityEngine;

namespace Deadzone.Progress
{
    [Serializable]
    public sealed class ArmsSliceDef
    {
        public string themeKey;
        public string counter;
        public long pointsPerUnit = 1;
        public long unitDivisor = 1;
    }

    /// <summary>Data of the daily Arms Race (Resources/ArmsRace.json): the day is cut into themed time slices; points of all slices add up.</summary>
    [Serializable]
    public sealed class ArmsRaceDef
    {
        public int sliceHours = 4;
        public List<ArmsSliceDef> slices = new List<ArmsSliceDef>();
        public List<EventMilestoneDef> milestones = new List<EventMilestoneDef>();

        public const string ResourcesName = "ArmsRace";

        public static ArmsRaceDef Parse(string json)
        {
            ArmsRaceDef def = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<ArmsRaceDef>(json);
            if (def == null) def = new ArmsRaceDef();
            if (def.sliceHours < 1 || def.sliceHours > 24) def.sliceHours = 4;
            def.slices.RemoveAll(s => s == null || string.IsNullOrEmpty(s.counter) || s.pointsPerUnit <= 0);
            foreach (ArmsSliceDef s in def.slices) if (s.unitDivisor < 1) s.unitDivisor = 1;
            def.milestones.RemoveAll(m => m == null || m.points <= 0 || m.rewards == null || m.rewards.Count == 0);
            def.milestones.Sort((a, b) => a.points.CompareTo(b.points));
            return def;
        }

        public static ArmsRaceDef Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcesName);
            return Parse(asset != null ? asset.text : null);
        }
    }

    [Serializable]
    public sealed class ArmsSliceState
    {
        public int slice;
        public long baseline;
        public long last;
    }

    [Serializable]
    public sealed class ArmsRaceStateData
    {
        public long dayIndex = -1;
        public List<ArmsSliceState> slices = new List<ArmsSliceState>();
        public List<int> claimed = new List<int>();
    }

    public enum ArmsClaimResult { Success, UnknownMilestone, NotReached, AlreadyClaimed, NoRoom }

    /// <summary>
    /// Daily Arms Race: every UTC day has several themed slices (for example construction, research, training); progress made inside the
    /// running slice earns points of that theme, the day's total unlocks milestone rewards (claimed once per day). Everything comes from data.
    /// </summary>
    public sealed class ArmsRaceService
    {
        private readonly PlayerData data;
        private readonly ProgressTracker tracker;
        private readonly ArmsRaceDef def;
        private readonly Func<long> now;
        private readonly Action onChanged;

        /// <summary>Point factor from research (EventPoints). Set by Game; null = 1.</summary>
        public Func<double> PointMultiplier { get; set; }

        public ArmsRaceService(PlayerData data, ProgressTracker tracker, ArmsRaceDef definition, Func<long> utcNow, Action onChanged)
        {
            this.data = data;
            this.tracker = tracker;
            this.def = definition ?? new ArmsRaceDef();
            this.now = utcNow;
            this.onChanged = onChanged;
        }

        private ArmsRaceStateData State => data.progress.armsRace;
        public ArmsRaceDef Definition => def;
        public bool Enabled => def.slices.Count > 0;
        public int SliceCount => def.slices.Count;

        private long SliceSeconds => def.sliceHours * 3600L;
        public int CurrentSlice => Enabled ? (int)((now() % ProgressTracker.SecondsPerDay) / SliceSeconds) % def.slices.Count : 0;
        public ArmsSliceDef CurrentTheme => Enabled ? def.slices[CurrentSlice] : null;
        public long SecondsToSliceEnd => SliceSeconds - (now() % SliceSeconds);

        /// <summary>Starts the day's bookkeeping and records the start value of the running slice.</summary>
        public void Observe()
        {
            if (!Enabled) return;
            long day = ProgressTracker.DayIndex(now());
            bool changed = false;
            if (State.dayIndex != day)
            {
                State.dayIndex = day;
                State.slices.Clear();
                State.claimed.Clear();
                changed = true;
            }

            int index = CurrentSlice;
            ArmsSliceDef slice = def.slices[index];
            long counter = tracker.Get(slice.counter);
            ArmsSliceState state = State.slices.Find(s => s.slice == index);
            if (state == null) { State.slices.Add(new ArmsSliceState { slice = index, baseline = counter, last = counter }); changed = true; }
            else if (counter > state.last) { state.last = counter; changed = true; }
            if (changed) onChanged?.Invoke();
        }

        public long SlicePoints(int index)
        {
            ArmsSliceState state = State.slices.Find(s => s.slice == index);
            if (state == null || index < 0 || index >= def.slices.Count) return 0;
            ArmsSliceDef slice = def.slices[index];
            double units = Math.Max(0, state.last - state.baseline);
            return (long)(units * slice.pointsPerUnit / slice.unitDivisor * Math.Max(1.0, PointMultiplier?.Invoke() ?? 1.0));
        }

        public long TotalPoints
        {
            get
            {
                Observe();
                long total = 0;
                for (int i = 0; i < def.slices.Count; i++) total += SlicePoints(i);
                return total;
            }
        }

        public bool IsClaimed(int milestone) => State.claimed.Contains(milestone);

        public ArmsClaimResult Claim(int milestone)
        {
            if (milestone < 0 || milestone >= def.milestones.Count) return ArmsClaimResult.UnknownMilestone;
            if (TotalPoints < def.milestones[milestone].points) return ArmsClaimResult.NotReached;
            if (IsClaimed(milestone)) return ArmsClaimResult.AlreadyClaimed;
            List<ResourceAmount> rewards = EventService.RewardsOf(def.milestones[milestone]);
            if (rewards.Count == 0 || !tracker.CanReceive(rewards)) return ArmsClaimResult.NoRoom;
            State.claimed.Add(milestone); // recorded before paying
            tracker.Grant(rewards);
            onChanged?.Invoke();
            return ArmsClaimResult.Success;
        }

        public int ClaimableCount()
        {
            long total = TotalPoints;
            int n = 0;
            for (int i = 0; i < def.milestones.Count; i++) if (total >= def.milestones[i].points && !IsClaimed(i)) n++;
            return n;
        }
    }
}
