using UnityEngine;

namespace HeroTower.Entities
{
    [CreateAssetMenu(fileName = "Princess_", menuName = "HeroTower/Entities/Princess")]
    public class PrincessDataSO : EntityDataSO
    {
        // Princess has no combat data.
        // Power = 0, only blocks the path and is the win condition for SaveTheGirl level.
    }
}