using System;
using System.Collections.Generic;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Pet;
using HeroTower.Shop;
using UnityEngine;

namespace HeroTower.UI
{
    public class ShopPetTab : MonoBehaviour
    {
        [SerializeField] private PetDatabaseSO database;
        [Tooltip("Thứ tự thẻ = thứ tự pet trong PetDatabase")]
        [SerializeField] private List<ShopPetCardView> cards = new();
        [SerializeField] private PetInfoPopup infoPopup;

        private Action _onNotEnoughCoins;

        public void SetNotEnoughCoinsHandler(Action handler) => _onNotEnoughCoins = handler;

        private void OnEnable()
        {
            EventBus<PetCollectionChangedEvent>.Subscribe(HandleCollectionChanged);
            Refresh();
        }

        private void OnDisable() => EventBus<PetCollectionChangedEvent>.Unsubscribe(HandleCollectionChanged);

        private void HandleCollectionChanged(PetCollectionChangedEvent evt) => Refresh();

        private void Refresh()
        {
            var dataManager = DataManager.Instance;
            if (database == null || dataManager == null) return;

            var collection = dataManager.PetCollection;
            var config = GetConfig();
            var pets = database.Pets;

            for (int i = 0; i < cards.Count; i++)
            {
                var pet = i < pets.Count ? pets[i] : null;
                var card = cards[i];
                card.gameObject.SetActive(pet != null);
                if (pet == null) continue;

                var state = PetShopLogic.GetCardState(collection.IsOwned(pet.petId), collection.EquippedPetId == pet.petId);
                PetShopEntry entry = null;
                var hasEntry = config != null && config.TryGetByPetId(pet.petId, out entry);
                card.Bind(pet, state, hasEntry ? GetPriceLabel(entry) : null, hasEntry && entry.kind == PetPriceKind.Coin,
                    HandleAction, HandleInfo);
            }
        }

        private static PetShopConfigSO GetConfig() => IAPManager.Instance != null ? IAPManager.Instance.PetShopConfig : null;

        private static string GetPriceLabel(PetShopEntry entry)
        {
            if (entry.kind == PetPriceKind.Coin) return entry.coinPrice.ToString("N0");

            var price = IAPManager.Instance != null ? IAPManager.Instance.GetLocalizedPrice(entry.productId) : string.Empty;
            return string.IsNullOrEmpty(price) ? entry.fallbackPrice : price;
        }

        private void HandleAction(PetDataSO pet)
        {
            var dataManager = DataManager.Instance;
            if (dataManager == null) return;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);

            var collection = dataManager.PetCollection;
            switch (PetShopLogic.GetCardState(collection.IsOwned(pet.petId), collection.EquippedPetId == pet.petId))
            {
                case PetCardState.Equip:
                    dataManager.EquipPet(pet.petId);
                    break;
                case PetCardState.Equipped:
                    dataManager.UnequipPet();
                    break;
                default:
                    Buy(pet);
                    break;
            }
        }

        private void Buy(PetDataSO pet)
        {
            var config = GetConfig();
            if (config == null || !config.TryGetByPetId(pet.petId, out var entry)) return;

            if (entry.kind == PetPriceKind.Iap)
            {
                IAPManager.Instance?.BuyPack(entry.productId);
                return;
            }

            if (!DataManager.Instance.TryBuyPetWithCoins(entry))
            {
                _onNotEnoughCoins?.Invoke();
                return;
            }

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxBuy);
        }

        public void CloseInfo()
        {
            if (infoPopup != null) infoPopup.Hide();
        }

        private void HandleInfo(ShopPetCardView card)
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            if (infoPopup != null) infoPopup.Show(card.Pet, (RectTransform)card.transform, card.InfoAnchor);
        }
    }
}
