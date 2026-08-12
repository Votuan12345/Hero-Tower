using UnityEngine;
using System;
using System.Collections.Generic;
using HeroTower.Map;

[CreateAssetMenu(fileName = "ThemeConversionMap", menuName = "HeroTower/Map/Theme Conversion Map")]
public class ThemeConversionMapSO : ScriptableObject
{
    public List<BlockConversionGroup> groups = new();
}