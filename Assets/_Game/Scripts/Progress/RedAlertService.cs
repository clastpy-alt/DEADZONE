using System;
using System.Collections.Generic;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.SaveSystem;

namespace Deadzone.Progress
{
    public enum RedAlertResult { Started, NoActiveAlert, Blocked }

    /// <summary>
    /// Red Alert: a timed zombie-wave defense event. The alert window, points and milestone rewards are an ordinary data event
    /// (Events.json, id "red_alert", counter red_alert_waves); this service runs the waves: each wave is a base-defense fight (squad plus towers
    /// and walls) against a harder wave than the one before. Every defended wave counts as one event unit; losing a wave costs troops but not progress.
    /// </summary>
    public sealed class RedAlertService
    {
        public const string EventId = "red_alert";
        public const int WaveOffset = 2; // alert waves start harder than the first base-defense waves

        private readonly PlayerData data;
        private readonly BattleService battles;
        private readonly EventService events;
        private readonly Func<long> now;
        private readonly Action onChanged;

        public RedAlertService(PlayerData data, BattleService battles, EventService events, Func<long> utcNow, Action onChanged)
        {
            this.data = data;
            this.battles = battles;
            this.events = events;
            this.now = utcNow;
            this.onChanged = onChanged;
        }

        private RedAlertStateData State => data.progress.redAlert;

        /// <summary>The running alert, or null when no alert is active right now.</summary>
        public EventInstance ActiveAlert()
        {
            foreach (EventInstance e in events.GetInstances())
                if (e.definition.id == EventId && e.status == EventStatus.Active) return e;
            return null;
        }

        public int CurrentWave
        {
            get
            {
                EventInstance alert = ActiveAlert();
                return alert != null && State.instanceId == alert.instanceId ? State.wave : 1;
            }
        }

        public static List<ResourceAmount> WaveRewards(int wave) => new List<ResourceAmount>
        {
            new ResourceAmount { type = ResourceType.Gold, amount = 300L * wave },
            new ResourceAmount { type = ResourceType.Steel, amount = 150L * wave }
        };

        public RedAlertResult Defend(out BattleReportData report)
        {
            report = null;
            EventInstance alert = ActiveAlert();
            if (alert == null) return RedAlertResult.NoActiveAlert;

            if (State.instanceId != alert.instanceId) { State.instanceId = alert.instanceId; State.wave = 1; }
            int wave = State.wave;
            StageDefinition def = BattleService.WaveDefinition(wave + WaveOffset);
            List<CombatGroup> zombies = StageCatalog.BuildZombies(def);
            BattleBlockReason reason = battles.FightCustom("redalert:" + wave, 0, 9000 + wave, zombies, WaveRewards(wave), out report, true);
            if (reason != BattleBlockReason.None) return RedAlertResult.Blocked;

            if (report.victory)
            {
                State.wave = wave + 1;
                GameStats.Add(StatKeys.RedAlertWaves, 1);
            }
            onChanged?.Invoke();
            return RedAlertResult.Started;
        }
    }
}
