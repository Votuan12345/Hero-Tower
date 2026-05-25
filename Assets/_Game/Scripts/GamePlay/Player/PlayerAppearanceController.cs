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

        private ClothesType _currentClothes = ClothesType.Original;
        private WeaponType  _currentWeapon  = WeaponType.Unarmed;
        private WeaponTier  _currentTier    = WeaponTier.Tier1;
        private bool        _isGodBlessing;

        private const string SkinClothesOriginal = "clothes/original";
        private const string SkinClothesArmor    = "clothes/armor";
        private const string SkinWeaponUnarmed   = "weapon/unarmed";

        public void Initialize()
        {
            _currentClothes = ClothesType.Original;
            _currentWeapon  = WeaponType.Unarmed;
            _currentTier    = WeaponTier.Tier1;
            _isGodBlessing  = false;
            RebuildSkin();
        }

        public void SetWeapon(WeaponDataSO weaponData)
        {
            _currentWeapon = weaponData?.weaponType ?? WeaponType.Unarmed;
            _currentTier   = weaponData?.tier ?? WeaponTier.Tier1;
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
            
            string weaponName = _currentWeapon == WeaponType.Unarmed
                ? SkinWeaponUnarmed
                : $"weapon/{_currentWeapon.ToString().ToLower()}";
            
            Debug.Log(weaponName);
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