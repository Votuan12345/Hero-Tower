using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_DominanceDragon", menuName = "HeroTower/Pet/Dominance Dragon")]
    public class DominanceDragonPetSO : PetDataSO
    {
        [Min(0)] public int enemyPowerReduction = 5;
        public GameObject playerBuffVfx;

        public override PetTalent CreateTalent() => new DominanceDragonTalent(this);
    }

    public class DominanceDragonTalent : PetTalent, IPetEnterTalent
    {
        private readonly DominanceDragonPetSO _data;

        public DominanceDragonTalent(DominanceDragonPetSO data) : base(data) => _data = data;

        public bool RunsEveryPhase => true;

        public async UniTask RunAsync(PetEnterContext ctx, IPetActor actor, CancellationToken ct)
        {
            var tasks = new List<UniTask>();
            await actor.PlayAnimAsync(PetAnimRole.Skill, ct, () => ApplyRoar(ctx, actor, tasks, ct));
            await UniTask.WhenAll(tasks);
        }

        private void ApplyRoar(PetEnterContext ctx, IPetActor actor, List<UniTask> tasks, CancellationToken ct)
        {
            if (ctx.Player != null)
                PetVfx.Spawn(_data.playerBuffVfx, ctx.Player.GetCenterPosition());

            if (ctx.Traps != null)
            {
                foreach (var trap in ctx.Traps)
                {
                    if (trap == null || !trap.IsActive || !trap.IsBomb) continue;
                    tasks.Add(DestroyTrapAsync(trap, ct));
                }
            }

            if (ctx.Enemies != null)
            {
                foreach (var enemy in ctx.Enemies)
                {
                    if (enemy == null || !enemy.IsActive) continue;

                    int before = enemy.Power;
                    int after = DragonMath.ReducePower(before, _data.enemyPowerReduction);
                    if (after >= before) continue;

                    enemy.SetRuntimePower(after);
                    actor.ShowEnemyLoss(enemy, before - after);
                }
            }
        }

        private static async UniTask DestroyTrapAsync(Entities.TrapEntity trap, CancellationToken ct)
        {
            await trap.PlayInteractVisualAsync(ct);
            trap.Collect();
        }
    }
}
