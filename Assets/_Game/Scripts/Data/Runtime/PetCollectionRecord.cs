using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Pet
{
    [Serializable]
    public class PetCollectionRecord
    {
        [SerializeField] private List<string> ownedPetIds = new();
        [SerializeField] private string equippedPetId = string.Empty;

        public IReadOnlyList<string> OwnedPetIds => Owned;
        public string EquippedPetId => equippedPetId ?? string.Empty;

        private List<string> Owned => ownedPetIds ??= new List<string>();

        public bool IsOwned(string petId) => !string.IsNullOrEmpty(petId) && Owned.Contains(petId);

        public bool Unlock(string petId)
        {
            if (string.IsNullOrEmpty(petId) || IsOwned(petId))
                return false;

            Owned.Add(petId);
            return true;
        }

        public bool Equip(string petId)
        {
            if (!IsOwned(petId) || EquippedPetId == petId)
                return false;

            equippedPetId = petId;
            return true;
        }

        public void ClearDebug()
        {
            Owned.Clear();
            equippedPetId = string.Empty;
        }

        public bool Unequip()
        {
            if (string.IsNullOrEmpty(equippedPetId))
                return false;

            equippedPetId = string.Empty;
            return true;
        }
    }
}
