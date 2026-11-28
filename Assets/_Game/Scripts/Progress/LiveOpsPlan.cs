using System;
using System.Collections.Generic;
using Deadzone.Data;
using UnityEngine;

namespace Deadzone.Progress
{
    [Serializable]
    public sealed class RegionDef
    {
        public string id;
        public string nameTr, nameEn;
        public int utcOffsetMinutes;

        public string Name(Language language) => language == Language.Turkish ? nameTr : nameEn;
    }

    [Serializable]
    public sealed class MaintenanceDef
    {
        public string id;
        public long startUtc;
        public int durationMinutes = 60;
        /// <summary>0 = one single window; otherwise the window repeats every N days.</summary>
        public int repeatDays;
        public string noteKey;
    }

    /// <summary>Live-operations data (Resources/LiveOps.json): launch day, regions for local-time tables and the maintenance windows. Data only, no code change needed.</summary>
    [Serializable]
    public sealed class LiveOpsDef
    {
        public const string ResourcesName = "LiveOps";
        public long launchUtc;
        public int launchDays = 30;
        public int noticeHours = 24;
        public List<RegionDef> regions = new List<RegionDef>();
        public List<MaintenanceDef> maintenance = new List<MaintenanceDef>();

        private static LiveOpsDef current;
        /// <summary>The shipped file, loaded once.</summary>
        public static LiveOpsDef Current => current ?? (current = Load());

        public static LiveOpsDef Parse(string json)
        {
            LiveOpsDef def = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<LiveOpsDef>(json);
            if (def == null) def = new LiveOpsDef();
            if (def.launchDays < 1 || def.launchDays > 120) def.launchDays = 30;
            if (def.noticeHours < 0) def.noticeHours = 0;
            def.regions.RemoveAll(r => r == null || string.IsNullOrEmpty(r.id) || r.utcOffsetMinutes < -720 || r.utcOffsetMinutes > 840);
            def.maintenance.RemoveAll(m => m == null || string.IsNullOrEmpty(m.id) || m.startUtc <= 0 || m.durationMinutes <= 0 || m.durationMinutes > 24 * 60
                || (m.repeatDays > 0 && m.repeatDays * 1440 <= m.durationMinutes)); // a repeating window must leave a gap
            return def;
        }

