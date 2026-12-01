using System.Linq;
using Deadzone.UI;
using Deadzone.World;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>Roadmap #3/#5: nearest and richest search helpers stay inside the explored radius.</summary>
    public sealed class WorldNodeFinderTests
    {
        [Test]
        public void Nearest_IsTheClosestExploredNodeOfTheKind()
        {
            WorldNode origin = WorldMap.Nodes.First(n => n.kind == WorldNodeKind.ZombieHorde);
            int expected = WorldMap.Nodes
                .Where(n => n.kind == WorldNodeKind.ZombieHorde && n != origin && WorldMap.IsVisible(n.x, n.y, WorldMap.MaxRadius))
                .Min(n => WorldNodeFinder.Distance(origin, n));

            WorldNode nearest = WorldNodeFinder.Nearest(origin, WorldNodeKind.ZombieHorde, WorldMap.MaxRadius);
            Assert.IsNotNull(nearest);
            Assert.AreNotEqual(origin.id, nearest.id);
            Assert.AreEqual(expected, WorldNodeFinder.Distance(origin, nearest));
        }

        [Test]
        public void Nearest_NeverLeavesTheExploredRadius()
        {
            WorldNode origin = WorldMap.Nodes.First(n => n.kind == WorldNodeKind.ZombieHorde);
            WorldNode nearest = WorldNodeFinder.Nearest(origin, WorldNodeKind.ZombieHorde, WorldMap.StartRadius);
            if (nearest == null) Assert.Pass("nothing of that kind is close enough yet");
            Assert.IsTrue(WorldMap.IsVisible(nearest.x, nearest.y, WorldMap.StartRadius));
        }

        [Test]
        public void Richest_IsTheHighestValueInsideTheRadius()
        {
            long expected = WorldMap.Nodes
                .Where(n => n.kind == WorldNodeKind.MilitaryCamp && WorldMap.IsVisible(n.x, n.y, WorldMap.MaxRadius))
                .Select(WorldNodeFinder.Value).DefaultIfEmpty(0).Max();

            WorldNode richest = WorldNodeFinder.Richest(WorldNodeKind.MilitaryCamp, WorldMap.MaxRadius);
            if (expected <= 0) Assert.IsNull(richest);
            else Assert.AreEqual(expected, WorldNodeFinder.Value(richest));
        }

        [Test]
        public void NullInputs_AreSafe()
        {
            Assert.IsNull(WorldNodeFinder.Nearest(null, WorldNodeKind.Laboratory, -1));
            Assert.IsNull(WorldNodeFinder.Richest(WorldNodeKind.Laboratory, -1));
            Assert.AreEqual(0, WorldNodeFinder.Value(null));
            Assert.AreEqual(int.MaxValue, WorldNodeFinder.Distance(null, null));
        }
    }
}
