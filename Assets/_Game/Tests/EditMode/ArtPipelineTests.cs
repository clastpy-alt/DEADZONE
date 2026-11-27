using Deadzone.EditorTools;
using NUnit.Framework;

namespace Deadzone.Tests
{
    public sealed class ArtPipelineTests
    {
        [Test]
        public void ShippedArtAssetsHaveNoValidationErrors()
        {
            var report = ArtValidator.Validate();
            Assert.Greater(report.ModelsChecked, 0, "no models found: folder paths changed?");
            Assert.IsEmpty(report.Errors, string.Join("\n", report.Errors));
            foreach (string warning in report.Warnings) UnityEngine.Debug.LogWarning("[ART] " + warning);
        }

        [Test]
        public void MobileEffectPrefabsStayInsideTheParticleBudget()
        {
            MobileEffectsTools.Generate();
            Assert.IsEmpty(MobileEffectsTools.Validate());
        }

        [Test]
        public void MarcusHumanoidPrototypeChainExists()
        {
            CharacterPipelineTools.Build();
            Assert.IsNotNull(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(CharacterPipelineTools.PrefabPath));
            var controller = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(CharacterPipelineTools.ControllerPath);
            Assert.IsNotNull(controller);
            foreach (var state in controller.layers[0].stateMachine.states)
                Assert.IsNotNull(state.state.motion, "shared controller state without a clip: " + state.state.name);
        }

        [Test]
        public void QualitySamplePrefabsMeetTheMobileBudgets()
        {
            QualitySampleTools.BuildAll();
            foreach (string path in new[] { QualitySampleTools.HqPrefab, QualitySampleTools.TilePrefab, QualitySampleTools.MarcusPrefab })
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
                Assert.IsNotNull(prefab, path);
                var materials = new System.Collections.Generic.HashSet<UnityEngine.Material>();
                foreach (var renderer in prefab.GetComponentsInChildren<UnityEngine.Renderer>(true))
                    foreach (var material in renderer.sharedMaterials) materials.Add(material);
                Assert.IsFalse(materials.Contains(null), path + ": renderer without material");
                bool building = path == QualitySampleTools.HqPrefab;
                // the HQ prefab keeps its (disabled) legacy colliders/foundation, only the visual instance must be single-material
                if (!building) Assert.AreEqual(1, materials.Count, path + ": one shared atlas material expected");
            }
            var hq = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(QualitySampleTools.HqPrefab);
            var tiers = hq.GetComponent<Deadzone.Buildings.BuildingVisualTiers>();
            Assert.IsNotNull(tiers, "HQ_Q keeps the BuildingVisualTiers contract");
            for (int i = 1; i <= Deadzone.Buildings.BuildingVisualTiers.TierCount; i++)
                Assert.IsNotNull(hq.transform.Find("Mil_Visual/BlenderModel/Tier" + i), "Tier" + i);
        }
    }
}
