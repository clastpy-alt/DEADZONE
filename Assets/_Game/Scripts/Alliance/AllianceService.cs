using System;
using System.Collections.Generic;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;

namespace Deadzone.Alliance
{
    /// <summary>Everything the alliance simulation needs from the game, passed in so it stays testable and server-ready.</summary>
    public sealed class AllianceContext
    {
        public PlayerData data;
        public ResourceWallet wallet;
        public ProgressTracker tracker;
        public Func<long> now;
        public Action onChanged;
        public BattleService battles;
        public Func<string, int, int> addItem;
        public Func<string, long> troopCount;
        public Func<string, long, long> changeTroops;      // troop id, delta (negative removes) -> amount really changed
        public Func<string, long, long> injure;            // troop id, casualties -> injured saved in the hospital
        public Func<ResearchEffect, double> research;      // research multipliers for troops in alliance fights
        /// <summary>Applies an aid help to the real job (kind 0 construction, 1 research). False when the job no longer exists.</summary>
        public Func<int, string, long, bool> applyAid;
        public Func<int, string, bool> hasJob;
    }

    public enum AllianceResult
    {
        Success, AlreadyInAlliance, NotInAlliance, InvalidName, NoPermission, UnknownMember, CannotAfford, LeaderMustTransfer, UnknownAlliance,
        InvalidAmount, DailyLimit, UnknownTech, UnknownItem, NoRoom, NotAvailable, InvalidTarget, AlreadyRunning, NothingToDo, NotEnoughTroops, NoEnergyOrSquad, Closed
    }

    /// <summary>
    /// Alliance system, OFFLINE SIMULATION: membership with R1-R5 ranks, aid, technology, donations, shop, rally, garrison, reinforcements,
    /// Titan Hunt and weekly competition. Other members are deterministic simulated players derived from the clock, so every rule can be tested
    /// without a server. A real release needs an authoritative server behind these same rules.
    /// </summary>
    public sealed partial class AllianceService
    {
        public const bool IsSimulated = true;
        public const int CreateCostGold = 5000;
        public const int MaxNameLength = 20;
        public const int EmblemShapeCount = 6;
        public const int EmblemColorCount = 6;

        private readonly AllianceContext c;

        public AllianceService(AllianceContext context)
        {
            c = context;
            if (c.data.alliance == null) c.data.alliance = new AllianceSaveData();
            if (c.data.alliance.rally == null) c.data.alliance.rally = new RallyData();
            if (c.data.alliance.titan == null) c.data.alliance.titan = new TitanHuntData();
            if (c.data.alliance.emblemShape < 0 || c.data.alliance.emblemShape >= EmblemShapeCount) c.data.alliance.emblemShape = 0;
            if (c.data.alliance.emblemColor < 0 || c.data.alliance.emblemColor >= EmblemColorCount) c.data.alliance.emblemColor = 0;
        }

        public AllianceSaveData State => c.data.alliance;
        public bool Joined => State.joined;
        private long Now => c.now();
        private long Today => ProgressTracker.DayIndex(Now);
        private long Week => ProgressTracker.WeekIndex(Now);

        private void Changed() => c.onChanged?.Invoke();

        // ------------------------------------------------------------------ ranks and permissions

        public static int MinRank(AllianceAction action)
        {
            switch (action)
            {
                case AllianceAction.StartRally: return 3;
                case AllianceAction.Disband:
                case AllianceAction.TransferLeader: return 5;
                default: return 4;
            }
        }

        public static bool Can(AllianceRank rank, AllianceAction action) => (int)rank >= MinRank(action);

        public AllianceMemberData Player => State.members.Find(m => m.isPlayer);
        public AllianceRank PlayerRank => Player == null ? AllianceRank.R1 : (AllianceRank)Player.rank;
        public bool PlayerCan(AllianceAction action) => Joined && Can(PlayerRank, action);

        public AllianceMemberData Member(string memberId) => State.members.Find(m => m.memberId == memberId);

