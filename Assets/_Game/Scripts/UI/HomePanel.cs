using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Shared;
using Spine;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public class HomePanel : MonoBehaviour
    {
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingButton;
        [SerializeField] private TextMeshProUGUI levelTxt;
        [SerializeField] private SkeletonGraphic skeletonAnimation;
        [SerializeField] private WeaponDataSO defaultWeaponDataSO;
        [SerializeField] private SkinDataSO defaultSkinDataSO;
        
        private void Start()
        {
            startButton.onClick.AddListener(OnClickStart);
            settingButton.onClick.AddListener(OnClickSetting);
            SetupCharacterDemo();
        }

        private void OnClickStart()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowGameplay();

            var levelId = DataManager.Instance != null
                ? DataManager.Instance.PlayerData.CurrentLevelId
                : 0;

            GameManager.Instance?.LoadLevel(levelId);
        }

        private void OnClickSetting()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowSettingPopup();
        }

        private void OnDestroy()
        {
            startButton.onClick.RemoveListener(OnClickStart);
            settingButton.onClick.RemoveListener(OnClickSetting);
        }

        public void SetLevelTxt(int levelId)
        {
            levelTxt.SetText("LEVEL " + (levelId + 1));
        }

        private void SetupCharacterDemo()
        {
            SetCharacterSkin(defaultWeaponDataSO, defaultSkinDataSO);
            skeletonAnimation.AnimationState.SetAnimation(0, "idle", loop: true);
        }
        
        private void SetCharacterSkin(WeaponDataSO weaponDataSo, SkinDataSO skinDataSo)
        {
            var weaponSkin = weaponDataSo != null
                ? weaponDataSo.GetSkinNameOrDefault()
                : WeaponDataSO.GetDefaultSkinName(WeaponType.Unarmed);
            
            var clothesSkin = skinDataSo != null
                ? skinDataSo.GetSkinNameOrDefault()
                : SkinDataSO.GetDefaultSkinName(ClothesType.Armor);
            
            var skeleton = skeletonAnimation.Skeleton;
            var data = skeleton.Data;

            var clothes = data.FindSkin(clothesSkin);
            var weapon = data.FindSkin(weaponSkin);

            if (clothes == null)
            {
                GameLogger.LogError($"Skin not found: {clothesSkin}");
                return;
            }

            if (weapon == null)
            {
                GameLogger.LogError($"Skin not found: {weaponSkin}");
                return;
            }

            Skin skin = new Skin("runtime");
            skin.AddSkin(clothes);
            skin.AddSkin(weapon);

            skeleton.SetSkin(skin);
            skeleton.SetSlotsToSetupPose();

            skeletonAnimation.AnimationState.Apply(skeleton);
        }
    }
}