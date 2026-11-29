using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Equipment;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>03.3.2 crafting against the live EquipmentConfig asset and database.</summary>
    public sealed class EquipmentCraftingPlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long UtcNowSeconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        private string saveDirectory;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-equip-craft-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        [UnityTest]
        public IEnumerator LiveRecipe_CraftsFieldGloves()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            yield return null;
            Assert.IsTrue(Game.IsInitialized, "Game should initialize after Bootstrap");

            EquipmentService equipment = Game.Equipment;
            Assert.NotNull(equipment.FindRecipeForSlot(EquipmentSlot.Gloves), "gloves recipe should exist in EquipmentConfig");
            const string recipeId = "craft_gloves_field";
            int ownedBefore = equipment.Owned.Count;

            EquipmentResult result = equipment.TryCraft(recipeId, out EquipmentInstanceData crafted);
            Assert.AreEqual(EquipmentResult.Success, result, "craft with default wallet");
            Assert.NotNull(crafted);
            Assert.AreEqual("gloves_field", crafted.definitionId);
            Assert.AreEqual(ownedBefore + 1, equipment.Owned.Count);
        }
    }
}