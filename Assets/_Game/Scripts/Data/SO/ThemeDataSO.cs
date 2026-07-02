using UnityEngine;

using HeroTower.Shared;

[CreateAssetMenu(fileName = "Theme_XX", menuName = "HeroTower/UI/Theme Data")]
public class ThemeDataSO : ScriptableObject
{
    public EnemyTheme enemyTheme;
    public string themeId;
    public string displayName;
    public Sprite icon;
}
