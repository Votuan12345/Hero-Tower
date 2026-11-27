using HeroTower.Entities;
using HeroTower.Shared;
using System;
using System.Collections.Generic;

[Serializable]
public class EnemyThemeVariant
{
    public EnemyTheme theme;
    public EnemyDataSO data;
}

[Serializable]
public class EnemyConversionGroup
{
    public string label;
    public List<EnemyThemeVariant> variants = new();
}

[Serializable]
public class RewardRoomThemeVariant
{
    public EnemyTheme theme;
    public RewardRoomDataSO data;
}

[Serializable]
public class RewardRoomConversionGroup
{
    public string label;
    public List<RewardRoomThemeVariant> variants = new();
}