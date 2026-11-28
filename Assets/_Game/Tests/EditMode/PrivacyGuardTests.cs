using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>
    /// Keeps DATA_INVENTORY.md honest (10.4.1): while the client makes no network calls and uses no tracking APIs, the document says so.
    /// When networking is added on purpose (08.02+), these tests fail and force the inventory and the store declarations to be updated first.
    /// </summary>
    public sealed class PrivacyGuardTests
    {
        private static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        private static IEnumerable<string> RuntimeSources()
        {
            foreach (string file in Directory.GetFiles(Path.Combine(Root, "Assets/_Game/Scripts"), "*.cs", SearchOption.AllDirectories))
                if (!file.Replace('\\', '/').Contains("/Editor/")) yield return file;
        }

        [Test]
        public void RuntimeCode_MakesNoNetworkCalls_AndUsesNoTrackingIdentifiers()
        {
            // Names are assembled from pieces so this file does not match itself (it lives in Tests, which is not scanned anyway).
            string[] forbidden =
            {
                "UnityWeb" + "Request", "Http" + "Client", "Web" + "Client", "System.Net." + "Sockets", "Web" + "Socket",
                "device" + "UniqueIdentifier", "advertising" + "Identifier", "Application.Request" + "AdvertisingIdentifier"
            };
            var hits = new List<string>();
            foreach (string file in RuntimeSources())
            {
                string text = File.ReadAllText(file);
                foreach (string name in forbidden)
                    if (text.Contains(name)) hits.Add(Path.GetFileName(file) + " uses " + name);
            }
            Assert.IsEmpty(hits, "Networking or tracking appeared in game code. Update DATA_INVENTORY.md, ANALYTICS_PLAN.md and the store declarations first, then extend this allow-list on purpose.\n" + string.Join("\n", hits));
        }

        [Test]
        public void UnityServicesThatCollectData_AreDisabledInProjectSettings()
        {
            string text = File.ReadAllText(Path.Combine(Root, "ProjectSettings/UnityConnectSettings.asset"));
            foreach (string section in new[] { "UnityAnalyticsSettings", "CrashReportingSettings", "PerformanceReportingSettings" })
            {
                Match block = Regex.Match(text, section + @":\s*(?:\r?\n\s+.*)*?\s+m_Enabled:\s*(\d)");
                Assert.IsTrue(block.Success, section + " not found in UnityConnectSettings.asset");
                Assert.AreEqual("0", block.Groups[1].Value, section + " must stay disabled until the data inventory and store declarations cover it");
            }
        }

        [Test]
        public void DataInventory_ExistsAndNamesTheCurrentFacts()
        {
            string text = File.ReadAllText(Path.Combine(Root, "DATA_INVENTORY.md"));
            StringAssert.Contains("Ağ çağrısı yok", text);
            StringAssert.Contains("events.jsonl", text);
            StringAssert.Contains("PlayerPrefs", text);
            StringAssert.Contains("Kart bilgisi", text);
        }
    }
}
