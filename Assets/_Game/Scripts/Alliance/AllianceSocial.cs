using System;
using System.Collections.Generic;
using System.Text;
using Deadzone.Data;

namespace Deadzone.Alliance
{
    public enum ChatChannel { Alliance = 0, Officers = 1, Operations = 2, Diplomacy = 3 }
    public enum DiplomacyState { Ally = 0, NonAggression = 1, Neutral = 2, Enemy = 3, War = 4 }

    [Serializable]
    public sealed class AllianceChatMessageData
    {
        public string memberId;
        public string name;
        public int rank;
        public int channel;
        public string text;
        public long utc;
        public bool pinned;
        public bool system;
    }

    [Serializable]
    public sealed class AllianceAnnouncementData
    {
        public string title;
        public string text;
        public string sender;
        public long utc;
        public int x = -1;
        public int y = -1;
    }

    [Serializable]
    public sealed class AllianceLogEntryData
    {
        public string what;
        public string detail;
        public long utc;
    }

    [Serializable]
    public sealed class DiplomacyRelationData
    {
        public string allianceId;
        public int state;
        public long sinceUtc;
    }

    [Serializable]
    public sealed class DiplomacyProposalData
    {
        public string proposalId;
        public string allianceId;
        public int state;          // 0 pending, 1 accepted, 2 rejected, 3 expired
        public long createdUtc;
        public long expiresUtc;
    }

    /// <summary>
    /// AL.07 social foundation (simulated until a real backend exists): sanitized chat with rate limits and
    /// channel permissions, announcements, a capped activity log and diplomacy proposals that need acceptance.
    /// </summary>
    public sealed class AllianceSocialService
    {
        public const int MaxMessages = 100;
        public const int MaxLogs = 100;
        public const int MaxAnnouncements = 20;
        public const int MaxTextLength = 200;
        public const int ChatRateSeconds = 5;
        public const long ProposalLifetimeSeconds = 48 * 3600;

        private readonly AllianceSaveData state;
        private readonly Func<long> now;
        private readonly Action onChanged;
        private readonly Dictionary<string, long> lastMessageUtc = new Dictionary<string, long>();

        public AllianceSocialService(AllianceSaveData state, Func<long> now, Action onChanged)
        {
            this.state = state;
            this.now = now;
            this.onChanged = onChanged;
            Ensure();
        }

        public IReadOnlyList<AllianceChatMessageData> Chat => state.chat;
        public IReadOnlyList<AllianceAnnouncementData> Announcements => state.announcements;
        public IReadOnlyList<AllianceLogEntryData> Logs => state.logs;
        public IReadOnlyList<DiplomacyRelationData> Relations => state.diplomacy;
        public IReadOnlyList<DiplomacyProposalData> Proposals => state.proposals;

        /// <summary>Removes angle brackets/control characters so user text can never inject rich text or markup.</summary>
        public static string Sanitize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var builder = new StringBuilder(Math.Min(text.Length, MaxTextLength));
            bool insideTag = false;
            foreach (char c in text)
            {
                if (builder.Length >= MaxTextLength) break;
                if (c == '<') { insideTag = true; continue; }
                if (c == '>') { insideTag = false; continue; }
                if (insideTag) continue; // drop the whole tag, not only the brackets
                if (char.IsControl(c) && c != '\n') continue;
                builder.Append(c);
            }
            return builder.ToString().Trim();
        }

        public bool CanSend(AllianceRank rank, ChatChannel channel) =>
            channel != ChatChannel.Officers || rank >= AllianceRank.R4;

        public bool SendChat(AllianceRank rank, string memberId, string name, ChatChannel channel, string text)
        {
            if (!CanSend(rank, channel)) return false;
            string clean = Sanitize(text);
            if (clean.Length == 0) return false;
            long time = now();
            if (lastMessageUtc.TryGetValue(memberId ?? "", out long last) && time - last < ChatRateSeconds) return false;
            lastMessageUtc[memberId ?? ""] = time;
            state.chat.Add(new AllianceChatMessageData
            {
                memberId = memberId, name = Sanitize(name), rank = (int)rank, channel = (int)channel,
                text = clean, utc = time
            });
            Trim(state.chat, MaxMessages);
            onChanged?.Invoke();
            return true;
        }

        public bool SetPinned(AllianceRank rank, int index, bool pinned)
        {
            if (rank < AllianceRank.R4 || index < 0 || index >= state.chat.Count) return false;
            state.chat[index].pinned = pinned;
            onChanged?.Invoke();
            return true;
        }

