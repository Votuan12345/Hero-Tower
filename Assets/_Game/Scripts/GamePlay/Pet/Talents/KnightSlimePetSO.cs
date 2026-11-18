using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_KnightSlime", menuName = "HeroTower/Pet/Knight Slime")]
    public class KnightSlimePetSO : PetDataSO
    {
        [Min(0)] public int bonusPerKill = 1;
        public GameObject swallowOrbVfx;
        [Min(0f)] public float orbFlyDuration = 0.4f;

        public override PetTalent CreateTalent() => new KnightSlimeTalent(this);
    }

    public class KnightSlimeTalent : PetTalent, IPetKillRewardBonus
    {
        private readonly KnightSlimePetSO _data;

        public KnightSlimeTalent(KnightSlimePetSO data) : base(data) => _data = data;

        public int BonusPerKill => _data.bonusPerKill;
    }
}
