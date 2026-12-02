using System;
using System.Collections.Generic;
using Deadzone.SaveSystem;
using Deadzone.Troops;

namespace Deadzone.Alliance
{
    // PHASE 08 is an OFFLINE TEST SIMULATION: there is no server. Other members are deterministic simulated players (LocalSimulatedBackend
    // rules live in AllianceService). Nothing here may be presented as a finished multiplayer feature until a real, authoritative server exists.

    /// <summary>Explicit values: never renumber.</summary>
    public enum AllianceRank { R1 = 1, R2 = 2, R3 = 3, R4 = 4, R5 = 5 }

    public enum AllianceAction { Invite, Kick, Promote, EditNotice, StartRally, SetRecommendedTech, Restock, StartTitanHunt, Disband, TransferLeader }

    [Serializable]
    public sealed class AllianceMemberData
    {
        public string memberId;
        public string name;
        public int rank = 1;
        public long power;
        public long contribution;
        public bool isPlayer;
        public long weeklyContribution;
    }

    [Serializable]
    public sealed class AidRequestData
    {
        public string requestId;
        public int kind;            // 0 = construction, 1 = research
        public string targetId;     // building id (construction) or tech id (research)
        public long startUtc;
        public int helps;
        public int maxHelps;
        public long secondsPerHelp;
    }

    [Serializable]
    public sealed class AllianceTechData
    {
        public string techId;
        public int level;
        public long exp;
    }

    [Serializable]
    public sealed class AllianceShopPurchaseData
    {
        public string itemId;
        public long dayIndex;
        public int count;
    }

    [Serializable]
    public sealed class RallyData
    {
        public string rallyId;
        public string targetNodeId;
        public string leaderId;
        public long startUtc;
        public long joinEndUtc;
        public List<TroopStackData> joined = new List<TroopStackData>();
        public bool resolved;
        public bool victory;
    }

    [Serializable]
    public sealed class ReinforcementData
    {
        public string memberId;
        public List<TroopStackData> troops = new List<TroopStackData>();
        public long returnUtc;
    }

    [Serializable]
    public sealed class TitanDamageData
    {
        public string memberId;
        public long damage;
    }

    [Serializable]
    public sealed class TitanHuntData
    {
        public bool active;
        public int huntNumber;
        public int level = 1;
        public long maxHp;
        public long hp;
        public long startUtc;
        public long endUtc;
        public long lastSimUtc;
        public long attemptsDay = -1;
        public int attemptsUsed;
        public bool defeated;
        /// <summary>AL.06 weekly boss id (empty in old saves = titan).</summary>
        public string bossId = "";
        public bool rewardClaimed;
        public List<TitanDamageData> damage = new List<TitanDamageData>();
    }

    [Serializable]
    public sealed class RivalScoreData
    {
        public string name;
        public long baseScore;
    }

    [Serializable]
    public sealed class AllianceReportData
    {
        public long utc;
        public string kind;
        public string title;
        public bool victory;
        public long value;
    }

    /// <summary>Save-version-12 alliance data (simulation).</summary>
    [Serializable]
    public sealed class AllianceSaveData
    {
        public bool joined;
        public string allianceId = "";
        public string name = "";
        public string tag = "";
        public string notice = "";
        /// <summary>2.txt §3 alliance emblem designer: shape index 0..5 and colour index 0..5.</summary>
        public int emblemShape;
        public int emblemColor;
        public int simSeed;
        public List<AllianceMemberData> members = new List<AllianceMemberData>();
        public List<AidRequestData> aidRequests = new List<AidRequestData>();
        public List<string> helpedOthers = new List<string>();
        public long helpDay = -1;
        public int helpsToday;
        /// <summary>AL.02 alliance progression state.</summary>
        public long upgradePoints;
        public long credits;
        public List<ResourceAmount> treasury = new List<ResourceAmount>();
        public List<AllianceTechData> techs = new List<AllianceTechData>();
        public string recommendedTech = "";
        public long donationDay = -1;
        public int donationsToday;
        public List<AllianceShopPurchaseData> shop = new List<AllianceShopPurchaseData>();
        public long restockDay = -1;
        public RallyData rally = new RallyData();
        public bool hasRally;
        public List<TroopStackData> garrison = new List<TroopStackData>();
        public List<ReinforcementData> reinforcements = new List<ReinforcementData>();
        public TitanHuntData titan = new TitanHuntData();
        public int titanHunts;
        public long competitionWeek = -1;
        /// <summary>EV.04 weekly alliance war state (simulated rival).</summary>
        public long warWeek = -1;
        public string warRivalId = "";
        public long warScoreUs;
        public long warScoreThem;
        public long warDay = -1;
        public long warDayScore;
        public bool warSettled;
        /// <summary>AL.07 social foundation (simulated until a backend exists).</summary>
        public List<AllianceChatMessageData> chat = new List<AllianceChatMessageData>();
        public List<AllianceAnnouncementData> announcements = new List<AllianceAnnouncementData>();
        public List<AllianceLogEntryData> logs = new List<AllianceLogEntryData>();
        public List<DiplomacyRelationData> diplomacy = new List<DiplomacyRelationData>();
        public List<DiplomacyProposalData> proposals = new List<DiplomacyProposalData>();
        public long competitionClaimedWeek = -1;
        public long previousWeek = -1;
        public long previousWeekScore;
        public List<AllianceReportData> reports = new List<AllianceReportData>();
    }
}
