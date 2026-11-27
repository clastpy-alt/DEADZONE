using System;
using System.Collections.Generic;

namespace Deadzone.Core
{
    /// <summary>
    /// Small generic object pool: Get() reuses a released object or creates a new one, Release() puts it back (up to a limit; extra objects are
    /// handed to the destroy callback). Releasing the same object twice is ignored, so UI and effect code cannot corrupt the pool.
    /// </summary>
    public sealed class ObjectPool<T> where T : class
    {
        private readonly Stack<T> free = new Stack<T>();
        private readonly HashSet<T> freeSet = new HashSet<T>();
        private readonly Func<T> create;
        private readonly Action<T> onGet;
        private readonly Action<T> onRelease;
        private readonly Action<T> onDestroy;
        private readonly int maxFree;

        public ObjectPool(Func<T> create, Action<T> onGet = null, Action<T> onRelease = null, Action<T> onDestroy = null, int maxFree = 2048)
        {
            this.create = create ?? throw new ArgumentNullException(nameof(create));
            this.onGet = onGet;
            this.onRelease = onRelease;
            this.onDestroy = onDestroy;
            this.maxFree = Math.Max(0, maxFree);
        }

        public int FreeCount => free.Count;
        public int CreatedCount { get; private set; }

        public T Get()
        {
            T item;
            if (free.Count > 0)
            {
                item = free.Pop();
                freeSet.Remove(item);
            }
            else
            {
                item = create();
                CreatedCount++;
            }
            onGet?.Invoke(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null || freeSet.Contains(item)) return;
            onRelease?.Invoke(item);
            if (free.Count >= maxFree) { onDestroy?.Invoke(item); return; }
            free.Push(item);
            freeSet.Add(item);
        }

        /// <summary>Destroys every pooled object (scene change, memory pressure).</summary>
        public void Clear()
        {
            while (free.Count > 0) onDestroy?.Invoke(free.Pop());
            freeSet.Clear();
        }
    }
}
