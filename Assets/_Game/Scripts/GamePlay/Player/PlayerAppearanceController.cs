using System.Collections.Generic;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Shared;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Player
{
    public class PlayerAppearanceController : MonoBehaviour
    {
        [SerializeField] private SkeletonAnimation skeletonAnimation;
        [SerializeField] private List<SpriteRenderer> arrowSpriteRenderers;
        
        private ClothesType _currentClothes = ClothesType.Original;
        private WeaponType  _currentWeapon  = WeaponType.Unarmed;
        private WeaponTier  _currentTier    = WeaponTier.Tier1;
        private string      _currentWeaponSkinName;
        private bool        _isGodBlessing;

        private const string SkinClothesOriginal = "clothes/original";
        private const string SkinClothesArmor    = "clothes/armor_1";
        private const string SkinWeaponUnarmed   = "weapon/unarmed";

        public void Initialize()
        {
            _currentClothes = ClothesType.Original;
            _currentWeapon  = WeaponType.Unarmed;
            _currentTier    = WeaponTier.Tier1;
            _currentWeaponSkinName = SkinWeaponUnarmed;
            _isGodBlessing  = false;
            RebuildSkin();
        }

        public void SetWeapon(WeaponDataSO weaponData)
        {
            _currentWeapon = weaponData?.weaponType ?? WeaponType.Unarmed;
            _currentTier   = weaponData?.tier ?? WeaponTier.Tier1;
            _currentWeaponSkinName = !string.IsNullOrWhiteSpace(weaponData?.skinName)
                ? weaponData.skinName
                : SkinWeaponUnarmed;

            if (weaponData != null && weaponData.arrowSprite != null && arrowSpriteRenderers != null)
            {
                foreach (var arrowSpriteRenderer in arrowSpriteRenderers)
                {
                    if(arrowSpriteRenderer == null) continue;
                    arrowSpriteRenderer.sprite = weaponData.arrowSprite;
                }
            }
            
            RebuildSkin();
        }

        public void SetClothes(ClothesType clothes)
        {
            if (_isGodBlessing) return;
            _currentClothes = clothes;
            RebuildSkin();
        }

        public void SetGodBlessing(bool active)
        {
            _isGodBlessing = active;
            RebuildSkin();
        }

        private void RebuildSkin()
        {
            var skeleton = skeletonAnimation.Skeleton;
            var skin     = new Skin("runtime_combo");

            string clothesName = (_isGodBlessing || _currentClothes == ClothesType.Armor)
                ? SkinClothesArmor
                : SkinClothesOriginal;
            
            string weaponName = string.IsNullOrWhiteSpace(_currentWeaponSkinName)
                ? SkinWeaponUnarmed
                : _currentWeaponSkinName;
            
            TryAddSkin(skeleton, skin, clothesName);
            TryAddSkin(skeleton, skin, weaponName);

            skeleton.SetSkin(skin);
            skeleton.SetSlotsToSetupPose();
        }

        private static void TryAddSkin(Skeleton skeleton, Skin target, string skinName)
        {
            var skin = skeleton.Data.FindSkin(skinName);
            if (skin != null)
                target.AddSkin(skin);
            else
                GameLogger.LogWarning($"[Appearance] Skin not found: '{skinName}'");
        }
    }
}
