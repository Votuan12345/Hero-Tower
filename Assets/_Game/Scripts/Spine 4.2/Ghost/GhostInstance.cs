using DG.Tweening;
using UnityEngine;

namespace GhostTrail
{
    /// <summary>
    /// Represents the LIFECYCLE of a pooled Ghost: spawn -> fade -> notify the GhostPool when the
    /// fade has finished. It does not render anything itself (delegated to GhostRenderer), nor does
    /// it decide when to return to the pool or be reclaimed early—that policy belongs to GhostPool.
    /// </summary>
    [RequireComponent(typeof(GhostRenderer))]
    public sealed class GhostInstance : MonoBehaviour
    {
        private GhostRenderer ghostRenderer;
        private Tweener fadeTweener;

        private GhostPool ownerPool;
        private int slotIndex;

        private Gradient colorOverFade;
        private float initialAlphaMultiplier = 1f;
        private float life = 1f; // 1 = just spawned, 0 = completely faded out

        // Cache the most recently applied FadeTime to avoid calling ChangeValues(), which boxes
        // two float values into objects and therefore generates GC allocations. During normal
        // gameplay, the settings rarely change between dashes, so this branch typically executes
        // only once.
        private float appliedFadeTime = -1f;

        private void Awake()
        {
            ghostRenderer = GetComponent<GhostRenderer>();

            // The Tween is created exactly ONCE and reused via Restart() on every Spawn.
            // SetAutoKill(false) prevents DOTween from destroying the tween (and generating GC)
            // after completion, avoiding a new Tweener allocation every time the character dashes.
            fadeTweener = DOTween.To(() => life, ApplyLife, 0f, 1f)
                .SetAutoKill(false)
                .OnComplete(HandleFadeComplete)
                .Pause();
        }

        /// <summary>
        /// Activates the Ghost by matching the source's world pose, capturing a visual snapshot,
        /// and starting the fade animation.
        /// </summary>
        /// <param name="source">The character's Transform at the moment the Ghost is spawned.</param>
        /// <param name="sourceMesh">The Mesh already baked by Spine for the current frame.</param>
        /// <param name="sourceMaterials">The character's current materials (already cached by the caller, so no allocation occurs per spawn).</param>
        /// <param name="ghostShader">Optional custom shader for the Ghost. Can be null.</param>
        /// <param name="settings">Fade and color configuration.</param>
        /// <param name="ownerPool">The pool that owns this Ghost. Used to notify the pool when the
        /// fade completes (instead of using an Action&lt;T&gt; callback, avoiding closure allocations
        /// on every spawn).</param>
        /// <param name="slotIndex">The ring-buffer slot occupied by this Ghost in <paramref name="ownerPool"/>.</param>
        public void Spawn(Transform source, Mesh sourceMesh, Material[] sourceMaterials, Shader ghostShader,
            GhostTrailSettings settings, GhostPool ownerPool, int slotIndex)
        {
            this.ownerPool = ownerPool;
            this.slotIndex = slotIndex;
            colorOverFade = settings.ColorOverFade;
            initialAlphaMultiplier = settings.InitialAlpha;

            SnapTransformTo(source);
            ghostRenderer.ApplySnapshot(sourceMesh, sourceMaterials, ghostShader);
            ghostRenderer.Show();

            life = 1f;
            ApplyLife(1f);

            if (!Mathf.Approximately(appliedFadeTime, settings.FadeTime))
            {
                fadeTweener.ChangeValues(1f, 0f, settings.FadeTime);
                appliedFadeTime = settings.FadeTime;
            }
            fadeTweener.SetEase(settings.FadeEase);
            fadeTweener.Restart();
        }

        /// <summary>
        /// Immediately stops the fade and hides the Ghost without waiting for the tween to complete
        /// naturally. Used when the Ghost is reclaimed early by the GhostPool.
        /// </summary>
        public void ForceStop()
        {
            fadeTweener.Pause();
            ghostRenderer.Hide();
        }

        private void SnapTransformTo(Transform source)
        {
            // "Parent trick": temporarily parent the Ghost to the source for exactly one frame so
            // Unity computes the correct world position, rotation, and scale automatically—even if
            // the source is inside a hierarchy with non-uniform scaling. The Ghost is then
            // immediately unparented while preserving the computed world transform.
            //
            // This avoids manually decomposing the world transformation matrix, which is error-prone
            // when shear or non-uniform scaling is involved. This is the same technique used by
            // Esoteric's original SkeletonGhost implementation.
            Transform t = transform;
            Transform originalParent = t.parent;
            t.SetParent(source, worldPositionStays: false);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            t.SetParent(originalParent, worldPositionStays: true);
        }

        private void ApplyLife(float t)
        {
            life = t;
            Color color = colorOverFade.Evaluate(t);
            color.a *= initialAlphaMultiplier;
            ghostRenderer.SetColor(color);
        }

        private void HandleFadeComplete()
        {
            ghostRenderer.Hide();
            ownerPool?.NotifyFadeComplete(slotIndex, this);
        }

        private void OnDestroy()
        {
            fadeTweener?.Kill();
        }
    }
}