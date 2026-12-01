using Deadzone.UI;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Saves the battle result screen layout as Resources/UI/BattleResultScreen.prefab so designers can edit it; the game loads that prefab
    /// when it exists and builds the same layout in code otherwise. Running it again keeps an existing prefab (no copies); the overwrite item replaces it.
    /// </summary>
    public static class BattleResultScreenTool
    {
        /// <summary>Batch entry: Unity -batchmode -executeMethod Deadzone.EditorTools.BattleResultScreenTool.GenerateBatch</summary>
        public static void GenerateBatch() => Debug.Log("[DEADZONE] Battle result screen: " + Save(false));

        public const string PrefabPath = EditorPaths.Resources + "/UI/" + "BattleResultScreen.prefab";

        [MenuItem("Tools/DEADZONE/UI/Generate Battle Result Screen", priority = 80)]
        private static void Generate() => Run(false);

        [MenuItem("Tools/DEADZONE/UI/Generate Battle Result Screen (Overwrite)", priority = 81)]
        private static void GenerateOverwrite() => Run(true);

        public static void Run(bool overwrite)
        {
            if (!ProjectSetup.CheckTextMeshPro()) return;
            Debug.Log("[DEADZONE] Battle result screen: " + Save(overwrite));
        }

        /// <summary>Returns what happened ("created", "kept", "replaced"). Public to the editor assembly so tests can run it.</summary>
        internal static string Save(bool overwrite)
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
            if (exists && !overwrite) return "kept " + PrefabPath;

            string folder = System.IO.Path.GetDirectoryName(PrefabPath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(EditorPaths.Resources, "UI");

            BattleResultScreen screen = BattleResultScreen.CreateDetached();
            try
            {
                PrefabUtility.SaveAsPrefabAsset(screen.gameObject, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(screen.gameObject);
            }
            AssetDatabase.SaveAssets();
            return (exists ? "replaced " : "created ") + PrefabPath;
        }
    }
}
