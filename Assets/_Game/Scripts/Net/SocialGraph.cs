using System;
using System.Collections.Generic;
using System.Text;
using Deadzone.SaveSystem;

namespace Deadzone.Net
{
    [Serializable]
    public sealed class PrivateMessageData
    {
        public string from;
        public string to;
        public string text;
        public long utc;
    }

    [Serializable]
    public sealed class SocialSaveData
    {
        public List<string> friends = new List<string>();
        public List<string> blocked = new List<string>();
        public List<PrivateMessageData> messages = new List<PrivateMessageData>();
    }

    /// <summary>
    /// NET.04 local social graph (simulated): friends, blocks and private messages with sanitized text and
    /// capped storage. Real delivery requires the authenticated backend and is not claimed here.
    /// </summary>
    public sealed class SocialGraphService
    {
        public const int MaxFriends = 50;
        public const int MaxMessages = 100;
        public const int MaxTextLength = 300;

        private readonly PlayerData data;
        private readonly Func<long> now;
        private readonly Action onChanged;

        public SocialGraphService(PlayerData data, Func<long> now, Action onChanged)
        {
            this.data = data;
            this.now = now;
            this.onChanged = onChanged;
            Ensure();
        }

        private SocialSaveData Social => data.social;
        public IReadOnlyList<string> Friends => Social.friends;
        public IReadOnlyList<string> Blocked => Social.blocked;
        public IReadOnlyList<PrivateMessageData> Messages => Social.messages;

        public static string Sanitize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            var builder = new StringBuilder(Math.Min(text.Length, MaxTextLength));
            bool tag = false;
            foreach (char c in text)
            {
                if (builder.Length >= MaxTextLength) break;
                if (c == '<') { tag = true; continue; }
                if (c == '>') { tag = false; continue; }
                if (tag) continue;
                if (char.IsControl(c) && c != '\n') continue;
                builder.Append(c);
            }
            return builder.ToString().Trim();
        }

        public bool AddFriend(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId) || IsBlocked(playerId)) return false;
            if (Social.friends.Contains(playerId) || Social.friends.Count >= MaxFriends) return false;
            Social.friends.Add(playerId);
            onChanged?.Invoke();
            return true;
        }

        public bool RemoveFriend(string playerId) => Social.friends.Remove(playerId);

        public bool IsBlocked(string playerId) => playerId != null && Social.blocked.Contains(playerId);

        public bool Block(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId) || IsBlocked(playerId)) return false;
            Social.blocked.Add(playerId);
            Social.friends.Remove(playerId);
            onChanged?.Invoke();
            return true;
        }

        public bool Unblock(string playerId) => Social.blocked.Remove(playerId);

        public bool SendMessage(string from, string to, string text)
        {
            string clean = Sanitize(text);
            if (clean.Length == 0 || string.IsNullOrWhiteSpace(to) || IsBlocked(to) || IsBlocked(from)) return false;
            Social.messages.Add(new PrivateMessageData { from = from, to = to, text = clean, utc = now() });
            if (Social.messages.Count > MaxMessages)
                Social.messages.RemoveRange(0, Social.messages.Count - MaxMessages);
            onChanged?.Invoke();
            return true;
        }

        public int UnreadFrom(string playerId)
        {
            int count = 0;
            foreach (PrivateMessageData message in Social.messages)
                if (message.from == playerId && message.to == data.playerId) count++;
            return count;
        }

        private void Ensure()
        {
            if (data.social == null) data.social = new SocialSaveData();
            if (data.social.friends == null) data.social.friends = new List<string>();
            if (data.social.blocked == null) data.social.blocked = new List<string>();
            if (data.social.messages == null) data.social.messages = new List<PrivateMessageData>();
        }
    }
}
