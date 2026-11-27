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
        public override bool AlwaysBelowPlayer => true;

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

            powerDisplay.Show(Power <= 0 ? string.Empty : FormatPowerText(Power));
        }

        protected override string FormatPowerText(int value)
        {
            if (value < 10) return ZString.Concat("  ", value);
            if (value < 100) return ZString.Concat(" ", value);
            return value.ToString();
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