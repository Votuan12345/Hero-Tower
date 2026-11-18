using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Pet
{
    public static class PetVfx
    {
        private const float DefaultLifetime = 3f;

        public static GameObject Spawn(GameObject prefab, Vector3 position, float lifetime = DefaultLifetime)
        {
            if (prefab == null) return null;

            var instance = Object.Instantiate(prefab, position, Quaternion.identity);
            Object.Destroy(instance, lifetime);
            return instance;
        }

        public static async UniTask FlyAsync(GameObject prefab, Vector3 from, Vector3 to, float duration, CancellationToken ct)
        {
            if (prefab == null || duration <= 0f) return;

            var instance = Object.Instantiate(prefab, from, Quaternion.identity);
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
