using System.Collections;
using System.Collections.Generic;
using HeroTower.Core;
using Sirenix.OdinInspector;
using Spine;
using Spine.Unity;
using UnityEngine;
using Event = UnityEngine.Event;

public class Test : MonoBehaviour
{
    [SerializeField] private SkeletonAnimation skeletonAnimation;

    private void Start()
    {
        skeletonAnimation.AnimationState.Event += (entry, e) =>
        {
            Debug.Log($"[Spine Event] anim={entry.Animation.Name} event={e.Data.Name}");
        };
    }
}