        // ------------------------------------------------------------------ creating, joining, leaving

        /// <summary>The simulated alliances a player could join (deterministic).</summary>
        public static List<(string id, string name, string tag)> Directory() => new List<(string, string, string)>
        {
            ("sim-iron", "Iron Vanguard", "IRV"), ("sim-ash", "Ash Wardens", "ASH"), ("sim-ember", "Ember Corps", "EMB")
        };

        private static readonly string[] SimNames =
        {
            "Kaplan", "Demir", "Vega", "Rook", "Sable", "Ilya", "Marlow", "Nova", "Tarek", "Brandt", "Selin", "Quill", "Hale", "Orin", "Zara", "Kestrel"
        };

        public AllianceResult Create(string name, string tag)
        {
            if (Joined) return AllianceResult.AlreadyInAlliance;
            name = name?.Trim();
            tag = tag?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength || string.IsNullOrEmpty(tag) || tag.Length < 2 || tag.Length > 4) return AllianceResult.InvalidName;
            if (!c.wallet.TrySpend(ResourceType.Gold, CreateCostGold)) return AllianceResult.CannotAfford;
            Form("player-" + c.data.playerId, name, tag.ToUpperInvariant(), AllianceRank.R5);
            return AllianceResult.Success;
        }

        public AllianceResult Join(string allianceId)
        {
            if (Joined) return AllianceResult.AlreadyInAlliance;
            var found = Directory().Find(d => d.id == allianceId);
            if (found.id == null) return AllianceResult.UnknownAlliance;
            Form(found.id, found.name, found.tag, AllianceRank.R1);
            return AllianceResult.Success;
        }

        private void Form(string allianceId, string name, string tag, AllianceRank playerRank)
        {
            AllianceSaveData s = State;
            s.joined = true;
            s.allianceId = allianceId;
            s.name = name;
            s.tag = tag;
            s.simSeed = Math.Abs(allianceId.GetHashCode() % 100000) + 1;
            s.members.Clear();
            s.aidRequests.Clear();
            s.helpedOthers.Clear();
            s.rally = new RallyData();
            s.hasRally = false;
            s.titan = new TitanHuntData();
            s.competitionWeek = Week;

            // Simulated members: ranks follow a fixed pyramid; the player takes the requested rank, the best simulated member leads otherwise.
            int[] ranks = playerRank == AllianceRank.R5 ? new[] { 4, 4, 3, 3, 2, 2, 2, 1, 1, 1 } : new[] { 5, 4, 4, 3, 3, 2, 2, 1, 1 };
            for (int i = 0; i < ranks.Length; i++)
            {
                s.members.Add(new AllianceMemberData
                {
                    memberId = "sim-" + i, name = SimNames[(s.simSeed + i * 3) % SimNames.Length], rank = ranks[i],
                    power = 20000 + ((s.simSeed * 31 + i * 7919) % 90000) + (5 - ranks[i]) * -1000 + ranks[i] * 8000
                });
            }
            s.members.Add(new AllianceMemberData { memberId = "player", name = c.data.playerName, rank = (int)playerRank, power = c.data.combatPower, isPlayer = true });
            AddReport("join", "alliance.report.joined", true, 0);
            Changed();
        }

