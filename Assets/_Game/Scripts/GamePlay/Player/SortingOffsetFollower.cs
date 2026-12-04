using UnityEngine;
using UnityEngine.Rendering;

namespace HeroTower.Player
{
    // Pet sau lưng player dùng player − 2, nên offset −1 giữ vật gắn trên lưng nằm giữa player và pet.
    [RequireComponent(typeof(SortingGroup))]
    public class SortingOffsetFollower : MonoBehaviour
    {
        [SerializeField] private Renderer target;
        [SerializeField] private int orderOffset = -1;

        private SortingGroup _group;

        private void Awake()
        {
            _group = GetComponent<SortingGroup>();
        }

        private void LateUpdate()
        {
            if (target == null) return;

            _group.sortingLayerID = target.sortingLayerID;
            _group.sortingOrder = target.sortingOrder + orderOffset;
        }
    }
}
