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
        [Tooltip("Hệ số nhân kích thước pet (1 = như prefab). Nhân theo: visual, visual win, aura, trail, VFX bước chân, VFX trên người pet (Slime hút/nuốt, Nấm chắn, Cáo thở). Không nhân: followOffset, VFX ở player/quái.")]
        [Min(0.1f)] public float visualScale = 1f;
        [Tooltip("Spine riêng cho lúc thắng (vd. rồng cầm guitar). Null = anim win trên visualPrefab.")]
        public GameObject winVisualPrefab;
        [Tooltip("Gắn vào winVisualPrefab, luôn bật lúc thắng.")]
        public GameObject winVfx;
        public Vector2 winVfxOffset;
        [Tooltip("Phát 1 lần lúc thắng màn.")]
        public AudioClip winSfx;
        public PetAnimNames anims = new();

        [Header("Follow")]
        [Tooltip("|x| = khoảng cách pet giữ với player (đi theo dấu chân); y = độ cao bay (pet đi bộ = 0).")]
        public Vector2 followOffset = new(-1.5f, 0f);
        [Tooltip("Thời gian tăng từ đứng yên lên maxFollowSpeed.")]
        [Min(0.01f)] public float followSmoothTime = 0.15f;
        [Tooltip("Tốc độ đi theo khi vừa vượt khoảng cách (≈ tốc độ player).")]
        [Min(0.1f)] public float followSpeed = 7.75f;
        [Tooltip("Tốc độ tối đa khi đuổi theo player ở xa.")]
        [Min(0.1f)] public float maxFollowSpeed = 16f;
        [Tooltip("Player quay đầu đứng yên → pet nhảy ra sau lưng player.")]
        [Min(0f)] public float turnHopHeight = 1.2f;
        [Min(0.05f)] public float turnHopDuration = 0.35f;
        [Tooltip("Tốc độ (đơn vị/giây) mà anim move ở 1× khớp bước chân. 0 = không đồng bộ.")]
        [Min(0f)] public float moveAnimSpeed = 5f;
        [Tooltip("Tốc độ phát anim Skill (1 = gốc). Delay dự phòng khi thiếu event hit cũng chia theo.")]
        [Min(0.1f)] public float skillAnimSpeed = 1f;

        [Header("Shadow (luôn nằm dưới đất)")]
        [Tooltip("Kích thước bóng (đơn vị world, nhân visualScale). 0 = không có bóng.")]
        public Vector2 shadowSize = new(1.2f, 0.5f);
        [Tooltip("Vị trí bóng so với điểm dưới đất của pet (x tự lật theo hướng pet).")]
        public Vector2 shadowOffset;

        [Header("Trail")]
        [Tooltip("Phát khi pet di chuyển; particle nên để Simulation Space = World.")]
        public GameObject moveTrailVfx;
        [Tooltip("Vị trí trail so với pet (x tự lật theo hướng player).")]
        public Vector2 trailOffset;
        [Tooltip("Tên bone Spine để trail bám theo (vd. đuôi). Để trống = dùng trailOffset.")]
        public string trailBone;

        [Header("Aura (luôn bật)")]
        [Tooltip("Gắn vào visual: ẩn / lật theo pet. sortingOrder trên prefab = độ lệch so với pet (âm = sau lưng).")]
        public GameObject auraVfx;
        public Vector2 auraOffset;

        [Header("Step (chạm đất khi di chuyển)")]
        public GameObject stepVfx;
        public Vector2 stepOffset;
        [Tooltip("Phát cùng stepVfx ở mỗi moveStepTimes (không phát trong anim win).")]
        public AudioClip stepSfx;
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
