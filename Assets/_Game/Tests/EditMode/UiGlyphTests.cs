using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>
    /// The default TextMeshPro font has no symbol glyphs: a star, sword, skull or checkmark in UI text shows as an empty box (found with a real screenshot).
    /// Player-facing source files may only use Latin letters (incl. Turkish), digits, punctuation and a short list of arrows/dashes the font has.
    /// </summary>
    public sealed class UiGlyphTests
    {
        private static readonly HashSet<char> Allowed = new HashSet<char> { '→', '—', '–', '‘', '’', '“', '”', '…', '·', '₺' };

        [Test]
        public void PlayerFacingTextUsesOnlyGlyphsTheFontHas()
        {
            string root = Path.Combine(Application.dataPath, "_Game", "Scripts");
            var bad = new List<string>();
            foreach (string folder in new[] { "UI", "Core" })
            {
                foreach (string file in Directory.GetFiles(Path.Combine(root, folder), "*.cs", SearchOption.AllDirectories))
                {
                    string text = File.ReadAllText(file);
                    foreach (char c in text)
                    {
                        if (c <= 'ſ' || Allowed.Contains(c)) continue; // Latin-1 + Latin Extended-A (all Turkish letters)
                        bad.Add(Path.GetFileName(file) + ": U+" + ((int)c).ToString("X4") + " '" + c + "'");
                        break; // one report per file is enough
                    }
                }
            }
            Assert.IsEmpty(bad, "symbols that the UI font cannot draw:\n" + string.Join("\n", bad));
        }
    }
}
