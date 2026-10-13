using UnityEngine;

namespace GhostTrail
{
    public sealed class GhostPool
    {
        private readonly ObjectPool<GhostInstance> pool;
        private readonly GhostInstance[] activeRing;
        private int ringIndex;

        public GhostPool(GhostInstance prefab, Transform poolParent, int capacity)
        {
            pool = new ObjectPool<GhostInstance>(
                prefab: prefab,
                parent: poolParent,
                prewarm: capacity,
                onGet: null,
                onRelease: ghost => ghost.ForceStop(),
                onDestroy: ghost => ghost.ForceStop(),
                maxSize: capacity);

            activeRing = new GhostInstance[capacity];
        }

        public GhostInstance AcquireNext(out int slotIndex)
        {
            slotIndex = ringIndex;
            ringIndex = (ringIndex + 1) % activeRing.Length;

            GhostInstance evicted = activeRing[slotIndex];
            if (evicted != null)
                pool.Release(evicted); // onRelease callback automatically calls ForceStop()

            GhostInstance ghost = pool.Get();
            activeRing[slotIndex] = ghost;
            return ghost;
        }

        public void NotifyFadeComplete(int slotIndex, GhostInstance ghost)
        {
            if (activeRing[slotIndex] == ghost)
                activeRing[slotIndex] = null;

            pool.Release(ghost);
        }
    }
}