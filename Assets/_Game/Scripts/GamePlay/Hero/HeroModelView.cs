using HeroTower.Player;
using UnityEngine;

namespace HeroTower.Hero
{
    public class HeroModelView : MonoBehaviour
    {
        [SerializeField] private PlayerSpineAnimator spineAnimator;
        [SerializeField] private PlayerAppearanceController appearance;
        [SerializeField] private Transform bowVfxAnchor;

        [Header("Override (trống = dùng anchor của Player)")]
        [SerializeField] private Transform headAnchorOverride;
        [SerializeField] private Transform centerOverride;
        [SerializeField] private Transform vfxSlotOverride;

        public PlayerSpineAnimator SpineAnimator => spineAnimator;
        public PlayerAppearanceController Appearance => appearance;
        public Transform BowVfxAnchor => bowVfxAnchor;
        public Transform HeadAnchorOverride => headAnchorOverride;
        public Transform CenterOverride => centerOverride;
        public Transform VfxSlotOverride => vfxSlotOverride;
    }
}
