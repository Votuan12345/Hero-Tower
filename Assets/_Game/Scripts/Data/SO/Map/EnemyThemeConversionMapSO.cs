using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnemyThemeConversionMap", menuName = "HeroTower/Map/Enemy Theme Conversion Map")]
public class EnemyThemeConversionMapSO : ScriptableObject
{
    public List<EnemyConversionGroup> groups = new();

    [Tooltip("Rương phục kích (RewardRoom EnemyAmbush) theo theme — đổi cả rương vì quái phục kích nằm trong SO rương.")]
    public List<RewardRoomConversionGroup> rewardRoomGroups = new();
}