using UnityEngine;

namespace HeroTower.Entities
{
    public class IsometricSorter : MonoBehaviour
    {
        [SerializeField] private int baseOrder = 3000;
        [SerializeField] private int multiplier = 100;
        [SerializeField] private int spawnIndexStep = 1;

        private int _spawnIndex;
        private Renderer[] _renderers;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        public void SetSpawnIndex(int index)
        {
            _spawnIndex = Mathf.Max(0, index);
            Apply();
        }

        private void LateUpdate() => Apply();

        private void Apply()
        {
            if (_renderers == null || _renderers.Length == 0)
                _renderers = GetComponentsInChildren<Renderer>(true);

            var order = baseOrder - Mathf.RoundToInt(transform.position.y * multiplier) + (_spawnIndex * spawnIndexStep);
            foreach (var r in _renderers)
            {
                if (r == null) continue;
                r.sortingOrder = order;
            }
        }
    }
}
