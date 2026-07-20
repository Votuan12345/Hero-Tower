using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Level
{
    [CreateAssetMenu(fileName = "TimeUpAmbushDatabase", menuName = "HeroTower/Level/TimeUp Ambush Database")]
    public class TimeUpAmbushDatabaseSO : ScriptableObject
    {
        [System.Serializable]
        public class Entry
        {
            public EnemyTheme theme;
            public EnemyDataSO tier1Enemy;
        }

        [SerializeField] private List<Entry> entries = new();

        public EnemyDataSO GetTier1Enemy(EnemyTheme theme)
        {
            foreach (var entry in entries)
            {
                if (entry != null && entry.theme == theme)
                    return entry.tier1Enemy;
            }

            return null;
        }
    }
}