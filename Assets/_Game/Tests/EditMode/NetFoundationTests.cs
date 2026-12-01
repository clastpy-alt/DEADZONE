using Deadzone.Net;
using Deadzone.SaveSystem;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>NET.01–03 client foundation: identity linking, environment validation, time guard, server choice.</summary>
    public sealed class NetFoundationTests
    {
        [Test]
        public void GuestCanLinkOnce()
        {
            var data = new PlayerData();
            Assert.IsTrue(SessionIdentity.IsGuest(data));
            Assert.IsFalse(SessionIdentity.Link(data, "  "));
            Assert.IsTrue(SessionIdentity.Link(data, "steam"));
            Assert.IsFalse(SessionIdentity.IsGuest(data));
            Assert.IsFalse(SessionIdentity.Link(data, "google"), "already linked");
            Assert.IsTrue(SessionIdentity.CanTransferProgress(data));
        }

        [Test]
        public void ProductionEnvironment_RequiresHttpsEndpoints()
        {
            var environment = new NetEnvironment { Kind = NetEnvironmentKind.Production, AuthBaseUrl = "http://auth", WorldBaseUrl = "https://world" };
            Assert.IsFalse(environment.Validate(out string problem));
            StringAssert.Contains("https", problem);
            environment.AuthBaseUrl = "https://auth";
            Assert.IsTrue(environment.Validate(out _));
            NetEnvironmentConfig.Configure(NetEnvironmentKind.Development, "", "");
            Assert.IsTrue(NetEnvironmentConfig.OnlineEnabled, "development runs locally");
        }

        [Test]
        public void TimeGuard_RejectsStaleAndFutureTimestamps()
        {
            long server = 1_000_000;
            var guard = new ServerTimeGuard(() => server, () => server - 10_000);
            Assert.IsTrue(guard.DeviceClockBehind);
            Assert.IsTrue(guard.IsRequestTimestampValid(server));
            Assert.IsFalse(guard.IsRequestTimestampValid(server - 301));
            Assert.IsFalse(guard.IsRequestTimestampValid(server + 301));
            Assert.IsTrue(guard.IsFutureTimestamp(server + 1_000));
            Assert.IsFalse(guard.IsFutureTimestamp(server + 10));
        }

        [Test]
        public void ServerSelection_BlocksFullAndMaintenance()
        {
            var data = new PlayerData();
            var selection = new GameServerSelection(data, () => { });
            Assert.AreEqual("eu-01", GameServerSelection.Recommended().id);
            Assert.IsFalse(selection.Select("ap-01"), "maintenance server cannot be joined");
            Assert.IsFalse(selection.Select("no-such-server"));
            Assert.IsTrue(selection.Select("eu-02"));
            Assert.AreEqual("eu-02", data.selectedServerId);
            Assert.AreEqual("eu-02", selection.Selected.id);
            Assert.IsTrue(selection.Select("eu-02"), "re-selecting the current server is fine");
        }

        [Test]
        public void ServerNames_AreLocalized()
        {
            foreach (GameServerInfo server in GameServerCatalog.All)
            {
                Assert.IsTrue(Core.Loc.Has(server.nameKey), server.nameKey);
                Assert.IsTrue(Core.Loc.Has(server.regionKey), server.regionKey);
            }
        }
    }
}
