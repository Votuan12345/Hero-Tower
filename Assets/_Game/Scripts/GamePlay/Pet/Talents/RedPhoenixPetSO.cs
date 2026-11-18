using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_RedPhoenix", menuName = "HeroTower/Pet/Red Phoenix")]
    public class RedPhoenixPetSO : PetDataSO
    {
        public GameObject reviveVfx;

        public override PetTalent CreateTalent() => new RedPhoenixTalent(this);
    }

    public class RedPhoenixTalent : PetTalent, IPetDeathGuard
    {
        private bool _used;

        public RedPhoenixTalent(RedPhoenixPetSO data) : base(data) { }

        public bool CanGuard => !_used;
        public void Consume() => _used = true;
        public override void BeginRun() => _used = false;
    }
}