        public AllianceResult Leave()
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (PlayerRank == AllianceRank.R5 && State.members.Count > 1) return AllianceResult.LeaderMustTransfer;
            // Troops stationed or travelling for the alliance come home first.
            RecallGarrison();
            foreach (ReinforcementData r in State.reinforcements) foreach (TroopStackData t in r.troops) c.changeTroops(t.troopId, t.count);
            if (State.hasRally && !State.rally.resolved) foreach (TroopStackData t in State.rally.joined) c.changeTroops(t.troopId, t.count);
            string keepName = c.data.playerName;
            c.data.alliance = new AllianceSaveData();
            c.data.playerName = keepName;
            Changed();
            return AllianceResult.Success;
        }

        public AllianceResult Disband()
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!PlayerCan(AllianceAction.Disband)) return AllianceResult.NoPermission;
            State.members.RemoveAll(m => !m.isPlayer);
            return Leave();
        }

        public int EmblemShape => Joined ? State.emblemShape : 0;
        public int EmblemColor => Joined ? State.emblemColor : 0;

        /// <summary>2.txt §3: officers/leader pick a preset shape and colour; the emblem is part of the alliance save.</summary>
        public AllianceResult SetEmblem(int shape, int color)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!PlayerCan(AllianceAction.EditNotice)) return AllianceResult.NoPermission;
            if (shape < 0 || shape >= EmblemShapeCount || color < 0 || color >= EmblemColorCount) return AllianceResult.InvalidAmount;
            if (State.emblemShape == shape && State.emblemColor == color) return AllianceResult.Success;
            State.emblemShape = shape;
            State.emblemColor = color;
            Changed();
            return AllianceResult.Success;
        }

        public AllianceResult SetNotice(string notice)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!PlayerCan(AllianceAction.EditNotice)) return AllianceResult.NoPermission;
            State.notice = (notice ?? "").Trim();
            if (State.notice.Length > 120) State.notice = State.notice.Substring(0, 120);
            Changed();
            return AllianceResult.Success;
        }

        // ------------------------------------------------------------------ rank management

        /// <summary>The officer may only touch members of a lower rank, and only up to one rank below their own.</summary>
        public AllianceResult Promote(string memberId)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!PlayerCan(AllianceAction.Promote)) return AllianceResult.NoPermission;
            AllianceMemberData target = Member(memberId);
            if (target == null || target.isPlayer) return AllianceResult.UnknownMember;
            if (target.rank >= (int)PlayerRank || target.rank + 1 >= (int)PlayerRank) return AllianceResult.NoPermission;
            target.rank++;
            AddReport("rank", "alliance.report.promoted", true, target.rank);
            Changed();
            return AllianceResult.Success;
        }

        public AllianceResult Demote(string memberId)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!PlayerCan(AllianceAction.Promote)) return AllianceResult.NoPermission;
            AllianceMemberData target = Member(memberId);
            if (target == null || target.isPlayer) return AllianceResult.UnknownMember;
            if (target.rank >= (int)PlayerRank || target.rank <= 1) return AllianceResult.NoPermission;
            target.rank--;
            Changed();
            return AllianceResult.Success;
        }

        public AllianceResult Kick(string memberId)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!PlayerCan(AllianceAction.Kick)) return AllianceResult.NoPermission;
            AllianceMemberData target = Member(memberId);
            if (target == null || target.isPlayer) return AllianceResult.UnknownMember;
            if (target.rank >= (int)PlayerRank) return AllianceResult.NoPermission;
            State.members.Remove(target);
            Changed();
            return AllianceResult.Success;
        }

        public AllianceResult TransferLeadership(string memberId)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!PlayerCan(AllianceAction.TransferLeader)) return AllianceResult.NoPermission;
            AllianceMemberData target = Member(memberId);
            if (target == null || target.isPlayer) return AllianceResult.UnknownMember;
            target.rank = 5;
            Player.rank = 4;
            Changed();
            return AllianceResult.Success;
        }

        // ------------------------------------------------------------------ reports and contribution

        internal void AddReportInternal(string kind, string title, bool victory, long value) => AddReport(kind, title, victory, value);
        internal void AddContributionInternal(long amount) => AddContribution(amount);

        private void AddReport(string kind, string title, bool victory, long value)
        {
            State.reports.Insert(0, new AllianceReportData { utc = Now, kind = kind, title = title, victory = victory, value = value });
            if (State.reports.Count > 30) State.reports.RemoveRange(30, State.reports.Count - 30);
        }

        private void AddContribution(long amount)
        {
            if (amount <= 0 || Player == null) return;
            Player.contribution += amount;
            Player.weeklyContribution += amount;
        }
    }
}
