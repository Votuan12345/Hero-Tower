using UnityEngine;

namespace HeroTower.Booster
{
    [CreateAssetMenu(fileName = "DivineSword", menuName = "HeroTower/Booster/Divine Sword")]
    public class DivineSwordDataSO : BoosterDataSO
    {
        public const string ID = "divine_sword";
        public override string BoosterId => ID;

        [Header("Targeting Config")]
        [Tooltip("Thời gian tween indicator đến enemy.")]
        public float indicatorTweenDuration = 0.15f;
    }
}
