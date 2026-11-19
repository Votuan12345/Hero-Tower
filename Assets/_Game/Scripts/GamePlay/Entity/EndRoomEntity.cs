using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Entities
{
    public class EndRoomEntity : BaseEntity, HeroTower.Hero.IHeroItemVisualTarget
    {
        public void ApplyHeroItemVisual(HeroTower.Hero.HeroLoadout loadout) =>
            visual?.SetItemIconResolver(loadout != null ? loadout.ResolveMapSprite : null);

        [SerializeField] private float openDelay = 0.2f;
        [SerializeField] private ChestSpineAnimator chestAnimator;
        [SerializeField] private RewardRoomVisual visual;
        [SerializeField] private Vector3 ambushSpawnOffset = new Vector3(2.5f, 0f, 0f);
        [SerializeField] private GameObject ambushVfxObject;
        [SerializeField] private float ambushShowDelayVFX = 0.1f;
        [SerializeField] private float ambushSpawnEnemyDelayVFX = 0.2f;
        [SerializeField] private float ambushVfxDelayDisable = 0.25f;
        [SerializeField] private Vector3 ambushVfxOffset = new Vector3(0f, 1.74f, 0f);
        [SerializeField] private Transform locationTag;

        [Header("Phase Fade Out")]
        [SerializeField, Min(0f)] private float phaseFadeOutDuration = 0.5f;

        [Header("Coin Fly")]
        [SerializeField] private Transform coinFlySpawnPoint;

        private EndRoomDataSO _endRoomData;

        public override EntityType EntityType => EntityType.EndRoom;
        public override int Power => 0;
        public IReadOnlyList<RewardRoomRewardEntry> Rewards =>
            _endRoomData != null && _endRoomData.rewards != null
            ? _endRoomData.rewards
            : System.Array.Empty<RewardRoomRewardEntry>();
        public Vector3 AmbushSpawnOffset => ambushSpawnOffset;
        public bool SkipKeyRewardView => _endRoomData != null && _endRoomData.skipKeyRewardView;

        public bool IsFaceRight => model != null && model.localScale.x < 0;
        public Vector3 CoinFlyWorldPosition => coinFlySpawnPoint.position;
        public bool SupportsDirectionalOpen => chestAnimator != null && chestAnimator.SupportsDirectionalOpen;

        public void Initialize(EndRoomDataSO data, MapNode node, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, stopOffsetOverride);
            _endRoomData = data;

            visual?.ResetVisual();
            MapController.Current?.RegisterEntity(node, this);
            chestAnimator?.Init();
            HideAmbushVfx();
        }

        public UniTask PlayOpenAsync(ChestOpenDirection direction, CancellationToken ct)
            => PlayOpenAsync(direction, Rewards, ct);

        public async UniTask PlayOpenAsync(
            ChestOpenDirection direction,
            IReadOnlyList<RewardRoomRewardEntry> rewards,
            CancellationToken ct,
            System.Action<RewardRoomRewardEntry> onRewardShown = null,
            System.Action<RewardRoomRewardEntry> onRewardHidden = null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxOpenChest);
            ShowLocationTag(false);

            if (chestAnimator != null)
            {
                chestAnimator.ShowVfxOpenChest(true);
                await chestAnimator.PlayOpenAsync(direction, ct);
            }

            if (visual != null)
            {
                await visual.PlayOpenAsync(rewards, ct, onRewardShown, onRewardHidden);
                chestAnimator.ShowVfxOpenChest(false);
                return;
            }

            if (openDelay > 0f)
                await UniTask.Delay(System.TimeSpan.FromSeconds(openDelay), cancellationToken: ct);
        }

        // Multi-Phase (phase chưa phải cuối): nhận rương xong → tắt VFX, mờ model Spine,
        // gỡ khỏi node + trả về pool để player đi tới cửa thoát không đè lên rương / không mở lại rương.
        public async UniTask FadeOutAndRemoveAsync(CancellationToken ct)
        {
            if (!IsActive) return;

            chestAnimator?.ShowVfxOpenChest(false);
            HideAmbushVfx();
            ShowLocationTag(false);

            if (chestAnimator != null && phaseFadeOutDuration > 0f)
                await chestAnimator.FadeOutAsync(phaseFadeOutDuration, ct);

            OnRemoved();
            RequestDespawn();
        }

        public void ResetCutsceneVisual()
        {
            chestAnimator?.Init();   
            visual?.ResetVisual(); 
            HideAmbushVfx();
        }

        public async UniTask PlayAmbushAsync(System.Action spawnEnemyAmbush, Vector3 enemyPos, CancellationToken ct)
        {
            if (ambushVfxObject == null)
            {
                spawnEnemyAmbush?.Invoke();
                return;
            }

            try
            {
                await UniTask.Delay(System.TimeSpan.FromSeconds(ambushShowDelayVFX), cancellationToken: ct);

                AudioManager.Instance.PlaySFX(AudioManager.Instance.sfxSmokePoof);

                ambushVfxObject.transform.position = enemyPos + ambushVfxOffset;
                ambushVfxObject.SetActive(true);

                await UniTask.Delay(System.TimeSpan.FromSeconds(ambushSpawnEnemyDelayVFX), cancellationToken: ct);

                spawnEnemyAmbush?.Invoke();

                await UniTask.Delay(System.TimeSpan.FromSeconds(ambushVfxDelayDisable), cancellationToken: ct);
            }
            finally
            {
                HideAmbushVfx();
            }
        }

        public void HideAmbushVfx()
        {
            if (ambushVfxObject == null) return;
            
            ambushVfxObject.SetActive(false);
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
