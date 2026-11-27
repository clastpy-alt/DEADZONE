using Deadzone.Core;
using NUnit.Framework;

namespace Deadzone.Tests
{
    public sealed class ObjectPoolTests
    {
        private sealed class Item { public int resets; public int gets; public bool destroyed; }

        private static ObjectPool<Item> Make(int max = 8) =>
            new ObjectPool<Item>(() => new Item(), i => i.gets++, i => i.resets++, i => i.destroyed = true, max);

        [Test]
        public void Get_ReusesReleasedObjectsInsteadOfCreatingNewOnes()
        {
            ObjectPool<Item> pool = Make();
            Item a = pool.Get();
            pool.Release(a);
            Item b = pool.Get();
            Assert.AreSame(a, b);
            Assert.AreEqual(1, pool.CreatedCount);
            Assert.AreEqual(2, a.gets);
            Assert.AreEqual(1, a.resets);
        }

        [Test]
        public void Release_IgnoresNullAndDoubleRelease()
        {
            ObjectPool<Item> pool = Make();
            Item a = pool.Get();
            pool.Release(null);
            pool.Release(a);
            pool.Release(a);
            Assert.AreEqual(1, pool.FreeCount);
            Assert.AreEqual(1, a.resets, "the second release did nothing");
            Assert.AreSame(a, pool.Get());
            Assert.AreEqual(0, pool.FreeCount);
        }

        [Test]
        public void ExtraObjectsAboveTheLimitAreDestroyed()
        {
            ObjectPool<Item> pool = Make(2);
            var items = new[] { pool.Get(), pool.Get(), pool.Get() };
            foreach (Item i in items) pool.Release(i);
            Assert.AreEqual(2, pool.FreeCount);
            Assert.IsTrue(items[2].destroyed);
            Assert.IsFalse(items[0].destroyed);
        }

        [Test]
        public void Clear_DestroysEverythingPooled()
        {
            ObjectPool<Item> pool = Make();
            Item a = pool.Get();
            Item b = pool.Get();
            pool.Release(a);
            pool.Release(b);
            pool.Clear();
            Assert.AreEqual(0, pool.FreeCount);
            Assert.IsTrue(a.destroyed && b.destroyed);
        }

        [Test]
        public void ManyCycles_CreateOnlyAsManyObjectsAsAreNeededAtOnce()
        {
            ObjectPool<Item> pool = Make(200);
            for (int cycle = 0; cycle < 50; cycle++)
            {
                var batch = new Item[100];
                for (int i = 0; i < batch.Length; i++) batch[i] = pool.Get();
                foreach (Item i in batch) pool.Release(i);
            }
            Assert.AreEqual(100, pool.CreatedCount);
        }
    }
}
