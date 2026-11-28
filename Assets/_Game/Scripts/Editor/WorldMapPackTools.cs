using System.IO;
using Deadzone.Visuals;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Saves the world map materials as assets in Resources/WorldMapPack ("map pack"). Player builds only keep shader variants that a saved
    /// material uses, so runtime-created materials lost the transparent mist and the glow in builds. Existing assets are never overwritten
    /// (hand tweaks survive); pass force to rebuild them from code.
    /// </summary>
    internal static class WorldMapPackTools
    {
        public const string Folder = "Assets/_Game/Resources/WorldMapPack";

        public static string Generate(bool force = false)
        {
            Directory.CreateDirectory(Path.GetFullPath(Folder));
            AssetDatabase.Refresh();
            var builder = new WorldMapMaterials(false);
            int created = 0, kept = 0;
            foreach (string key in WorldMapMaterials.AllKeys)
            {
                string path = Folder + "/" + key + ".mat";
                bool exists = AssetDatabase.LoadAssetAtPath<Material>(path) != null;
                if (exists && !force) { kept++; continue; }
                if (exists) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(builder.CreateRuntime(key), path);
                created++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "World map pack: " + created + " materials created, " + kept + " kept (" + Folder + ").";
        }

        [MenuItem("Tools/DEADZONE/Setup World Map Pack", priority = 61)]
        private static void GenerateMenu() => Debug.Log("[DEADZONE] " + Generate());

        [MenuItem("Tools/DEADZONE/Rebuild World Map Pack (overwrite)", priority = 62)]
        private static void RebuildMenu() => Debug.Log("[DEADZONE] " + Generate(true));
    }
}
