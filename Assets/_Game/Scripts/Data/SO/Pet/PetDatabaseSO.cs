using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "PetDatabase", menuName = "HeroTower/Pet/Pet Database")]
    public class PetDatabaseSO : ScriptableObject
    {
        [SerializeField] private List<PetDataSO> pets = new();

        public IReadOnlyList<PetDataSO> Pets => pets;

        public PetDataSO Find(string petId)
        {
            if (string.IsNullOrEmpty(petId))
                return null;

            foreach (var pet in pets)
            {
                if (pet != null && pet.petId == petId)
                    return pet;
            }

            return null;
        }
    }
}
