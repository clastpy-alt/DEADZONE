using System;
using Deadzone.SaveSystem;

namespace Deadzone.Alliance
{
    /// <summary>
    /// AL.09 alliance save migration: fills every alliance list, clamps invalid numbers and keeps the existing
    /// identity intact. Idempotent; old saves without the alliance system are left untouched (joined = false).
    /// </summary>
    public static class AllianceSaveMigration
    {
        public static bool Ensure(PlayerData data)
        {
            if (data == null) return false;
            if (data.alliance == null) { data.alliance = new AllianceSaveData(); return true; }
            AllianceSaveData state = data.alliance;
            bool changed = false;
            changed |= Fill(ref state.members);
            changed |= Fill(ref state.aidRequests);
            changed |= Fill(ref state.helpedOthers);
            changed |= Fill(ref state.techs);
            changed |= Fill(ref state.shop);
            changed |= Fill(ref state.garrison);
            changed |= Fill(ref state.reinforcements);
            changed |= Fill(ref state.chat);
            changed |= Fill(ref state.announcements);
            changed |= Fill(ref state.logs);
            changed |= Fill(ref state.diplomacy);
            changed |= Fill(ref state.proposals);
            changed |= Fill(ref state.treasury);

            if (state.credits < 0) { state.credits = 0; changed = true; }
            if (state.upgradePoints < 0) { state.upgradePoints = 0; changed = true; }
            if (state.helpDay < -1) { state.helpDay = -1; changed = true; }
            if (state.donationDay < -1) { state.donationDay = -1; changed = true; }
            if (state.restockDay < -1) { state.restockDay = -1; changed = true; }
            if (state.helpsToday < 0) { state.helpsToday = 0; changed = true; }
            if (state.donationsToday < 0) { state.donationsToday = 0; changed = true; }

            int before = state.members.Count;
            state.members.RemoveAll(m => m == null || string.IsNullOrEmpty(m.memberId));
            changed |= state.members.Count != before;
            return changed;
        }

        private static bool Fill<T>(ref System.Collections.Generic.List<T> list)
        {
            if (list != null) return false;
            list = new System.Collections.Generic.List<T>();
            return true;
        }
    }
}
