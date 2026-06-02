using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Entities
{
    public class EndRoomEntity : BaseEntity
    {
        [SerializeField] private GameObject vfxCoin;
        
        public override EntityType EntityType => EntityType.EndRoom;
        public override int Power => 0;

        //private EndRoomSpineAnimator _spineAnimator;
        
        public void Initialize(EndRoomDataSO data, MapNode node)
        {
            base.Initialize(data);
            //_spineAnimator = GetComponent<EndRoomSpineAnimator>();
            MapController.Current?.RegisterEntity(node, this);
            if(vfxCoin != null) vfxCoin.SetActive(false);
        }

        public async UniTask PlayOpenAsync(CancellationToken ct)
        {
            await UniTask.Delay(System.TimeSpan.FromSeconds(1f), cancellationToken: ct);
        }
    }
}