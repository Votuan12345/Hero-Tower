using System;
using System.Collections.Generic;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Pet;
using UnityEngine;

namespace HeroTower.UI
{
    public class PetSelectPopup : PopupUI
    {
        [SerializeField] private PetDatabaseSO database;
        [SerializeField] private RectTransform content;
        [SerializeField] private PetItemView itemPrefab;

        private readonly List<PetItemView> _items = new();

        private void OnEnable() => EventBus<PetCollectionChangedEvent>.Subscribe(HandleCollectionChanged);

        protected override void OnDisable()
        {
            base.OnDisable();
            EventBus<PetCollectionChangedEvent>.Unsubscribe(HandleCollectionChanged);
        }

        public override void Show(Action callback = null)
        {
            if (database == null)
            {
                Debug.LogWarning("[PetSelectPopup] PetDatabase chưa gán.");
                return;
            }

            Refresh();
            base.Show(callback);
        }

        private void HandleCollectionChanged(PetCollectionChangedEvent evt) => Refresh();

        private void Refresh()
        {
            var dataManager = DataManager.Instance;
            if (database == null || dataManager == null) return;

            var collection = dataManager.PetCollection;
            var pets = database.Pets;

            for (int i = 0; i < pets.Count; i++)
            {
                if (i >= _items.Count)
                    _items.Add(Instantiate(itemPrefab, content));

                var pet = pets[i];
                var item = _items[i];
                item.gameObject.SetActive(pet != null);
                if (pet == null) continue;

                item.Bind(pet, collection.IsOwned(pet.petId), collection.EquippedPetId == pet.petId,
                    p => DataManager.Instance.EquipPet(p.petId),
                    () => DataManager.Instance.UnequipPet());
            }

            for (int i = pets.Count; i < _items.Count; i++)
                _items[i].gameObject.SetActive(false);
        }
    }
}
