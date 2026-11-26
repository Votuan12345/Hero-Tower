using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Camera;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Pet;
using HeroTower.Player;
using UnityEngine;

namespace HeroTower.Level
{
    // Hạ boss phase 1 của level dùng thử → pet đi ra từ cửa thoát phase, về theo player.
    // Pet thử chỉ đổi ở runtime (không ghi save): StartLevel kế tiếp đọc lại pet đang trang bị.
    [Serializable]
    public sealed class PetTrialCutscene
    {
        [SerializeField] private int trialLevelId = 4;
        [SerializeField] private PetDataSO pet;
        [SerializeField, Min(0f)] private float doorFocusDuration = 0.6f;
        [SerializeField, Min(0f)] private float fadeInDuration = 0.6f;
        [Tooltip("Tốc độ pet đi từ cửa về player (follow thường ~7.75).")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 4f;
        [SerializeField, Min(0.1f)] private float cameraFollowSharpness = 8f;
        [SerializeField, Min(0f)] private float holdAfterArrive = 0.8f;
        [SerializeField] private GameObject heartVfx;
        [Tooltip("Popup \"0\" trên đầu pet; tắt nếu che pet.")]
        [SerializeField] private bool showZeroPopup = true;

        private CameraController _camera;
        private PlayerController _player;
        private GameplayHudGate _hudGate;

        public void Initialize(CameraController camera, PlayerController player, GameplayHudGate hudGate)
        {
            _camera = camera;
            _player = player;
            _hudGate = hudGate;
        }

        public bool HasPending(int levelId, int phaseIndex) =>
            pet != null && _player != null && _player.Pet != null && phaseIndex == 0 && levelId == trialLevelId;

        public async UniTask PlayAsync(DoorEntity door, CancellationToken ct)
        {
            var petController = _player.Pet;
            _hudGate?.Lock(HudLockReason.Tutorial);
            _player.LockInput(PlayerInputLock.Tutorial);
            _camera?.SetInputEnabled(false);

            try
            {
                door.Open();
                if (_camera != null)
                    await _camera.FocusWorldPositionAsync(door.transform.position, doorFocusDuration, ct);

                petController.BeginRun(pet, true);
                var entrance = petController.PlayTrialEntranceAsync(
                    BuildRoute(door), door.WaitForOpenAsync(), fadeInDuration, walkSpeed, heartVfx, showZeroPopup, ct);
                await FollowWithCameraAsync(entrance, petController, door.transform.position, ct);

                if (holdAfterArrive > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(holdAfterArrive), cancellationToken: ct);
                if (_camera != null)
                    await _camera.ReturnToFollowAsync(ct);
            }
            finally
            {
                _camera?.SetInputEnabled(true);
                _player.UnlockInput(PlayerInputLock.Tutorial);
                _hudGate?.Unlock(HudLockReason.Tutorial);
            }
        }

        private async UniTask FollowWithCameraAsync(UniTask entrance, PetController petController, Vector3 focus, CancellationToken ct)
        {
            while (entrance.Status == UniTaskStatus.Pending)
            {
                if (_camera != null)
                {
                    focus = Vector3.Lerp(focus, petController.Position, 1f - Mathf.Exp(-cameraFollowSharpness * Time.deltaTime));
                    _camera.FocusWorldPositionAsync(focus, 0f, ct).Forget();
                }

                await UniTask.Yield(PlayerLoopTiming.PreLateUpdate, ct);
            }

            await entrance;
        }

        // Cửa → đường đi giống player (kèm waypoint) → player. Không nối được → đi thẳng từ cửa tới player.
        private List<Vector3> BuildRoute(DoorEntity door)
        {
            var route = new List<Vector3> { door.transform.position };
            var map = MapController.Current;
            var nodes = map != null ? PetTrialPath.FindNodePath(door.OccupiedNode, _player.CurrentNode, n => n.Neighbors) : null;
            if (nodes != null)
                route.AddRange(map.GetFullMovePath(nodes));
            else
                GameLogger.LogWarning("[PetTrialCutscene] Không tìm được đường từ cửa tới player → pet đi thẳng.");

            route.Add(_player.transform.position);
            return route;
        }
    }
}
