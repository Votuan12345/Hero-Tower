using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_DominanceDragon", menuName = "HeroTower/Pet/Dominance Dragon")]
    public class DominanceDragonPetSO : PetDataSO
    {
        [Min(0)] public int playerPowerBonus = 25;
        public GameObject playerBuffVfx;

        [Header("Miệng (gốc lửa / sóng)")]
        public string mouthBone = "dragon_head_idle";
        public Vector2 mouthOffset;

        [Header("Phase đầu (diễn đầy đủ)")]
        [Tooltip("Chỗ rồng bay tới để rống, so với hero, x theo hướng mục tiêu.")]
        public Vector2 standOffset = new(1.2f, 2f);
        [Min(0.01f)] public float flyDuration = 0.3f;
        [Tooltip("Thời gian sóng lan từ miệng tới mục tiêu xa nhất (camera lia cùng lúc).")]
        [Min(0.05f)] public float waveTravelDuration = 1.1f;

        [Header("Camera phase đầu")]
        [Tooltip("Lúc bay lên + gồng: camera lại gần rồng (size × hệ số).")]
        [Range(0.5f, 1f)] public float cameraCloseZoom = 0.82f;
        [Min(0.01f)] public float cameraCloseDuration = 0.45f;
        [Tooltip("Lúc rống: giật lùi ra rộng (size × hệ số) cho 'đã'.")]
        [Range(1f, 1.6f)] public float cameraRoarZoom = 1.15f;
        [Min(0.01f)] public float cameraRoarZoomDuration = 0.22f;
        public DG.Tweening.Ease cameraRoarZoomEase = DG.Tweening.Ease.OutBack;
        public DG.Tweening.Ease cameraPanEase = DG.Tweening.Ease.InOutSine;
        [Tooltip("Dừng lại ở mục tiêu xa nhất để nhìn kết quả.")]
        [Min(0f)] public float cameraEndHold = 0.4f;
        [Min(0.01f)] public float cameraReturnDuration = 1.3f;
        public DG.Tweening.Ease cameraReturnEase = DG.Tweening.Ease.InOutSine;

        [Header("Phase 2+ (bản gọn)")]
        [Min(0.05f)] public float quickWaveDuration = 0.4f;

        [Header("VFX")]
        [Tooltip("Lửa hút vào miệng lúc gồng.")]
        public GameObject chargeVfx;
        [Tooltip("Lửa phụt + khói ở miệng lúc rống.")]
        public GameObject roarBurstVfx;
        [Tooltip("Vòng sóng âm: tâm ở miệng, code cho nở sao cho mép vòng luôn ở giữa camera.")]
        public GameObject waveRingVfx;
        [Tooltip("Bán kính dải sáng / size hạt của prefab vòng (pet_ring.png: dải ở 75% nửa quad = 0.375). Đổi texture thì chỉnh số này.")]
        [Range(0.1f, 1f)] public float waveRingEdgeRatio = 0.375f;
        [Tooltip("Từ tỉ lệ thời gian này sóng mờ dần, tới đích thì tắt.")]
        [Range(0f, 1f)] public float waveFadeStart = 0.75f;
        [Tooltip("Vòng sóng nổ ra tại thùng bom lúc sóng chạm tới.")]
        [Min(0f)] public float bombImpactScale = 1.5f;
        [Tooltip("Khoảng cách sóng tối thiểu khi không có mục tiêu.")]
        [Min(1f)] public float minWaveDistance = 8f;

        public override PetTalent CreateTalent() => new DominanceDragonTalent(this);
    }

    public class DominanceDragonTalent : PetTalent, IPetEnterTalent
    {
        private readonly DominanceDragonPetSO _data;

        public DominanceDragonTalent(DominanceDragonPetSO data) : base(data) => _data = data;

        public bool RunsEveryPhase => true;

        public async UniTask RunAsync(PetEnterContext ctx, IPetActor actor, CancellationToken ct)
        {
            var player = ctx.Player;
            var targets = CollectBombs(ctx);
            var reachPoints = new List<Vector2>(targets.Count);
            foreach (var bomb in targets)
                reachPoints.Add(bomb.transform.position);
            if (ctx.Enemies != null)
                foreach (var enemy in ctx.Enemies)
                    if (enemy != null && enemy.IsActive)
                        reachPoints.Add(enemy.transform.position);

            var heroPos = player != null ? player.transform.position : actor.Position;
            int farthest = DragonMath.FarthestIndex(reachPoints, heroPos);
            bool faceRight = farthest >= 0 ? reachPoints[farthest].x >= heroPos.x : player == null || player.IsFacingRight;
            var aim = farthest >= 0
                ? (Vector3)reachPoints[farthest]
                : heroPos + new Vector3(faceRight ? _data.minWaveDistance : -_data.minWaveDistance, 0f, 0f);

            var vfx = new DragonRoarVfx(_data, player != null && player.SpineAnimator != null ? player.SpineAnimator.MainRenderer : null);
            var pending = new List<UniTask>();
            if (ctx.IsFirstPhase)
                await RunFullAsync(ctx, actor, targets, aim, faceRight, vfx, pending, ct);
            else
                await RunQuickAsync(ctx, actor, targets, aim, vfx, pending, ct);

            await UniTask.WhenAll(pending);
        }

        private static List<TrapEntity> CollectBombs(PetEnterContext ctx)
        {
            var bombs = new List<TrapEntity>();
            if (ctx.Traps != null)
                foreach (var trap in ctx.Traps)
                    if (trap != null && trap.IsActive && trap.IsBomb)
                        bombs.Add(trap);
            return bombs;
        }

        private void GrantBonus(Player.PlayerController player, IPetActor actor, DragonRoarVfx vfx)
        {
            if (player == null) return;

            vfx.Buff(player.GetCenterPosition());
            if (_data.playerPowerBonus <= 0) return;

            player.SetPower(player.CurrentPower + _data.playerPowerBonus);
            actor.ShowPlayerGain(_data.playerPowerBonus);
        }

        private Vector3 Mouth(IPetActor actor) => actor.GetBonePoint(_data.mouthBone, _data.mouthOffset);

        private async UniTask RunFullAsync(PetEnterContext ctx, IPetActor actor, List<TrapEntity> targets, Vector3 aim,
            bool faceRight, DragonRoarVfx vfx, List<UniTask> pending, CancellationToken ct)
        {
            var player = ctx.Player;
            var camera = ctx.Camera;
            var home = actor.Position;
            var stand = player != null ? DragonMath.StandPoint(player.transform.position, faceRight, _data.standOffset) : home;

            actor.FaceTarget(aim);
            var closeUp = camera != null
                ? UniTask.WhenAll(
                    camera.FocusWorldPositionAsync(stand, _data.cameraCloseDuration, _data.cameraPanEase, ct),
                    camera.ZoomToAsync(_data.cameraCloseZoom, _data.cameraCloseDuration, _data.cameraPanEase, ct))
                : UniTask.CompletedTask;
            await UniTask.WhenAll(FlyAsync(actor, home, stand, ct), closeUp);
            actor.FaceTarget(aim);

            var sweep = UniTask.CompletedTask;
            var follow = UniTask.CompletedTask;
            vfx.Charge(Mouth(actor));
            await actor.PlayAnimAsync(PetAnimRole.Skill, ct, () =>
            {
                var mouth = Mouth(actor);
                vfx.Burst(mouth, aim);
                sweep = SweepAsync(targets, mouth, aim, _data.waveTravelDuration,
                    camera != null ? () => camera.ViewCenter : null, vfx, pending, ct);
                if (camera != null)
                    follow = UniTask.WhenAll(
                        camera.FocusWorldPositionAsync(aim, _data.waveTravelDuration, _data.cameraPanEase, ct),
                        camera.ZoomToAsync(_data.cameraRoarZoom, _data.cameraRoarZoomDuration, _data.cameraRoarZoomEase, ct));
            });
            await UniTask.WhenAll(sweep, follow);

            if (camera != null)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(_data.cameraEndHold), cancellationToken: ct);
                await UniTask.WhenAll(
                    camera.ReturnToFollowAsync(_data.cameraReturnDuration, _data.cameraReturnEase, ct),
                    camera.RestoreZoomAsync(_data.cameraReturnDuration, _data.cameraReturnEase, ct));
            }
            GrantBonus(player, actor, vfx);

            await FlyAsync(actor, stand, home, ct);
            if (player != null)
                actor.FaceTarget(player.transform.position);
        }

        private async UniTask RunQuickAsync(PetEnterContext ctx, IPetActor actor, List<TrapEntity> targets, Vector3 aim,
            DragonRoarVfx vfx, List<UniTask> pending, CancellationToken ct)
        {
            var player = ctx.Player;
            var sweep = UniTask.CompletedTask;

            actor.FaceTarget(aim);
            vfx.Charge(Mouth(actor));
            await actor.PlayAnimAsync(PetAnimRole.Skill, ct, () =>
            {
                var mouth = Mouth(actor);
                vfx.Burst(mouth, aim);
                sweep = SweepAsync(targets, mouth, aim, _data.quickWaveDuration, null, vfx, pending, ct);
                GrantBonus(player, actor, vfx);
            });
            await sweep;
        }

        private async UniTask FlyAsync(IPetActor actor, Vector3 from, Vector3 to, CancellationToken ct)
        {
            for (float t = 0f; t < _data.flyDuration; t += Time.deltaTime)
            {
                float k = t / _data.flyDuration;
                actor.MoveToGuardPosition(Vector3.Lerp(from, to, k * k * (3f - 2f * k)));
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }
            actor.MoveToGuardPosition(to);
        }

        private UniTask SweepAsync(List<TrapEntity> bombs, Vector3 from, Vector3 to, float duration,
            Func<Vector3> viewCenter, DragonRoarVfx vfx, List<UniTask> pending, CancellationToken ct)
        {
            var points = new List<Vector2>(bombs.Count);
            foreach (var bomb in bombs)
                points.Add(bomb.transform.position);

            return vfx.SweepAsync(from, to, duration, _data.cameraPanEase, viewCenter, points, i =>
            {
                var bomb = bombs[i];
                if (bomb == null || !bomb.IsActive) return;
                vfx.Impact(bomb.transform.position);
                pending.Add(DestroyTrapAsync(bomb, ct));
            }, ct);
        }

        private static async UniTask DestroyTrapAsync(TrapEntity trap, CancellationToken ct)
        {
            await trap.PlayInteractVisualAsync(ct);
            trap.Collect();
        }
    }

    // Phần hình ảnh tiếng rống, dùng chung cho talent và scene preview.
    public sealed class DragonRoarVfx
    {
        private const float MinRingRadius = 0.3f;
        private const float TrackBlendIn = 0.2f;
        private const float TrackArrive = 0.97f;
        private const float TrackTimeout = 0.6f;

        private readonly DominanceDragonPetSO _data;
        private readonly Renderer _sortingReference;

        public DragonRoarVfx(DominanceDragonPetSO data, Renderer sortingReference)
        {
            _data = data;
            _sortingReference = sortingReference;
        }

        private GameObject Spawn(GameObject prefab, Vector3 at, Quaternion rotation, float lifetime = 3f)
        {
            var instance = PetVfx.Spawn(prefab, at, rotation, lifetime);
            PetVfx.MatchSorting(instance, _sortingReference);
            return instance;
        }

        public void Charge(Vector3 mouth) => Spawn(_data.chargeVfx, mouth, Quaternion.identity);
        public void Buff(Vector3 heroCenter) => Spawn(_data.playerBuffVfx, heroCenter, Quaternion.identity);

        public void Burst(Vector3 mouth, Vector3 aim)
        {
            var delta = (Vector2)(aim - mouth);
            var direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.right;
            Spawn(_data.roarBurstVfx, mouth, Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
        }

        public void Impact(Vector3 at)
        {
            if (_data.bombImpactScale <= 0f) return;
            var ring = Spawn(_data.waveRingVfx, at, Quaternion.identity);
            if (ring != null)
                ring.transform.localScale = Vector3.one * _data.bombImpactScale;
        }

        // Một vòng sóng tâm ở miệng (from) nở tới to. Có viewCenter (camera đang lia) thì mép vòng đi qua đúng tâm camera
        // (không co lại; đầu sóng nở từ nhỏ rồi mới bám camera); không có thì nở theo ease/duration. onHit(i) khi mép chạm hitPoints[i].
        public async UniTask SweepAsync(Vector3 from, Vector3 to, float duration, DG.Tweening.Ease ease,
            Func<Vector3> viewCenter, IReadOnlyList<Vector2> hitPoints, Action<int> onHit, CancellationToken ct)
        {
            float reach = Vector2.Distance(from, to);
            var fractions = new float[hitPoints.Count];
            for (int i = 0; i < fractions.Length; i++)
                fractions[i] = DragonMath.RingHitFraction(hitPoints[i], from, reach);
            var hit = new bool[fractions.Length];

            var ring = Spawn(_data.waveRingVfx, from, Quaternion.identity, duration + 1f);
            var ps = ring != null ? ring.GetComponentInChildren<ParticleSystem>() : null;
            var look = ps != null ? TakeControl(ps, duration + 1f) : default;
            var buffer = new ParticleSystem.Particle[1];
            float radius = MinRingRadius;
            try
            {
                float maxTime = viewCenter != null ? duration + TrackTimeout : duration;
                for (float t = 0f; ; t += Time.deltaTime)
                {
                    float k = Mathf.Clamp01(t / duration);
                    float progress = DG.Tweening.DOVirtual.EasedValue(0f, 1f, k, ease);
                    if (viewCenter != null && reach > 0.0001f)
                    {
                        float tracked = Mathf.Clamp01(Vector2.Distance(viewCenter(), from) / reach);
                        progress = Mathf.Lerp(progress, tracked, Mathf.SmoothStep(0f, 1f, k / TrackBlendIn));
                    }
                    radius = Mathf.Max(radius, reach * progress, MinRingRadius);
                    progress = reach > 0.0001f ? Mathf.Clamp01(radius / reach) : 1f;

                    bool done = t >= maxTime || (viewCenter != null ? progress >= TrackArrive && k >= 1f : k >= 1f);
                    float fade = done ? 1f : Mathf.Max(progress, t / maxTime);
                    if (ps != null)
                        DriveRing(ps, buffer, radius / _data.waveRingEdgeRatio, look.ColorAt(k, fade, _data.waveFadeStart));

                    for (int i = 0; i < fractions.Length; i++)
                    {
                        if (hit[i] || (progress < fractions[i] && !done)) continue;
                        hit[i] = true;
                        onHit?.Invoke(i);
                    }

                    if (done) return;
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                }
            }
            finally
            {
                if (ring != null)
                    UnityEngine.Object.Destroy(ring);
            }
        }

        private readonly struct RingLook
        {
            private const float FadeIn = 0.1f;
            private const float GradientSpan = 0.35f;
            private readonly Color _start;
            private readonly Gradient _gradient;

            public RingLook(Color start, Gradient gradient)
            {
                _start = start;
                _gradient = gradient;
            }

            // Màu lấy từ đoạn đầu (cam) của Color over Lifetime trong prefab; alpha do code: hiện nhanh theo thời gian k,
            // mờ dần theo fade (quãng sóng đã đi) từ fadeStart.
            public Color ColorAt(float k, float fade, float fadeStart)
            {
                var color = _gradient != null ? _start * _gradient.Evaluate(fade * GradientSpan) : _start;
                color.a = _start.a * Mathf.Clamp01(k / FadeIn) * DragonMath.PulseAlpha(fade, fadeStart);
                return color;
            }
        }

        // Tắt các module tự co giãn/mờ của prefab, phát đúng 1 hạt để code điều khiển size + màu từng frame.
        private static RingLook TakeControl(ParticleSystem ps, float lifetime)
        {
            var main = ps.main;
            main.startLifetime = lifetime;
            var emission = ps.emission;
            emission.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = false;
            var colorModule = ps.colorOverLifetime;
            var gradient = colorModule.enabled && colorModule.color.mode == ParticleSystemGradientMode.Gradient
                ? colorModule.color.gradient
                : null;
            colorModule.enabled = false;

            ps.Clear();
            ps.Emit(1);
            var start = main.startColor.mode == ParticleSystemGradientMode.Color ? main.startColor.color : Color.white;
            return new RingLook(start, gradient);
        }

        private static void DriveRing(ParticleSystem ps, ParticleSystem.Particle[] buffer, float size, Color color)
        {
            int count = ps.GetParticles(buffer);
            if (count == 0) return;

            var p = buffer[0];
            p.position = ps.main.simulationSpace == ParticleSystemSimulationSpace.World ? ps.transform.position : Vector3.zero;
            p.startSize = size;
            p.startColor = color;
            buffer[0] = p;
            ps.SetParticles(buffer, 1);
        }
    }
}
