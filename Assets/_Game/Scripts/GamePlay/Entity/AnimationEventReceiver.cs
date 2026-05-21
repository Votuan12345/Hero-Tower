using System;
using UnityEngine;

namespace HeroTower.Entities
{
    /// <summary>
    /// Gắn vào prefab. Animation Event gọi AnimComplete() cuối clip.
    /// Phase 1: chưa dùng. Phase 2: replace UniTask.Delay stub.
    /// </summary>
    public class AnimationEventReceiver : MonoBehaviour
    {
        public event Action OnAnimationComplete;

        // Gọi từ Animation Event
        public void AnimComplete() => OnAnimationComplete?.Invoke();
    }
}