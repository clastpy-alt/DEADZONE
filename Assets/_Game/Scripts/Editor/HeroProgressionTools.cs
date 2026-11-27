using Deadzone.Heroes;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    internal static class HeroProgressionTools
    {
        [MenuItem("Tools/DEADZONE/Setup Phase 03.4 (Hero Progression)")]
        internal static void Setup()
        {
            Debug.Log("[DEADZONE] " + HeroDataGenerator.Generate());
            Debug.Log("[DEADZONE] " + ItemDataGenerator.Generate());
            string path = $"{EditorPaths.Resources}/{HeroProgressionConfig.ResourceName}.asset";
            if (AssetDatabase.LoadAssetAtPath<HeroProgressionConfig>(path) == null)
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<HeroProgressionConfig>(), path);
            UIPrefabGenerator.AddHeroProgression();
            AssetDatabase.SaveAssets();
        }
    }
}
