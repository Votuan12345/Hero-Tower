using HeroTower.Map;
using System;
using System.Collections.Generic;

[Serializable]
public class ThemeBlockVariant
{
    public ThemeBlockPaletteSO theme;
    public MapBlockDataSO block;
}

[Serializable]
public class BlockConversionGroup
{
    public string label;
    public List<ThemeBlockVariant> variants = new();
}