using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;

namespace HeroTower.Level
{
    // Lý do khoá là cờ, không đếm: nhiều finally gọi Unlock khi chưa Lock → Unlock lặp phải vô hại.
    public sealed class GameplayHudGate
    {
        private const HudLockReason HudInputMask =
            HudLockReason.LevelLoading | HudLockReason.PreGameplay | HudLockReason.Tutorial | HudLockReason.LevelEnd;
        private const HudLockReason RelicTabMask = HudLockReason.GameplayNotReady;
        private const HudLockReason BoosterBarMask = HudLockReason.TimeUp | HudLockReason.RelicSword;

        private HudLockReason _locks;
        private bool _swordAvailable = true;
        private bool _godBlessingAvailable = true;
        private IGameplayHudPresenter _presenter;

        public HudLockReason ActiveLocks => _locks;
        public GameplayHudState State { get; private set; } = GameplayHudState.AllOpen;

        public void Lock(HudLockReason reasons)
        {
            _locks |= reasons;
            Refresh();
        }

        public void Unlock(HudLockReason reasons)
        {
            _locks &= ~reasons;
            Refresh();
        }

        public void ResetAll()
        {
            _locks = HudLockReason.None;
            _swordAvailable = true;
            _godBlessingAvailable = true;
            Refresh();
        }

        public void SetBoosterAvailability(bool sword, bool godBlessing)
        {
            _swordAvailable = sword;
            _godBlessingAvailable = godBlessing;
            Refresh();
        }

        public void SetPresenter(IGameplayHudPresenter presenter) => _presenter = presenter;

        public void ClearPresenter(IGameplayHudPresenter presenter)
        {
            if (_presenter == presenter)
                _presenter = null;
        }

        public void ShowHiddenLayout() => _presenter?.ShowHiddenLayout();

        public void ShowIntroLayout() => _presenter?.ShowIntroLayout();

        public UniTask ShowGameplayLayoutAsync(bool animate, CancellationToken token) =>
            _presenter?.ShowGameplayLayoutAsync(animate, token) ?? UniTask.CompletedTask;

        private void Refresh()
        {
            var next = new GameplayHudState(
                (_locks & HudInputMask) == 0,
                (_locks & RelicTabMask) == 0,
                (_locks & BoosterBarMask) == 0,
                _swordAvailable,
                _godBlessingAvailable);

            if (next.Equals(State))
                return;

            State = next;
            EventBus<GameplayHudStateChangedEvent>.Raise(new GameplayHudStateChangedEvent { State = next });
        }
    }
}
