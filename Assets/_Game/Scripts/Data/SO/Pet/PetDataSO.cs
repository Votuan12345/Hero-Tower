using System;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Pet
{
    public enum PetRank { Common, Uncommon, Rare, UltraRare, Legendary }

    public enum PetAnimRole { Idle, Move, Win, Skill, Protect, Attack, Revive, IdleExtra }

    [Serializable]
    public class PetAnimNames
    {
        public string idle;
        public string move;
        public string win;
        public string skill;
        public string protect;
        public string attack;
        public string revive;
        public string idleExtra;
        [Min(0f)] public float idleExtraInterval;

        public string Get(PetAnimRole role) => role switch
        {
            PetAnimRole.Idle => idle,
            PetAnimRole.Move => move,
            PetAnimRole.Win => win,
            PetAnimRole.Skill => skill,
            PetAnimRole.Protect => protect,
            PetAnimRole.Attack => attack,
            PetAnimRole.Revive => revive,
            PetAnimRole.IdleExtra => idleExtra,
            _ => null
        };
    }

    [Serializable]
    public class PetMomentFeedback
    {
        [Tooltip("Tên event spine lúc hiệu ứng xảy ra. Trống = không chờ event, dùng fallbackHitDelay.")]
        public string hitEvent = "hit";
        [Tooltip("Anim thiếu event / thiếu anim: hiệu ứng xảy ra sau khoảng này.")]
        [Min(0f)] public float fallbackHitDelay = 0.3f;
        public AudioClip sfx;
        public bool vibrate;
        public VibrationType vibration = VibrationType.Light;
        public CameraShakeType cameraShake = CameraShakeType.None;
        [Tooltip("Spawn tại pet lúc hit.")]
        public GameObject vfx;
    }

    public abstract class PetDataSO : ScriptableObject
    {
        [Tooltip("Khoá save — không đổi sau khi phát hành.")]
        public string petId;
        public string displayName;
        public PetRank rank;
        public string talentName;
        [TextArea] public string talentDescription;
        public Sprite icon;
        [Tooltip("Chỉ hiển thị, chưa dùng để mua.")]
        public string priceLabel;
        [Tooltip("Spine pet. Null = không hiện pet nhưng talent vẫn chạy.")]
        public GameObject visualPrefab;
        public PetAnimNames anims = new();

        [Header("Feedback (lúc event hit)")]
        public PetMomentFeedback skillFeedback = new();
        public PetMomentFeedback protectFeedback = new();
        public PetMomentFeedback attackFeedback = new();
        public PetMomentFeedback reviveFeedback = new();

        public PetMomentFeedback GetFeedback(PetAnimRole role) => role switch
        {
            PetAnimRole.Skill => skillFeedback,
            PetAnimRole.Protect => protectFeedback,
            PetAnimRole.Attack => attackFeedback,
            PetAnimRole.Revive => reviveFeedback,
            _ => null
        };

        public abstract PetTalent CreateTalent();
    }
}
