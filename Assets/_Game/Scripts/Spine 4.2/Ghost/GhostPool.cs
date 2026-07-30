using UnityEngine;

namespace GhostTrail
{
    /// <summary>
    /// Wraps the project's generic <c>ObjectPool&lt;GhostInstance&gt;</c> (the existing pooling
    /// implementation—without duplicating pooling logic) into a specialized pool with a strict
    /// active-capacity limit for the Ghost Trail system.
    ///
    /// ==== WHY NOT USE ObjectPool&lt;T&gt;.Get() / Release() DIRECTLY ====
    /// ObjectPool&lt;T&gt; only limits the number of INACTIVE objects waiting in the pool (via
    /// maxSize). It does NOT limit the number of ACTIVE objects at the same time. Whenever the
    /// inactive queue is empty, Get() simply calls CreateNew().
    ///
    /// If the character dashes continuously with a spawnInterval smaller than fadeTime (a very
    /// common case—for example, spawnInterval = 0.05s and fadeTime = 0.35s, resulting in roughly
    /// seven active ghosts at once), and the dash lasts long enough, new Get() requests may arrive
    /// before any existing Ghost has been released. In that case, the pool would silently
    /// Instantiate() more objects indefinitely, violating the core requirements of "no continuous
    /// Instantiate/Destroy" and "Ghosts must always be reused".
    ///
    /// The solution is for GhostPool to manage its own fixed-size "ring" array, whose capacity
    /// matches the maximum number of active Ghosts (the same circular-index technique used by
    /// Esoteric's original SkeletonGhost implementation). When the next slot in the ring already
    /// contains an active Ghost that is still fading, that Ghost is INTERRUPTED (ForceStop) and
    /// returned to the pool BEFORE a new Ghost is acquired. This guarantees that the total number
    /// of active Ghosts never exceeds the configured capacity, and that <c>pool.Get()</c> always
    /// finds an inactive object ready for reuse (meaning CreateNew() is never called after the
    /// initial prewarm phase).
    ///
    /// Trade-off: if a dash lasts too long and spawnInterval is much smaller than fadeTime, the
    /// oldest Ghost will disappear abruptly instead of finishing its fade smoothly. This is an
    /// intentional trade-off to enforce a hard performance cap on mobile devices. The effect can
    /// be reduced by increasing maxGhosts or using a larger spawnInterval in the Inspector.
    /// </summary>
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

        /// <summary>
        /// Returns a GhostInstance ready to be spawned. If the ring is already full, the OLDEST
        /// Ghost occupying that slot is immediately reclaimed. The returned
        /// <paramref name="slotIndex"/> must be passed back to <see cref="NotifyFadeComplete"/>
        /// when the Ghost finishes fading naturally.
        /// </summary>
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

        /// <summary>
        /// Called by GhostInstance when its fade completes NATURALLY (i.e. it was not interrupted
        /// by an eviction). The slot is cleared only if it still references this exact instance,
        /// preventing a race where the slot has already been reused by AcquireNext() for another
        /// Ghost.
        /// </summary>
        public void NotifyFadeComplete(int slotIndex, GhostInstance ghost)
        {
            if (activeRing[slotIndex] == ghost)
                activeRing[slotIndex] = null;

            pool.Release(ghost);
        }
    }
}