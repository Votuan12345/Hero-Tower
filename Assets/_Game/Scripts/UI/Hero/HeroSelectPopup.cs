using System;
using System.Collections.Generic;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Hero;
using UnityEngine;

namespace HeroTower.UI
{
    public class HeroSelectPopup : PopupUI
    {
        [SerializeField] private HeroDatabaseSO database;
        [SerializeField] private RectTransform content;
        [SerializeField] private HeroItemView itemPrefab;

        private readonly List<HeroItemView> _items = new();

        private void OnEnable() => EventBus<HeroCollectionChangedEvent>.Subscribe(HandleCollectionChanged);

        protected override void OnDisable()
        {
            base.OnDisable();
            EventBus<HeroCollectionChangedEvent>.Unsubscribe(HandleCollectionChanged);
        }

        public override void Show(Action callback = null)
        {
            if (database == null)
            {
                Debug.LogWarning("[HeroSelectPopup] HeroDatabase chưa gán.");
                return;
            }

            Refresh();
            base.Show(callback);
        }

        private void HandleCollectionChanged(HeroCollectionChangedEvent evt) => Refresh();

        private void Refresh()
        {
            var dataManager = DataManager.Instance;
            if (database == null || dataManager == null) return;

            var collection = dataManager.HeroCollection;
            var equipped = database.FindOrDefault(collection.EquippedHeroId);
            var heroes = database.Heroes;

            for (int i = 0; i < heroes.Count; i++)
            {
                if (i >= _items.Count)
                    _items.Add(Instantiate(itemPrefab, content));

                var hero = heroes[i];
                var item = _items[i];
                item.gameObject.SetActive(hero != null);
                if (hero == null) continue;

                bool isDefault = hero == database.Default;
                item.Bind(hero, isDefault || collection.IsOwned(hero.heroId), hero == equipped, HandleEquip);
            }

            for (int i = heroes.Count; i < _items.Count; i++)
                _items[i].gameObject.SetActive(false);
        }

        private void HandleEquip(HeroDataSO hero)
        {
            if (hero == database.Default) DataManager.Instance.EquipDefaultHero();
            else DataManager.Instance.EquipHero(hero.heroId);
        }
    }
}
