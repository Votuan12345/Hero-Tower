using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
using UnityEngine;
using Event = UnityEngine.Event;

public class Test : MonoBehaviour
{
    [SerializeField] private SkeletonAnimation skeletonAnimation;
    Skin _runtimeSkin;
    
    private const string SkinClothesOriginal = "clothes/original";
    private const string SkinClothesArmor    = "clothes/armor";
    private const string SkinWeaponUnarmed   = "weapon/unarmed";
    private const string SkinWeaponSword     = "weapon/sword";
    private const string SkinWeaponBow       = "weapon/bow";
    
    
    private const string AnimIdle  = "idle";
    private const string AnimMove  = "move";
    private const string AnimHurt  = "hurt";
    private const string AnimDie   = "die";
    private const string AnimDanceWin    = "dance_win";
    private const string AnimDanceReward = "dance_reward";
    private const string AnimAttack = "bow-attacks_1";
    
    private void Start()
    {
        _runtimeSkin = new Skin("runtime_combo");
    }
    
    [Button]
    public void SetBowSkin()
    {
        var skeleton = skeletonAnimation.Skeleton;
        _runtimeSkin.Clear();
        
        TryAddSkin(skeleton, SkinClothesOriginal);
        TryAddSkin(skeleton, SkinWeaponBow);
        skeleton.SetSkin(_runtimeSkin);
        skeleton.SetSlotsToSetupPose();
    }
    
    [Button]
    public void SetSwordSkin()
    {
        var skeleton = skeletonAnimation.Skeleton;
        _runtimeSkin.Clear();
        
        TryAddSkin(skeleton, SkinClothesOriginal);
        TryAddSkin(skeleton, SkinWeaponSword);
        skeleton.SetSkin(_runtimeSkin);
        skeleton.SetSlotsToSetupPose();
    }
    
    private void TryAddSkin(Skeleton skeleton, string skinName)
    {
        var skin = skeleton.Data.FindSkin(skinName);
        if (skin != null)
            _runtimeSkin.AddSkin(skin);
        else
            GameLogger.LogWarning($"[Appearance] Skin not found: '{skinName}'");
    }

    [Button]
    private void ChangeAnimation()
    {
        skeletonAnimation.AnimationState.SetAnimation(0, AnimAttack, loop: false);
    }
    
    [Button]
    private void ResetAnimation()
    {
        skeletonAnimation.AnimationState.SetAnimation(0, AnimMove, loop: true);
    }
    
    [Button("Check Time")]
    private void CheckTimeNow()
    {
        Debug.Log(DateTime.Now.Minute);
    }

    private List<UniTask> listTasks = new List<UniTask>();
    
    [Button("Test Task")]
    private void TestTask()
    {
        listTasks.Clear();
        listTasks.Add(TestTaskAsync());
        listTasks.Add(TestTaskAsync());
    }

    private UniTask TestTaskAsync()
    {
        Debug.Log("Task Test");
        return UniTask.CompletedTask;
    }
}

