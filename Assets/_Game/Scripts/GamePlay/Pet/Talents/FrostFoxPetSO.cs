using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_FrostFox", menuName = "HeroTower/Pet/Frost Fox")]
    public class FrostFoxPetSO : PetDataSO
    {
        [Min(0)] public int powerBonus = 10;
        public GameObject shieldVfx;

        public override PetTalent CreateTalent() => new FrostFoxTalent(this);
    }

    public class FrostFoxTalent : PetTalent, IPetEnterTalent
    {
        private readonly FrostFoxPetSO _data;

        public FrostFoxTalent(FrostFoxPetSO data) : base(data) => _data = data;

        public bool RunsEveryPhase => false;

        public async UniTask RunAsync(PetEnterContext ctx, IPetActor actor, CancellationToken ct)
        {
            var player = ctx.Player;
            if (player == null) return;

            actor.FaceTarget(player.transform.position);
            await actor.PlayAnimAsync(PetAnimRole.Skill, ct, () =>
            {
                PetVfx.Spawn(_data.shieldVfx, player.GetCenterPosition());
                player.SetPower(player.CurrentPower + _data.powerBonus);
                actor.ShowPlayerGain(_data.powerBonus);
            });
        }
    }
}
