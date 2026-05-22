using HeroTower.Core;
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
        private bool        _isGodBlessing;
        private Skin        _runtimeSkin;

        // ─── Skin name constants ──────────────────────────────────────────────────
        private const string SkinClothesOriginal = "clothes/original";
        private const string SkinClothesArmor    = "clothes/armor";
        private const string SkinWeaponUnarmed   = "weapon/unarmed";
        private const string SkinWeaponSword     = "weapon/sword";
        private const string SkinWeaponBow       = "weapon/bow";

        // ─── Lifecycle ───────────────────────────────────────────────────────────
        private void Awake()
        {
            _runtimeSkin = new Skin("runtime_combo");
        }

        // ─── Public API ──────────────────────────────────────────────────────────
        public void Initialize()
        {
            _currentClothes = ClothesType.Original;
            _currentWeapon  = WeaponType.Unarmed;
            _isGodBlessing  = false;
            RebuildSkin();
        }

        public void SetWeapon(WeaponType weapon)
        {
            _currentWeapon = weapon;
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

        // ─── Internal ────────────────────────────────────────────────────────────
        private void RebuildSkin()
        {
            var skeleton = skeletonAnimation.Skeleton;
            _runtimeSkin.Clear();

            // God Blessing override → clothes/armor tạm
            string clothesName = (_isGodBlessing || _currentClothes == ClothesType.Armor)
                ? SkinClothesArmor
                : SkinClothesOriginal;

            string weaponName = _currentWeapon switch
            {
                WeaponType.Sword => SkinWeaponSword,
                WeaponType.Bow   => SkinWeaponBow,
                _                => SkinWeaponUnarmed
            };

            TryAddSkin(skeleton, clothesName);
            TryAddSkin(skeleton, weaponName);

            skeleton.SetSkin(_runtimeSkin);
            skeleton.SetSlotsToSetupPose();
            // skeletonAnimation.AnimationState.Apply(skeleton);
            // skeletonAnimation.Update(0);
            
            GameLogger.Log($"[Appearance] Rebuild: {clothesName} + {weaponName}");
        }

        private void TryAddSkin(Skeleton skeleton, string skinName)
        {
            var skin = skeleton.Data.FindSkin(skinName);
            if (skin != null)
                _runtimeSkin.AddSkin(skin);
            else
                GameLogger.LogWarning($"[Appearance] Skin not found: '{skinName}'");
        }
    }
}