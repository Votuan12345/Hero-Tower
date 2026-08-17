using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnemyThemeConversionMap", menuName = "HeroTower/Map/Enemy Theme Conversion Map")]
public class EnemyThemeConversionMapSO : ScriptableObject
{
    public List<EnemyConversionGroup> groups = new();
}