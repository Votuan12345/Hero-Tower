namespace HeroTower.Player
{
    // Xuống vật cưỡi sau đòn, lên lại ở lần cất cánh (bắt đầu di chuyển) kế tiếp.
    public sealed class WeaponMountState
    {
        public bool Mounted { get; private set; } = true;

        public bool Dismount()
        {
            if (!Mounted) return false;
            Mounted = false;
            return true;
        }

        public bool OnTakeOff()
        {
            if (Mounted) return false;
            Mounted = true;
            return true;
        }

        public bool Reset() => OnTakeOff();
    }
}
