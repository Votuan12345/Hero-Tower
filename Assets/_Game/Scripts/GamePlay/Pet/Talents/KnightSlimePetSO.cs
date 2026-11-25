using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_KnightSlime", menuName = "HeroTower/Pet/Knight Slime")]
    public class KnightSlimePetSO : PetDataSO
    {
        [Min(0)] public int bonusPerKill = 1;

        [Header("Swallow")]
        public string mouthBone = "slime_mouth_2";
        public Vector2 mouthOffset;
        [Tooltip("Viên sáng bay từ quái vào miệng slime.")]
        public GameObject swallowOrbVfx;
        [Min(0.01f)] public float orbFlySpeed = 14f;
        [Tooltip("Quái ở xa: bay nhanh hơn để kịp tới trước lúc nuốt.")]
        [Min(0.05f)] public float orbMaxFlyTime = 0.9f;
        public float orbArcHeight = 4f;
        [Tooltip("Nhiều quái cùng lúc: viên sau xuất phát trễ hơn viên trước.")]
        [Min(0f)] public float orbStagger = 0.06f;
        [Tooltip("Gió hút ở miệng, chạy từ đầu anim swallow tới lúc nuốt.")]
        public GameObject suckVfx;
        [Tooltip("Lúc nuốt (hit).")]
        public GameObject gulpVfx;

        public override PetTalent CreateTalent() => new KnightSlimeTalent(this);
    }

    public class KnightSlimeTalent : PetTalent, IPetKillRewardBonus
    {
        private readonly KnightSlimePetSO _data;

        public KnightSlimeTalent(KnightSlimePetSO data) : base(data) => _data = data;

        public int BonusPerKill => _data.bonusPerKill;
    }

    // Phần hình ảnh lúc slime nuốt, dùng chung cho PetController và scene preview.
    public sealed class SlimeSwallowVfx
    {
        private readonly KnightSlimePetSO _data;
        private readonly Renderer _sortingReference;
        private readonly float _scale;
        private GameObject _suck;

        public SlimeSwallowVfx(KnightSlimePetSO data, Renderer sortingReference, float scale = 1f)
        {
            _data = data;
            _sortingReference = sortingReference;
            _scale = scale;
        }

        public void StartSuck(Func<Vector3> mouth, CancellationToken ct)
        {
            if (_data.suckVfx == null || _suck != null) return;

            _suck = PetVfx.Scale(UnityEngine.Object.Instantiate(_data.suckVfx, mouth(), Quaternion.identity), _scale);
            PetVfx.MatchSorting(_suck, _sortingReference);
            FollowAsync(_suck.transform, mouth, ct).Forget();
        }

        private async UniTaskVoid FollowAsync(Transform suck, Func<Vector3> mouth, CancellationToken ct)
        {
            while (suck != null && _suck != null && suck == _suck.transform)
            {
                suck.position = mouth();
                if (await UniTask.Yield(PlayerLoopTiming.PreLateUpdate, ct).SuppressCancellationThrow()) return;
            }
        }

        public void StopSuck()
        {
            if (_suck == null) return;

            foreach (var system in _suck.GetComponentsInChildren<ParticleSystem>())
                system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            UnityEngine.Object.Destroy(_suck, 1f);
            _suck = null;
        }

        public void Gulp(Vector3 mouth)
        {
            StopSuck();
            PetVfx.MatchSorting(PetVfx.Scale(PetVfx.Spawn(_data.gulpVfx, mouth), _scale), _sortingReference);
        }

        public UniTask FlyOrbsAsync(IReadOnlyList<Vector3> from, Func<Vector3> mouth, CancellationToken ct)
        {
            if (_data.swallowOrbVfx == null || from == null) return UniTask.CompletedTask;

            var flights = new List<UniTask>(from.Count);
            for (int i = 0; i < from.Count; i++)
            {
                float height = _data.orbArcHeight * (i % 2 == 0 ? 1f : 0.6f);
                flights.Add(FlyOrbAsync(from[i], mouth, height, i * _data.orbStagger, ct));
            }

            return UniTask.WhenAll(flights);
        }

        private async UniTask FlyOrbAsync(Vector3 from, Func<Vector3> mouth, float height, float delay, CancellationToken ct)
        {
            if (delay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct);

            float duration = PetArc.FlightTime(Vector3.Distance(from, mouth()), _data.orbFlySpeed, _data.orbMaxFlyTime);
            var orb = PetVfx.Scale(UnityEngine.Object.Instantiate(_data.swallowOrbVfx, from, Quaternion.identity), _scale);
            PetVfx.MatchSorting(orb, _sortingReference);
            try
            {
                for (float t = 0f; t < duration; t += Time.deltaTime)
                {
                    orb.transform.position = PetArc.Evaluate(from, mouth(), height, t / duration);
                    await UniTask.Yield(PlayerLoopTiming.Update, ct);
                }
            }
            finally
            {
                if (orb != null)
                {
                    // Lõi (Local) tắt ngay khi tới miệng; vệt (World) tan dần.
                    foreach (var system in orb.GetComponentsInChildren<ParticleSystem>())
                    {
                        bool isTrail = system.main.simulationSpace == ParticleSystemSimulationSpace.World;
                        system.Stop(false, isTrail ? ParticleSystemStopBehavior.StopEmitting : ParticleSystemStopBehavior.StopEmittingAndClear);
                    }
                    UnityEngine.Object.Destroy(orb, 0.4f);
                }
            }
        }
    }
}
