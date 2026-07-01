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
