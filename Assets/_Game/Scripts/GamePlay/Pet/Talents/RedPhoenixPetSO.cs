using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_RedPhoenix", menuName = "HeroTower/Pet/Red Phoenix")]
    public class RedPhoenixPetSO : PetDataSO
    {
        [Tooltip("Lúc hero sống lại: vòng sóng + chớp + huy hiệu trên đầu hero.")]
        public GameObject reviveVfx;

        [Header("Rebirth")]
        [Tooltip("Chỗ phượng hoàng bay tới, so với chân hero.")]
        public Vector2 hoverOffset = new(0f, 5.6f);
        [Min(0.01f)] public float hoverFlyDuration = 0.35f;
        public float liftHeight = 1.2f;
        [Min(0.01f)] public float liftDuration = 0.45f;
        [Min(0.01f)] public float dropDuration = 0.35f;
        [Tooltip("Time.timeScale từ lúc bay tới đến lúc hero sống lại.")]
        [Range(0.2f, 1f)] public float slowTimeScale = 0.7f;

        [Header("Camera")]
        [Range(0.5f, 1f)] public float cameraZoom = 0.75f;
        [Min(0.01f)] public float cameraZoomDuration = 0.5f;
        [Range(1f, 1.5f)] public float cameraBurstZoom = 1.05f;
        [Min(0.01f)] public float cameraBurstDuration = 0.2f;
        [Min(0.01f)] public float cameraReturnDuration = 1.1f;
        public DG.Tweening.Ease cameraEase = DG.Tweening.Ease.InOutSine;

        [Header("VFX")]
        [Tooltip("Quầng vàng tụ quanh phượng hoàng lúc bay tới.")]
        public GameObject gatherVfx;
        [Tooltip("Lông lửa rơi từ phượng hoàng khi bắt đầu dang cánh.")]
        public GameObject featherRainVfx;
        [Tooltip("Vị trí gốc prefab so với pet. Bù độ cao có sẵn của emitter để lông rơi từ thân pet.")]
        public Vector2 featherRainOffset = new(0f, -1.4f);
        [Tooltip("Cột sáng + hào quang + đôi cánh lửa sau lưng hero (spawn ở chân, nâng theo hero).")]
        public GameObject rebirthVfx;
        [Tooltip("Bụi sáng lúc hero đáp xuống.")]
        public GameObject landVfx;
        public Vector2 bodyOffset = new(0f, 1f);

        public override PetTalent CreateTalent() => new RedPhoenixTalent(this);
    }

    public static class PhoenixMath
    {
        public static float LiftAt(float t, float height)
        {
            float k = 1f - Mathf.Clamp01(t);
            return height * (1f - k * k * k);
        }

        public static float DropAt(float t, float height)
        {
            float k = Mathf.Clamp01(t);
            return height * (1f - k * k);
        }
    }

    public class RedPhoenixTalent : PetTalent, IPetDeathGuard, IPetReviveShow
    {
        private readonly RedPhoenixPetSO _data;
        private bool _used;

        public RedPhoenixTalent(RedPhoenixPetSO data) : base(data) => _data = data;

        public bool CanGuard => !_used;
        public void Consume() => _used = true;
        public override void BeginRun() => _used = false;

        public async UniTask PlayReviveAsync(PetReviveContext ctx, IPetActor actor, Action revive, CancellationToken ct)
        {
            var player = ctx.Player;
            var camera = ctx.Camera;
            if (player == null)
            {
                await actor.PlayAnimAsync(PetAnimRole.Revive, ct, revive);
                return;
            }

            var vfx = new PhoenixRebirthVfx(_data, player.SpineAnimator != null ? player.SpineAnimator.MainRenderer : null);
            bool slowed = false;
            try
            {
                var feet = player.transform.position;
                var hover = feet + (Vector3)_data.hoverOffset;
                actor.FaceTarget(feet);

                if (Mathf.Approximately(Time.timeScale, 1f))
                {
                    Time.timeScale = _data.slowTimeScale;
                    slowed = true;
                }

                var closeUp = camera != null
                    ? UniTask.WhenAll(
                        camera.FocusWorldPositionAsync(player.GetCenterPosition(), _data.cameraZoomDuration, _data.cameraEase, ct),
                        camera.ZoomToAsync(_data.cameraZoom, _data.cameraZoomDuration, _data.cameraEase, ct))
                    : UniTask.CompletedTask;
                vfx.Gather(actor.Position + (Vector3)_data.bodyOffset);
                actor.PlayMoveLoop();
                await UniTask.WhenAll(FlyAsync(actor, actor.Position, _data.followOffset.y, hover, _data.hoverOffset.y, ct), closeUp);

                vfx.FeatherRain(actor.Position);
                var lift = UniTask.CompletedTask;
                await actor.PlayAnimAsync(PetAnimRole.Revive, ct, () =>
                {
                    vfx.Rebirth(feet);
                    lift = LiftAsync(player, ct);
                });
                await lift;

                revive?.Invoke();
                vfx.Revived(player.GetCenterPosition());
                if (slowed && Mathf.Approximately(Time.timeScale, _data.slowTimeScale))
                    Time.timeScale = 1f;
                slowed = false;

                if (camera != null)
                    await camera.ZoomToAsync(_data.cameraBurstZoom * _data.cameraZoom, _data.cameraBurstDuration,
                        DG.Tweening.Ease.OutBack, ct);

                var back = camera != null
                    ? UniTask.WhenAll(
                        camera.ReturnToFollowAsync(_data.cameraReturnDuration, _data.cameraEase, ct),
                        camera.RestoreZoomAsync(_data.cameraReturnDuration, _data.cameraEase, ct))
                    : UniTask.CompletedTask;
                await DropAsync(player, ct);
                vfx.Land(feet);
                actor.FaceTarget(ctx.FollowPosition);
                actor.PlayMoveLoop();
                await UniTask.WhenAll(FlyAsync(actor, actor.Position, _data.hoverOffset.y, ctx.FollowPosition, _data.followOffset.y, ct), back);
            }
            finally
            {
                if (slowed && Mathf.Approximately(Time.timeScale, _data.slowTimeScale))
                    Time.timeScale = 1f;
                player.SetVisualLift(0f);
                if (ct.IsCancellationRequested)
                    vfx.Clear();
            }
        }

        private async UniTask FlyAsync(IPetActor actor, Vector3 from, float fromHeight, Vector3 to, float toHeight,
            CancellationToken ct)
        {
            for (float t = 0f; t < _data.hoverFlyDuration; t += Time.deltaTime)
            {
                float k = t / _data.hoverFlyDuration;
                float eased = k * k * (3f - 2f * k);
                actor.MoveToGuardPosition(Vector3.Lerp(from, to, eased), Mathf.Lerp(fromHeight, toHeight, eased));
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
            actor.MoveToGuardPosition(to, toHeight);
        }

        private async UniTask LiftAsync(Player.PlayerController player, CancellationToken ct)
        {
            for (float t = 0f; t < _data.liftDuration; t += Time.deltaTime)
            {
                player.SetVisualLift(PhoenixMath.LiftAt(t / _data.liftDuration, _data.liftHeight));
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
            player.SetVisualLift(_data.liftHeight);
        }

        private async UniTask DropAsync(Player.PlayerController player, CancellationToken ct)
        {
            for (float t = 0f; t < _data.dropDuration; t += Time.deltaTime)
            {
                player.SetVisualLift(PhoenixMath.DropAt(t / _data.dropDuration, _data.liftHeight));
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
            player.SetVisualLift(0f);
        }
    }

    // Phần hình ảnh màn hồi sinh, dùng chung cho talent và scene preview.
    public sealed class PhoenixRebirthVfx
    {
        private readonly RedPhoenixPetSO _data;
        private readonly Renderer _sortingReference;
        private readonly List<GameObject> _owned = new();

        public PhoenixRebirthVfx(RedPhoenixPetSO data, Renderer sortingReference)
        {
            _data = data;
            _sortingReference = sortingReference;
        }

        private void Spawn(GameObject prefab, Vector3 at, float lifetime = 3f)
        {
            var instance = PetVfx.Spawn(prefab, at, lifetime);
            PetVfx.MatchSorting(instance, _sortingReference);
            if (instance != null)
                _owned.Add(instance);
        }

        public void Gather(Vector3 at) => Spawn(_data.gatherVfx, at);
        public void FeatherRain(Vector3 petPosition) => Spawn(_data.featherRainVfx, petPosition + (Vector3)_data.featherRainOffset);
        public void Rebirth(Vector3 feet) => Spawn(_data.rebirthVfx, feet, 4f);
        public void Revived(Vector3 heroCenter) => Spawn(_data.reviveVfx, heroCenter);
        public void Land(Vector3 feet) => Spawn(_data.landVfx, feet);

        // Chỉ gọi khi bị huỷ giữa chừng (Restart); bình thường hạt tự tắt theo lifetime.
        public void Clear()
        {
            foreach (var go in _owned)
                if (go != null)
                    UnityEngine.Object.Destroy(go);
            _owned.Clear();
        }
    }
}
