using System;
using System.Collections.Generic;
using HeroTower.Shared;

namespace HeroTower.Editor.LevelValidation
{
    // Luật nội dung của một phase, thuần để test. Mỗi phase tự có đích riêng theo levelType của chính nó (GameManager).
    public static class LevelRules
    {
        // Đích của phase suy từ nội dung: chỉ EndRoom → Normal, Boss + Công chúa → SaveTheGirl, chỉ Boss → Boss.
        public static List<string> CheckGoal(LevelType levelType, int endRooms, int bosses, int princesses, List<string> warnings)
        {
            var errors = new List<string>();

            if (endRooms == 0 && bosses == 0 && princesses == 0)
            {
                errors.Add($"Không có đích nào (EndRoom / Boss / Boss + Công chúa) — level {levelType} không thể thắng.");
                return errors;
            }

            if (endRooms > 0 && (bosses > 0 || princesses > 0))
            {
                errors.Add($"Vừa có EndRoom ({endRooms}) vừa có Boss ({bosses}) / Công chúa ({princesses}) — chỉ được có một loại đích.");
                return errors;
            }

            if (princesses > 0 && bosses == 0)
            {
                errors.Add($"Có Công chúa nhưng không có Boss.");
                return errors;
            }

            var expected = ExpectedType(endRooms, bosses, princesses);
            if (expected != levelType)
                errors.Add($"levelType = {levelType} nhưng nội dung là {Describe(expected)} → phải là {expected}.");

            if (endRooms > 1) warnings?.Add($"Có {endRooms} EndRoom.");
            if (princesses > 1) warnings?.Add($"Có {princesses} Công chúa.");
            if (bosses > 1 && expected == LevelType.Boss) warnings?.Add($"Level Boss có {bosses} boss — hạ boss nào cũng thắng ngay.");

            return errors;
        }

        public static LevelType ExpectedType(int endRooms, int bosses, int princesses)
        {
            if (endRooms > 0) return LevelType.Normal;
            return princesses > 0 ? LevelType.SaveTheGirl : LevelType.Boss;
        }

        private static string Describe(LevelType type) => type switch
        {
            LevelType.Normal => "chỉ EndRoom",
            LevelType.SaveTheGirl => "Boss + Công chúa",
            _ => "chỉ Boss"
        };

        public static MapType ExpectedMap(EnemyTheme theme) => theme switch
        {
            EnemyTheme.Goblin => MapType.Map1,
            EnemyTheme.Demon => MapType.Map2,
            EnemyTheme.Skeleton => MapType.Map3,
            EnemyTheme.Nam => MapType.Map4,
            _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, null)
        };

        // Theme của quái/boss đọc từ tên asset (Enemy_Goblin_1, RangeEnemy_Demon, MiniBoss_Nam_Bom...). null = tên không chứa theme.
        public static EnemyTheme? ThemeFromAssetName(string assetName)
        {
            if (string.IsNullOrEmpty(assetName)) return null;

            foreach (var token in assetName.Split('_', ' ', '-'))
            {
                foreach (EnemyTheme theme in Enum.GetValues(typeof(EnemyTheme)))
                {
                    if (string.Equals(token, theme.ToString(), StringComparison.OrdinalIgnoreCase))
                        return theme;
                }
            }

            return null;
        }
    }
}
