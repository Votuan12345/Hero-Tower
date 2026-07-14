using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "EndRoom_Data", menuName = "HeroTower/Entities/End Room")]
    public class EndRoomDataSO : EntityDataSO
    {
        [Header("Reward")]
        public int coinReward = 100;
    }
}
