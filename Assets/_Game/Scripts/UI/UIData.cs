using System.Collections.Generic;
using HeroTower.Entities;

namespace HeroTower.UI
{
    public struct WinData
    {
        public int LevelId;
        public int CoinEarned;
    }

    public struct TreasureData
    {
        public List<ItemDataSO> UnlockedItems;
    }
}