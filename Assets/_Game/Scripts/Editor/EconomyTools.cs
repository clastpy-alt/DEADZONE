using System.IO;
using Deadzone.Progress;
using Deadzone.Shop;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>Content-creator tools: central economy tables and a check of the data files that are edited without code.</summary>
    public static class EconomyTools
    {
        [MenuItem("Tools/DEADZONE/Generate Economy Tables", priority = 60)]
        public static void GenerateEconomyTables()
        {
            string markdown = EconomyReport.Markdown(EventCatalog.Load());
            File.WriteAllText("ECONOMY_TABLES.md", markdown);
            Debug.Log("[DEADZONE] ECONOMY_TABLES.md written.");
        }

        [MenuItem("Tools/DEADZONE/Validate Live Data", priority = 61)]
        public static void ValidateLiveData()
        {
            var problems = LiveDataValidator.ValidateAll();
            if (problems.Count == 0) Debug.Log("[DEADZONE] Live data (Events, ArmsRace, RadarTables) is valid.");
            else foreach (string p in problems) Debug.LogWarning("[DEADZONE] " + p);
        }
    }
}
