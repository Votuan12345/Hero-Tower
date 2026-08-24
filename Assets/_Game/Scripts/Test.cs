using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Core;
using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
using UnityEngine;
using DOTweenIso;
using TMPro;

public class Test : MonoBehaviour
{
    [SerializeField] private SkeletonAnimation skeletonAnimation;
    [SerializeField] private TextMeshPro textMesh;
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
    
    private Vector3 _originPosition;
    private bool _isCachePosition = false;

    private WorldCounter _worldCounter; 
    private void Awake()
    {
        CachePosition();
    }

    private void Start()
    {
        _worldCounter = new WorldCounter(textMesh);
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

    [Button("Test Tween ISO")]
    private void TestTweenISO(IsoDirection dir = IsoDirection.Down, float distance = 5f, float duration = 0.5f, Ease ease = Ease.OutQuad)
    {
        CachePosition();
        transform.DOIsoMove(dir, distance, duration, ease);
    }

    [Button("Reset Position")]
    private void ResetPosition()
    {
        transform.position = _originPosition;
    }

    private void CachePosition()
    {
        if (_isCachePosition) return;
        _isCachePosition = true;
        
        _originPosition = transform.position;
    }

    [Button("Test Timer")]
    private void TestTimer(float startValue, float endValue, CounterMode mode = CounterMode.CountDown)
    {
        if (textMesh == null || _worldCounter == null) return;
        _worldCounter.Start(startValue, endValue, mode);
    }

    [Button("Stop Timer")]
    private void StopTimer()
    {
        if (textMesh == null || _worldCounter == null) return;
        _worldCounter.Stop();
    }

    [Button("CheckTimer")]
    private void CheckTimer()
    {
        DateTime time = DateTime.Now;
        Debug.Log($"HH:{time.Hour} MM:{time.Minute} SS:{time.Second}");
    }
}

