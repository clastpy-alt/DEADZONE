using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deadzone.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// DZ-024: licensed sets whose licence wording is not verified (library.json record not Ready) must never ship. Everything in a
    /// Resources folder is packed into every build, so while our build methods run, the Resources folder of each such set is renamed
    /// to "Resources_NotInBuild" (GUIDs kept) and restored afterwards. Default deny: an unknown Resources folder under the licensed
    /// art root counts as unverified. A build started any other way fails while such a folder is still in place. In the game the
    /// dressing / nature / crowd layers simply show nothing when their set is absent.
    /// </summary>
    public sealed class LicensedBuildGuard : IPreprocessBuildWithReport
    {
        public const string LicensedRoot = "Assets/_Game/Art/Fab";
        public const string ExcludedSuffix = "_NotInBuild";

        /// <summary>Resources folders of licensed sets and the library.json records whose licences cover them.</summary>
        public static readonly (string folder, string[] manifestIds)[] KnownSets =
        {
            (LicensedRoot + "/Construction/Resources", new[] { "fab-construction-site-vol-1", "fab-construction-site-vol-2" }),
            (LicensedRoot + "/WorldMapNature/Resources", new[] { "asset-store-mountain-terrain-rocks-tree" }),
            (LicensedRoot + "/Premium/Resources", new[] { "asset-store-free-zombie-male-aab" }),
        };

        public int callbackOrder => -1000;

        public static AssetManifestFile LoadLibrary()
        {
            string path = Path.Combine(Application.dataPath, "..", "Docs", "FabManifests", "library.json");
            return File.Exists(path) ? JsonUtility.FromJson<AssetManifestFile>(File.ReadAllText(path)) : new AssetManifestFile();
        }

        /// <summary>Every Resources folder currently under the licensed art root (Unity path form).</summary>
        public static List<string> DiscoverResourcesFolders()
        {
            var found = new List<string>();
            if (!Directory.Exists(LicensedRoot)) return found;
            foreach (string dir in Directory.GetDirectories(LicensedRoot, "Resources", SearchOption.AllDirectories))
                found.Add(dir.Replace('\\', '/'));
            return found;
        }

        /// <summary>Pure rule: which of the given Resources folders must stay out of a build.</summary>
        public static List<string> FoldersToExclude(AssetManifestFile library, IEnumerable<string> resourcesFolders)
        {
            var byId = (library?.assets ?? Array.Empty<AssetManifest>()).Where(a => a != null && !string.IsNullOrEmpty(a.id))
                .GroupBy(a => a.id).ToDictionary(g => g.Key, g => g.First());
            var exclude = new List<string>();
            foreach (string folder in resourcesFolders.Select(f => f.Replace('\\', '/').TrimEnd('/')).Distinct())
            {
                var known = KnownSets.FirstOrDefault(s => s.folder == folder);
                bool ready = known.manifestIds != null && known.manifestIds.Length > 0 && known.manifestIds.All(id =>
                    byId.TryGetValue(id, out AssetManifest record) && AssetManifestRules.Classify(record) == AssetStatus.Ready);
                if (!ready) exclude.Add(folder);   // unverified, missing record, or unknown folder: default deny
            }
            return exclude;
        }

        public static List<string> CurrentExclusions() => FoldersToExclude(LoadLibrary(), DiscoverResourcesFolders());

        /// <summary>Renames the folders for the duration of a build; Dispose (finally) puts them back.</summary>
        public sealed class Scope : IDisposable
        {
            private readonly List<(string original, string renamed)> moved = new List<(string, string)>();
            public IReadOnlyList<(string original, string renamed)> Moved => moved;

            public Scope(IEnumerable<string> folders)
            {
                foreach (string folder in folders)
                {
                    if (!AssetDatabase.IsValidFolder(folder)) continue;
                    string newName = Path.GetFileName(folder) + ExcludedSuffix;
                    string error = AssetDatabase.RenameAsset(folder, newName);
                    if (!string.IsNullOrEmpty(error)) throw new BuildFailedException("[DEADZONE] Could not exclude " + folder + ": " + error);
                    moved.Add((folder, Path.GetDirectoryName(folder).Replace('\\', '/') + "/" + newName));
                    Debug.Log("[DEADZONE] Licence guard: " + folder + " kept out of this build (licence not verified).");
                }
                AssetDatabase.Refresh();
            }

            public void Dispose()
            {
                for (int i = moved.Count - 1; i >= 0; i--)
                {
                    (string original, string renamed) = moved[i];
                    if (AssetDatabase.IsValidFolder(renamed)) AssetDatabase.RenameAsset(renamed, Path.GetFileName(original));
                }
                moved.Clear();
                AssetDatabase.Refresh();
            }
        }

        public static Scope Exclude() => new Scope(CurrentExclusions());

        /// <summary>Builds that did not go through Exclude() (e.g. the Build window) fail instead of shipping unverified sets.</summary>
        public void OnPreprocessBuild(BuildReport report)
        {
            List<string> blocking = CurrentExclusions();
            if (blocking.Count > 0)
                throw new BuildFailedException("[DEADZONE] Licence guard: unverified licensed sets would ship (" + string.Join(", ", blocking) +
                                               "). Build with Tools > DEADZONE > Build Windows Playtest, or verify the licence in library.json.");
        }

        /// <summary>After a crash or failed build, put any renamed folder back so the editor keeps working.</summary>
        [InitializeOnLoadMethod]
        private static void RestoreLeftovers()
        {
            EditorApplication.delayCall += () =>
            {
                if (BuildPipeline.isBuildingPlayer || !Directory.Exists(LicensedRoot)) return;
                bool changed = false;
                foreach (string dir in Directory.GetDirectories(LicensedRoot, "Resources" + ExcludedSuffix, SearchOption.AllDirectories))
                {
                    string renamed = dir.Replace('\\', '/');
                    string original = renamed.Substring(0, renamed.Length - ExcludedSuffix.Length);
                    if (AssetDatabase.IsValidFolder(original)) continue;
                    AssetDatabase.RenameAsset(renamed, "Resources");
                    Debug.Log("[DEADZONE] Licence guard: restored " + original + " after an interrupted build.");
                    changed = true;
                }
                if (changed) AssetDatabase.Refresh();
            };
        }
    }
}
