using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Entities;
using HeroTower.Player;

namespace HeroTower.Relic
{
    public interface IRelicChoosePresenter
    {
        // false = không hiện được popup → RelicManager không khoá input / pause timer.
        bool Show(IReadOnlyList<RelicCardData> cards, RerollOption reroll, int coinCost, Action<int> onPick, Action onReroll);
        void Refresh(IReadOnlyList<RelicCardData> cards, RerollOption reroll);
        void Hide();
    }

    public interface IRelicIntroPresenter
    {
        bool CanPlay { get; }
        UniTask PlayAsync(PlayerController player, CancellationToken token);
    }

    public interface IRelicPowerFeedbackPresenter
    {
        UniTask PlayPlayerLossAsync(PlayerController player, int amount, CancellationToken ct);
        UniTask PlayEnemyLossAsync(EnemyEntity enemy, int amount, CancellationToken ct);
    }
}
