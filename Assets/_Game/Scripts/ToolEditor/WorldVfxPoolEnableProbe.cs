#if UNITY_EDITOR
using System;
using UnityEngine;

namespace HeroTower.Tests.Combat
{
    [ExecuteAlways]
    public sealed class WorldVfxPoolEnableProbe : MonoBehaviour
    {
        [NonSerialized] public int EnableCount;
        [NonSerialized] public Vector3 FirstEnabledPosition;

        private void OnEnable()
        {
            if (EnableCount == 0)
                FirstEnabledPosition = transform.position;

            EnableCount++;
        }
    }
}
#endif
