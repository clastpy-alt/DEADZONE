using System;
using System.Collections.Generic;
using Deadzone.SaveSystem;

namespace Deadzone.Net
{
    public enum ServerStatus { Open = 0, Full = 1, Maintenance = 2, Recommended = 3 }

    public sealed class GameServerInfo
    {
        public string id;
        public string nameKey;
        public string regionKey;
        public int capacity;
        public ServerStatus status;
        public bool CanJoin => status != ServerStatus.Full && status != ServerStatus.Maintenance;
    }

    public static class GameServerCatalog
    {
        public static readonly GameServerInfo[] All =
        {
            new GameServerInfo { id = "eu-01", nameKey = "net.server.eu01", regionKey = "net.region.eu", capacity = 5000, status = ServerStatus.Recommended },
            new GameServerInfo { id = "eu-02", nameKey = "net.server.eu02", regionKey = "net.region.eu", capacity = 5000, status = ServerStatus.Open },
            new GameServerInfo { id = "na-01", nameKey = "net.server.na01", regionKey = "net.region.na", capacity = 4000, status = ServerStatus.Open },
            new GameServerInfo { id = "ap-01", nameKey = "net.server.ap01", regionKey = "net.region.ap", capacity = 3000, status = ServerStatus.Maintenance }
        };

        public static GameServerInfo Get(string id)
        {
            foreach (GameServerInfo server in All) if (server.id == id) return server;
            return null;
        }
    }

    /// <summary>
    /// NET.03 server selection on the client. The selection is stored in the save; joining/character transfer
    /// stays server-side and is not faked here.
    /// </summary>
    public sealed class GameServerSelection
    {
        private readonly PlayerData data;
        private readonly Action onChanged;

        public GameServerSelection(PlayerData data, Action onChanged)
        {
            this.data = data;
            this.onChanged = onChanged;
        }

        public string SelectedServerId => data.selectedServerId ?? "";
        public GameServerInfo Selected => GameServerCatalog.Get(SelectedServerId);

        public bool Select(string serverId)
        {
            GameServerInfo server = GameServerCatalog.Get(serverId);
            if (server == null || !server.CanJoin) return false;
            if (data.selectedServerId == serverId) return true;
            data.selectedServerId = serverId;
            onChanged?.Invoke();
            return true;
        }

        /// <summary>A recommended server for first-time players (deterministic, never a maintenance one).</summary>
        public static GameServerInfo Recommended()
        {
            foreach (GameServerInfo server in GameServerCatalog.All)
                if (server.status == ServerStatus.Recommended) return server;
            foreach (GameServerInfo server in GameServerCatalog.All)
                if (server.CanJoin) return server;
            return null;
        }
    }
}
