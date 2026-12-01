using System;

namespace Deadzone.Alliance
{
    public enum WarObjective { Gathering = 0, Building = 1, Research = 2, Commander = 3, Training = 4, War = 5, ZombieHunt = 6 }

    public readonly struct WarSettlement
    {
        public readonly bool Settled;
        public readonly bool Victory;
        public readonly long RewardCredits;
        public readonly long RewardSteel;

        public WarSettlement(bool settled, bool victory, long credits, long steel)
        {
            Settled = settled; Victory = victory; RewardCredits = credits; RewardSteel = steel;
        }
    }

    /// <summary>
    /// EV.04 weekly alliance war (WS): deterministic matchmaking, a seven-day objective rotation, capped daily
    /// scoring, one weekly settlement and a fresh competition per week. Simulated rival until a backend exists.
    /// </summary>
    public sealed class AllianceWarService
    {
        public const int WeekSeconds = 7 * 86400;
        public const int MaxDailyScore = 5_000;
        public const long WinCredits = 2_000, DrawCredits = 1_000, LossCredits = 500;
        public const long WinSteel = 5_000, DrawSteel = 2_000, LossSteel = 500;

        private readonly AllianceSaveData state;
        private readonly Func<long> now;
        private readonly Action onChanged;

        public AllianceWarService(AllianceSaveData state, Func<long> now, Action onChanged)
        {
            this.state = state;
            this.now = now;
            this.onChanged = onChanged;
            EnsureWeek();
        }

        public long Week => now() / WeekSeconds;
        public int DayIndex => (int)((now() / 86400) % 7);
        public WarObjective TodayObjective => (WarObjective)DayIndex;
        public string RivalId => state.warRivalId;
        public long ScoreUs => state.warScoreUs;
        public long ScoreThem => state.warScoreThem;
        public bool Settled => state.warSettled;

        /// <summary>Deterministic rival score for a whole week (simulated opponents).</summary>
        public static long RivalWeeklyScore(long week)
        {
            unchecked
            {
                int hash = (int)(week * 2654435761u) & 0x7fffffff;
                return 7 * 400L + hash % 900;
            }
        }

        /// <summary>Starts a fresh week once the previous one was settled (or none existed).</summary>
        public void EnsureWeek()
        {
            long week = Week;
            if (state.warWeek == week) return;
            if (state.warWeek >= 0 && !state.warSettled) return; // keep the finished week until it is settled
            state.warWeek = week;
            state.warRivalId = "sim-" + (week % 8);
            state.warScoreUs = 0;
            state.warScoreThem = RivalWeeklyScore(week);
            state.warDay = -1;
            state.warSettled = false;
            onChanged?.Invoke();
        }

        /// <summary>Adds daily-capped points; returns the accepted amount.</summary>
        public long AddScore(long points)
        {
            if (points <= 0) return 0;
            EnsureWeek();
            if (state.warSettled) return 0;
            int day = DayIndex;
            if (state.warDay != day) { state.warDay = day; state.warDayScore = 0; }
            long room = Math.Max(0, MaxDailyScore - state.warDayScore);
            long accepted = Math.Min(room, points);
            if (accepted <= 0) return 0;
            state.warDayScore += accepted;
            state.warScoreUs += accepted;
            onChanged?.Invoke();
            return accepted;
        }

        /// <summary>Settles the finished week once. Rewards are returned for the caller to grant.</summary>
        public WarSettlement SettleWeek()
        {
            if (state.warWeek < 0 || state.warSettled || now() / WeekSeconds == state.warWeek)
                return default;
            state.warSettled = true;
            bool victory = state.warScoreUs > state.warScoreThem;
            bool draw = state.warScoreUs == state.warScoreThem;
            long credits = victory ? WinCredits : draw ? DrawCredits : LossCredits;
            long steel = victory ? WinSteel : draw ? DrawSteel : LossSteel;
            onChanged?.Invoke();
            return new WarSettlement(true, victory, credits, steel);
        }

        /// <summary>After settling, call to drop the old week and start the current one.</summary>
        public void RollWeek()
        {
            if (!state.warSettled) return;
            state.warWeek = -1;
            EnsureWeek();
        }
    }
}
