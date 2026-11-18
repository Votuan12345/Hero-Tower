using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_MushroomBuddy", menuName = "HeroTower/Pet/Mushroom Buddy")]
    public class MushroomBuddyPetSO : PetDataSO
    {
        public override PetTalent CreateTalent() => new MushroomBuddyTalent(this);
    }
}
