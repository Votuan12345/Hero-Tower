using System.Collections.Generic;
using HeroTower.Entities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.UI
{
    public enum TreasureDrawTier { Free, RewardedAd }
    public enum TreasureDrawDirective { Normal, ForceBooster, ForceCoin }

    public class TreasureDrawPool
    {
        public readonly List<TreasurePrize> Boosters;
        public readonly List<TreasurePrize> Coins;

        public TreasureDrawPool(List<TreasurePrize> boosters, List<TreasurePrize> coins)
        {
            Boosters = boosters;
            Coins = coins;
        }

        public bool HasAnyBooster => Boosters.Count > 0;
    }

    [CreateAssetMenu(fileName = "TreasurePool", menuName = "HeroTower/UI/Treasure Pool")]
    public class TreasurePoolSO : ScriptableObject
    {
        [ListDrawerSettings(ShowIndexLabels = true)]
        [RequiredListLength(9)]
        [SerializeField] private List<TreasurePrize> prizes = new();
        [SerializeField] private CoinEntityDataSO coinEntityDataSo;

        [Header("Booster Odds (0-100, tỉ lệ % thực nhận Booster mỗi lượt mở)")]
        [SerializeField, Range(0, 100)] private int freeTierBoosterPercent = 10;
        [SerializeField, Range(0, 100)] private int rewardedAdTierBoosterPercent = 40;

        private const int BoosterSlotCount = 2;

        /// <summary>
        /// Builds the per-popup draw deck: đúng BoosterSlotCount (2) Booster slot, chọn NGẪU NHIÊN
        /// trong số các Booster đã unlock (không còn lấy cứng 2 phần tử đầu danh sách nữa) + toàn bộ
        /// Coin entries, PAD thêm coin ngẫu nhiên (lấy lại từ coinEntries, cho phép trùng) nếu deck
        /// bị thiếu so với tổng số ô (prizes.Count) — tránh crash khi số Booster entries trong SO
        /// nhiều hơn 2 (chỉ 2 lọt vào deck, phần coin còn lại không đủ lấp 9 ô).
        /// </summary>
        public TreasureDrawPool BuildDrawPool()
        {
            int currentLevel = DataManager.Instance?.PlayerData.CurrentLevelId ?? 0;

            var boosterEntries = new List<TreasurePrize>();
            var coinEntries = new List<TreasurePrize>();
            foreach (var p in prizes)
            {
                if (p.IsBooster) boosterEntries.Add(p);
                else coinEntries.Add(p);
            }

            if (boosterEntries.Count < BoosterSlotCount)
                GameLogger.LogWarning($"[TreasurePool] Expected at least {BoosterSlotCount} Booster entries in prizes, found {boosterEntries.Count}.");

            var unlockedBoosters = new List<TreasurePrize>();
            foreach (var b in boosterEntries)
                if (b.IsAvailableAt(currentLevel))
                    unlockedBoosters.Add(b);

            var boosters = new List<TreasurePrize>();
            if (unlockedBoosters.Count >= BoosterSlotCount)
            {
                var pickPool = new List<TreasurePrize>(unlockedBoosters);
                for (int i = 0; i < BoosterSlotCount; i++)
                {
                    var idx = Random.Range(0, pickPool.Count);
                    boosters.Add(pickPool[idx]);
                    pickPool.RemoveAt(idx);
                }
            }
            else if (unlockedBoosters.Count == 1)
            {
                boosters.Add(unlockedBoosters[0]);
                boosters.Add(unlockedBoosters[0]); // same booster can drop twice
            }
            // 0 unlocked -> boosters stays empty, popup falls back to coin-only

            var coins = new List<TreasurePrize>(coinEntries);

            var requiredTotal = prizes.Count;
            var shortfall = requiredTotal - (boosters.Count + coins.Count);
            if (shortfall > 0)
            {
                if (coinEntries.Count == 0)
                {
                    GameLogger.LogError("[TreasurePool] No Coin entries available to pad prize deck shortfall.");
                }
                else
                {
                    for (int i = 0; i < shortfall; i++)
                        coins.Add(coinEntries[Random.Range(0, coinEntries.Count)]);
                }
            }

            return new TreasureDrawPool(boosters, coins);
        }

        /// <summary>
        /// Weighted draw without replacement from the given pool. Mutates the pool.
        /// Tỉ lệ Booster là % TUYỆT ĐỐI theo tier, chỉ áp dụng khi cả Booster lẫn Coin còn trong pool.
        /// </summary>
        public TreasurePrize DrawPrize(TreasureDrawPool pool, TreasureDrawTier tier, TreasureDrawDirective directive)
        {
            bool hasBooster = pool.Boosters.Count > 0;
            bool hasCoin = pool.Coins.Count > 0;

            bool pickBooster;
            if (directive == TreasureDrawDirective.ForceBooster && hasBooster) pickBooster = true;
            else if (directive == TreasureDrawDirective.ForceCoin && hasCoin) pickBooster = false;
            else if (!hasBooster) pickBooster = false;
            else if (!hasCoin) pickBooster = true;
            else
            {
                var boosterPercent = tier == TreasureDrawTier.Free ? freeTierBoosterPercent : rewardedAdTierBoosterPercent;
                pickBooster = Random.Range(0, 100) < boosterPercent;
            }

            if (pickBooster)
            {
                var idx = Random.Range(0, pool.Boosters.Count);
                var prize = pool.Boosters[idx];
                pool.Boosters.RemoveAt(idx);
                return prize;
            }
            else
            {
                var idx = Random.Range(0, pool.Coins.Count);
                var prize = pool.Coins[idx];
                pool.Coins.RemoveAt(idx);
                return prize;
            }
        }

        public Sprite CoinSprite => coinEntityDataSo != null && coinEntityDataSo.icon != null ? coinEntityDataSo.icon : null;
    }
}