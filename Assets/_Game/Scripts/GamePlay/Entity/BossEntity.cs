using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Entities
{
    public class BossEntity : EnemyEntity
    {
        [SerializeField] private BossSpineAnimator _bossSpineAnimator;
        
        public override EntityType EntityType => EntityType.Boss;

        [SerializeField] private float roarDuration = 1f;
        [SerializeField] private GameObject roarVFXObj;
        [SerializeField] private float delayBeforeRoarVFX = 0.2f;
        
        private BossEntityDataSO _bossData;

        public void Initialize(BossEntityDataSO data, MapNode node, int overridePower = -1, int orderIndex = 0, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, node, overridePower, orderIndex, stopOffsetOverride);
            _bossData = data;
            
            if(roarVFXObj != null) roarVFXObj.SetActive(false);
        }

        public override void SetFacing(bool faceRight)
        {
            base.SetFacing(faceRight);
            
            var roarVfxScale = roarVFXObj.transform.localScale;
            roarVFXObj.transform.localScale = new Vector3(faceRight ? Mathf.Abs(roarVfxScale.x) : -Mathf.Abs(roarVfxScale.x), roarVfxScale.y, roarVfxScale.z);
        }

        public override void OnDefeated(bool raiseEvent = true)
        {
            if (raiseEvent)
            {
                EventBus<BossDefeatedEvent>.Raise(new BossDefeatedEvent
                {
                    BossId = _bossData != null ? _bossData.entityId : string.Empty,
                    NodeId = OccupiedNode?.NodeId,
                    PowerGained = _power
                });
            }

            OnRemoved();
            RequestDespawn();
        }

        // ─── Boss-only Async Anim Stubs ───────────────────────────────────────────

        public async UniTask PlayRoarAsync(CancellationToken ct)
        {
            if(_bossData.isMale) AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxMaleBossRoar);
            else AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxFemaleBossRoar);
            
            EventBus<VibrationRequestedEvent>.Raise(new VibrationRequestedEvent
            {
                Type = VibrationType.Heavy
            });
            
            if (_bossSpineAnimator != null)
            {
                PlayRoarVFXAsync(ct).Forget();
                await _bossSpineAnimator.PlayRoarAsync(ct);
            }
            else await UniTask.Delay(TimeSpan.FromSeconds(roarDuration), cancellationToken: ct);
            
            if(roarVFXObj != null) roarVFXObj.SetActive(false);
        }

        public void StopRoarVFXObj()
        {
            if(roarVFXObj != null) roarVFXObj.SetActive(false);
        }

        private async UniTask PlayRoarVFXAsync(CancellationToken ct)
        {
            if (roarVFXObj != null)
            {
                try
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(delayBeforeRoarVFX), cancellationToken: ct);
                    roarVFXObj.SetActive(true);
                }
                catch (OperationCanceledException)
                {
                    if(roarVFXObj != null) roarVFXObj.SetActive(false);
                    throw;
                }
            }
        }

        private async UniTask TestRoarAnim(CancellationToken ct)
        {
            if (_bossSpineAnimator != null)
            {
                PlayRoarVFXAsync(ct).Forget();
                await _bossSpineAnimator.PlayRoarAsync(ct);
            }
            else await UniTask.Delay(TimeSpan.FromSeconds(roarDuration), cancellationToken: ct);
            
            if(roarVFXObj != null) roarVFXObj.SetActive(false);
        }
        
        [Button("Test Play Roar")]
        private void TestPlayRoar()
        {
            if(roarVFXObj != null) roarVFXObj.SetActive(false);
            _bossSpineAnimator.ResetToIdle();
            
            TestRoarAnim(CancellationToken.None).Forget();
        }
    }
}