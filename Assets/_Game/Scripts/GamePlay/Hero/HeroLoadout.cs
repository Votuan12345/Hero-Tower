using System.Collections.Generic;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Hero
{
    // Dịch đồ của item trên map (asset của hero mặc định) sang đồ của hero đang chọn.
    public sealed class HeroLoadout
    {
        public static HeroLoadout Identity { get; } = new(null, null, null, null, null, false);

        private readonly string _heroId;
        private readonly Dictionary<WeaponDataSO, WeaponDataSO> _weapons = new();
        private readonly Dictionary<SkinDataSO, SkinDataSO> _skins = new();
        private readonly WeaponDataSO _godWeapon;
        private readonly SkinDataSO _godSkin;
        private readonly bool _logMissing;
        private readonly HashSet<Object> _loggedMissing = new();

        private HeroLoadout(
            string heroId,
            IReadOnlyList<HeroWeaponPair> weapons,
            IReadOnlyList<HeroSkinPair> skins,
            WeaponDataSO godWeapon,
            SkinDataSO godSkin,
            bool logMissing)
        {
            _heroId = heroId;
            _godWeapon = godWeapon;
            _godSkin = godSkin;
            _logMissing = logMissing;

            if (weapons != null)
                foreach (var pair in weapons)
                    if (pair?.source != null && pair.hero != null) _weapons[pair.source] = pair.hero;

            if (skins != null)
                foreach (var pair in skins)
                    if (pair?.source != null && pair.hero != null) _skins[pair.source] = pair.hero;
        }

        // logMissing = false cho hero mặc định: đồ không có trong bảng của nó (vd. item God đặt trên map) vốn là đồ đúng.
        public static HeroLoadout From(HeroDataSO hero, bool logMissing = true) =>
            hero == null
                ? Identity
                : new HeroLoadout(hero.heroId ?? string.Empty, hero.weapons, hero.skins, hero.godWeapon, hero.godSkin, logMissing);

        public string HeroId => _heroId;

        public WeaponDataSO ResolveWeapon(WeaponDataSO source) => Resolve(_weapons, source);

        public SkinDataSO ResolveSkin(SkinDataSO source) => Resolve(_skins, source);

        public WeaponDataSO GodWeaponOr(WeaponDataSO current) => _godWeapon != null ? _godWeapon : current;

        public SkinDataSO GodSkinOr(SkinDataSO current) => _godSkin != null ? _godSkin : current;

        public Sprite ResolveMapSprite(ItemDataSO item)
        {
            if (item == null) return null;
            if (item.weaponData != null) return ResolveWeapon(item.weaponData)?.mapSprite;
            if (item.skinData != null) return ResolveSkin(item.skinData)?.mapSprite;
            return null;
        }

        // Null = spawn prefab gốc của item (kể cả khi prefab skin gán nhầm, thiếu ItemEntity).
        public GameObject ResolveMapItemPrefab(ItemDataSO item)
        {
            if (item == null) return null;

            GameObject prefab = null;
            if (item.weaponData != null) prefab = ResolveWeapon(item.weaponData)?.mapItemPrefab;
            else if (item.skinData != null) prefab = ResolveSkin(item.skinData)?.mapItemPrefab;

            return prefab != null && prefab.GetComponent<ItemEntity>() != null ? prefab : null;
        }

        private T Resolve<T>(Dictionary<T, T> table, T source) where T : Object
        {
            if (source == null) return null;
            if (table.TryGetValue(source, out var mapped)) return mapped;

            if (_logMissing && _loggedMissing.Add(source))
                GameLogger.LogWarning($"[HeroLoadout] '{_heroId}' thiếu đồ cho '{source.name}' → dùng đồ hero mặc định.");
            return source;
        }
    }
}
