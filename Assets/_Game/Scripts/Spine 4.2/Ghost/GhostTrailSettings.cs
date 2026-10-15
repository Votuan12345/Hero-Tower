using System;
using DG.Tweening;
using UnityEngine;

namespace GhostTrail
{
    [Serializable]
    public sealed class GhostTrailSettings
    {
        [Header("Spawn")]
        [Tooltip("Time interval (in seconds) between two consecutive Ghost spawns while dashing.")]
        [Range(0.01f, 0.5f)]
        [SerializeField] private float spawnInterval = 0.05f;

        [Tooltip("Maximum number of Ghosts allowed to exist SIMULTANEOUSLY. This is also used as " +
                 "both the pool's Prewarm size and Max Size. If Ghosts are spawned faster than " +
                 "they can fade out, the oldest Ghost will have its fade interrupted and be " +
                 "immediately reused instead of creating a new object.")]
        [Range(1, 64)]
        [SerializeField] private int maxGhosts = 10;

        [Header("Fade")]
        [Tooltip("Time (in seconds) for a Ghost to fade from fully spawned to completely invisible.")]
        [Range(0.05f, 2f)]
        [SerializeField] private float fadeTime = 0.35f;

        [Tooltip("Maximum alpha multiplier (0-1) applied to the entire fade curve. " +
                 "Useful for making the Ghost globally more transparent or more opaque without " +
                 "modifying the Gradient below.")]
        [Range(0f, 1f)]
        [SerializeField] private float initialAlpha = 0.6f;

        [Tooltip("Ghost color and alpha over its fade lifetime: the key at time 1 represents a " +
                 "newly spawned Ghost, while the key at time 0 represents a Ghost about to " +
                 "disappear. The alpha read from the Gradient is multiplied by 'Initial Alpha' " +
                 "above.")]
        [SerializeField] private Gradient colorOverFade = CreateDefaultGradient();

        [Tooltip("DOTween easing function applied to the entire fade animation.")]
        [SerializeField] private Ease fadeEase = Ease.OutQuad;

        public float SpawnInterval => spawnInterval;
        public int MaxGhosts => maxGhosts;
        public float FadeTime => fadeTime;
        public float InitialAlpha => initialAlpha;
        public Gradient ColorOverFade => colorOverFade;
        public Ease FadeEase => fadeEase;

        private static Gradient CreateDefaultGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                colorKeys: new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                alphaKeys: new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 1f)
                });
            return gradient;
        }

        public void Validate()
        {
            spawnInterval = Mathf.Max(0.005f, spawnInterval);
            fadeTime = Mathf.Max(0.01f, fadeTime);
            maxGhosts = Mathf.Max(1, maxGhosts);
            initialAlpha = Mathf.Clamp01(initialAlpha);
        }
    }
}