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
        [SerializeField] private GameObject idleArrow;
        [SerializeField, Range(0f, 1f)] private float arrowReleaseFraction = 0.75f;
        [SerializeField] private ArrowProjectile  arrowProjectile;
        
        // Anim name constants
        private const string AnimIdle  = "idle";
        private const string AnimMove  = "move";
        private const string AnimHurt  = "hurt";
        private const string AnimDie   = "die";
        private const string AnimDanceWin    = "dance_win";
        private const string AnimDanceReward = "dance_reward";
        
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
        
        public UniTask PlayAttackAsync(WeaponType weapon, bool isA, CancellationToken ct)
            => PlayOneShotAsync(GetAttackAnim(weapon, isA), ct);

        public UniTask PlayHurtAsync(CancellationToken ct) => PlayOneShotAsync(AnimHurt, ct);
        public UniTask PlayDieAsync(CancellationToken ct)  => PlayOneShotAsync(AnimDie, ct);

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

            if (animName != AnimDie)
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

        public async UniTask PlayBowAttackAsync(bool isA, Vector3 targetPos, CancellationToken ct)
        {
            var animName = GetAttackAnim(WeaponType.Bow, isA);
            ShowIdleArrow(true);
            ShowFlyArrow(false);
            
            void OnSpineEvent(TrackEntry entry, Spine.Event e)
            {
                if (e.Data.Name != "arrow_release") return;
                ShowIdleArrow(false);
                arrowProjectile.transform.position = idleArrow.transform.position;
                arrowProjectile.transform.rotation = idleArrow.transform.rotation;
                
                arrowProjectile?.FlyToAsync(targetPos, ct).Forget();
            }
            
            skeletonAnimation.AnimationState.Event += OnSpineEvent;

            try
            {
                await PlayOneShotAsync(animName, ct);
            }
            finally
            {
                skeletonAnimation.AnimationState.Event -= OnSpineEvent;
            }
        }
        
        public void ShowIdleArrow(bool show)
        {
            if (idleArrow != null)
                idleArrow.SetActive(show);
        }

        public void ShowFlyArrow(bool show)
        {
            if (arrowProjectile != null)
            {
                arrowProjectile.gameObject.SetActive(show);
            }
        }

        public async UniTask ShowIdleArrowAync(CancellationToken ct)
        {
            ShowIdleArrow(true);
            
            await UniTask.Delay(TimeSpan.FromSeconds(arrowReleaseFraction), cancellationToken: ct);
            
            ShowIdleArrow(false);
        }
        
        public UniTask PlayDanceRewardAsync(CancellationToken ct)
            => PlayOneShotAsync(AnimDanceReward, ct);
    }
}
