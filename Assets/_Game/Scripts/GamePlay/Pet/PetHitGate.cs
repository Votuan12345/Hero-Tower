using System;

namespace HeroTower.Pet
{
    // Hiệu ứng của một lần diễn anim chạy đúng 1 lần: lúc event hit, hết fallback, hoặc lúc anim kết thúc mà chưa chạy.
    public sealed class PetHitGate
    {
        private readonly Action _hit;

        public PetHitGate(Action hit) => _hit = hit;

        public bool HasFired { get; private set; }

        public void Trigger()
        {
            if (HasFired) return;

            HasFired = true;
            try
            {
                _hit?.Invoke();
            }
            catch (Exception e)
            {
                // Thường chạy trong Spine Event dispatch: để lọt exception sẽ làm skeleton ngừng phát Complete/End.
                UnityEngine.Debug.LogException(e);
            }
        }

        public void Finish(bool cancelled)
        {
            if (!cancelled)
                Trigger();
        }
    }
}
