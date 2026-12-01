using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>
    /// 7.txt quality gate (code-verifiable part): the project stays inside the permanent 5 GB installed-size
    /// budget and the budget categories are documented. Art/3D production itself needs supplied assets.
    /// </summary>
    public sealed class ProjectBudgetTests
    {
        private const long FiveGigabytes = 5_000_000_000L;

        private static long DirectoryBytes(string path)
        {
            if (!Directory.Exists(path)) return 0;
            long total = 0;
            foreach (string file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
            {
                try { total += new FileInfo(file).Length; }
                catch (IOException) { }
            }
            return total;
        }

        [Test]
        public void AssetsFolder_IsInsideTheFiveGigabyteBudget()
        {
            long bytes = DirectoryBytes(Path.Combine(Application.dataPath, "_Game"));
            Debug.Log($"[DEADZONE] Assets/_Game size: {bytes / (1024 * 1024)} MB of the 5.000 MB budget");
            Assert.Less(bytes, FiveGigabytes, "installed content must stay under the permanent 5 GB ceiling");
        }

        [Test]
        public void PerformanceBudget_DocumentsEveryCategory()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "PERFORMANCE_BUDGET.md"));
            Assert.IsTrue(File.Exists(path), path);
            string text = File.ReadAllText(path);
            foreach (string category in new[] { "doku", "model", "animasyon", "ses", "arayüz", "5 gb" })
                StringAssert.Contains(category.ToLowerInvariant(), text.ToLowerInvariant());
        }

        [Test]
        public void ArtFolder_DoesNotDuplicateTheSameFile()
        {
            // Cheap guard against accidental copies of large art (same name + same size in two places).
            string art = Path.Combine(Application.dataPath, "_Game", "Art");
            if (!Directory.Exists(art)) Assert.Pass("no Art folder yet");
            var seen = new System.Collections.Generic.Dictionary<string, long>();
            foreach (string file in Directory.GetFiles(art, "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(".meta")) continue;
                long size = new FileInfo(file).Length;
                if (size < 100_000) continue; // only large files matter for the budget
                string name = Path.GetFileNameWithoutExtension(file);
                if (seen.TryGetValue(name, out long previous) && previous == size)
                    Assert.Fail("duplicate large asset: " + file);
                seen[name] = size;
            }
        }
    }
}
