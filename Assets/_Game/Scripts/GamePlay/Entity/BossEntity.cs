using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using Sirenix.OdinInspector;
using UnityEngine;
using HeroTower.Shared;
using Cysharp.Text;

namespace HeroTower.Entities
{
    public class BossEntity : EnemyEntity
    {
        [SerializeField] private BossSpineAnimator _bossSpineAnimator;
        [SerializeField] private Transform locationTag;

        public override EntityType EntityType => EntityType.Boss;

        [SerializeField] private float roarDuration = 1f;
        
        private BossEntityDataSO _bossData;

        public void Initialize(BossEntityDataSO data, MapNode node, int overridePower = -1, int orderIndex = 0, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, node, overridePower, orderIndex, stopOffsetOverride);
            _bossData = data;
            ShowLocationTag(false);
        }
        
        public override void OnDefeated(bool raiseEvent = true)
        {
            ReportRelicKill();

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
                await _bossSpineAnimator.PlayRoarAsync(ct);
            }
            else await UniTask.Delay(TimeSpan.FromSeconds(roarDuration), cancellationToken: ct);
        }

        public void StopRoarVFXObj()
        {
            _bossSpineAnimator.ShowSpineRoarObject(false);
        }

        private async UniTask TestRoarAnim(CancellationToken ct)
        {
            if (_bossSpineAnimator != null)
            {
                await _bossSpineAnimator.PlayRoarAsync(ct);
            }
            else await UniTask.Delay(TimeSpan.FromSeconds(roarDuration), cancellationToken: ct);
        }

        protected override void UpdateCurrentPowerText()
        {
            if (powerDisplay == null) return;

            if (Power <= 0) powerDisplay.Show(string.Empty);
            else if (Power < 10) powerDisplay.Show(ZString.Concat("  ", Power));
            else if (Power < 100) powerDisplay.Show(ZString.Concat(" ", Power));
            else
            {
                powerDisplay.Show(Power.ToString());
            }
        }

        [Button("Test Play Roar")]
        private void TestPlayRoar()
        {
            _bossSpineAnimator.ResetToIdle();
            
            TestRoarAnim(CancellationToken.None).Forget();
        }

        public void ShowLocationTag(bool isShow)
        {
            if(locationTag != null)
            {
                locationTag.gameObject.SetActive(isShow);
            }
        }
    }
}