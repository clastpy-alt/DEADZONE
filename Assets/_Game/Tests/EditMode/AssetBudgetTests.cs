using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>
    /// 10.6.5 / PERFORMANCE_BUDGET guard on the source assets: the whole game, installed and downloaded, must stay under 5 GB (4.5 GB planned, 0.5 GB reserve). The
    /// editor cannot measure the installed size on a device, so these checks only stop source assets from growing unnoticed: far inside the ceiling today, and any
    /// single huge file is flagged before it is committed. Source size is not build size and not device size.
    /// </summary>
    public sealed class AssetBudgetTests
    {
        private const long Megabyte = 1024L * 1024L;
        /// <summary>The own game assets (Assets/_Game) may take this much while art is still being produced; the budget table gives textures 1350 MB and models 900 MB overall.</summary>
        private const long GameAssetsLimit = 400 * Megabyte;
        /// <summary>Everything under Assets, third-party imports included.</summary>
        private const long AllAssetsLimit = 1024 * Megabyte;
        /// <summary>A single source file above this belongs in an asset pack that is downloaded later, not in the project.</summary>
        private const long SingleFileLimit = 40 * Megabyte;

        private static long SizeOf(string folder) =>
            Directory.Exists(folder) ? Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Where(f => !f.EndsWith(".meta")).Sum(f => new FileInfo(f).Length) : 0;

        [Test]
        public void PrintSizes()
        {
            string assets = Application.dataPath;
            var sb = new System.Text.StringBuilder("SOURCE ASSET SIZES (MB)");
            sb.AppendLine();
            foreach (string dir in Directory.GetDirectories(assets).OrderBy(d => d))
                sb.AppendLine($"{Path.GetFileName(dir),-34} {SizeOf(dir) / (double)Megabyte,8:0.0}");
            foreach (string dir in Directory.GetDirectories(Path.Combine(assets, "_Game")).OrderBy(d => d))
                sb.AppendLine($"  _Game/{Path.GetFileName(dir),-27} {SizeOf(dir) / (double)Megabyte,8:0.0}");
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }

        [Test]
        public void TheOwnGameAssets_AndAllAssets_StayInsideTheirLimits()
        {
            long game = SizeOf(Path.Combine(Application.dataPath, "_Game"));
            long all = SizeOf(Application.dataPath);
            Assert.LessOrEqual(game, GameAssetsLimit, $"Assets/_Game is {game / Megabyte} MB; the limit is {GameAssetsLimit / Megabyte} MB until the art pipeline sets real budgets");
            Assert.LessOrEqual(all, AllAssetsLimit, $"Assets is {all / Megabyte} MB; the limit is {AllAssetsLimit / Megabyte} MB");
        }

        [Test]
        public void NoSingleSourceFile_IsHuge()
        {
            var huge = Directory.GetFiles(Application.dataPath, "*", SearchOption.AllDirectories)
                .Where(f => !f.EndsWith(".meta"))
                .Select(f => new FileInfo(f))
                .Where(f => f.Length > SingleFileLimit)
                .Select(f => $"{f.FullName.Substring(Application.dataPath.Length)} ({f.Length / Megabyte} MB)")
                .ToList();
            Assert.IsEmpty(huge, "files above " + SingleFileLimit / Megabyte + " MB (plan them as downloadable content): " + string.Join(", ", huge));
        }
    }
}
