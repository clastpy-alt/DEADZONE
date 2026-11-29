using System.IO;
using System.Linq;
using Deadzone.Core;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>
    /// Fab / external asset rules: Unreal-only, paid, game-ripped and unverified packages are never Ready, packages that forbid AI use are marked file-handling only,
    /// and the shipped library record (Docs/FabManifests/library.json) is consistent. The record states what is true today: no package has been downloaded or had
    /// its licence verified on this machine.
    /// </summary>
    public sealed class AssetManifestTests
    {
        private static AssetManifest Good() => new AssetManifest
        {
            id = "x", title = "X", source = "fab", listingUrl = "https://example.test", price = "free", licenseKind = "standard", licenseQuote = "quoted wording",
            licenseVerified = true, downloaded = true, engines = new[] { "unity" }, formats = new[] { "fbx" }, purpose = "test"
        };

        private static AssetManifestFile Library()
        {
            string path = Path.Combine(Application.dataPath, "..", "Docs", "FabManifests", "library.json");
            Assert.IsTrue(File.Exists(path), path);
            return JsonUtility.FromJson<AssetManifestFile>(File.ReadAllText(path));
        }

        [Test]
        public void AVerifiedDownloadedUnityPackage_IsReady()
        {
            Assert.AreEqual(AssetStatus.Ready, AssetManifestRules.Classify(Good()));
            Assert.IsEmpty(AssetManifestRules.Reasons(Good()));
            Assert.IsEmpty(AssetManifestRules.Validate(Good()));
        }

        [Test]
        public void UnrealOnly_Paid_AndGameRippedPackages_AreBlocked_WhateverElseIsTrue()
        {
            AssetManifest unreal = Good(); unreal.licenseKind = "ue-only";
            AssetManifest paid = Good(); paid.price = "paid";
            AssetManifest ripped = Good(); ripped.extractedFromGame = true;
            AssetManifest unrealFormat = Good(); unrealFormat.engines = new[] { "unreal" }; unrealFormat.formats = new[] { "uasset" };
            foreach (AssetManifest m in new[] { unreal, paid, ripped, unrealFormat })
            {
                Assert.AreEqual(AssetStatus.Blocked, AssetManifestRules.Classify(m), string.Join("; ", AssetManifestRules.Reasons(m)));
                Assert.IsNotEmpty(AssetManifestRules.Reasons(m));
            }
        }

        [Test]
        public void AnUnrealPackageWithAConvertibleFormat_IsNotBlocked_ButNeedsVerification()
        {
            AssetManifest m = Good(); m.engines = new[] { "unreal" }; m.formats = new[] { "fbx", "png" }; m.licenseVerified = false;
            Assert.AreEqual(AssetStatus.NeedsVerification, AssetManifestRules.Classify(m), "FBX and PNG files can be imported; the licence still has to be read");
        }

        [Test]
        public void WithoutAVerifiedLicence_OrWithoutTheFiles_NothingIsReady()
        {
            AssetManifest unverified = Good(); unverified.licenseVerified = false;
            AssetManifest missing = Good(); missing.downloaded = false;
            Assert.AreEqual(AssetStatus.NeedsVerification, AssetManifestRules.Classify(unverified));
            Assert.AreEqual(AssetStatus.NeedsVerification, AssetManifestRules.Classify(missing));
            CollectionAssert.Contains(AssetManifestRules.Reasons(unverified), "licence wording not verified");
            CollectionAssert.Contains(AssetManifestRules.Reasons(missing), "files not on this machine");
        }

        [Test]
        public void PackagesThatForbidAiUse_AreFileHandlingOnly()
        {
            AssetManifest restricted = Good(); restricted.aiUsageAllowed = false;
            Assert.IsTrue(AssetManifestRules.FileHandlingOnly(restricted));
            Assert.IsFalse(AssetManifestRules.FileHandlingOnly(Good()));
        }

        [Test]
        public void TheRecordItselfIsChecked_MissingFieldsAndOversizedTexturesAreReported()
        {
            AssetManifest noQuote = Good(); noQuote.licenseQuote = "";
            Assert.IsTrue(AssetManifestRules.Validate(noQuote).Any(p => p.Contains("quoted wording")));
            AssetManifest big = Good(); big.maxTextureSize = 4096; big.notes = "";
            Assert.IsTrue(AssetManifestRules.Validate(big).Any(p => p.Contains("downsample plan")));
            big.notes = "textures are downsampled to 1024 px";
            Assert.IsFalse(AssetManifestRules.Validate(big).Any(p => p.Contains("downsample plan")));
            Assert.IsTrue(AssetManifestRules.Validate(new AssetManifest()).Count >= 4);
        }

        // ---------------------------------------------------------------- the shipped record

        [Test]
        public void TheLibraryRecord_HasNoProblems_AndKeepsOneRecordPerPackage()
        {
            AssetManifestFile library = Library();
            Assert.GreaterOrEqual(library.assets.Length, 24, "the four verified listings, the twenty named packs and the zombie pack");
            var problems = library.assets.SelectMany(AssetManifestRules.Validate).ToList();
            Assert.IsEmpty(problems, string.Join("\n", problems));
            Assert.AreEqual(library.assets.Length, library.assets.Select(a => a.id).Distinct().Count(), "duplicate ids");
        }

        [Test]
        public void TheLibraryRecord_TellsTheTruth_OnlyTheTwoImportedPackagesAreReady()
        {
            // 2026-11-29: the Renegade (Fab Standard License) and the zombie (Asset Store EULA) were downloaded, licence-checked and imported.
            // Any other package turning Ready must be added here on purpose, with its evidence in the record.
            var imported = new[] { "fab-scifi-character-08-renegade", "asset-store-free-zombie-male-aab" };
            // V19 (2026-11-29): files verified on disk (VaultCache entitlement / Asset Store cache) but the licence tier wording
            // is not confirmed yet, so these must stay NeedsVerification, never Ready.
            var downloadedUnverified = new[]
            {
                "fab-construction-site-vol-1", "fab-construction-site-vol-2", "fab-stone-golem",
                "asset-store-mountain-terrain-rocks-tree", "asset-store-starter-assets-fp-tp",
            };
            AssetManifestFile library = Library();
            TestContext.WriteLine(string.Join("\n", library.assets.Select(a => $"{AssetManifestRules.Classify(a),-18} {a.id}")));
            foreach (AssetManifest a in library.assets)
            {
                if (imported.Contains(a.id))
                {
                    Assert.AreEqual(AssetStatus.Ready, AssetManifestRules.Classify(a), a.id);
                    Assert.IsNotEmpty(a.licenseQuote, a.id + ": the licence wording is quoted");
                    Assert.IsNotEmpty(a.listingUrl, a.id + ": the listing is linked");
                    string folder = a.id.StartsWith("fab-") ? "Assets/_Game/Art/Fab/Sci_Fi_Character_08" : "Assets/_Game/Art/Fab/ZombieMale_AAB";
                    if (System.IO.Directory.Exists(folder))     // git-ignored: present on the machine that holds the files, absent in a clean checkout
                        Assert.IsTrue(System.IO.File.Exists(folder + "/LICENSE.txt"), folder + " keeps its licence note");
                    continue;
                }
                if (downloadedUnverified.Contains(a.id))
                {
                    Assert.AreEqual(AssetStatus.NeedsVerification, AssetManifestRules.Classify(a), a.id + ": on disk, licence wording not verified");
                    Assert.IsTrue(a.downloaded, a.id);
                    Assert.IsFalse(a.licenseVerified, a.id + " must not claim a verified licence without its quoted wording");
                    continue;
                }
                Assert.AreNotEqual(AssetStatus.Ready, AssetManifestRules.Classify(a), a.id + " cannot be Ready: no licence wording was verified and no file is on this machine");
                Assert.IsFalse(a.downloaded, a.id);
                Assert.IsFalse(a.licenseVerified, a.id);
            }
        }

        [Test]
        public void TheAiRestrictedPackages_AreRecordedAsFileHandlingOnly()
        {
            AssetManifestFile library = Library();
            foreach (string id in new[] { "fab-60-free-game-ui-icons", "fab-moss-texture-material-vol-01" })
            {
                AssetManifest a = library.assets.Single(x => x.id == id);
                Assert.IsTrue(AssetManifestRules.FileHandlingOnly(a), id + ": the listing says 'Allows usage with AI: No'");
                StringAssert.Contains("FILE HANDLING ONLY", a.notes);
            }
            Assert.IsTrue(library.assets.Single(x => x.id == "fab-free-game-sound-effects-starter-pack").generatedWithAi, "the sound pack is AI generated and the record says so");
        }

        [Test]
        public void RawLicensedFiles_AreKeptOutOfTheRepository()
        {
            string ignore = File.ReadAllText(Path.Combine(Application.dataPath, "..", ".gitignore"));
            foreach (string rule in new[] { "/FabInbox/", "/Assets/_Game/Art/Fab/", "/Assets/_Game/Audio/Fab/" })
                StringAssert.Contains(rule, ignore);
        }
    }
}
