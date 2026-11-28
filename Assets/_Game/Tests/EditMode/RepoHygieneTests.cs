using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>
    /// 01.6/01.7 repository hygiene: no editor line-number prefixes in documents, no obvious secrets in tracked text, secrets and build output
    /// ignored by git, and the active documents state the current 5 GB limit. Runs with every EditMode pass.
    /// </summary>
    public sealed class RepoHygieneTests
    {
        private static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        private static IEnumerable<string> RootDocuments()
        {
            foreach (string file in Directory.GetFiles(Root, "*.md", SearchOption.TopDirectoryOnly)) yield return file;
        }

        private static IEnumerable<string> TrackedTextFiles()
        {
            foreach (string file in RootDocuments()) yield return file;
            foreach (string folder in new[] { "Assets/_Game/Scripts", "Assets/_Game/Tests", "Tools", "env" })
            {
                string path = Path.Combine(Root, folder);
                if (!Directory.Exists(path)) continue;
                foreach (string file in Directory.GetFiles(path, "*.*", SearchOption.AllDirectories))
                {
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    if (ext == ".cs" || ext == ".ps1" || ext == ".py" || ext == ".json" || ext == ".env" || ext == ".md" || ext == ".txt") yield return file;
                }
            }
            foreach (string file in Directory.GetFiles(Root, "*.ps1", SearchOption.TopDirectoryOnly)) yield return file;
        }

        [Test]
        public void Documents_HaveNoEditorLineNumberPrefixes()
        {
            var bad = new List<string>();
            var prefix = new Regex(@"^\d+\t", RegexOptions.Multiline);
            foreach (string file in RootDocuments())
            {
                int count = prefix.Matches(File.ReadAllText(file)).Count;
                if (count > 0) bad.Add(Path.GetFileName(file) + ": " + count + " lines start with a number and a tab (editor line numbers were pasted into the file)");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void TrackedText_ContainsNoObviousSecrets()
        {
            // Patterns are assembled from pieces so this file does not match itself.
            var patterns = new Dictionary<string, Regex>
            {
                { "cloud access key", new Regex("AK" + "IA[0-9A-Z]{16}") },
                { "google api key", new Regex("AI" + "za[0-9A-Za-z_\\-]{35}") },
                { "private key block", new Regex("-----BEGIN (RSA |EC |OPENSSH )?PRIVATE" + " KEY-----") },
                { "secret key token", new Regex("\\bsk" + "-[A-Za-z0-9]{32,}") },
                { "slack token", new Regex("\\bxox[baprs]" + "-[A-Za-z0-9\\-]{10,}") },
                { "github token", new Regex("\\bgh[pousr]" + "_[A-Za-z0-9]{30,}") },
                { "bearer jwt", new Regex("Bearer " + "eyJ[A-Za-z0-9_\\-]{20,}") }
            };
            var found = new List<string>();
            foreach (string file in TrackedTextFiles())
            {
                string text = File.ReadAllText(file);
                foreach (KeyValuePair<string, Regex> pattern in patterns)
                    if (pattern.Value.IsMatch(text)) found.Add(Path.GetRelativePath(Root, file) + ": looks like a " + pattern.Key);
            }
            Assert.IsEmpty(found, string.Join("\n", found));
        }

        [Test]
        public void GitIgnore_CoversSecretsAndBuildOutput()
        {
            string ignore = File.ReadAllText(Path.Combine(Root, ".gitignore"));
            foreach (string entry in new[] { "*.keystore", "*.jks", "*.p12", "*.pem", ".env", "google-services.json", "GoogleService-Info.plist", "/Reports/", "/[Bb]uilds/", "/[Ll]ogs/", "/[Ll]ibrary/" })
                StringAssert.Contains(entry, ignore, ".gitignore must list " + entry);
        }

        [Test]
        public void EnvironmentExamples_ExistAndHoldOnlyPlaceholders()
        {
            foreach (string name in new[] { "dev", "test", "live" })
            {
                string path = Path.Combine(Root, "env", name + ".example.env");
                Assert.IsTrue(File.Exists(path), path);
                string text = File.ReadAllText(path);
                StringAssert.Contains("DEADZONE_ENV=" + name, text);
                Assert.IsFalse(Regex.IsMatch(text, "(?i)(password|pass|secret|key)\\s*=\\s*[A-Za-z0-9+/]{20,}"), name + " example must not contain a real-looking secret");
            }
        }

        [Test]
        public void ActiveDocuments_StateTheCurrentSizeLimit()
        {
            foreach (string name in new[] { "CLAUDE.md", "AGENTS.md", "PERFORMANCE_BUDGET.md", "MASTER_PROMPT.md" })
            {
                string path = Path.Combine(Root, name);
                if (!File.Exists(path)) continue;
                foreach (string line in File.ReadAllLines(path))
                {
                    if (!Regex.IsMatch(line, "\\b3 GB\\b")) continue;
                    bool historical = line.Contains("eski") || line.Contains("geçersiz") || line.Contains("Eski");
                    Assert.IsTrue(historical, name + " still presents 3 GB as active: " + line.Trim());
                }
            }
            StringAssert.Contains("5 GB", File.ReadAllText(Path.Combine(Root, "PERFORMANCE_BUDGET.md")));
        }

        [Test]
        public void ClientSourceNeverReferencesTheLiveServerKeyVariable()
        {
            // Environment names may appear in tools and docs, but runtime game code must not read secrets from anywhere.
            foreach (string file in Directory.GetFiles(Path.Combine(Root, "Assets/_Game/Scripts"), "*.cs", SearchOption.AllDirectories))
            {
                if (file.Replace('\\', '/').Contains("/Editor/")) continue;
                string text = File.ReadAllText(file);
                Assert.IsFalse(text.Contains("DEADZONE_KEYSTORE") || text.Contains("SERVER_KEY"), Path.GetFileName(file) + " must not touch signing or server secrets");
            }
        }
    }
}
