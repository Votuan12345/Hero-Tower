using HeroTower.Shared;
using Sirenix.OdinInspector;
using Spine.Unity;
using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Player;
using UnityEngine;

public class WeaponVFXTester : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SkeletonAnimation skeletonAnimation;
    [SerializeField] private PlayerAppearanceController appearanceController;

    [Header("Weapon Test")]
    [SerializeField] private WeaponType weaponType = WeaponType.Unarmed;
    [SerializeField] private WeaponTier weaponTier = WeaponTier.Tier1;

    [Header("VFX Attack A")]
    [SerializeField] private GameObject vfxAttackA;
    [SerializeField] private Vector3 vfxOffsetA;
    [SerializeField] private float vfxDelayA;

    [Header("VFX Attack B")]
    [SerializeField] private GameObject vfxAttackB;
    [SerializeField] private Vector3 vfxOffsetB;
    [SerializeField] private float vfxDelayB;

    [Header("VFX Slot")]
    [SerializeField] private Transform vfxSlot;

    // ─── Runtime ─────────────────────────────────────────────────────────────
    private GameObject _vfxInstanceA;
    private GameObject _vfxInstanceB;

    private static readonly string[] AttackAnimMap =
    {
        // Unarmed
        "unarmed-attacks_kick", "unarmed-attacks_punch",
        // Sword
        "sword_attacks_1", "sword_attacks_2",
        // Bow
        "bow-attacks_1", "bow-attacks_2"
    };

    // ─── Buttons ─────────────────────────────────────────────────────────────

    [Button("▶ Play Attack A"), GUIColor(0.4f, 0.8f, 0.4f)]
    private void PlayAttackA()
    {
        PlayAttack(isA: true);
    }

    [Button("▶ Play Attack B"), GUIColor(0.4f, 0.8f, 0.4f)]
    private void PlayAttackB()
    {
        PlayAttack(isA: false);
    }

    [Button("🎨 Apply Weapon Skin"), GUIColor(0.4f, 0.6f, 1f)]
    private void ApplyWeaponSkin()
    {
        if (appearanceController == null)
        {
            Debug.LogWarning("[Tester] appearanceController is null");
            return;
        }

        // Tạo WeaponDataSO tạm runtime để test
        var tempData = ScriptableObject.CreateInstance<WeaponDataSO>();
        tempData.weaponType = weaponType;
        tempData.tier       = weaponTier;
        tempData.skinName   = $"weapon/{weaponType.ToString().ToLower()}_{(int)weaponTier}";

        appearanceController.SetWeapon(tempData);
        Debug.Log($"[Tester] Applied skin: {tempData.skinName}");

        // Rebuild VFX instances
        RebuildVFXInstances();
    }

    [Button("🔄 Reset to Idle"), GUIColor(1f, 0.6f, 0.3f)]
    private void ResetToIdle()
    {
        skeletonAnimation.AnimationState.SetAnimation(0, "idle", loop: true);
    }

    // ─── Internal ────────────────────────────────────────────────────────────

    private void PlayAttack(bool isA)
    {
        var animName = GetAttackAnim(isA);
        if (string.IsNullOrEmpty(animName))
        {
            Debug.LogWarning($"[Tester] No anim for {weaponType} isA={isA}");
            return;
        }

        Debug.Log($"[Tester] Playing: {animName}");
        skeletonAnimation.AnimationState.SetAnimation(0, animName, loop: false);
        skeletonAnimation.AnimationState.AddAnimation(0, "idle", loop: true, delay: 0f);

        // Trigger VFX
        var vfxGO     = isA ? _vfxInstanceA : _vfxInstanceB;
        var delay     = isA ? vfxDelayA     : vfxDelayB;
        var offset    = isA ? vfxOffsetA    : vfxOffsetB;

        if (vfxGO != null)
            TriggerVFX(vfxGO, offset, delay);
        else
            Debug.LogWarning($"[Tester] VFX {(isA ? "A" : "B")} is null — assign trong Inspector");
    }

    private void TriggerVFX(GameObject vfxGO, Vector3 offset, float delay)
    {
        vfxGO.transform.localPosition = offset;

        if (delay <= 0f)
        {
            vfxGO.SetActive(false);
            vfxGO.SetActive(true);
            return;
        }

        // Dùng coroutine cho delay vì test class không dùng UniTask
        StartCoroutine(DelayedActivate(vfxGO, delay));
    }

    private System.Collections.IEnumerator DelayedActivate(GameObject go, float delay)
    {
        go.SetActive(false);
        yield return new WaitForSeconds(delay);
        go.SetActive(true);
    }

    private void RebuildVFXInstances()
    {
        // Chỉ wrap ref, không Instantiate — dùng ref trực tiếp từ Inspector
        _vfxInstanceA = vfxAttackA;
        _vfxInstanceB = vfxAttackB;

        if (_vfxInstanceA != null) _vfxInstanceA.SetActive(false);
        if (_vfxInstanceB != null) _vfxInstanceB.SetActive(false);
    }

    private string GetAttackAnim(bool isA) => weaponType switch
    {
        WeaponType.Unarmed => isA ? "unarmed-attacks_kick"  : "unarmed-attacks_punch",
        WeaponType.Sword   => isA ? "sword_attacks_1"       : "sword_attacks_2",
        WeaponType.Bow     => isA ? "bow-attacks_1"         : "bow-attacks_2",
        _                  => ""
    };

    private void OnDestroy()
    {
        StopAllCoroutines();
    }
}