using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Pet
{
    public static class PetVfx
    {
        private const float DefaultLifetime = 3f;

        public static GameObject Spawn(GameObject prefab, Vector3 position, float lifetime = DefaultLifetime)
            => Spawn(prefab, position, Quaternion.identity, lifetime);

        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime = DefaultLifetime)
        {
            if (prefab == null) return null;

            var instance = Object.Instantiate(prefab, position, rotation);
            Object.Destroy(instance, lifetime);
            return instance;
        }

        public static GameObject Scale(GameObject instance, float scale)
        {
            if (instance != null && !Mathf.Approximately(scale, 1f))
                instance.transform.localScale *= scale;
            return instance;
        }

        // sortingOrder trên prefab là độ lệch so với reference (âm = vẽ sau). Chỉ gọi 1 lần cho mỗi instance mới.
        public static void MatchSorting(GameObject instance, Renderer reference)
        {
            if (instance == null || reference == null) return;

            foreach (var r in instance.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                r.sortingLayerID = reference.sortingLayerID;
                r.sortingOrder += reference.sortingOrder;
            }
        }

        public static async UniTask FlyAsync(GameObject prefab, Vector3 from, Vector3 to, float duration, CancellationToken ct,
            Renderer sortingReference = null, float scale = 1f)
        {
            if (prefab == null || duration <= 0f) return;

            var instance = Scale(Object.Instantiate(prefab, from, Quaternion.identity), scale);
            MatchSorting(instance, sortingReference);
            try
            {
                for (float t = 0f; t < duration; t += Time.deltaTime)
                {
                    instance.transform.position = Vector3.Lerp(from, to, t / duration);
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                }
            }
            finally
            {
                if (instance != null) Object.Destroy(instance);
            }
        }
    }
}