        public bool Announce(AllianceRank rank, string sender, string title, string text, int x = -1, int y = -1)
        {
            if (rank < AllianceRank.R4) return false;
            string cleanTitle = Sanitize(title);
            string cleanText = Sanitize(text);
            if (cleanTitle.Length == 0 || cleanText.Length == 0) return false;
            state.announcements.Add(new AllianceAnnouncementData
            {
                title = cleanTitle, text = cleanText, sender = Sanitize(sender), utc = now(), x = x, y = y
            });
            Trim(state.announcements, MaxAnnouncements);
            Log("alliance.log.announce", cleanTitle);
            onChanged?.Invoke();
            return true;
        }

        public DiplomacyState RelationWith(string allianceId)
        {
            DiplomacyRelationData relation = state.diplomacy.Find(r => r.allianceId == allianceId);
            return relation == null ? DiplomacyState.Neutral : (DiplomacyState)relation.state;
        }

        /// <summary>Creates a proposal; mutual states require the other side's acceptance.</summary>
        public bool ProposeDiplomacy(AllianceRank rank, string allianceId, DiplomacyState desired, out DiplomacyProposalData proposal)
        {
            proposal = null;
            if (rank < AllianceRank.R4 || string.IsNullOrEmpty(allianceId)) return false;
            if (state.proposals.Exists(p => p.allianceId == allianceId && p.state == 0)) return false;
            long time = now();
            proposal = new DiplomacyProposalData
            {
                proposalId = Guid.NewGuid().ToString("N"),
                allianceId = allianceId,
                state = 0,
                createdUtc = time,
                expiresUtc = time + ProposalLifetimeSeconds
            };
            state.proposals.Add(proposal);
            onChanged?.Invoke();
            return true;
        }

        /// <summary>Accepting establishes the relationship; the proposal must still be pending and unexpired.</summary>
        public bool AcceptProposal(string proposalId, DiplomacyState stateToSet)
        {
            DiplomacyProposalData proposal = Find(proposalId);
            if (proposal == null || proposal.state != 0 || now() >= proposal.expiresUtc) return false;
            proposal.state = 1;
            SetRelation(proposal.allianceId, stateToSet);
            onChanged?.Invoke();
            return true;
        }

        public bool RejectProposal(string proposalId)
        {
            DiplomacyProposalData proposal = Find(proposalId);
            if (proposal == null || proposal.state != 0) return false;
            proposal.state = 2;
            onChanged?.Invoke();
            return true;
        }

        public int ExpireProposals()
        {
            long time = now();
            int expired = 0;
            foreach (DiplomacyProposalData proposal in state.proposals)
            {
                if (proposal.state != 0 || time < proposal.expiresUtc) continue;
                proposal.state = 3;
                expired++;
            }
            if (expired > 0) onChanged?.Invoke();
            return expired;
        }

        public void Log(string what, string detail)
        {
            state.logs.Add(new AllianceLogEntryData { what = what, detail = Sanitize(detail), utc = now() });
            Trim(state.logs, MaxLogs);
        }

        private void SetRelation(string allianceId, DiplomacyState relation)
        {
            DiplomacyRelationData entry = state.diplomacy.Find(r => r.allianceId == allianceId);
            if (entry == null) { entry = new DiplomacyRelationData { allianceId = allianceId }; state.diplomacy.Add(entry); }
            entry.state = (int)relation;
            entry.sinceUtc = now();
            Log("alliance.log.diplomacy", allianceId + ":" + relation);
        }

        private DiplomacyProposalData Find(string proposalId) =>
            state.proposals.Find(p => p.proposalId == proposalId);

        private static void Trim<T>(List<T> list, int max)
        {
            if (list.Count > max) list.RemoveRange(0, list.Count - max);
        }

        private void Ensure()
        {
            if (state.chat == null) state.chat = new List<AllianceChatMessageData>();
            if (state.announcements == null) state.announcements = new List<AllianceAnnouncementData>();
            if (state.logs == null) state.logs = new List<AllianceLogEntryData>();
            if (state.diplomacy == null) state.diplomacy = new List<DiplomacyRelationData>();
            if (state.proposals == null) state.proposals = new List<DiplomacyProposalData>();
            state.chat.RemoveAll(m => m == null || string.IsNullOrEmpty(m.text));
            state.logs.RemoveAll(l => l == null);
            Trim(state.chat, MaxMessages);
            Trim(state.logs, MaxLogs);
        }
    }
}
