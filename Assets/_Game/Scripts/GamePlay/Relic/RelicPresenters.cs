using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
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
}
