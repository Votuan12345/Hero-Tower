using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Map;
using UnityEngine;

namespace HeroTower.Entities
{
    public class PrincessEntity : BaseEntity
    {
        [SerializeField] PrincessSpineAnimator _spineAnimator;
        
        public override EntityType EntityType => EntityType.Princess;
        public override int Power => 0;

        public void Initialize(PrincessDataSO data, MapNode node, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, stopOffsetOverride);
            _spineAnimator.Init();
            MapController.Current?.RegisterEntity(node, this);
        }

        public override void SetOrderSorting(int order)
        {
            base.SetOrderSorting(order);
            _spineAnimator?.SetOrderSorting(order);
        }

        public override void SetFacing(bool faceRight)
        {
            base.SetFacing(!faceRight);
        }

        public void PlayScaredLoop()
        {
            _spineAnimator?.PlayScaredLoop();
        }

        public void PlayDanceLoop()
        {
            _spineAnimator?.ResetMainSkeleton();
            _spineAnimator?.PlayDanceLoop();
        }
        
        public UniTask PlayDieAsync(CancellationToken ct) =>
            _spineAnimator != null ? _spineAnimator.PlayDie(ct) : UniTask.CompletedTask;
    }
}
