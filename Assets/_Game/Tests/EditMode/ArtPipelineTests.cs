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
    }
}
