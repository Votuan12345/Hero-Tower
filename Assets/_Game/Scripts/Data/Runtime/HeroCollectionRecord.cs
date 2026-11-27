using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Hero
{
    // EquippedHeroId rỗng = hero mặc định (luôn sở hữu, không nằm trong danh sách).
    [Serializable]
    public class HeroCollectionRecord
    {
        [SerializeField] private List<string> ownedHeroIds = new();
        [SerializeField] private string equippedHeroId = string.Empty;

        public IReadOnlyList<string> OwnedHeroIds => Owned;
        public string EquippedHeroId => equippedHeroId ?? string.Empty;

        private List<string> Owned => ownedHeroIds ??= new List<string>();

        public bool IsOwned(string heroId) => !string.IsNullOrEmpty(heroId) && Owned.Contains(heroId);

        public bool Unlock(string heroId)
        {
            if (string.IsNullOrEmpty(heroId) || IsOwned(heroId))
                return false;

            Owned.Add(heroId);
            return true;
        }

        public bool Equip(string heroId)
        {
            if (!IsOwned(heroId) || EquippedHeroId == heroId)
                return false;

            equippedHeroId = heroId;
            return true;
        }

        public bool UseDefault()
        {
            if (string.IsNullOrEmpty(equippedHeroId))
                return false;

            equippedHeroId = string.Empty;
            return true;
        }

        public void ClearDebug()
        {
            Owned.Clear();
            equippedHeroId = string.Empty;
        }
    }
}
