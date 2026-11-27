using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Deadzone.Core;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>Every literal text key used in the game code must exist in the Turkish/English tables (otherwise the player would see the raw key).</summary>
    public sealed class LocalizationUsageTests
    {
        private static readonly Regex Direct = new Regex("Loc\\.T\\(\"([A-Za-z0-9_.]+)\"\\)", RegexOptions.Compiled);
        private static readonly Regex Formatted = new Regex("(?<![A-Za-z])L\\(\"([A-Za-z0-9_.]+)\"\\s*[,)]", RegexOptions.Compiled);
        private static readonly Regex Keyed = new Regex("(?:SetKey|nameKey\\s*=|descKey\\s*=|NameKey\\s*=|DescKey\\s*=)\\s*\\(?\"([A-Za-z0-9_.]+)\"\\s*[,);]", RegexOptions.Compiled);

        private static IEnumerable<string> SourceFiles()
        {
            string root = Path.Combine(Application.dataPath, "_Game", "Scripts");
            foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Replace('\\', '/').Contains("/Editor/")) continue; // editor tools are not player-facing
                yield return file;
            }
        }

        [Test]
        public void EveryLiteralLocalizationKeyUsedInCodeExists()
        {
            var missing = new SortedSet<string>();
            foreach (string file in SourceFiles())
            {
                string text = File.ReadAllText(file);
                foreach (Match m in Direct.Matches(text)) if (!Loc.Has(m.Groups[1].Value)) missing.Add(m.Groups[1].Value + "  (" + Path.GetFileName(file) + ")");
                foreach (Match m in Formatted.Matches(text)) if (!Loc.Has(m.Groups[1].Value)) missing.Add(m.Groups[1].Value + "  (" + Path.GetFileName(file) + ")");
                foreach (Match m in Keyed.Matches(text)) if (!Loc.Has(m.Groups[1].Value)) missing.Add(m.Groups[1].Value + "  (" + Path.GetFileName(file) + ")");
            }
            Assert.IsEmpty(missing, "missing text keys:\n" + string.Join("\n", missing));
        }

        [Test]
        public void TheScannerActuallyFindsKeys()
        {
            int count = 0;
            foreach (string file in SourceFiles()) count += Direct.Matches(File.ReadAllText(file)).Count;
            Assert.Greater(count, 100, "if this fails the scanner is broken, not the game");
        }
    }
}
