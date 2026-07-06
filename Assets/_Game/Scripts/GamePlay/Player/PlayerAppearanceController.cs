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
        private string      _currentClothesSkinName;
        private string      _currentWeaponSkinName;
        private bool        _isGodBlessing;

        private MeshRenderer _meshRenderer;

        public void Initialize(SkinDataSO defaultSkinData = null, WeaponDataSO defaultWeaponData = null)
        {
            _currentClothes = defaultSkinData?.clothesType ?? ClothesType.Original;
            _currentWeapon  = defaultWeaponData?.weaponType ?? WeaponType.Unarmed;
            _currentTier = defaultWeaponData?.tier ?? WeaponTier.Tier1;
            
            _currentClothesSkinName = defaultSkinData != null
                ? defaultSkinData.GetSkinNameOrDefault()
                : SkinDataSO.GetDefaultSkinName(_currentClothes);
            _currentWeaponSkinName = defaultWeaponData != null
                ? defaultWeaponData.GetSkinNameOrDefault()
                : WeaponDataSO.GetDefaultSkinName(_currentWeapon);
            _isGodBlessing  = false;

            if(_meshRenderer == null) _meshRenderer = skeletonAnimation.GetComponent<MeshRenderer>();

            SetArrowSprite(defaultWeaponData);
            RebuildSkin();
        }

        public void SetWeapon(WeaponDataSO weaponData)
        {
            if (_isGodBlessing) return;
            if(weaponData == null) return;
            
            _currentWeapon = weaponData?.weaponType ?? WeaponType.Unarmed;
            _currentTier   = weaponData?.tier ?? WeaponTier.Tier1;
            _currentWeaponSkinName = weaponData != null
                ? weaponData.GetSkinNameOrDefault()
                : WeaponDataSO.GetDefaultSkinName(_currentWeapon);

            SetArrowSprite(weaponData);
            
            RebuildSkin();
        }

        private void SetArrowSprite(WeaponDataSO weaponData)
        {
            if (weaponData != null && weaponData.arrowSprite != null && arrowSpriteRenderers != null && weaponData.weaponType == WeaponType.Bow)
            {
                foreach (var arrowSpriteRenderer in arrowSpriteRenderers)
                {
                    if(arrowSpriteRenderer == null) continue;
                    arrowSpriteRenderer.sprite = weaponData.arrowSprite;
                }
            }
        }

        public void SetClothes(ClothesType clothes)
        {
            if (_isGodBlessing) return;
            _currentClothes = clothes;
            _currentClothesSkinName = SkinDataSO.GetDefaultSkinName(clothes);
            RebuildSkin();
        }

        public void SetSkin(SkinDataSO skinData)
        {
            if (_isGodBlessing) return;
            if (skinData == null) return;

            _currentClothes = skinData.clothesType;
            _currentClothesSkinName = skinData.GetSkinNameOrDefault();
            RebuildSkin();
        }

        public void SetLayerSorting(string layerSortingName, int orderInLayer = 0)
        {
            if (_meshRenderer == null && skeletonAnimation != null)
                _meshRenderer = skeletonAnimation.GetComponent<MeshRenderer>();

            if (_meshRenderer != null)
            {
                _meshRenderer.sortingLayerName = layerSortingName;
                _meshRenderer.sortingOrder = orderInLayer;
            }

            if (arrowSpriteRenderers == null) return;

            foreach (var arrowSpriteRenderer in arrowSpriteRenderers)
            {
                if (arrowSpriteRenderer == null) continue;
                arrowSpriteRenderer.sortingLayerName = layerSortingName;
                arrowSpriteRenderer.sortingOrder = orderInLayer;
            }
        }

        public void SetGodBlessing(bool active)
        {
            _isGodBlessing = active;
        }

        private void RebuildSkin()
        {
            var skeleton = skeletonAnimation.Skeleton;
            var skin     = new Skin("runtime_combo");

            string clothesName = _isGodBlessing
                ? SkinDataSO.GetDefaultSkinName(ClothesType.Armor_God)
                : string.IsNullOrWhiteSpace(_currentClothesSkinName)
                    ? SkinDataSO.GetDefaultSkinName(_currentClothes)
                    : _currentClothesSkinName;
            
            string weaponName = _isGodBlessing
                ? WeaponDataSO.GetDefaultSkinName(WeaponType.Sword_God)
                :string.IsNullOrWhiteSpace(_currentWeaponSkinName)
                ? WeaponDataSO.GetDefaultSkinName(_currentWeapon)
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

        public void SetArrowIconTranform(ArrowIconTranform value)
        {
            foreach (var arrowSpriteRenderer in arrowSpriteRenderers)
            {
                if (arrowSpriteRenderer == null) continue;
                arrowSpriteRenderer.transform.localPosition = value.localPosition;
                arrowSpriteRenderer.transform.localRotation = Quaternion.Euler(value.localRotation);
                arrowSpriteRenderer.transform.localScale = value.localScale;
            }
        }
    }
}
