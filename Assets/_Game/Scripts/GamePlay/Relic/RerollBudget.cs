namespace HeroTower.Relic
{
    public enum RerollOption
    {
        None,
        Coin,
        CoinFallbackAd,
        Ad
    }

    // Budget theo Run (spec §7.3): 1 lượt Coin + maxAdRerolls lượt Rewarded Ads.
    public class RerollBudget
    {
        private readonly int _maxAdRerolls;
        private readonly CoinFallbackAdMode _mode;
        private bool _coinUsed;
        private int _adUsed;

        public RerollBudget(int coinCost, int maxAdRerolls, CoinFallbackAdMode mode)
        {
            CoinCost = coinCost;
            _maxAdRerolls = maxAdRerolls;
            _mode = mode;
        }

        public int CoinCost { get; }

        private bool HasAdLeft => _adUsed < _maxAdRerolls;

        public RerollOption GetNextOption(int currentCoins)
        {
            if (!_coinUsed)
            {
                if (currentCoins >= CoinCost)
                    return RerollOption.Coin;

                if (_mode == CoinFallbackAdMode.ConsumesAdSlot && !HasAdLeft)
                    return RerollOption.None;

                return RerollOption.CoinFallbackAd;
            }

            return HasAdLeft ? RerollOption.Ad : RerollOption.None;
        }

        public void Consume(RerollOption option)
        {
            switch (option)
            {
                case RerollOption.Coin:
                    _coinUsed = true;
                    break;
                case RerollOption.CoinFallbackAd:
                    if (_mode == CoinFallbackAdMode.ReplacesCoinSlot) _coinUsed = true;
                    else _adUsed++;
                    break;
                case RerollOption.Ad:
                    _adUsed++;
                    break;
            }
        }

        public void Reset()
        {
            _coinUsed = false;
            _adUsed = 0;
        }
    }
}
