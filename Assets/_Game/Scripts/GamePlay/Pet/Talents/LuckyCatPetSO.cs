using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_LuckyCat", menuName = "HeroTower/Pet/Lucky Cat")]
    public class LuckyCatPetSO : PetDataSO
    {
        public override PetTalent CreateTalent() => new LuckyCatTalent(this);
    }
}
