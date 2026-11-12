using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Gameplay;
using HeroTower.Map;
using HeroTower.Relic;
using HeroTower.Shared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;

namespace HeroTower.Player
{
    internal sealed class LeverInteraction
    {
        private readonly PlayerController _player;
        private CancellationTokenSource _leverSkipCts;

        public LeverInteraction(PlayerController player)
        {
            _player = player;
        }

        public void CollectLever(MapNode node)
        {
            var lever = node.Entities.OfType<LeverEntity>().FirstOrDefault(l => l != null && l.IsActive && !l.IsActivated);
            if (lever == null)
            {
                _player.StateMachine.ChangeState(_player.StateMachine.IdleState);
                _player.RefreshReachableGroundRings();
                return;
            }

            _player.ResetInteractionCts();
            ActivateLeverAsync(lever, _player.InteractionToken).Forget();
        }

        public void SkipLeverCameraFocus() => _leverSkipCts?.Cancel();

        private async UniTaskVoid ActivateLeverAsync(LeverEntity lever, CancellationToken ct)
        {
            _player.SetInputEnabled(false);
            _player.SpineAnimator?.PlayIdle();

            var target = ResolveSingleLeverCameraTarget(lever.TriggerId);

            try
            {
                await RunCameraFocusAsync(
                    target.HasTarget,
                    target.WorldPosition,
                    token => RunLeverActivationSequenceAsync(lever, target, token),
                    ct);
            }
            finally
            {
                PlayerInteractionCommon.ReturnToIdleIfAlive(_player);
            }
        }

        // Multi-Phase: mở cửa thoát phase + camera lia tới cửa giống lever (có nút Skip).
        // Không đổi state player — caller (GameManager) gọi ResumeAfterPhaseGoal sau đó.
        public async UniTask RevealPhaseExitAsync(DoorEntity door, CancellationToken ct)
        {
            if (door == null) return;

            door.Open();
            await RunCameraFocusAsync(
                true,
                door.transform.position,
                token => door.WaitForOpenAsync().AttachExternalCancellation(token),
                ct);
        }

        // Pan camera tới target song song với sequence; nút Skip huỷ phần chờ và trả camera ngay.
        // Dùng chung cho lever và cửa thoát phase. Cancellation (Skip / Home / Restart) được nuốt tại đây.
        private async UniTask RunCameraFocusAsync(
            bool hasTarget,
            Vector3 worldTarget,
            Func<CancellationToken, UniTask> sequence,
            CancellationToken ct)
        {
            var cameraController = _player.CameraController;
            var cameraFocused = false;

            _leverSkipCts?.Cancel();
            _leverSkipCts?.Dispose();
            _leverSkipCts = CancellationTokenSource.CreateLinkedTokenSource(ct); // linked -> ct thật (Home/Restart) huỷ vẫn kéo theo huỷ skip token
            var skipToken = _leverSkipCts.Token;

            try
            {
                if (hasTarget && cameraController != null)
                {
                    cameraController.SetInputEnabled(false);
                    cameraController.FocusWorldPositionAsync(worldTarget, ct).Forget(); // pan song song với sequence
                    cameraFocused = true;
                    EventBus<LeverCameraFocusChangedEvent>.Raise(new LeverCameraFocusChangedEvent { Active = true });
                }

                await sequence(ct).AttachExternalCancellation(skipToken);

                if (cameraFocused)
                    await cameraController.ReturnToFollowAsync(skipToken);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                EventBus<LeverCameraFocusChangedEvent>.Raise(new LeverCameraFocusChangedEvent { Active = false });

                _leverSkipCts?.Dispose();
                _leverSkipCts = null;

                if (cameraFocused && cameraController != null)
                {
                    cameraController.SnapToFollowTarget();
                    cameraController.SetInputEnabled(true);
                }
            }
        }

        private static async UniTask RunLeverActivationSequenceAsync(LeverEntity lever, LeverCameraTarget target, CancellationToken ct)
        {
            await lever.ActivateAsync(ct);

            if (target.Door != null)
                await target.Door.WaitForOpenAsync().AttachExternalCancellation(ct);
            else if (target.Fog != null)
                await target.Fog.WaitForClearAsync().AttachExternalCancellation(ct);
        }

        private static LeverCameraTarget ResolveSingleLeverCameraTarget(int triggerId)
        {
            var mapController = MapController.Current;
            if (mapController == null) return LeverCameraTarget.None;

            DoorEntity matchedDoor = null;
            FogArea matchedFog = null;
            var matchCount = 0;

            foreach (var node in mapController.GetAllNodes())
            {
                foreach (var entity in node.Entities)
                {
                    if (entity is DoorEntity door && door.WouldOpenOnTrigger(triggerId))
                    {
                        matchedDoor = door;
                        matchCount++;
                    }
                }
            }

            foreach (var fog in mapController.GetAllFogAreas())
            {
                if (fog != null && fog.WouldClearOnTrigger(triggerId))
                {
                    matchedFog = fog;
                    matchCount++;
                }
            }

            if (matchCount != 1)
                return LeverCameraTarget.None; // 0 hoặc >1 -> giữ nguyên behavior cũ, không pan

            return matchedDoor != null
                ? LeverCameraTarget.ForDoor(matchedDoor)
                : LeverCameraTarget.ForFog(matchedFog);
        }

        private readonly struct LeverCameraTarget
        {
            public readonly bool HasTarget;
            public readonly Vector3 WorldPosition;
            public readonly DoorEntity Door;
            public readonly FogArea Fog;

            private LeverCameraTarget(bool hasTarget, Vector3 worldPosition, DoorEntity door, FogArea fog)
            {
                HasTarget = hasTarget;
                WorldPosition = worldPosition;
                Door = door;
                Fog = fog;
            }

            public static LeverCameraTarget None => default;

            public static LeverCameraTarget ForDoor(DoorEntity door) =>
                new(true, door.transform.position, door, null);

            public static LeverCameraTarget ForFog(FogArea fog) =>
                new(true, fog.GetFocusWorldPosition(), null, fog);
        }
    }
}
