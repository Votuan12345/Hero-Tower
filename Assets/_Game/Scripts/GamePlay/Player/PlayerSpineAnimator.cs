using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Shared;
using Spine;
using Spine.Unity;
using UnityEngine;
using AnimationState = Spine.AnimationState;

namespace HeroTower.Player
{
    public class PlayerSpineAnimator : MonoBehaviour
    {
        [SerializeField] private SkeletonAnimation skeletonAnimation;

        [Header("Arrow")]
        [SerializeField] private ArrowProjectile arrowPrefab;
        [SerializeField] private Transform arrowSpawnPoint; // BoneFollower theo bone tay
        [SerializeField] private GameObject idleArrow;
        [SerializeField, Range(0f, 1f)] private float arrowReleaseFraction = 0.6f;

        // Anim name constants
        private const string AnimIdle  = "idle";
        private const string AnimMove  = "move";
        private const string AnimHurt  = "hurt";
        private const string AnimDie   = "die";
        private const string AnimDanceWin    = "dance_win";
        private const string AnimDanceReward = "dance_reward";
        
        private const string EventArrowRelease = "arrow_release";
        
        // ─── Anim name lookup ─────────────────────────────────────────────────────
        private static string GetAttackAnim(WeaponType weapon, bool isA) => weapon switch
        {
            WeaponType.Unarmed => isA ? "unarmed-attacks_kick"  : "unarmed-attacks_punch",
            WeaponType.Sword   => isA ? "sword_attacks_1"       : "sword_attacks_2",
            WeaponType.Bow     => isA ? "bow-attacks_1"         : "bow-attacks_2",
            _                  => "unarmed-attacks_kick"
        };

        // ─── Public API ──────────────────────────────────────────────────────────
        public void PlayIdle() => PlayLoop(AnimIdle);
        public void PlayMove() => PlayLoop(AnimMove);
        public ArrowProjectile ArrowPrefab => arrowPrefab;
        
        public UniTask PlayAttackAsync(WeaponType weapon, bool isA, CancellationToken ct)
        {
            var animName = GetAttackAnim(weapon, isA);
            return weapon == WeaponType.Bow
                ? PlayBowAttackAsync(animName, ct)
                : PlayOneShotAsync(animName, ct);
        }

        public UniTask PlayHurtAsync(CancellationToken ct) => PlayOneShotAsync(AnimHurt, ct);
        public UniTask PlayDieAsync(CancellationToken ct)  => PlayOneShotAsync(AnimDie, ct);

        // Expose cho PlayerAttackState biết vị trí spawn arrow
        public Vector3 ArrowSpawnPosition => arrowSpawnPoint != null
            ? arrowSpawnPoint.position
            : transform.position;

        // ─── Internal ────────────────────────────────────────────────────────────
        private void PlayLoop(string animName)
        {
            skeletonAnimation.AnimationState.SetAnimation(0, animName, loop: true);
        }

        private async UniTask PlayOneShotAsync(string animName, CancellationToken ct)
        {
            var tcs = new UniTaskCompletionSource();

            var trackEntry = skeletonAnimation.AnimationState
                .SetAnimation(0, animName, loop: false);

            trackEntry.Complete += _ => tcs.TrySetResult();
            
            trackEntry.Interrupt += _ => tcs.TrySetResult();

            try
            {
                await tcs.Task.AttachExternalCancellation(ct);
            }
            catch (OperationCanceledException)
            {
                throw;
            }

            skeletonAnimation.AnimationState.AddAnimation(0, AnimIdle, loop: true, delay: 0f);
        }

        private async UniTask PlayBowAttackAsync(string animName, CancellationToken ct)
        {
            var completeTcs = new UniTaskCompletionSource();
            
            AnimationState.TrackEntryDelegate onComplete = null;
            AnimationState.TrackEntryEventDelegate onEvent = null;

            ShowIdleArrow(true);
            
            onComplete = entry =>
            {
                if (entry.Animation.Name != animName) return;
                skeletonAnimation.AnimationState.Complete -= onComplete;
                skeletonAnimation.AnimationState.Event    -= onEvent;
                completeTcs.TrySetResult();
            };

            onEvent = (entry, e) =>
            {
                if (e.Data.Name != EventArrowRelease) return;
                ShowIdleArrow(false);
                OnArrowRelease?.Invoke();
            };

            skeletonAnimation.AnimationState.Complete += onComplete;
            skeletonAnimation.AnimationState.Event    += onEvent;
            skeletonAnimation.AnimationState.SetAnimation(0, animName, loop: false);

            try
            {
                await completeTcs.Task.AttachExternalCancellation(ct);
            }
            catch (OperationCanceledException)
            {
                skeletonAnimation.AnimationState.Complete -= onComplete;
                skeletonAnimation.AnimationState.Event    -= onEvent;
                throw;
            }

            skeletonAnimation.AnimationState.AddAnimation(0, AnimIdle, loop: true, delay: 0f);
        }
        
        public void PlayDanceWinLoop()
        {
            skeletonAnimation.AnimationState.SetAnimation(0, AnimDanceWin, loop: true);
        }

        public void PlayDanceLoop(string animName)
        {
            skeletonAnimation.AnimationState.SetAnimation(0, animName, loop: true);
        }
        
        public void ShowIdleArrow(bool show)
        {
            if (idleArrow != null)
                idleArrow.SetActive(show);
        }
        
        public UniTask PlayDanceRewardAsync(CancellationToken ct)
            => PlayOneShotAsync(AnimDanceReward, ct);
        
        /// <summary>Fire tại frame release của bow attack.</summary>
        public event Action OnArrowRelease;
    }
}