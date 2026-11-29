using System.IO;
using System.Linq;
using Deadzone.Core;
using Deadzone.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>DZ-024: licence-unverified licensed sets in Resources never ship; verified ones do; unknown ones are denied.</summary>
    public sealed class LicensedBuildGuardTests
    {
        private static AssetManifest Record(string id, bool verified) => new AssetManifest
        {
            id = id, title = id, source = "fab", listingUrl = "https://example.test", price = "owned", licenseKind = "standard",
            licenseQuote = verified ? "quoted" : null, licenseVerified = verified, downloaded = true,
            engines = new[] { "unity" }, formats = new[] { "unitypackage" }, purpose = "test",
        };

        private static string Folder(int i) => LicensedBuildGuard.KnownSets[i].folder;

        [Test]
        public void UnverifiedSets_AreExcluded_VerifiedSetsShip()
        {
            var library = new AssetManifestFile
            {
                assets = new[]
                {
                    Record("fab-construction-site-vol-1", false), Record("fab-construction-site-vol-2", false),
                    Record("asset-store-mountain-terrain-rocks-tree", false), Record("asset-store-free-zombie-male-aab", true),
                },
            };
            var exclude = LicensedBuildGuard.FoldersToExclude(library, new[] { Folder(0), Folder(1), Folder(2) });
            CollectionAssert.AreEquivalent(new[] { Folder(0), Folder(1) }, exclude);
        }

        [Test]
        public void ASetCoveredByTwoRecords_ShipsOnlyWhenBothAreVerified()
        {
            var oneVerified = new AssetManifestFile { assets = new[] { Record("fab-construction-site-vol-1", true), Record("fab-construction-site-vol-2", false) } };
            var bothVerified = new AssetManifestFile { assets = new[] { Record("fab-construction-site-vol-1", true), Record("fab-construction-site-vol-2", true) } };
            Assert.Contains(Folder(0), LicensedBuildGuard.FoldersToExclude(oneVerified, new[] { Folder(0) }));
            Assert.IsEmpty(LicensedBuildGuard.FoldersToExclude(bothVerified, new[] { Folder(0) }));
        }

        [Test]
        public void UnknownFolder_OrMissingRecord_IsDeniedByDefault()
        {
            var library = new AssetManifestFile { assets = new AssetManifest[0] };
            string unknown = LicensedBuildGuard.LicensedRoot + "/SomeNewPack/Resources";
            var exclude = LicensedBuildGuard.FoldersToExclude(library, new[] { unknown, Folder(2) });
            CollectionAssert.AreEquivalent(new[] { unknown, Folder(2) }, exclude);
            Assert.AreEqual(1, LicensedBuildGuard.FoldersToExclude(library, new[] { Folder(2) + "/", Folder(2).Replace('/', '\\') }).Count, "paths normalised");
        }

        [Test]
        public void Scope_RenamesForTheBuild_AndRestoresWithTheSameGuid()
        {
            string parent = LicensedBuildGuard.LicensedRoot + "/_GuardTest";
            string resources = parent + "/Resources";
            Directory.CreateDirectory(resources);
            File.WriteAllText(resources + "/probe.txt", "probe");
            AssetDatabase.Refresh();
            string guid = AssetDatabase.AssetPathToGUID(resources + "/probe.txt");
            try
            {
                using (var scope = new LicensedBuildGuard.Scope(new[] { resources }))
                {
                    Assert.AreEqual(1, scope.Moved.Count);
                    Assert.IsFalse(AssetDatabase.IsValidFolder(resources), "out of Resources during the build");
                    Assert.IsTrue(AssetDatabase.IsValidFolder(resources + LicensedBuildGuard.ExcludedSuffix));
                }
                Assert.IsTrue(AssetDatabase.IsValidFolder(resources), "restored after the build");
                Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(resources + "/probe.txt"), "same asset, same GUID");
            }
            finally
            {
                AssetDatabase.DeleteAsset(parent);
                AssetDatabase.Refresh();
            }
        }

        [Test]
        public void RealProject_KeepsTheNoAiConstructionAndNatureSetsOutOfBuilds()
        {
            var present = LicensedBuildGuard.DiscoverResourcesFolders();
            if (present.Count == 0) Assert.Ignore("No licensed Resources folders installed (clean clone).");
            var exclude = LicensedBuildGuard.CurrentExclusions();
            TestContext.WriteLine("present: " + string.Join(", ", present) + "\nexcluded: " + string.Join(", ", exclude));
            if (present.Contains(Folder(0))) Assert.Contains(Folder(0), exclude, "Construction (NoAI, licence tier unverified) must not ship");
            if (present.Contains(Folder(1))) Assert.Contains(Folder(1), exclude, "Mountain Terrain (licence text unverified) must not ship");
            if (present.Contains(Folder(2))) Assert.IsFalse(exclude.Contains(Folder(2)), "Zombie (Asset Store EULA verified) may ship");
        }

        [Test]
        public void PreprocessCheck_FailsABuildThatBypassesTheGuard()
        {
            if (LicensedBuildGuard.CurrentExclusions().Count == 0) Assert.Ignore("Nothing to block on this machine.");
            Assert.Throws<UnityEditor.Build.BuildFailedException>(() => new LicensedBuildGuard().OnPreprocessBuild(null));
        }
    }
}
