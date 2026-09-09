using System.Threading;
using Spine.Unity;
using UnityEngine;
using Cysharp.Threading.Tasks;
using Game.Core;
using System.Collections.Generic;

namespace HeroTower.Entities
{
    public enum ChestOpenDirection
    {
        Left,
        Right,
        Up,
        Down
    }

    [System.Serializable]
    public struct VfxChestLocalPosition
    {
        public ChestOpenDirection Direction;
        public Vector3 localPos;
    }

    public class ChestSpineAnimator : MonoBehaviour
    {
        [SerializeField] protected SkeletonAnimation skeletonAnimation;
        [SerializeField] protected GameObject vfxOpenChest;
        [SerializeField] protected List<VfxChestLocalPosition> vfxChestLocalPositions;
        [SerializeField] protected bool supportsDirectionalOpen;

        protected const string AnimIdle = "idle";
        protected const string AnimOpen = "open";

        protected const string AnimOpenUp = "open1";
        protected const string AnimOpenDown = "open2";
        protected const string AnimOpenLeft = "open3";
        protected const string AnimOpenRight = "open4";

        public bool SupportsDirectionalOpen => supportsDirectionalOpen;

        public virtual void Init()
        {
            ResetToIdle();
        }

        protected virtual void ResetToIdle()
        {
            PlayIdle();
            if (vfxOpenChest != null) vfxOpenChest.SetActive(false);
        }

        public virtual void PlayIdle()
        {
            SpineAnimationUtility.TryPlayLoop(skeletonAnimation, AnimIdle);
        }

        public UniTask PlayOpenAsync(CancellationToken ct)
        {
            return SpineAnimationUtility.PlayOneShotAsync(
                skeletonAnimation,
                AnimOpen,
                ct);
        }

        public UniTask PlayOpenAsync(ChestOpenDirection direction, CancellationToken ct)
        {
            return SpineAnimationUtility.PlayOneShotAsync(
                skeletonAnimation,
                supportsDirectionalOpen ? GetOpenAnimName(direction) : AnimOpen,
                ct);
        }

        protected virtual string GetOpenAnimName(ChestOpenDirection direction)
        {
            return direction switch
            {
                ChestOpenDirection.Left => AnimOpenLeft,
                ChestOpenDirection.Right => AnimOpenRight,
                ChestOpenDirection.Up => AnimOpenUp,
                ChestOpenDirection.Down => AnimOpenDown,
                _ => AnimOpen
            };
        }

        public virtual void ShowVfxOpenChest(bool show)
        {
            if (vfxOpenChest != null) vfxOpenChest.SetActive(show);
        }

        public virtual void ShowVfxOpenChest(bool show, ChestOpenDirection direction)
        {
            if (vfxOpenChest != null) vfxOpenChest.SetActive(show);

            if (show)
            {
                if(vfxChestLocalPositions == null || vfxChestLocalPositions.Count == 0)
                {
                    GameLogger.LogWarning($"[ChestSpineAnimator] No VFX local position defined for chest open direction: {direction}");
                    return;
                }

                vfxOpenChest.transform.localPosition = vfxChestLocalPositions.Find(x => x.Direction == direction).localPos;
            }
        }
    }

    public static class ChestOpenDirectionResolver
    {
        public static ChestOpenDirection GetOpposite(Vector3 chestPosition, Vector3 playerPosition, bool isModelMirrored)
        {
            var delta = playerPosition - chestPosition;

            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
            {
                var direction = delta.x >= 0f ? ChestOpenDirection.Left : ChestOpenDirection.Right;
                return isModelMirrored ? Flip(direction) : direction;
            }

            return delta.y >= 0f ? ChestOpenDirection.Down : ChestOpenDirection.Up;
        }

        private static ChestOpenDirection Flip(ChestOpenDirection direction)
        {
            return direction == ChestOpenDirection.Left ? ChestOpenDirection.Right : ChestOpenDirection.Left;
        }
    }
}
