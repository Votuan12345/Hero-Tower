using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Entities;
using HeroTower.Player;
using HeroTower.Relic;
using UnityEngine;

namespace HeroTower.UI
{
    // Feedback trừ Power do relic (spec D29): VFX debuff + chữ "−số". Chỉ dùng cho relic.
    public class RelicPowerFeedback : MonoBehaviour, IRelicPowerFeedbackPresenter
    {
        [SerializeField] private GameObject debuffVfxPrefab;
        [SerializeField] private DamagePopupView popupPrefab;
        [SerializeField, Min(0f)] private float effectDuration = 1f;
        [SerializeField] private Vector3 enemyPopupOffset = new(0f, 0.5f, 0f);
        [SerializeField, Min(0.1f)] private float bossSizeMultiplier = 2.2f;
        [SerializeField, Min(1)] private int prewarmCount = 2;

        private ObjectPool<DamagePopupView> _pool;
        private RelicManager _relicManager;

        private void Awake()
        {
            _relicManager = GetComponent<RelicManager>();
            if (popupPrefab != null)
                _pool = new ObjectPool<DamagePopupView>(popupPrefab, transform, prewarm: prewarmCount);
        }

        private void OnEnable()
        {
            if (_relicManager != null) _relicManager.SetPowerFeedbackPresenter(this);
        }

        private void OnDisable()
        {
            if (_relicManager != null) _relicManager.ClearPowerFeedbackPresenter(this);
        }

        private void OnDestroy()
        {
            _pool?.Dispose();
        }

        public async UniTask PlayPlayerLossAsync(PlayerController player, int amount, CancellationToken ct)
        {
            if (player == null || amount <= 0) return;

            var preset = PlayVfx(player.RelicDebuffVfx, player.transform.position, player.VfxSlot);
            player.ShowDamagePopup(amount);
            await DelayAsync(ct);
            HidePreset(preset);
        }

        public async UniTask PlayEnemyLossAsync(EnemyEntity enemy, int amount, CancellationToken ct)
        {
            if (enemy == null || amount <= 0) return;

            var preset = PlayVfx(enemy.RelicDebuffVfx, enemy.transform.position, enemy.VfxSlot);

            if (_pool != null)
            {
                var position = enemy.transform.position + Vector3.up * enemy.GetDisplayHeight() + enemyPopupOffset;
                var instance = _pool.Get();
                instance.Play(amount, position, () => _pool.Release(instance), enemy is BossEntity ? bossSizeMultiplier : 1f);
            }

            await DelayAsync(ct);
            HidePreset(preset);
        }

        // Ưu tiên VFX đặt sẵn trong vfxSlot của prefab (chỉnh tay vừa từng model) → bật lại từ đầu, trả về để tắt sau.
        // Chưa đặt sẵn → tạo từ debuffVfxPrefab tại gốc entity như cũ, trả về null.
        private GameObject PlayVfx(GameObject preset, Vector3 position, Transform parent)
        {
            if (preset != null)
            {
                preset.SetActive(false);
                preset.SetActive(true);
                return preset;
            }

            if (debuffVfxPrefab == null) return null;

            var vfx = Instantiate(debuffVfxPrefab, position, Quaternion.identity, parent);
            Destroy(vfx, effectDuration + 0.5f);
            return null;
        }

        private static void HidePreset(GameObject preset)
        {
            if (preset != null)
                preset.SetActive(false);
        }

        private UniTask DelayAsync(CancellationToken ct) =>
            UniTask.Delay(TimeSpan.FromSeconds(effectDuration), cancellationToken: ct).SuppressCancellationThrow();
    }
}
