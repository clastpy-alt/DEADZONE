using System;
using System.Collections.Generic;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.World;
using UnityEngine;

namespace Deadzone.Progress
{
    /// <summary>
    /// Checks the data files that content creators edit without code (Events.json, ArmsRace.json, RadarTables.json, LiveOps.json). The loaders silently skip broken
    /// entries so a typo can never crash the game; this validator makes every skipped entry visible (Tools > DEADZONE > Validate Live Data, and a test).
    /// </summary>
    public static class LiveDataValidator
    {
        public static List<string> ValidateEvents(string json)
        {
            var problems = new List<string>();
            if (string.IsNullOrWhiteSpace(json)) { problems.Add("Events: file is empty."); return problems; }
            EventFile file = JsonUtility.FromJson<EventFile>(json);
            if (file == null || file.events == null) { problems.Add("Events: not valid JSON or no 'events' list."); return problems; }

            var ids = new HashSet<string>();
            foreach (EventDefinition d in file.events)
            {
                string name = d == null ? "(null)" : d.id;
                if (d == null) { problems.Add("Events: null entry."); continue; }
                if (string.IsNullOrEmpty(d.id)) problems.Add("Events: an entry has no id.");
                else if (!ids.Add(d.id)) problems.Add($"Events: duplicate id '{d.id}'.");
                if (string.IsNullOrEmpty(d.counter)) problems.Add($"Events '{name}': counter is missing.");
                if (d.durationHours <= 0) problems.Add($"Events '{name}': durationHours must be above 0.");
                if (d.repeatDays > 0 && d.repeatDays * 24 < d.durationHours) problems.Add($"Events '{name}': repeats overlap (repeatDays*24 < durationHours).");
                if (string.IsNullOrEmpty(d.nameTr) || string.IsNullOrEmpty(d.nameEn)) problems.Add($"Events '{name}': needs nameTr and nameEn.");
                if (d.pointsPerUnit <= 0) problems.Add($"Events '{name}': pointsPerUnit must be above 0.");
                if (d.milestones == null || d.milestones.Count == 0) problems.Add($"Events '{name}': no milestones.");
                else
                {
                    long last = 0;
                    foreach (EventMilestoneDef m in d.milestones)
                    {
                        if (m == null || m.points <= 0) { problems.Add($"Events '{name}': a milestone has no points."); continue; }
                        if (m.points <= last) problems.Add($"Events '{name}': milestone points must increase ({m.points}).");
                        last = m.points;
                        CheckRewards(problems, "Events '" + name + "'", m.rewards);
                    }
                }
            }
            return problems;
        }

        private static void CheckRewards(List<string> problems, string owner, List<EventRewardLine> rewards)
        {
            if (rewards == null || rewards.Count == 0) { problems.Add($"{owner}: a milestone has no rewards."); return; }
            foreach (EventRewardLine r in rewards)
            {
                if (r == null || !Enum.TryParse(r.resource, out ResourceType _)) problems.Add($"{owner}: unknown resource '{r?.resource}'.");
                else if (r.amount <= 0) problems.Add($"{owner}: reward amount must be above 0.");
            }
        }

        public static List<string> ValidateArmsRace(string json)
        {
            var problems = new List<string>();
            ArmsRaceDef def = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<ArmsRaceDef>(json);
            if (def == null) { problems.Add("ArmsRace: file is empty or not valid JSON."); return problems; }
            if (def.sliceHours < 1 || def.sliceHours > 24) problems.Add("ArmsRace: sliceHours must be 1-24.");
            if (def.slices == null || def.slices.Count == 0) problems.Add("ArmsRace: no slices.");
            else foreach (ArmsSliceDef s in def.slices)
            {
                if (s == null || string.IsNullOrEmpty(s.counter)) problems.Add("ArmsRace: a slice has no counter.");
                else if (s.pointsPerUnit <= 0) problems.Add($"ArmsRace '{s.themeKey}': pointsPerUnit must be above 0.");
                if (s != null && !Loc.Has("armsrace.theme." + s.themeKey)) problems.Add($"ArmsRace '{s.themeKey}': no localized theme name.");
            }
            if (def.milestones == null || def.milestones.Count == 0) problems.Add("ArmsRace: no milestones.");
            else foreach (EventMilestoneDef m in def.milestones) if (m != null) CheckRewards(problems, "ArmsRace", m.rewards);
            return problems;
        }

