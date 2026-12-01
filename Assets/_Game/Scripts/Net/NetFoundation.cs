using System;
using Deadzone.SaveSystem;

namespace Deadzone.Net
{
    /// <summary>
    /// NET.01 client-side identity: the local guest id already exists in PlayerData; linking a provider is
    /// recorded once. Real authentication needs a backend and is intentionally not simulated as secure.
    /// </summary>
    public static class SessionIdentity
    {
        public const int MaxProviderLength = 40;

        public static bool IsGuest(PlayerData data) => string.IsNullOrEmpty(data.accountProvider);

        public static bool Link(PlayerData data, string provider)
        {
            if (data == null || !IsGuest(data) || string.IsNullOrWhiteSpace(provider)) return false;
            provider = provider.Trim();
            if (provider.Length > MaxProviderLength) return false;
            data.accountProvider = provider;
            data.accountLinkedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return true;
        }

        /// <summary>Progress transfer is only possible for a linked account; the actual transfer is server-side.</summary>
        public static bool CanTransferProgress(PlayerData data) => data != null && !IsGuest(data);
    }

    public enum NetEnvironmentKind { Development = 0, Staging = 1, Production = 2 }

    /// <summary>NET.01 environment configuration. URLs only; no keys or secrets belong in client code.</summary>
    public sealed class NetEnvironment
    {
        public NetEnvironmentKind Kind = NetEnvironmentKind.Development;
        public string AuthBaseUrl = "";
        public string WorldBaseUrl = "";

        public bool IsProduction => Kind == NetEnvironmentKind.Production;

        public bool Validate(out string problem)
        {
            problem = null;
            if (IsProduction && string.IsNullOrWhiteSpace(AuthBaseUrl)) problem = "production needs an auth endpoint";
            else if (IsProduction && string.IsNullOrWhiteSpace(WorldBaseUrl)) problem = "production needs a world endpoint";
            else if (IsProduction && (!AuthBaseUrl.StartsWith("https://") || !WorldBaseUrl.StartsWith("https://"))) problem = "production endpoints must use https";
            return problem == null;
        }
    }

    public static class NetEnvironmentConfig
    {
        public static NetEnvironment Current { get; private set; } = new NetEnvironment();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Current = new NetEnvironment();

        public static void Configure(NetEnvironmentKind kind, string authBaseUrl, string worldBaseUrl)
        {
            Current = new NetEnvironment { Kind = kind, AuthBaseUrl = authBaseUrl ?? "", WorldBaseUrl = worldBaseUrl ?? "" };
        }

        /// <summary>Development builds may run fully local; production must pass endpoint validation.</summary>
        public static bool OnlineEnabled => !Current.IsProduction || Current.Validate(out _);
    }

    /// <summary>
    /// NET.02 authoritative time guard: rewards and ledger entries must not trust a device clock that moved
    /// backwards; a request older than the allowed skew is rejected.
    /// </summary>
    public sealed class ServerTimeGuard
    {
        public const int MaxSkewSeconds = 300;

        private readonly Func<long> serverNow;
        private readonly Func<long> deviceNow;

        public ServerTimeGuard(Func<long> serverNow, Func<long> deviceNow)
        {
            this.serverNow = serverNow;
            this.deviceNow = deviceNow;
        }

        public bool DeviceClockBehind => deviceNow() < serverNow() - MaxSkewSeconds;

        /// <summary>True when the request timestamp is plausible for the current server time.</summary>
        public bool IsRequestTimestampValid(long requestUtc)
        {
            long now = serverNow();
            return requestUtc >= now - MaxSkewSeconds && requestUtc <= now + MaxSkewSeconds;
        }

        /// <summary>Detects a saved timestamp that lies in the future (a sign of clock manipulation).</summary>
        public bool IsFutureTimestamp(long savedUtc)
        {
            return savedUtc > serverNow() + MaxSkewSeconds;
        }
    }
}
