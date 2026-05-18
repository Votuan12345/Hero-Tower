using UnityEngine;

namespace HeroTower.Booster
{
    [CreateAssetMenu(fileName = "GodGuides", menuName = "HeroTower/Booster/God Guides")]
    public class GodGuidesDataSO : BoosterDataSO
    {
        public const string ID = "god_guides";
        public override string BoosterId => ID;

        [Header("Arrow Config")]
        public float arrowSpacing = 4.5f;

        public int minArrows = 3;

        public int maxArrows = 30;

        public float flowSpeed = 0.3f;

        public float arrowScale = 1f;
    }
}
