using System;

namespace HeroTower.Player
{
    [Flags]
    public enum PlayerInputLock
    {
        None = 0,
        Busy = 1 << 0,
        TimeUp = 1 << 1,
        LevelFlow = 1 << 2,
        Relic = 1 << 3,
        Booster = 1 << 4,
        Tutorial = 1 << 5,
    }

    public sealed class PlayerInputGate
    {
        public PlayerInputLock Locks { get; private set; }
        public bool IsOpen => Locks == PlayerInputLock.None;

        public bool IsLocked(PlayerInputLock reason) => (Locks & reason) != 0;

        public void Lock(PlayerInputLock reason) => Locks |= reason;

        public void Unlock(PlayerInputLock reason) => Locks &= ~reason;

        public void Set(PlayerInputLock reason, bool locked)
        {
            if (locked) Lock(reason);
            else Unlock(reason);
        }
    }
}
