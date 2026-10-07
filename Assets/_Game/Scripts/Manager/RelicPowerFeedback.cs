using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Entities;
using HeroTower.Player;
using HeroTower.UI;
using UnityEngine;

// Feedback trừ Power do relic (spec D29): VFX debuff + chữ "−số". Chỉ dùng cho relic.
public class RelicPowerFeedback : MonoBehaviour
{
    [SerializeField] private GameObject debuffVfxPrefab;
    [SerializeField] private DamagePopupView popupPrefab;
    [SerializeField, Min(0f)] private float effectDuration = 1f;
    [SerializeField] private Vector3 enemyPopupOffset = new(0f, 0.5f, 0f);
    [SerializeField, Min(1)] private int prewarmCount = 2;

    private ObjectPool<DamagePopupView> _pool;

    private void Awake()
    {
        if (popupPrefab != null)
            _pool = new ObjectPool<DamagePopupView>(popupPrefab, transform, prewarm: prewarmCount);
    }

    private void OnDestroy()
    {
        _pool?.Dispose();
    }

    public async UniTask PlayPlayerLossAsync(int amount, CancellationToken ct)
    {
        if (amount <= 0) return;

        var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
        if (player == null) return;

        SpawnVfx(player.transform.position, player.VfxSlot);
        player.ShowDamagePopup(amount);
        await DelayAsync(ct);
    }

    public async UniTask PlayEnemyLossAsync(EnemyEntity enemy, int amount, CancellationToken ct)
    {
        if (enemy == null || amount <= 0) return;

        SpawnVfx(enemy.transform.position, enemy.VfxSlot);

        if (_pool != null)
        {
            var position = enemy.transform.position + Vector3.up * enemy.GetDisplayHeight() + enemyPopupOffset;
            var instance = _pool.Get();
            instance.Play(amount, position, () => _pool.Release(instance));
        }

        await DelayAsync(ct);
    }

    // Gắn vào vfxSlot (không bị scale theo thân to/nhỏ), vị trí giữ ở gốc entity như cũ.
    private void SpawnVfx(Vector3 position, Transform parent)
    {
        if (debuffVfxPrefab == null) return;

        var vfx = Instantiate(debuffVfxPrefab, position, Quaternion.identity, parent);
        Destroy(vfx, effectDuration + 0.5f);
    }

    private UniTask DelayAsync(CancellationToken ct) =>
        UniTask.Delay(TimeSpan.FromSeconds(effectDuration), cancellationToken: ct).SuppressCancellationThrow();
}
