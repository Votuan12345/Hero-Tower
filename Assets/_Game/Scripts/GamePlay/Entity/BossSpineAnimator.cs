using System.Threading;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Entities
{
    public class BossSpineAnimator : EnemySpineAnimator
    {
        [SerializeField] protected SkeletonAnimation roarSkeleton;
        [SerializeField] protected GameObject roarSpineObj;
        
        private const string RoarEventName1 = "roar_start";
        private const string RoarEventName2 = "roar_end";
        
        private const string AnimRoar  = "roar";
        
        public async UniTask PlayRoarAsync(CancellationToken ct)
        {
            void OnSpineEvent(TrackEntry trackEntry, Spine.Event e)
            {
                if (e.Data.Name == RoarEventName1)
                {
                    ShowSpineRoarObject(true);
                }
                else if(e.Data.Name == RoarEventName2)
                {
                    ShowSpineRoarObject(false);
                }
            }
            
            if (roarSkeleton != null)
            {
                mainSkeleton.gameObject.SetActive(false);
                roarSkeleton.gameObject.SetActive(true);
                
                roarSkeleton.AnimationState.Event += OnSpineEvent;
                
                try
                {
                    await PlayOneShotAsync(roarSkeleton, AnimRoar, ct, false);
                }
                finally
                {
                    roarSkeleton.AnimationState.Event -= OnSpineEvent;
                    roarSkeleton.gameObject.SetActive(false);
                    mainSkeleton.gameObject.SetActive(true);
                    
                    mainSkeleton.AnimationState.AddAnimation(0, AnimIdle, loop: true, delay: 0f);
                }
            }
            else
            {
                mainSkeleton.AnimationState.Event += OnSpineEvent;

                try
                {
                    await PlayOneShotAsync(mainSkeleton, AnimRoar, ct);
                }
                finally
                {
                    mainSkeleton.AnimationState.Event -= OnSpineEvent;
                }
            }
        }

        public void ShowSpineRoarObject(bool show)
        {
            if(roarSpineObj != null && roarSpineObj.activeSelf != show)
                roarSpineObj.SetActive(show);
        }
        
        public override void ResetToIdle()
        {
            if (roarSkeleton != null)
                roarSkeleton.gameObject.SetActive(false);
            
            ShowSpineRoarObject(false);
            base.ResetToIdle();
        }

        #if UNITY_EDITOR
        [Button]
        public void SetSpineObject(GameObject spineObj)
        {
            this.roarSpineObj = spineObj;
            UnityEditor.EditorUtility.SetDirty(this);
        }
        #endif
    }
}
