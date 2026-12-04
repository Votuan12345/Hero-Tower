using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "Skin_", menuName = "HeroTower/Skin/Skin Data")]
    public class SkinDataSO : ScriptableObject
    {
        [Header("Identity")]
        public ClothesType clothesType = ClothesType.Original;

        [Header("Skin")]
        [Tooltip("Ten skin trong Spine, vi du: clothes/original, clothes/armor_1")]
        public string skinName;

        [Header("Hero")]
        [Tooltip("Hình item trên map khi hero dùng giáp này. Trống = giữ hình của prefab item.")]
        public Sprite mapSprite;
        [Tooltip("Prefab item trên map khi hero dùng giáp này. Trống = prefab item gốc. Phải có ItemEntity.")]
        public GameObject mapItemPrefab;
        [Tooltip("Anim chạy 1 lần khi nhặt (vd. mọc cánh). Trống = không chạy.")]
        public string equipAnimation;

        public string GetSkinNameOrDefault()
        {
            return string.IsNullOrWhiteSpace(skinName)
                ? GetDefaultSkinName(clothesType)
                : skinName;
        }

        public static string GetDefaultSkinName(ClothesType clothesType)
        {
            return clothesType switch
            {
                ClothesType.Armor => "clothes/armor_1",
                ClothesType.Armor_God => "clothes/armor_god",
                _ => "clothes/original"
            };
        }
    }
}
