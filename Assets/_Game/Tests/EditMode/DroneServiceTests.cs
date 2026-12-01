using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.Drones;
using NUnit.Framework;

namespace Deadzone.Tests
{
  public sealed class DroneServiceTests
  {
    private TestWorld world;
    private DroneService drones;

    [SetUp]
    public void SetUp()
    {
      world = TestWorld.Create();
      world.AddInstance(world.Data, "drone_base", 10);
      drones = new DroneService(world.Data, world.Wallet, () => world.Buildings.GetLevel("drone_base"), () => { });
    }

    [TearDown]
    public void TearDown() => world.Cleanup();

    [Test]
    public void AllowedSlots_MatchDroneBaseRules()
    {
      Assert.AreEqual(3, drones.AllowedSlots);
      world.SetLevel("drone_base", 30);
      drones = new DroneService(world.Data, world.Wallet, () => world.Buildings.GetLevel("drone_base"), () => { });
      Assert.AreEqual(5, drones.AllowedSlots);
    }

    [Test]
    public void UnlockAndUpgrade_PayOnceAndRaisePower()
    {
      world.Set(ResourceType.TrainingData, 50_000);
      world.Set(ResourceType.BattleChip, 500);
      long powerBefore = drones.GetPower();

      Assert.AreEqual(DroneActionResult.Success, drones.Unlock(0));
      Assert.AreEqual(1, drones.LevelAt(0));
      Assert.Greater(drones.GetPower(), powerBefore);
      Assert.AreEqual(DroneActionResult.Success, drones.Unlock(0));

      long goldBefore = world.Get(ResourceType.TrainingData);
      Assert.AreEqual(DroneActionResult.Success, drones.Upgrade(0));
      Assert.AreEqual(2, drones.LevelAt(0));
      Assert.Less(world.Get(ResourceType.TrainingData), goldBefore);
    }

    [Test]
    public void LockedSlot_CannotUnlock()
    {
      world.SetLevel("drone_base", 1);
      drones = new DroneService(world.Data, world.Wallet, () => world.Buildings.GetLevel("drone_base"), () => { });
      Assert.AreEqual(DroneActionResult.SlotLocked, drones.CanUnlock(1));
    }

    [Test]
    public void EnsureDroneData_CreatesFiveSlots()
    {
      world.Data.drones = null;
      DroneService.EnsureDroneData(world.Data);
      Assert.AreEqual(5, world.Data.drones.Count);
    }
  }
}