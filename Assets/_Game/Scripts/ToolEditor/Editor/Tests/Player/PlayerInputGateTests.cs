using HeroTower.Player;
using NUnit.Framework;

namespace HeroTower.Tests.PlayerInput
{
    public class PlayerInputGateTests
    {
        [Test]
        public void NewGate_IsOpen()
        {
            var gate = new PlayerInputGate();
            Assert.IsTrue(gate.IsOpen);
            Assert.AreEqual(PlayerInputLock.None, gate.Locks);
        }

        [Test]
        public void Lock_ClosesGate()
        {
            var gate = new PlayerInputGate();
            gate.Lock(PlayerInputLock.Busy);
            Assert.IsFalse(gate.IsOpen);
            Assert.IsTrue(gate.IsLocked(PlayerInputLock.Busy));
        }

        [Test]
        public void Reasons_AreIndependent()
        {
            var gate = new PlayerInputGate();
            gate.Lock(PlayerInputLock.Busy);
            gate.Lock(PlayerInputLock.TimeUp);

            gate.Unlock(PlayerInputLock.Busy);
            Assert.IsFalse(gate.IsOpen);
            Assert.IsFalse(gate.IsLocked(PlayerInputLock.Busy));
            Assert.IsTrue(gate.IsLocked(PlayerInputLock.TimeUp));

            gate.Unlock(PlayerInputLock.TimeUp);
            Assert.IsTrue(gate.IsOpen);
        }

        [Test]
        public void Set_LocksAndUnlocks()
        {
            var gate = new PlayerInputGate();
            gate.Set(PlayerInputLock.Relic, true);
            Assert.IsTrue(gate.IsLocked(PlayerInputLock.Relic));
            gate.Set(PlayerInputLock.Relic, false);
            Assert.IsTrue(gate.IsOpen);
        }

        [Test]
        public void Unlock_NotLockedReason_KeepsOtherLocks()
        {
            var gate = new PlayerInputGate();
            gate.Lock(PlayerInputLock.Tutorial);
            gate.Unlock(PlayerInputLock.Booster);
            Assert.AreEqual(PlayerInputLock.Tutorial, gate.Locks);
        }

        [Test]
        public void LockSameReasonTwice_SingleUnlockOpens()
        {
            var gate = new PlayerInputGate();
            gate.Lock(PlayerInputLock.LevelFlow);
            gate.Lock(PlayerInputLock.LevelFlow);
            gate.Unlock(PlayerInputLock.LevelFlow);
            Assert.IsTrue(gate.IsOpen);
        }
    }
}
