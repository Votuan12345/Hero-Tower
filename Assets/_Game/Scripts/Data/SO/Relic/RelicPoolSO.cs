using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Relic
{
    [CreateAssetMenu(fileName = "RelicPool_", menuName = "HeroTower/Relic/Relic Pool")]
    public class RelicPoolSO : ScriptableObject
    {
        [SerializeField] private List<RelicDataSO> relics = new();

        public IReadOnlyList<RelicDataSO> Relics => relics;
    }
}
