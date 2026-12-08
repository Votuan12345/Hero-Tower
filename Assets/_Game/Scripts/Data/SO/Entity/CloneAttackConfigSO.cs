using System.Collections.Generic;
using HeroTower.Core;
using UnityEngine;

namespace HeroTower.Entities
{
    public enum CloneHitMode { MainOnly, All, None }

    public enum CloneVfxMode { All, LastPerStep, None }

    [System.Serializable]
    public class CloneAttackEntry
    {
        [Tooltip("Vũ khí cung cấp đòn + skin vũ khí cho phân thân.")]
        public WeaponDataSO attackWeapon;
        public AttackVariant attackVariant = AttackVariant.B;

        [Tooltip("Vị trí theo % quãng hero → mục tiêu (0 = chỗ hero, 1 = mục tiêu). Luôn đứng cùng độ cao chân hero.")]
        [Range(0f, 1.5f)] public float positionFraction = 0.5f;

        [Tooltip("Giây tính từ lúc step chứa phân thân bắt đầu.")]
        [Min(0f)] public float appearDelay = 0.6f;

        [Tooltip("MainOnly = chỉ nhát gây đau muộn nhất của đòn. Hit của phân thân là hit thật (trừ power, Boss giật).")]
        public CloneHitMode hitMode = CloneHitMode.MainOnly;

        public bool overrideFeel;
        public CombatFeelSequenceType feelType = CombatFeelSequenceType.Combo;
    }

    [CreateAssetMenu(fileName = "CloneAttack", menuName = "Hero Tower/Combat/Clone Attack Config")]
    public class CloneAttackConfigSO : ScriptableObject
    {
        public List<CloneAttackEntry> clones = new();

        [Header("Chung")]
        [Tooltip("Scale so với hero.")]
        [Range(0.3f, 1.5f)] public float scale = 0.8f;
        [Range(0.25f, 3f)] public float animSpeed = 1f;
        [Tooltip("Sorting order = order của hero + offset - thứ tự phân thân.")]
        public int sortingOffset = -1;

        [Header("VFX")]
        public CloneVfxMode vfxMode = CloneVfxMode.LastPerStep;
        [Range(0.1f, 2f)] public float vfxScale = 0.8f;

        [Header("Màu vàng (Spine/Skeleton Tint)")]
        [Tooltip("Gán shader Spine/Skeleton Tint để chắc chắn shader có trong build.")]
        public Shader tintShader;
        public Color tint = new(1f, 0.82f, 0.3f, 1f);
        public Color darkColor = new(0.55f, 0.28f, 0f, 1f);

        [Header("Hiện / tan")]
        [Min(0f)] public float fadeIn = 0.15f;
        [Min(0f)] public float hold = 0.1f;
        [Min(0f)] public float fadeOut = 0.25f;
        public GameObject smokePrefab;
        [Min(0f)] public float smokeScale = 0.5f;
    }
}
