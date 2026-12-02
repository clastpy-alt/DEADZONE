using Deadzone.UI;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>1.txt §28: the minimap paints explored cells, the base and the selection.</summary>
    public sealed class WorldMiniMapTests
    {
        [Test]
        public void UnexploredCells_AreDark_AndTheBaseIsGold()
        {
            Color32[] pixels = WorldMiniMap.BuildPixels(WorldMap.StartRadius, null);
            Assert.AreEqual(WorldMap.Size * WorldMap.Size, pixels.Length);
            Color32 basePixel = pixels[WorldMap.BaseY * WorldMap.Size + WorldMap.BaseX];
            Assert.AreEqual((byte)212, basePixel.r);
            Assert.AreEqual((byte)175, basePixel.g);
            Color32 far = pixels[0]; // a corner is far outside the start radius
            Assert.Less(far.r + far.g + far.b, 60, "unexplored cells stay dark");
        }

        [Test]
        public void Selection_IsPaintedWhite_AndNodeColorsDiffer()
        {
            WorldNode node = null;
            foreach (WorldNode candidate in WorldMap.Nodes)
            {
                if (candidate.kind != WorldNodeKind.PlayerBase && WorldMap.IsVisible(candidate.x, candidate.y, WorldMap.StartRadius))
                {
                    node = candidate;
                    break;
                }
            }
            Assert.IsNotNull(node, "the start radius reveals at least one location");
            Color32[] pixels = WorldMiniMap.BuildPixels(WorldMap.StartRadius, node.id);
            Color32 selected = pixels[node.y * WorldMap.Size + node.x];
            Assert.AreEqual((byte)245, selected.r);
            Assert.AreNotEqual(WorldMiniMap.ColorFor(WorldNodeKind.ZombieHorde), WorldMiniMap.ColorFor(WorldNodeKind.Forest));
        }

        [Test]
        public void Texture_IsCreatedAtTheGridSize()
        {
            Texture2D texture = WorldMiniMap.Create(WorldMap.StartRadius, null);
            try
            {
                Assert.AreEqual(WorldMap.Size, texture.width);
                Assert.AreEqual(WorldMap.Size, texture.height);
            }
            finally { Object.DestroyImmediate(texture); }
        }
    }
}
