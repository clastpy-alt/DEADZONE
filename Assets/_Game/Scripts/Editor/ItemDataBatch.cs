using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Batch entry so CI/agents can refresh item assets without the Editor UI:
    /// Unity -batchmode -quit -projectPath . -executeMethod Deadzone.EditorTools.ItemDataBatch.Generate
    /// The generator is idempotent: existing assets keep their hand edits, only missing items are added.
    /// </summary>
    public static class ItemDataBatch
    {
        public static void Generate()
        {
            string report = ItemDataGenerator.Generate();
            Debug.Log("[DEADZONE] " + report);
            AssetDatabase.SaveAssets();
            string validation = ItemDataGenerator.Validate(out bool ok);
            Debug.Log("[DEADZONE] " + (ok ? "VALIDATE OK: " : "VALIDATE FAILED: ") + validation);
        }
    }
}