        public static List<string> ValidateRadarTables(string json)
        {
            var problems = new List<string>();
            RadarTables tables = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<RadarTables>(json);
            if (tables == null) { problems.Add("RadarTables: file is empty or not valid JSON."); return problems; }
            foreach (RadarMissionKind kind in Enum.GetValues(typeof(RadarMissionKind)))
                if (tables.missions.Find(m => m.kind == kind.ToString()) == null) problems.Add($"RadarTables: no entry for {kind} (the built-in values are used).");
            foreach (RadarMissionDef m in tables.missions)
            {
                if (!Enum.TryParse(m.kind, out RadarMissionKind _)) problems.Add($"RadarTables: unknown kind '{m.kind}'.");
                foreach (RadarEnemyDef e in m.enemies) if (!Enum.TryParse(e.zombie, out ZombieKind _)) problems.Add($"RadarTables '{m.kind}': unknown zombie '{e.zombie}'.");
                foreach (RadarRewardDef r in m.rewards)
                {
                    if (!Enum.TryParse(r.resource, out ResourceType _)) problems.Add($"RadarTables '{m.kind}': unknown resource '{r.resource}'.");
                    else if (r.perDifficulty <= 0) problems.Add($"RadarTables '{m.kind}': reward must be above 0.");
                }
            }
            return problems;
        }

        public static List<string> ValidateLiveOps(string json)
        {
            var problems = new List<string>();
            LiveOpsDef def = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<LiveOpsDef>(json);
            if (def == null) { problems.Add("LiveOps: file is empty or not valid JSON."); return problems; }
            if (def.launchUtc <= 0) problems.Add("LiveOps: launchUtc is missing.");
            if (def.launchDays < 1 || def.launchDays > 120) problems.Add("LiveOps: launchDays must be 1-120.");
            if (def.regions == null || def.regions.Count == 0) problems.Add("LiveOps: no regions.");
            else foreach (RegionDef r in def.regions)
            {
                if (r == null || string.IsNullOrEmpty(r.id)) problems.Add("LiveOps: a region has no id.");
                else if (string.IsNullOrEmpty(r.nameTr) || string.IsNullOrEmpty(r.nameEn)) problems.Add($"LiveOps region '{r.id}': needs nameTr and nameEn.");
                else if (r.utcOffsetMinutes < -720 || r.utcOffsetMinutes > 840) problems.Add($"LiveOps region '{r.id}': utcOffsetMinutes out of range.");
            }
            if (def.maintenance != null) foreach (MaintenanceDef m in def.maintenance)
            {
                if (m == null || string.IsNullOrEmpty(m.id)) { problems.Add("LiveOps: a maintenance window has no id."); continue; }
                if (m.startUtc <= 0) problems.Add($"LiveOps maintenance '{m.id}': startUtc is missing.");
                if (m.durationMinutes <= 0 || m.durationMinutes > 1440) problems.Add($"LiveOps maintenance '{m.id}': durationMinutes must be 1-1440.");
                if (m.repeatDays > 0 && m.repeatDays * 1440 <= m.durationMinutes) problems.Add($"LiveOps maintenance '{m.id}': repeats overlap.");
                if (!string.IsNullOrEmpty(m.noteKey) && !Loc.Has(m.noteKey)) problems.Add($"LiveOps maintenance '{m.id}': no localized note '{m.noteKey}'.");
            }
            return problems;
        }

        public static List<string> ValidateAll()
        {
            var problems = new List<string>();
            problems.AddRange(ValidateEvents(Text(EventCatalog.ResourcesName)));
            problems.AddRange(ValidateArmsRace(Text(ArmsRaceDef.ResourcesName)));
            problems.AddRange(ValidateRadarTables(Text(RadarTables.ResourcesName)));
            problems.AddRange(ValidateLiveOps(Text(LiveOpsDef.ResourcesName)));
            return problems;
        }

        private static string Text(string resourceName) => Resources.Load<TextAsset>(resourceName)?.text;
    }
}
