using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>
    /// Construction dressing on the real Base scene with an isolated save and a test clock. Uses a primitive
    /// dressing set so it runs without the licensed Fab props, and checks the props never change gameplay state.
    /// </summary>
    public sealed class ConstructionSiteDressingPlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private const string Building = "food_farm";
        private string saveDirectory;
        private TestClock clock;
        private ConstructionDressingSet set;
        private GameObject[] templates;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-dressing-" + Guid.NewGuid().ToString("N"));
            clock = new TestClock();
            Game.ResetForTests(saveDirectory, clock);

            templates = new[] { GameObject.CreatePrimitive(PrimitiveType.Cube), GameObject.CreatePrimitive(PrimitiveType.Cylinder) };
            foreach (GameObject t in templates)
            {
                t.SetActive(false);                       // inactive templates: never visible or selectable themselves
                UnityEngine.Object.DontDestroyOnLoad(t);  // survive LoadSceneAsync(Base), like prefab assets would
            }
            Application.logMessageReceived += CountErrors;
            set = ScriptableObject.CreateInstance<ConstructionDressingSet>();
            set.perimeterProps = new[] { templates[0] };
            set.materialProps = new[] { templates[1] };
            set.perimeterCount = 4;
            set.materialCount = 3;
            ConstructionSiteDressing.OverrideSetForTests(set);
        }

        private int errorLogs;

        private void CountErrors(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errorLogs++;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= CountErrors;
            ConstructionSiteDressing.ClearOverrideForTests();
            foreach (GameObject t in templates) UnityEngine.Object.Destroy(t);
            UnityEngine.Object.Destroy(set);
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static IEnumerator LoadBase()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            Assert.IsNotNull(load, "Base scene is not in Build Settings");
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;
        }

        private static BuildingSelectable Find(string id)
        {
            foreach (BuildingSelectable b in UnityEngine.Object.FindObjectsByType<BuildingSelectable>())
                if (b.BuildingId == id) return b;
            return null;
        }

        [UnityTest]
        public IEnumerator Upgrade_ShowsSite_CompletionRemovesIt_AndGameplayIsUnchanged()
        {
            yield return LoadBase();
            BuildingSelectable farm = Find(Building);
            Assert.IsNotNull(farm);
            var dressing = farm.GetComponent<ConstructionSiteDressing>();
            Assert.IsNotNull(dressing, "every building gets the dressing component");
            Assert.IsFalse(dressing.IsShowing, "no site before an upgrade starts");

            long woodBefore = Game.Wallet.Get(ResourceType.Wood);
            Assert.AreEqual(UpgradeBlockReason.None, Game.Upgrades.TryStartUpgrade(Building));
            long woodAfterStart = Game.Wallet.Get(ResourceType.Wood);
            long secondsLeft = Game.Upgrades.RemainingSeconds(Game.Upgrades.GetJob(Building));
            yield return null;

            Assert.IsTrue(dressing.IsShowing, "the site appears when the upgrade starts");
            Assert.AreEqual(7, dressing.PropCount, "4 perimeter + 3 material props");
            Assert.AreEqual(0, dressing.Site.GetComponentsInChildren<Collider>(true).Length, "props never block building selection");
            Assert.AreEqual(1, Game.Buildings.GetLevel(Building), "dressing does not change the level");
            Assert.AreEqual(woodAfterStart, Game.Wallet.Get(ResourceType.Wood), "dressing does not change the wallet");
            Assert.AreEqual(secondsLeft, Game.Upgrades.RemainingSeconds(Game.Upgrades.GetJob(Building)), "dressing does not change the duration");
            Assert.LessOrEqual(woodAfterStart, woodBefore, "the upgrade itself was paid by the normal service, not refunded");

            foreach (BuildingSelectable other in UnityEngine.Object.FindObjectsByType<BuildingSelectable>())
            {
                if (other == farm) continue;
                var d = other.GetComponent<ConstructionSiteDressing>();
                Assert.IsFalse(d != null && d.IsShowing, $"{other.BuildingId} is not under construction and shows no site");
            }

            clock.Now += secondsLeft + 1;
            Game.Tick();
            yield return null;
            Assert.AreEqual(2, Game.Buildings.GetLevel(Building));
            Assert.IsFalse(dressing.IsShowing, "the site is removed when the upgrade completes");
        }

        [UnityTest]
        public IEnumerator CancelledUpgrade_RemovesTheSite()
        {
            yield return LoadBase();
            var dressing = Find(Building).GetComponent<ConstructionSiteDressing>();
            Game.Upgrades.TryStartUpgrade(Building);
            yield return null;
            Assert.IsTrue(dressing.IsShowing);

            Assert.IsTrue(Game.Upgrades.Cancel(Building));
            yield return null;
            Assert.IsFalse(dressing.IsShowing, "cancel removes the temporary site");
            Assert.AreEqual(1, Game.Buildings.GetLevel(Building));
        }

        private static int SiteGroups(BuildingSelectable building)
        {
            int count = 0;
            foreach (Transform child in building.transform)
                if (child.name == ConstructionSiteDressing.SiteObjectName) count++;
            return count;
        }

        [UnityTest]
        public IEnumerator RepeatedEvents_NeverCreateASecondSiteGroup()
        {
            yield return LoadBase();
            BuildingSelectable farm = Find(Building);
            var dressing = farm.GetComponent<ConstructionSiteDressing>();
            Game.Upgrades.TryStartUpgrade(Building);
            for (int i = 0; i < 5; i++)
            {
                GameEvents.RaiseConstructionChanged();
                GameEvents.RaiseBuildingChanged(Building);
                dressing.Refresh();
            }
            yield return null;
            Assert.AreEqual(1, SiteGroups(farm), "one site group per building");
            Assert.AreEqual(7, dressing.PropCount);
        }

        [UnityTest]
        public IEnumerator SaveReload_RebuildsTheRunningSite_Once()
        {
            yield return LoadBase();
            Assert.AreEqual(UpgradeBlockReason.None, Game.Upgrades.TryStartUpgrade(Building));
            Game.Save(true);

            // Close and reopen while the job is still running (well before it ends).
            Game.ResetForTests(saveDirectory, clock);
            yield return LoadBase();
            BuildingSelectable farm = Find(Building);
            Assert.IsNotNull(Game.Upgrades.GetJob(Building), "the job survived the reload");
            var dressing = farm.GetComponent<ConstructionSiteDressing>();
            Assert.IsTrue(dressing.IsShowing, "the running construction is shown again after loading");
            Assert.AreEqual(1, SiteGroups(farm));
            Assert.AreEqual(1, Game.Buildings.GetLevel(Building));
        }

        [UnityTest]
        public IEnumerator WithoutLicensedAssets_NoSite_AndNoErrors()
        {
            ConstructionSiteDressing.OverrideSetForTests(null); // clean clone: the git-ignored set is absent
            yield return LoadBase();
            var dressing = Find(Building).GetComponent<ConstructionSiteDressing>();
            Assert.AreEqual(UpgradeBlockReason.None, Game.Upgrades.TryStartUpgrade(Building));
            yield return null;
            Assert.IsFalse(dressing.IsShowing);
            Assert.AreEqual(0, errorLogs, "no errors or exceptions when the licensed set is absent");
        }
    }
}
