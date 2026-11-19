using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Hero
{
    [CreateAssetMenu(fileName = "HeroDatabase", menuName = "HeroTower/Hero/Hero Database")]
    public class HeroDatabaseSO : ScriptableObject
    {
        [SerializeField] private List<HeroDataSO> heroes = new();
        [SerializeField] private HeroDataSO defaultHero;

        public IReadOnlyList<HeroDataSO> Heroes => heroes;
        public HeroDataSO Default => defaultHero;

        public HeroDataSO FindOrDefault(string heroId)
        {
            if (string.IsNullOrEmpty(heroId))
                return defaultHero;

            foreach (var hero in heroes)
            {
                if (hero != null && hero.heroId == heroId)
                    return hero;
            }

            return defaultHero;
        }
    }
}
