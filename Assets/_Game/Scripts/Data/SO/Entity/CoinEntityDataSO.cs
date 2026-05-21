using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "CoinEntity", menuName = "HeroTower/Entities/Coin")]
    public class CoinEntityDataSO : EntityDataSO
    {
        [MinValue(1)]
        public int coinValue = 1;
    }
}