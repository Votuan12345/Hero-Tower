using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Entities;
using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_MiniReaper", menuName = "HeroTower/Pet/Mini Reaper")]
    public class MiniReaperPetSO : PetDataSO
    {
        [Min(1)] public int killCount = 3;
        [Tooltip("Tâm thân Reaper so với vị trí pet (gốc tia sáng, chỗ hồn quấn quanh).")]
        public Vector2 bodyOffset = new(0f, 1.2f);

        [Header("Phase đầu (diễn đầy đủ)")]
        public GameObject summonVfx;
        [Min(0f)] public float summonDuration = 0.4f;
        [Tooltip("Khói tím lúc biến mất / hiện ra.")]
        public GameObject vanishVfx;
        [Min(0f)] public float cameraMoveDuration = 0.35f;
        [Tooltip("Khoảng cách thêm ngoài StopOffset của quái, về phía player.")]
        [Min(0f)] public float standDistance = 1.2f;
        public float standHeight = 1f;
        [Min(0f)] public float perEnemyGap = 0.15f;
        public float soulRiseHeight = 1.5f;
        [Min(0.01f)] public float soulRiseDuration = 0.45f;
        public float orbitRadius = 0.9f;
        [Tooltip("Radian / giây.")]
        public float orbitSpeed = 4f;

        [Header("Tia sáng / hồn")]
        [Tooltip("Prefab dài 1 đơn vị theo +X; con tên 'Core' được kéo dài theo khoảng cách.")]
        public GameObject beamVfx;
        public GameObject hitVfx;
        [Tooltip("Hồn (loop, đuôi World).")]
        public GameObject soulVfx;
        [Tooltip("Lúc hồn nhập vào player.")]
        public GameObject transferVfx;
        [Min(0.01f)] public float soulFlySpeed = 14f;
        [Min(0.05f)] public float soulMaxFlyTime = 0.8f;
        public float soulArcHeight = 3f;
        [Min(0f)] public float soulStagger = 0.12f;

        public override PetTalent CreateTalent() => new MiniReaperTalent(this);
    }

    public static class ReaperMath
    {
        // Đứng cạnh quái về phía player, cách thêm StopOffset (chỗ player đứng đánh) + standDistance, bay cao standHeight.
        public static Vector3 StandPoint(Vector3 enemy, float playerX, float stopOffset, float standDistance, float standHeight)
        {
            float side = playerX >= enemy.x ? 1f : -1f;
            return enemy + new Vector3(side * (Mathf.Max(0f, stopOffset) + standDistance), standHeight, 0f);
        }

        // Ellipse dẹt (y = nửa bán kính) cho hồn quấn quanh, chia đều góc.
        public static Vector3 OrbitOffset(int index, int count, float time, float radius, float speed)
        {
            float angle = (count > 0 ? index * Mathf.PI * 2f / count : 0f) + time * speed;
            return new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.5f, 0f);
        }
    }

    public class MiniReaperTalent : PetTalent, IPetEnterTalent
    {
        private readonly MiniReaperPetSO _data;
        private readonly System.Random _rng = new();

        public MiniReaperTalent(MiniReaperPetSO data) : base(data) => _data = data;

        public bool RunsEveryPhase => true;

        public async UniTask RunAsync(PetEnterContext ctx, IPetActor actor, CancellationToken ct)
        {
            var player = ctx.Player;
            if (player == null || ctx.Enemies == null) return;

            var candidates = new List<EnemyEntity>();
            var positions = new List<Vector2>();
            foreach (var enemy in ctx.Enemies)
            {
                if (enemy == null || !enemy.IsActive || enemy is BossEntity || enemy is BomberEntity) continue;
                candidates.Add(enemy);
                positions.Add(enemy.transform.position);
            }

            var picked = MiniReaperTargeting.Pick(positions, player.transform.position, _data.killCount, _rng);
            if (picked.Count == 0) return;

            var targets = new List<EnemyEntity>(picked.Count);
            foreach (var index in picked)
                targets.Add(candidates[index]);

            var vfx = new ReaperHarvestVfx(_data, player.SpineAnimator != null ? player.SpineAnimator.MainRenderer : null);
            try
            {
                int reward = ctx.IsFirstPhase
                    ? await RunFullAsync(ctx, actor, targets, vfx, ct)
                    : await RunQuickAsync(ctx, actor, targets, vfx, ct);
                if (reward <= 0) return;

                player.SetPower(player.CurrentPower + reward);
                actor.ShowPlayerGain(reward);
            }
            finally
            {
                actor.SetHidden(false);
                vfx.Dispose();
            }
        }

        private Vector3 Body(IPetActor actor) => actor.Position + (Vector3)_data.bodyOffset;

        private async UniTask<int> RunFullAsync(PetEnterContext ctx, IPetActor actor, List<EnemyEntity> targets,
            ReaperHarvestVfx vfx, CancellationToken ct)
        {
            var player = ctx.Player;
            var camera = ctx.Camera;
            var home = actor.Position;
            int reward = 0;
            var captures = new List<UniTask>(targets.Count);

            actor.FaceTarget(targets[0].transform.position);
            vfx.Summon(Body(actor));
            await UniTask.Delay(TimeSpan.FromSeconds(_data.summonDuration), cancellationToken: ct);
            vfx.Puff(Body(actor));
            actor.SetHidden(true);

            using var orbitCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            vfx.OrbitLoopAsync(() => Body(actor), orbitCts.Token).Forget();

            foreach (var enemy in targets)
            {
                if (enemy == null || !enemy.IsActive) continue;

                var target = enemy.transform.position;
                var stand = ReaperMath.StandPoint(target, player.transform.position.x, enemy.StopOffset,
                    _data.standDistance, _data.standHeight);
                if (camera != null)
                    await camera.FocusWorldPositionAsync((stand + target) * 0.5f, _data.cameraMoveDuration, ct);

                actor.MoveToGuardPosition(stand, _data.standHeight);
                actor.FaceTarget(target);
                actor.SetHidden(false);
                vfx.Puff(Body(actor));

                await actor.PlayAnimAsync(PetAnimRole.Skill, ct, () =>
                {
                    reward += enemy.Power;
                    var aim = enemy.GetAttackTargetPosition();
                    Strike(enemy, Body(actor), aim, vfx, ct);
                    captures.Add(KillAndCaptureAsync(enemy, aim, () => Body(actor), vfx, ct));
                });

                await UniTask.Delay(TimeSpan.FromSeconds(_data.perEnemyGap), cancellationToken: ct);
                vfx.Puff(Body(actor));
                actor.SetHidden(true);
            }

            if (camera != null)
                await camera.ReturnToFollowAsync(ct);

            actor.MoveToGuardPosition(home);
            actor.FaceTarget(player.transform.position);
            actor.SetHidden(false);
            vfx.Puff(Body(actor));

            await UniTask.WhenAll(captures);
            orbitCts.Cancel();
            await vfx.ReleaseOrbitAsync(player.GetCenterPosition, ct);
            return reward;
        }

        private async UniTask<int> RunQuickAsync(PetEnterContext ctx, IPetActor actor, List<EnemyEntity> targets,
            ReaperHarvestVfx vfx, CancellationToken ct)
        {
            var player = ctx.Player;
            int reward = 0;
            var flights = new List<UniTask>(targets.Count);

            actor.FaceTarget(targets[0].transform.position);
            await actor.PlayAnimAsync(PetAnimRole.Skill, ct, () =>
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    var enemy = targets[i];
                    if (enemy == null || !enemy.IsActive) continue;

                    reward += enemy.Power;
                    flights.Add(QuickStrikeAsync(enemy, actor, player, vfx, i * _data.soulStagger, ct));
                }
            });

            await UniTask.WhenAll(flights);
            return reward;
        }

        private async UniTask QuickStrikeAsync(EnemyEntity enemy, IPetActor actor, Player.PlayerController player,
            ReaperHarvestVfx vfx, float delay, CancellationToken ct)
        {
            if (delay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct);

            var aim = enemy.GetAttackTargetPosition();
            Strike(enemy, Body(actor), aim, vfx, ct);
            await UniTask.WhenAll(KillAsync(enemy, ct), vfx.FlySoulAsync(aim, player.GetCenterPosition, ct));
        }

        private static void Strike(EnemyEntity enemy, Vector3 from, Vector3 aim, ReaperHarvestVfx vfx, CancellationToken ct)
        {
            vfx.Beam(from, aim);
            vfx.Hit(aim);
            enemy.PlayHitFeedbackAsync(ct).Forget();
        }

        private static async UniTask KillAndCaptureAsync(EnemyEntity enemy, Vector3 corpse, Func<Vector3> reaper,
            ReaperHarvestVfx vfx, CancellationToken ct)
        {
            await UniTask.WhenAll(KillAsync(enemy, ct), vfx.CaptureSoulAsync(corpse, reaper, ct));
        }

        private static async UniTask KillAsync(EnemyEntity enemy, CancellationToken ct)
        {
            await enemy.PlayDieAsync(ct);
            enemy.OnDefeated();
        }
    }

    // Phần hình ảnh Soul Harvest, dùng chung cho talent và scene preview.
    public sealed class ReaperHarvestVfx : IDisposable
    {
        private const string BeamCoreName = "Core";

        private readonly MiniReaperPetSO _data;
        private readonly Renderer _sortingReference;
        private readonly List<GameObject> _orbit = new();
        private readonly List<GameObject> _souls = new();

        public ReaperHarvestVfx(MiniReaperPetSO data, Renderer sortingReference)
        {
            _data = data;
            _sortingReference = sortingReference;
        }

        private GameObject Spawn(GameObject prefab, Vector3 at, Quaternion rotation = default)
        {
            var instance = PetVfx.Spawn(prefab, at, rotation == default ? Quaternion.identity : rotation);
            PetVfx.MatchSorting(instance, _sortingReference);
            return instance;
        }

        public void Summon(Vector3 at) => Spawn(_data.summonVfx, at);
        public void Puff(Vector3 at) => Spawn(_data.vanishVfx, at);
        public void Hit(Vector3 at) => Spawn(_data.hitVfx, at);
        public void Transfer(Vector3 at) => Spawn(_data.transferVfx, at);

        public void Beam(Vector3 from, Vector3 to)
        {
            var delta = to - from;
            float length = delta.magnitude;
            if (_data.beamVfx == null || length < 0.01f) return;

            var beam = Spawn(_data.beamVfx, from, Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg));
            foreach (var system in beam.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (system.name == BeamCoreName)
                {
                    system.transform.localPosition = new Vector3(length * 0.5f, 0f, 0f);
                    system.transform.localScale = new Vector3(length, 1f, 1f);
                    continue;
                }

                var shape = system.shape;
                if (!shape.enabled || shape.shapeType != ParticleSystemShapeType.Box) continue;
                shape.position = new Vector3(length * 0.5f, shape.position.y, shape.position.z);
                shape.scale = new Vector3(length, shape.scale.y, shape.scale.z);
            }
        }

        private GameObject SpawnSoul(Vector3 at)
        {
            if (_data.soulVfx == null) return null;

            var soul = UnityEngine.Object.Instantiate(_data.soulVfx, at, Quaternion.identity);
            PetVfx.MatchSorting(soul, _sortingReference);
            _souls.Add(soul);
            return soul;
        }

        // Hồn bốc lên khỏi xác rồi bị hút vào Reaper, sau đó quấn quanh (OrbitLoopAsync lo vị trí).
        public async UniTask CaptureSoulAsync(Vector3 corpse, Func<Vector3> reaper, CancellationToken ct)
        {
            var soul = SpawnSoul(corpse);
            if (soul == null) return;

            var top = corpse + Vector3.up * _data.soulRiseHeight;
            for (float t = 0f; t < _data.soulRiseDuration; t += Time.deltaTime)
            {
                float k = 1f - (1f - t / _data.soulRiseDuration) * (1f - t / _data.soulRiseDuration);
                soul.transform.position = Vector3.Lerp(corpse, top, k);
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            await FlyArcAsync(soul.transform, top, reaper, _data.soulArcHeight * 0.5f, ct);
            _orbit.Add(soul);
        }

        public async UniTask OrbitLoopAsync(Func<Vector3> center, CancellationToken ct)
        {
            float time = 0f;
            while (!ct.IsCancellationRequested)
            {
                time += Time.deltaTime;
                for (int i = 0; i < _orbit.Count; i++)
                    if (_orbit[i] != null)
                        _orbit[i].transform.position = center() + ReaperMath.OrbitOffset(i, _orbit.Count, time, _data.orbitRadius, _data.orbitSpeed);

                if (await UniTask.Yield(PlayerLoopTiming.PreLateUpdate, ct).SuppressCancellationThrow()) return;
            }
        }

        public UniTask ReleaseOrbitAsync(Func<Vector3> target, CancellationToken ct)
        {
            var flights = new List<UniTask>(_orbit.Count);
            for (int i = 0; i < _orbit.Count; i++)
                flights.Add(ReleaseAsync(_orbit[i], target, i * _data.soulStagger, ct));
            _orbit.Clear();
            return UniTask.WhenAll(flights);
        }

        private async UniTask ReleaseAsync(GameObject soul, Func<Vector3> target, float delay, CancellationToken ct)
        {
            if (soul == null) return;
            if (delay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct);

            await FlyArcAsync(soul.transform, soul.transform.position, target, _data.soulArcHeight, ct);
            Transfer(target());
            Release(soul);
        }

        public async UniTask FlySoulAsync(Vector3 from, Func<Vector3> target, CancellationToken ct)
        {
            var soul = SpawnSoul(from);
            if (soul == null) return;

            await FlyArcAsync(soul.transform, from, target, _data.soulArcHeight, ct);
            Transfer(target());
            Release(soul);
        }

        private async UniTask FlyArcAsync(Transform soul, Vector3 from, Func<Vector3> to, float height, CancellationToken ct)
        {
            float duration = PetArc.FlightTime(Vector3.Distance(from, to()), _data.soulFlySpeed, _data.soulMaxFlyTime);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                soul.position = PetArc.Evaluate(from, to(), height, t / duration);
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
            }

            soul.position = to();
        }

        // Lõi (Local) tắt ngay; đuôi (World) tan dần.
        private void Release(GameObject soul)
        {
            if (soul == null) return;

            _souls.Remove(soul);
            foreach (var system in soul.GetComponentsInChildren<ParticleSystem>())
            {
                bool isTrail = system.main.simulationSpace == ParticleSystemSimulationSpace.World;
                system.Stop(false, isTrail ? ParticleSystemStopBehavior.StopEmitting : ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            UnityEngine.Object.Destroy(soul, 0.6f);
        }

        public void Dispose()
        {
            foreach (var soul in _souls)
                if (soul != null)
                    UnityEngine.Object.Destroy(soul);
            _souls.Clear();
            _orbit.Clear();
        }
    }
}
