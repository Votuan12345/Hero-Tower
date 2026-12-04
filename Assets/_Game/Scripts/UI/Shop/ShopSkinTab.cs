using System;
using System.Collections.Generic;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Hero;
using HeroTower.Shop;
using UnityEngine;

namespace HeroTower.UI
{
    public class ShopSkinTab : MonoBehaviour
    {
        [SerializeField] private List<ShopSkinCardView> cards = new();

        private Action _onNotEnoughCoins;

        public void SetNotEnoughCoinsHandler(Action handler) => _onNotEnoughCoins = handler;

        private void OnEnable()
        {
            EventBus<HeroCollectionChangedEvent>.Subscribe(HandleCollectionChanged);
            Refresh();
        }

        private void OnDisable() => EventBus<HeroCollectionChangedEvent>.Unsubscribe(HandleCollectionChanged);

        private void HandleCollectionChanged(HeroCollectionChangedEvent evt) => Refresh();

        private void Refresh()
        {
            var dataManager = DataManager.Instance;
            if (dataManager == null) return;

            var collection = dataManager.HeroCollection;
            var config = GetConfig();

            foreach (var card in cards)
            {
                if (card == null) continue;
                var hero = card.Hero;
                card.gameObject.SetActive(hero != null);
                if (hero == null) continue;

                var state = GetState(hero);
                HeroShopEntry entry = null;
                var hasEntry = config != null && config.TryGetByHeroId(hero.heroId, out entry);
                var isCoin = hasEntry && entry.kind == PetPriceKind.Coin;
                var canBuy = hasEntry && (isCoin || !string.IsNullOrEmpty(entry.productId));
                card.Bind(state, hasEntry ? GetPriceLabel(entry) : null, isCoin, canBuy, HandleAction);
            }
        }

        private static PetCardState GetState(HeroDataSO hero)
        {
            var collection = DataManager.Instance.HeroCollection;
            return PetShopLogic.GetCardState(collection.IsOwned(hero.heroId), collection.EquippedHeroId == hero.heroId);
        }

        private static HeroShopConfigSO GetConfig() => IAPManager.Instance != null ? IAPManager.Instance.HeroShopConfig : null;

        private static string GetPriceLabel(HeroShopEntry entry)
        {
            if (entry.kind == PetPriceKind.Coin) return entry.coinPrice.ToString("N0");

            var price = IAPManager.Instance != null && !string.IsNullOrEmpty(entry.productId)
                ? IAPManager.Instance.GetLocalizedPrice(entry.productId)
                : string.Empty;
            return string.IsNullOrEmpty(price) ? entry.fallbackPrice : price;
        }

        private void HandleAction(HeroDataSO hero)
        {
            var dataManager = DataManager.Instance;
            if (dataManager == null || hero == null) return;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);

            switch (GetState(hero))
            {
                case PetCardState.Equip:
                    dataManager.EquipHero(hero.heroId);
                    break;
                case PetCardState.Equipped:
                    dataManager.EquipDefaultHero();
                    break;
                default:
                    Buy(hero);
                    break;
            }
        }

        private void Buy(HeroDataSO hero)
        {
            var config = GetConfig();
            if (config == null || !config.TryGetByHeroId(hero.heroId, out var entry)) return;

            if (entry.kind == PetPriceKind.Iap)
            {
                if (!string.IsNullOrEmpty(entry.productId))
                    IAPManager.Instance?.BuyPack(entry.productId);
                return;
            }

            if (!DataManager.Instance.TryBuyHeroWithCoins(entry))
            {
                _onNotEnoughCoins?.Invoke();
                return;
            }

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxBuy);
        }
    }
}
