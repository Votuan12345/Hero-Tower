using UnityEngine;

[CreateAssetMenu(fileName = "Theme_XX", menuName = "HeroTower/UI/Theme Data")]
public class ThemeDataSO : ScriptableObject
{
    public string themeId;
    public string displayName;
    public Sprite icon;
}