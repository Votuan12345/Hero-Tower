using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

[CreateAssetMenu(fileName = "ThemeDatabase", menuName = "HeroTower/UI/Theme Database")]
public class ThemeDatabaseSO : ScriptableObject
{
    public const int SegmentLength = 5; 
        
    [ListDrawerSettings(ShowIndexLabels = true)]
    [SerializeField] private List<ThemeDataSO> themes = new();

    // ─── API ─────────────────────────────────────────────────────────────────
        
    public ThemeDataSO GetCurrentTheme(int levelId)
    {
        int index = GetThemeIndex(levelId);
        return index < themes.Count ? themes[index] : themes[^1];
    }
        
    public ThemeDataSO GetNextTheme(int levelId)
    {
        int nextIndex = GetThemeIndex(levelId) + 1;
        return nextIndex < themes.Count ? themes[nextIndex] : null;
    }
        
    public int GetFilledDots(int levelId)
    {
        return levelId % SegmentLength + 1; // 0→1, 1→2, ..., 4→5
    }

    public int TotalThemes => themes.Count;

    private int GetThemeIndex(int levelId) => levelId / SegmentLength;

#if UNITY_EDITOR
    [Button("Validate")]
    private void Validate()
    {
        if (themes.Count == 0)
        {
            Debug.LogError("[ThemeDatabase] Chưa có theme nào!");
            return;
        }

        for (int i = 0; i < themes.Count; i++)
        {
            if (themes[i] == null)
                Debug.LogError($"[ThemeDatabase] Theme slot {i} is null!");
            else if (themes[i].icon == null)
                Debug.LogWarning($"[ThemeDatabase] Theme '{themes[i].themeId}' thiếu icon!");
        }

        Debug.Log($"[ThemeDatabase] ✓ {themes.Count} themes. " +
                  $"Mỗi theme = {SegmentLength} levels. " +
                  $"Cover tối đa level {themes.Count * SegmentLength}.");
    }
#endif
}