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
        public GameObject soulVfx;
        [Min(0f)] public float soulFlyDuration = 0.5f;

        public override PetTalent CreateTalent() => new MiniReaperTalent(this);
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

            actor.FaceTarget(candidates[picked[0]].transform.position);

            int reward = 0;
            var tasks = new List<UniTask>(picked.Count);
            await actor.PlayAnimAsync(PetAnimRole.Skill, ct, () =>
            {
                foreach (var index in picked)
                {
                    var enemy = candidates[index];
                    reward += enemy.Power;
                    tasks.Add(KillAsync(enemy, player.GetCenterPosition(), ct));
                }
            });

            await UniTask.WhenAll(tasks);
            if (reward <= 0) return;

            player.SetPower(player.CurrentPower + reward);
            actor.ShowPlayerGain(reward);
        }

        private async UniTask KillAsync(EnemyEntity enemy, Vector3 playerCenter, CancellationToken ct)
        {
            var from = enemy.transform.position;
            await enemy.PlayDieAsync(ct);
            enemy.OnDefeated();
            await PetVfx.FlyAsync(_data.soulVfx, from, playerCenter, _data.soulFlyDuration, ct);
        }
    }
}
