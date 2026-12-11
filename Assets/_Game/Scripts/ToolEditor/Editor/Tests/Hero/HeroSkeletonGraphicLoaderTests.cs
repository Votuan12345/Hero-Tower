using HeroTower.UI;
using NUnit.Framework;
using Spine.Unity;
using UnityEditor;

namespace HeroTower.Tests.Hero
{
    public class HeroSkeletonGraphicLoaderTests
    {
        private const string ShadowPath = "Assets/_Game/Model_Spine/Character/Shadow Prince/hero_Shadow_prince_SkeletonData.asset";
        private const string BingoPath = "Assets/_Game/Model_Spine/Character/Shadow Prince/vfx_attack_bingo_SkeletonData.asset";

        [Test]
        public void MultiPageAtlas_NeedsMultipleCanvasRenderers()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(ShadowPath);
            Assert.IsNotNull(asset);
            Assert.IsTrue(HeroSkeletonGraphicLoader.NeedsMultipleCanvasRenderers(asset));
        }

        [Test]
        public void SinglePageAtlas_KeepsSingleCanvasRenderer()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(BingoPath);
            Assert.IsNotNull(asset);
            Assert.IsFalse(HeroSkeletonGraphicLoader.NeedsMultipleCanvasRenderers(asset));
            Assert.IsFalse(HeroSkeletonGraphicLoader.NeedsMultipleCanvasRenderers(null));
        }
    }
}
