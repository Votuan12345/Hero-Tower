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
        [Min(0)] public int enemyPowerReduction = 5;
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
        [Min(1)] public int waveCount = 3;
        [Min(0f)] public float waveStagger = 0.12f;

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
        [Tooltip("Một đợt sóng rống, hướng +X; code cho bay và phình to.")]
        public GameObject roarWaveVfx;
        public Vector2 waveScale = new(0.6f, 2.6f);
        [Tooltip("Vòng sóng lan tròn (map nhiều tầng); code scale theo khoảng cách xa nhất.")]
        public GameObject waveRingVfx;
        [Tooltip("Trên đầu quái lúc bị -Power.")]
        public GameObject debuffVfx;
        [Tooltip("Khoảng cách sóng tối thiểu khi không có mục tiêu.")]
        [Min(1f)] public float minWaveDistance = 8f;

        public override PetTalent CreateTalent() => new DominanceDragonTalent(this);
    }

    public class DominanceDragonTalent : PetTalent, IPetEnterTalent
    {
        private readonly DominanceDragonPetSO _data;

        public DominanceDragonTalent(DominanceDragonPetSO data) : base(data) => _data = data;

        public bool RunsEveryPhase => true;

        private readonly struct Target
        {
            public Target(EnemyEntity enemy, TrapEntity trap, Vector3 position)
            {
                Enemy = enemy;
                Trap = trap;
                Position = position;
            }

            public EnemyEntity Enemy { get; }
            public TrapEntity Trap { get; }
            public Vector3 Position { get; }
        }

        public async UniTask RunAsync(PetEnterContext ctx, IPetActor actor, CancellationToken ct)
        {
            var player = ctx.Player;
            var targets = CollectTargets(ctx);
            var points = new List<Vector2>(targets.Count);
            foreach (var t in targets)
                points.Add(t.Position);

            var heroPos = player != null ? player.transform.position : actor.Position;
            int farthest = DragonMath.FarthestIndex(points, heroPos);
            bool faceRight = farthest >= 0 ? targets[farthest].Position.x >= heroPos.x : player == null || player.IsFacingRight;
            var aim = farthest >= 0
                ? targets[farthest].Position
                : heroPos + new Vector3(faceRight ? _data.minWaveDistance : -_data.minWaveDistance, 0f, 0f);

            var vfx = new DragonRoarVfx(_data, player != null && player.SpineAnimator != null ? player.SpineAnimator.MainRenderer : null);
            var pending = new List<UniTask>();
            try
            {
                if (ctx.IsFirstPhase)
                    await RunFullAsync(ctx, actor, targets, aim, faceRight, vfx, pending, ct);
                else
                    await RunQuickAsync(ctx, actor, targets, aim, vfx, pending, ct);

                await UniTask.WhenAll(pending);
            }
            finally
            {
                vfx.Dispose();
            }
        }

        private static List<Target> CollectTargets(PetEnterContext ctx)
        {
            var targets = new List<Target>();
            if (ctx.Traps != null)
                foreach (var trap in ctx.Traps)
                    if (trap != null && trap.IsActive && trap.IsBomb)
                        targets.Add(new Target(null, trap, trap.transform.position));

            if (ctx.Enemies != null)
                foreach (var enemy in ctx.Enemies)
                    if (enemy != null && enemy.IsActive)
                        targets.Add(new Target(enemy, null, enemy.transform.position));
            return targets;
        }

        private Vector3 Mouth(IPetActor actor) => actor.GetBonePoint(_data.mouthBone, _data.mouthOffset);

        private async UniTask RunFullAsync(PetEnterContext ctx, IPetActor actor, List<Target> targets, Vector3 aim,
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
                vfx.Roar(mouth, aim, _data.waveCount, _data.waveTravelDuration, ct);
                sweep = SweepAsync(targets, mouth, _data.waveTravelDuration, actor, vfx, pending, ct);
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
            if (player != null)
                vfx.Buff(player.GetCenterPosition());

            await FlyAsync(actor, stand, home, ct);
            if (player != null)
                actor.FaceTarget(player.transform.position);
        }

        private async UniTask RunQuickAsync(PetEnterContext ctx, IPetActor actor, List<Target> targets, Vector3 aim,
            DragonRoarVfx vfx, List<UniTask> pending, CancellationToken ct)
        {
            var player = ctx.Player;
            var sweep = UniTask.CompletedTask;

            actor.FaceTarget(aim);
            vfx.Charge(Mouth(actor));
            await actor.PlayAnimAsync(PetAnimRole.Skill, ct, () =>
            {
                var mouth = Mouth(actor);
                vfx.Roar(mouth, aim, 1, _data.quickWaveDuration, ct);
                sweep = SweepAsync(targets, mouth, _data.quickWaveDuration, actor, vfx, pending, ct);
                if (player != null)
                    vfx.Buff(player.GetCenterPosition());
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

        private UniTask SweepAsync(List<Target> targets, Vector3 origin, float duration, IPetActor actor,
            DragonRoarVfx vfx, List<UniTask> pending, CancellationToken ct)
        {
            float max = 0f;
            foreach (var t in targets)
                max = Mathf.Max(max, Vector2.Distance(t.Position, origin));

            var hits = new List<UniTask>(targets.Count);
            foreach (var t in targets)
                hits.Add(HitAsync(t, DragonMath.HitDelay(Vector2.Distance(t.Position, origin), max, duration),
                    actor, vfx, pending, ct));
            return UniTask.WhenAll(hits);
        }

        private async UniTask HitAsync(Target target, float delay, IPetActor actor, DragonRoarVfx vfx,
            List<UniTask> pending, CancellationToken ct)
        {
            if (delay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct);

            if (target.Trap != null)
            {
                if (target.Trap.IsActive)
                    pending.Add(DestroyTrapAsync(target.Trap, ct));
                return;
            }

            var enemy = target.Enemy;
            if (enemy == null || !enemy.IsActive) return;

            int before = enemy.Power;
            int after = DragonMath.ReducePower(before, _data.enemyPowerReduction);
            if (after >= before) return;

            enemy.SetRuntimePower(after);
            actor.ShowEnemyLoss(enemy, before - after);
            vfx.Debuff(enemy.transform.position + Vector3.up * enemy.GetDisplayHeight());
            enemy.PlayHitFeedbackAsync(ct).Forget();
        }

        private static async UniTask DestroyTrapAsync(TrapEntity trap, CancellationToken ct)
        {
            await trap.PlayInteractVisualAsync(ct);
            trap.Collect();
        }
    }

    // Phần hình ảnh tiếng rống, dùng chung cho talent và scene preview.
    public sealed class DragonRoarVfx : IDisposable
    {
        private const float WaveLifetimePad = 0.5f;

        private readonly DominanceDragonPetSO _data;
        private readonly Renderer _sortingReference;
        private readonly List<GameObject> _waves = new();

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
        public void Debuff(Vector3 head) => Spawn(_data.debuffVfx, head, Quaternion.identity);
        public void Buff(Vector3 heroCenter) => Spawn(_data.playerBuffVfx, heroCenter, Quaternion.identity);

        public void Roar(Vector3 mouth, Vector3 aim, int waveCount, float duration, CancellationToken ct)
        {
            var delta = aim - mouth;
            float distance = Mathf.Max(_data.minWaveDistance, ((Vector2)delta).magnitude);
            var direction = ((Vector2)delta).sqrMagnitude > 0.0001f ? ((Vector2)delta).normalized : Vector2.right;
            var rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

            Spawn(_data.roarBurstVfx, mouth, rotation);
            var ring = Spawn(_data.waveRingVfx, mouth, Quaternion.identity);
            if (ring != null)
                ring.transform.localScale = Vector3.one * distance;

            for (int i = 0; i < waveCount; i++)
                WaveAsync(mouth, direction, rotation, distance, duration, i * _data.waveStagger, ct).Forget();
        }

        private async UniTaskVoid WaveAsync(Vector3 from, Vector2 direction, Quaternion rotation, float distance,
            float duration, float delay, CancellationToken ct)
        {
            if (_data.roarWaveVfx == null) return;
            if (delay > 0f && await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct).SuppressCancellationThrow())
                return;

            var wave = Spawn(_data.roarWaveVfx, from, rotation, duration + WaveLifetimePad);
            _waves.Add(wave);
            var to = from + (Vector3)(direction * distance);
            for (float t = 0f; t < duration && wave != null; t += Time.deltaTime)
            {
                float k = t / duration;
                wave.transform.position = Vector3.Lerp(from, to, k);
                wave.transform.localScale = Vector3.one * Mathf.Lerp(_data.waveScale.x, _data.waveScale.y, k);
                if (await UniTask.Yield(PlayerLoopTiming.Update, ct).SuppressCancellationThrow()) return;
            }
        }

        public void Dispose()
        {
            foreach (var wave in _waves)
                if (wave != null)
                    UnityEngine.Object.Destroy(wave);
            _waves.Clear();
        }
    }
}