        public static LiveOpsDef Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcesName);
            return Parse(asset != null ? asset.text : null);
        }
    }

    /// <summary>One run of an event (a start, an end and the claim window), computed from data alone.</summary>
    public sealed class EventRun
    {
        public EventDefinition definition;
        public long cycle;
        public long start, end, claimEnd;
        public string InstanceId => definition.id + "#" + cycle;
    }

    public struct MaintenanceSpan
    {
        public string id;
        public string noteKey;
        public long start, end;
    }

    public sealed class PlanDay
    {
        public int day; // 1-based
        public long startUtc;
        public List<EventRun> active = new List<EventRun>();
        public List<EventRun> starting = new List<EventRun>();
        public List<MaintenanceSpan> maintenance = new List<MaintenanceSpan>();
    }

    /// <summary>
    /// The live-event plan for the launch month: which runs are active on each day, when maintenance happens, and rule checks that must hold
    /// before beta (every day has events to play, no event starts or ends its claim window inside maintenance). Pure functions over data, so the
    /// plan can be tested and printed without a running game.
    /// </summary>
    public static class LiveOpsPlan
    {
        public const int MinActiveEventsPerDay = 2;
        private const long Day = 86400;

        // ------------------------------------------------------------------ runs

        public static List<EventRun> Runs(IEnumerable<EventDefinition> definitions, long fromUtc, long toUtc)
        {
            var list = new List<EventRun>();
            foreach (EventDefinition d in definitions)
            {
                long period = d.repeatDays > 0 ? d.repeatDays * Day : 0;
                long first = period == 0 ? 0 : Math.Max(0, (fromUtc - d.anchorUtc) / period - 1);
                for (long c = first; ; c++)
                {
                    long start = d.anchorUtc + c * period;
                    if (start > toUtc) break;
                    long end = start + d.durationHours * 3600L;
                    if (end >= fromUtc) list.Add(new EventRun { definition = d, cycle = c, start = start, end = end, claimEnd = end + d.claimHours * 3600L });
                    if (period == 0) break;
                }
            }
            list.Sort((a, b) => a.start.CompareTo(b.start));
            return list;
        }

        // ------------------------------------------------------------------ maintenance

        public static List<MaintenanceSpan> MaintenanceSpans(LiveOpsDef def, long fromUtc, long toUtc)
        {
            var list = new List<MaintenanceSpan>();
            foreach (MaintenanceDef m in def.maintenance)
            {
                long length = m.durationMinutes * 60L;
                long period = m.repeatDays > 0 ? m.repeatDays * Day : 0;
                long first = period == 0 ? 0 : Math.Max(0, (fromUtc - m.startUtc) / period - 1);
                for (long c = first; ; c++)
                {
                    long start = m.startUtc + c * period;
                    if (start > toUtc) break;
                    if (start + length >= fromUtc) list.Add(new MaintenanceSpan { id = m.id, noteKey = m.noteKey, start = start, end = start + length });
                    if (period == 0) break;
                }
            }
            list.Sort((a, b) => a.start.CompareTo(b.start));
            return list;
        }

        public static bool InMaintenance(LiveOpsDef def, long utc)
        {
            foreach (MaintenanceSpan s in MaintenanceSpans(def, utc - Day, utc + 1)) if (utc >= s.start && utc < s.end) return true;
            return false;
        }

        /// <summary>The window that is running now, or the next one (searching 'withinDays' ahead); null when there is none.</summary>
        public static MaintenanceSpan? NextOrCurrent(LiveOpsDef def, long utc, int withinDays = 30)
        {
            foreach (MaintenanceSpan s in MaintenanceSpans(def, utc - Day, utc + withinDays * Day)) if (s.end > utc) return s;
            return null;
        }

        public static long Overlap(long aStart, long aEnd, long bStart, long bEnd) => Math.Max(0, Math.Min(aEnd, bEnd) - Math.Max(aStart, bStart));

        /// <summary>
        /// Compensation rule: an event keeps its full running time. Time spent in maintenance does not count, so the event ends later by exactly the
        /// downtime that falls inside it (a window reached only because of the extension counts too). 'spans' may also hold an unplanned outage.
        /// </summary>
        public static long CompensatedEnd(EventRun run, IList<MaintenanceSpan> spans)
        {
            var sorted = new List<MaintenanceSpan>(spans);
            sorted.Sort((a, b) => a.start.CompareTo(b.start));
            long remaining = run.end - run.start; // running time still to be served
            long cursor = run.start;
            foreach (MaintenanceSpan s in sorted)
            {
                if (s.end <= cursor) continue;
                if (s.start > cursor)
                {
                    long available = s.start - cursor;
                    if (available >= remaining) return cursor + remaining;
                    remaining -= available;
                }
                cursor = s.end;
            }
            return cursor + remaining;
        }

        // ------------------------------------------------------------------ launch month

        public static List<PlanDay> BuildLaunchMonth(IEnumerable<EventDefinition> definitions, LiveOpsDef def)
        {
            long from = def.launchUtc, to = def.launchUtc + def.launchDays * Day;
            var runs = Runs(definitions, from - Day, to);
            List<MaintenanceSpan> spans = MaintenanceSpans(def, from, to);
            var days = new List<PlanDay>();
            for (int i = 0; i < def.launchDays; i++)
            {
                long a = from + i * Day, b = a + Day;
                var day = new PlanDay { day = i + 1, startUtc = a };
                foreach (EventRun r in runs)
                {
                    if (r.start < b && r.end > a) day.active.Add(r);
                    if (r.start >= a && r.start < b) day.starting.Add(r);
                }
                foreach (MaintenanceSpan s in spans) if (s.start < b && s.end > a) day.maintenance.Add(s);
                days.Add(day);
            }
            return days;
        }

        /// <summary>Rule violations of a plan; an empty list means the plan may go to beta.</summary>
        public static List<string> Check(List<PlanDay> plan, LiveOpsDef def)
        {
            var problems = new List<string>();
            var seen = new HashSet<string>();
            foreach (PlanDay day in plan)
            {
                if (day.active.Count < MinActiveEventsPerDay) problems.Add($"Day {day.day}: only {day.active.Count} active event(s), at least {MinActiveEventsPerDay} needed.");
                foreach (EventRun r in day.starting)
                {
                    if (!seen.Add(r.InstanceId)) continue;
                    if (InMaintenance(def, r.start)) problems.Add($"Day {day.day}: '{r.InstanceId}' starts inside maintenance.");
                    if (InMaintenance(def, r.claimEnd - 1)) problems.Add($"Day {day.day}: '{r.InstanceId}' claim window ends inside maintenance.");
                }
            }
            return problems;
        }

        /// <summary>Local start time of a run for each region of the data, e.g. "Türkiye 15:00 · Avrupa 13:00" (for the plan document and the calendar).</summary>
        public static string RegionalStarts(EventRun run, LiveOpsDef def, Language language)
        {
            var parts = new List<string>();
            foreach (RegionDef region in def.regions)
                parts.Add(region.Name(language) + " " + Core.LocaleFormat.Time(run.start, region.utcOffsetMinutes, language));
            return string.Join(" · ", parts);
        }
    }
}
