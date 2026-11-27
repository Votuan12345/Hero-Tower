using HeroTower.Core;
using HeroTower.UI;
using UnityEngine;

namespace HeroTower.Player
{
    public class PlayerDamagePopupController : MonoBehaviour
    {
        [SerializeField] private DamagePopupView popupPrefab;
        [SerializeField] private Transform spawnAnchor;
        [SerializeField] private Vector3 spawnOffset = new(0f, 2f, 0f);
        [SerializeField, Min(1)] private int prewarmCount = 2;
        [SerializeField] private Color gainColor = new(0.235f, 0.9f, 0.353f, 1f);

        private ObjectPool<DamagePopupView> _pool;

        private void Awake()
        {
            if (popupPrefab != null)
                _pool = new ObjectPool<DamagePopupView>(popupPrefab, transform, prewarm: prewarmCount);
        }

        public void ShowDamage(int amount)
        {
            if (_pool == null || amount <= 0) return;

            var spawnPosition = (spawnAnchor != null ? spawnAnchor.position : transform.position) + spawnOffset;
            var instance = _pool.Get();
            instance.Play(amount, spawnPosition, () => _pool.Release(instance));
        }

        public void ShowGain(int amount)
        {
            if (_pool == null || amount <= 0) return;

            var spawnPosition = (spawnAnchor != null ? spawnAnchor.position : transform.position) + spawnOffset;
            var instance = _pool.Get();
            instance.PlayText(HeroTower.Pet.PetPopupText.Gain(amount), gainColor, spawnPosition, () => _pool.Release(instance));
        }

        private void OnDestroy()
        {
            _pool?.Dispose();
        }
    }
}