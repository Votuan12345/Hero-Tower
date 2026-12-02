using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Player
{
    /// <summary>
    /// Pool VFX đặt ở toạ độ world (không bám entity), theo từng prefab.
    /// Spawn và Release đều reset transform về prefab + phát lại particle từ đầu, để lần dùng sau không mang trạng thái cũ.
    /// Instance bị Unity huỷ (đổi scene) được bỏ qua và tạo mới.
    /// </summary>
    public sealed class WorldVfxPool
    {
        private readonly string _rootName;
        private Transform _root;
        private readonly Dictionary<GameObject, Stack<GameObject>> _free = new();
        private readonly HashSet<GameObject> _active = new();

        public WorldVfxPool(string rootName)
        {
            _rootName = rootName;
        }

        public int CountActive => _active.Count;

        public int CountFree(GameObject prefab) => prefab != null && _free.TryGetValue(prefab, out var s) ? s.Count : 0;

        public GameObject Spawn(GameObject prefab, Vector3 position, float scaleMultiplier = 1f)
        {
            if (prefab == null) return null;

            _active.RemoveWhere(x => x == null);
            var instance = PopFree(prefab);
            if (instance == null)
                instance = Object.Instantiate(prefab, GetRoot());

            instance.SetActive(false);
            ResetTransform(instance, prefab, scaleMultiplier);
            instance.transform.position = position;
            _active.Add(instance);
            instance.SetActive(true);
            RestartParticles(instance);
            return instance;
        }

        public void Release(GameObject prefab, GameObject instance)
        {
            if (!_active.Remove(instance) || instance == null || prefab == null) return;

            instance.SetActive(false);
            ResetTransform(instance, prefab, 1f);

            if (!_free.TryGetValue(prefab, out var stack))
                _free[prefab] = stack = new Stack<GameObject>();
            stack.Push(instance);
        }

        private GameObject PopFree(GameObject prefab)
        {
            if (!_free.TryGetValue(prefab, out var stack)) return null;

            while (stack.Count > 0)
            {
                var instance = stack.Pop();
                if (instance != null) return instance;
            }

            return null;
        }

        private Transform GetRoot()
        {
            if (_root == null)
                _root = new GameObject(_rootName).transform;
            return _root;
        }

        private void ResetTransform(GameObject instance, GameObject prefab, float scaleMultiplier)
        {
            var t = instance.transform;
            if (t.parent != GetRoot()) t.SetParent(_root, false);
            t.localPosition = Vector3.zero;
            t.localRotation = prefab.transform.localRotation;
            t.localScale = prefab.transform.localScale * scaleMultiplier;
        }

        private static void RestartParticles(GameObject instance)
        {
            if (!instance.TryGetComponent<ParticleSystem>(out var ps))
            {
                foreach (var child in instance.GetComponentsInChildren<ParticleSystem>(true))
                {
                    child.Clear(false);
                    child.Play(false);
                }
                return;
            }

            ps.Clear(true);
            ps.Play(true);
        }
    }
}
