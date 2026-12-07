using System;
using System.Collections.Generic;
using System.Text;
using HeroTower.Entities;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace HeroTower.Hero
{
    [CreateAssetMenu(fileName = "Hero_", menuName = "HeroTower/Hero/Hero Data")]
    public class HeroDataSO : ScriptableObject
    {
        [Header("Identity")]
        public string heroId;
        public string displayName;
        public string rank;
        [Tooltip("Chỉ hiển thị, chưa nối IAP.")]
        public string priceLabel;
        public Sprite icon;

        [Header("Model")]
        [Tooltip("Prefab có HeroModelView. Hero mặc định để trống (dùng model đặt sẵn trong Player).")]
        public AssetReferenceGameObject modelPrefab;

        [Header("Đồ (source = asset của hero mặc định mà item trên map trỏ tới)")]
        [InfoBox("@" + nameof(MissingReport), InfoMessageType.Warning, nameof(HasMissing))]
        public List<HeroWeaponPair> weapons = new();
        public List<HeroSkinPair> skins = new();

        [Header("God Blessing")]
        [Tooltip("Trống = giữ đồ đang cầm, chỉ bật VFX God.")]
        public WeaponDataSO godWeapon;
        public SkinDataSO godSkin;

        [Header("Anim nền theo đồ (trống = idle / move)")]
        public List<HeroLocomotionEntry> locomotion = new();

        [Header("Home")]
        [Tooltip("Skin Spine ghép lại khi đứng ở Home. Trống = skin mặc định của skeleton.")]
        public List<string> homeSkins = new();
        public string homeIdleAnimation = "idle";
        [Tooltip("Anim lặp định kỳ ở Home. Trống = chỉ idle.")]
        public string homeSpecialAnimation;
        [Tooltip("Nhân vào scale skeleton (không đổi khung UI).")]
        public float homeScale = 1f;

        private bool HasMissing => MissingReport.Length > 0;

        private string MissingReport
        {
            get
            {
                var sb = new StringBuilder();
                foreach (var pair in weapons)
                    if (pair != null && pair.source != null && pair.hero == null) sb.Append(pair.source.name).Append(", ");
                foreach (var pair in skins)
                    if (pair != null && pair.source != null && pair.hero == null) sb.Append(pair.source.name).Append(", ");
                if (godWeapon == null) sb.Append("godWeapon, ");
                if (godSkin == null) sb.Append("godSkin, ");
                return sb.Length == 0 ? string.Empty : "Còn trống: " + sb.ToString().TrimEnd(',', ' ');
            }
        }
    }

    [Serializable]
    public class HeroWeaponPair
    {
        public WeaponDataSO source;
        public WeaponDataSO hero;
    }

    [Serializable]
    public class HeroSkinPair
    {
        public SkinDataSO source;
        public SkinDataSO hero;
    }

    [Serializable]
    public class HeroLocomotionEntry
    {
        public bool anyClothes = true;
        [HideIf(nameof(anyClothes))] public ClothesType clothes;
        public bool anyWeapon = true;
        [HideIf(nameof(anyWeapon))] public WeaponType weapon;
        public string idle;
        public List<string> moves = new();
        [Tooltip("Loop khi di chuyển với bộ đồ này. Trống = tiếng chạy mặc định (AudioManager.sfxRunning).")]
        public AudioClip moveLoopSfx;

        [Tooltip("Anim idle phụ thỉnh thoảng chen vào giữa idle (vd. xoay gậy). Trống = không có.")]
        public string idleVariant;
        [Tooltip("Khoảng thời gian ngẫu nhiên (giây, min–max) đứng idle liên tục trước khi chạy idle phụ.")]
        [HideIf(nameof(NoIdleVariant))] public Vector2 idleVariantInterval = new(4f, 8f);

        [Tooltip("Khoảng hở chân – mặt đất khi bay (world unit). 0 = không bay.")]
        [Min(0f)] public float flyHeight;
        [Tooltip("Anim bay tự nâng chân lên bao nhiêu (world unit) so với idle. Dùng để hạ chân chạm đất trước khi về idle.")]
        [HideIf(nameof(NotFlying)), Min(0f)] public float flyAnimLift;
        [Tooltip("Thời gian cất cánh / hạ cánh (giây).")]
        [HideIf(nameof(NotFlying)), Min(0f)] public float takeOffLandDuration = 0.25f;

        public bool Flies => flyHeight > 0f;
        public float AirborneOffset => flyHeight - flyAnimLift;
        public float GroundedOffset => -flyAnimLift;
        private bool NotFlying => !Flies;
        private bool NoIdleVariant => string.IsNullOrEmpty(idleVariant);
    }
}
