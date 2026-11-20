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
        [Tooltip("Spine riêng cho lúc thắng (vd. rồng cầm guitar). Null = anim win trên visualPrefab.")]
        public GameObject winVisualPrefab;
        [Tooltip("Gắn vào winVisualPrefab, luôn bật lúc thắng.")]
        public GameObject winVfx;
        public Vector2 winVfxOffset;
        public PetAnimNames anims = new();

        [Header("Follow")]
        [Tooltip("Vị trí sau lưng player (x âm = phía sau); tự lật khi player quay mặt.")]
        public Vector2 followOffset = new(-1.5f, 0f);
        [Min(0.01f)] public float followSmoothTime = 0.15f;
        [Tooltip("Tốc độ (đơn vị/giây) mà anim move ở 1× khớp bước chân. 0 = không đồng bộ.")]
        [Min(0f)] public float moveAnimSpeed = 5f;

        [Header("Trail")]
        [Tooltip("Phát khi pet di chuyển; particle nên để Simulation Space = World.")]
        public GameObject moveTrailVfx;
        [Tooltip("Vị trí trail so với pet (x tự lật theo hướng player).")]
        public Vector2 trailOffset;

        [Header("Aura (luôn bật)")]
        [Tooltip("Gắn vào visual: ẩn / lật theo pet. sortingOrder trên prefab = độ lệch so với pet (âm = sau lưng).")]
        public GameObject auraVfx;
        public Vector2 auraOffset;

        [Header("Step (chạm đất khi di chuyển)")]
        public GameObject stepVfx;
        public Vector2 stepOffset;
        [Tooltip("Giây trong 1 vòng anim move lúc pet chạm đất (chưa có event spine thì đặt theo anim).")]
        public float[] moveStepTimes;
        [Tooltip("Chạm đất trong anim win. Trống VFX = dùng stepVfx.")]
        public GameObject winStepVfx;
        public float[] winStepTimes;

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
