#if UNITY_EDITOR
using HeroTower.Map;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Editor
{
    public partial class LevelAuthoringWindow
    {
        private static void AddSpineDecor(GameObject go, MapBlockPlacement placement)
        {
            var block = placement.blockData;
            var skeleton = SkeletonAnimation.AddToGameObject(go, block.spineData, quiet: true);
            skeleton.initialSkinName = block.spineSkin;
            skeleton.initialFlipX = placement.flipX;
            skeleton.loop = false;
            skeleton.Initialize(true);
            skeleton.AnimationName = block.spineAnimation;

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sortingLayerName = string.IsNullOrEmpty(placement.sortingLayerName) ? "Default" : placement.sortingLayerName;
            renderer.sortingOrder = placement.sortingOrder;

            var decor = go.AddComponent<SpineMapDecor>();
            decor.SetupEditor(skeleton, block.spineAnimation, block.spineContentOffset);
            decor.enabled = false;
            decor.enabled = true;
        }

        private static bool IsSpineFlipX(GameObject go)
        {
            var skeleton = go.GetComponent<SkeletonAnimation>();
            return skeleton != null && skeleton.initialFlipX;
        }
    }
}
#endif
