using System.Collections.Generic;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;

[CreateAssetMenu(fileName = "ThemeDatabase", menuName = "HeroTower/UI/Theme Database")]
public class ThemeDatabaseSO : ScriptableObject
{
    [ListDrawerSettings(ShowIndexLabels = true)]
    [SerializeField] private List<ThemeDataSO> themes = new();

    private Dictionary<EnemyTheme, ThemeDataSO> _map;

    private void OnEnable() => Build();

    public void Build()
    {
        _map = new Dictionary<EnemyTheme, ThemeDataSO>();
        foreach (var theme in themes)
        {
            if (theme == null)
                continue;

            if (_map.ContainsKey(theme.enemyTheme))
            {
                Debug.LogWarning($"[ThemeDatabase] Duplicate enemy theme: {theme.enemyTheme}", this);
                continue;
            }

            _map.Add(theme.enemyTheme, theme);
        }
    }

    // ─── API ─────────────────────────────────────────────────────────────────

    public ThemeDataSO Get(EnemyTheme enemyTheme)
    {
        if (_map == null)
            Build();

        return _map.TryGetValue(enemyTheme, out var theme) ? theme : null;
    }

    public Sprite GetIcon(EnemyTheme enemyTheme) => Get(enemyTheme)?.icon;

    public int TotalThemes => themes.Count;

#if UNITY_EDITOR
    [Button("Validate")]
    private void Validate()
    {
        if (themes.Count == 0)
        {
            Debug.LogError("[ThemeDatabase] Chưa có theme nào!");
            return;
        }

        var seen = new HashSet<EnemyTheme>();
        for (int i = 0; i < themes.Count; i++)
        {
            if (themes[i] == null)
            {
                Debug.LogError($"[ThemeDatabase] Theme slot {i} is null!");
                continue;
            }

            if (!seen.Add(themes[i].enemyTheme))
                Debug.LogError($"[ThemeDatabase] Duplicate enemy theme: {themes[i].enemyTheme}");

            if (themes[i].icon == null)
                Debug.LogWarning($"[ThemeDatabase] Theme '{themes[i].themeId}' thiếu icon!");
        }

        Debug.Log($"[ThemeDatabase] ✓ {themes.Count} themes.");
    }
#endif
}
