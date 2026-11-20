using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_IceScorpion", menuName = "HeroTower/Pet/Ice Scorpion")]
    public class IceScorpionPetSO : PetDataSO
    {
        public EnemyRangedAttackConfig shot = new();

        public override PetTalent CreateTalent() => new IceScorpionTalent(this);
    }
}
