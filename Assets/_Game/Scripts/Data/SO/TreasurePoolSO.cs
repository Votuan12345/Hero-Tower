using System.Collections.Generic;
using HeroTower.Entities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.UI
{
    [CreateAssetMenu(fileName = "TreasurePool", menuName = "HeroTower/UI/Treasure Pool")]
    public class TreasurePoolSO : ScriptableObject
    {
        [ListDrawerSettings(ShowIndexLabels = true)]
        [RequiredListLength(9)]
        [SerializeField] private List<TreasurePrize> prizes = new();
        [SerializeField] private CoinEntityDataSO coinEntityDataSo;
        [SerializeField] private Sprite chestClosed;
        [SerializeField] private Sprite chestOpen;
        
        public List<TreasurePrize> PickRandom9()
        {
            var result = new List<TreasurePrize>(9);
            if (prizes.Count == 0)
            {
                GameLogger.LogWarning("[TreasurePool] Pool is empty!");
                return result;
            }

            // Fisher-Yates shuffle on a copy
            var pool = new List<TreasurePrize>(prizes);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            for (int i = 0; i < 9; i++)
                result.Add(pool[i % pool.Count]);

            return result;
        }
        
        public Sprite CoinSprite => coinEntityDataSo != null && coinEntityDataSo.icon != null ? coinEntityDataSo.icon : null;
        public Sprite ChestClosed => chestClosed;
        public Sprite ChestOpen => chestOpen;
    }
}