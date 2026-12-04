using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Player
{
    /// <summary>
    /// Pool VFX đặt ở toạ độ world (không bám entity), theo từng prefab.
    /// Spawn và Release reset transform về prefab. Spawn phát lại particle từ đầu.
    /// Instance bị Unity huỷ (đổi scene) được bỏ qua và tạo mới.
    /// </summary>
    public sealed class WorldVfxPool : System.IDisposable
    {
        private readonly string _rootName;
        private Transform _root;
        private Transform _inactiveParent;
        private readonly Dictionary<GameObject, Stack<GameObject>> _free = new();
        private readonly Dictionary<GameObject, GameObject> _active = new();
        private readonly List<GameObject> _destroyedActive = new();
        private bool _disposed;

        public WorldVfxPool(string rootName)
        {
            _rootName = rootName;
        }

        public int CountActive => _active.Count;

        /// <summary>Thời gian particle của prefab chạy hết: max(startDelay + startLifetime) của các system đang bật và có emission.</summary>
        public static float EstimateLifetime(GameObject prefab)
        {
            if (prefab == null) return 0f;

            var longest = 0f;
            foreach (var ps in prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (!ps.gameObject.activeSelf || !ps.emission.enabled) continue;
                var main = ps.main;
                longest = Mathf.Max(longest, main.startDelay.constantMax + main.startLifetime.constantMax);
            }

            return longest;
        }

        public int CountFree(GameObject prefab) => prefab != null && _free.TryGetValue(prefab, out var s) ? s.Count : 0;

        public GameObject Spawn(GameObject prefab, Vector3 position, float scaleMultiplier = 1f)
        {
            if (_disposed || prefab == null) return null;

            RemoveDestroyedActive();
            var instance = PopFree(prefab) ?? CreateInactiveInstance(prefab);

            instance.SetActive(false);
            ResetTransform(instance, prefab, scaleMultiplier);
            instance.transform.position = position;
            _active.Add(instance, prefab);
            instance.SetActive(true);
            RestartParticles(instance);
            return instance;
        }

        public void Release(GameObject instance)
        {
            if (ReferenceEquals(instance, null) || !_active.Remove(instance, out var prefab) || instance == null)
                return;

            instance.SetActive(false);
            if (_disposed || instance == null) return;
            if (prefab == null)
            {
                DestroyGameObject(instance);
                return;
            }

            ResetTransform(instance, prefab, 1f);

            if (!_free.TryGetValue(prefab, out var stack))
                _free[prefab] = stack = new Stack<GameObject>();
            stack.Push(instance);
        }

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            _active.Clear();
            _free.Clear();

            if (_root != null)
                DestroyGameObject(_root.gameObject);

            _root = null;
            _inactiveParent = null;
        }

        private void RemoveDestroyedActive()
        {
            foreach (var instance in _active.Keys)
                if (instance == null) _destroyedActive.Add(instance);

            foreach (var instance in _destroyedActive)
                _active.Remove(instance);

            _destroyedActive.Clear();
        }

        private GameObject CreateInactiveInstance(GameObject prefab)
        {
            if (_inactiveParent == null)
            {
                var inactiveParent = new GameObject("Inactive");
                inactiveParent.SetActive(false);
                _inactiveParent = inactiveParent.transform;
                _inactiveParent.SetParent(GetRoot(), false);
            }

            return Object.Instantiate(prefab, _inactiveParent);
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
                    child.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    child.Play(false);
                }
                return;
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play(true);
        }

        private static void DestroyGameObject(GameObject instance)
        {
            if (Application.isPlaying)
                Object.Destroy(instance);
            else
                Object.DestroyImmediate(instance);
        }
    }
}
