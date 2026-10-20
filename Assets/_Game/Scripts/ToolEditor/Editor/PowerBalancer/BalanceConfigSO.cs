using System;
using UnityEngine;

namespace HeroTower.Editor.PowerBalancer
{
    // Mọi ngưỡng / tỉ lệ của Power Balancer. Giá trị mặc định là bản thử — GD chỉnh theo dữ liệu thật.
    [CreateAssetMenu(fileName = "BalanceConfig", menuName = "HeroTower/Power Balancer/Balance Config")]
    public class BalanceConfigSO : ScriptableObject
    {
        [Serializable]
        public class DifficultyTargets
        {
            [Tooltip("Power enemy đề xuất = tỉ lệ × Power người chơi lúc tới node (bản thử – GD chỉnh).")]
            public float enemyRatio = 0.8f;
            public float bossRatioMin = 0.75f;
            public float bossRatioMax = 0.9f;
            [Tooltip("Buff đề xuất = tỉ lệ × Power lúc tới (bản thử – GD chỉnh).")]
            public float buffRatio = 0.3f;
            [Tooltip("DeBuff đề xuất = tỉ lệ × Power lúc tới (bản thử – GD chỉnh).")]
            public float debuffRatio = 0.25f;
            public int multiplierMin = 2;
            public int multiplierMax = 3;
            [Header("Số hướng giải chính – level 1 phase (baseline)")]
            public int singlePhaseRoutesMin = 3;
            public int singlePhaseRoutesMax = 5;
            [Header("Level ≥2 phase (baseline + relic đóng góp)")]
            public int multiPhaseRoutesMin = 3;
            public int multiPhaseRoutesMax = 5;
            public int relicRoutesMin = 2;
            public int relicRoutesMax = 2;
            [Tooltip("Tỉ lệ thắng tối thiểu của người chơi Sensible. 0 = không xét.")]
            public float minWinRate;
        }

        public DifficultyTargets easy = new()
        {
            enemyRatio = 0.6f, bossRatioMin = 0.5f, bossRatioMax = 0.7f, buffRatio = 0.35f, debuffRatio = 0.15f,
            multiplierMin = 2, multiplierMax = 3,
            singlePhaseRoutesMin = 3, singlePhaseRoutesMax = 99,
            multiPhaseRoutesMin = 3, multiPhaseRoutesMax = 99, relicRoutesMin = 0, relicRoutesMax = 99,
            minWinRate = 0.85f
        };

        public DifficultyTargets normal = new()
        {
            enemyRatio = 0.8f, bossRatioMin = 0.75f, bossRatioMax = 0.9f, buffRatio = 0.3f, debuffRatio = 0.25f,
            multiplierMin = 2, multiplierMax = 3,
            singlePhaseRoutesMin = 3, singlePhaseRoutesMax = 5,
            multiPhaseRoutesMin = 3, multiPhaseRoutesMax = 5, relicRoutesMin = 2, relicRoutesMax = 6,
            minWinRate = 0f
        };

        public DifficultyTargets hard = new()
        {
            enemyRatio = 0.9f, bossRatioMin = 0.85f, bossRatioMax = 0.95f, buffRatio = 0.25f, debuffRatio = 0.35f,
            multiplierMin = 2, multiplierMax = 2,
            singlePhaseRoutesMin = 1, singlePhaseRoutesMax = 2,
            multiPhaseRoutesMin = 3, multiPhaseRoutesMax = 3, relicRoutesMin = 2, relicRoutesMax = 6,
            minWinRate = 0f
        };

        [Header("Hướng giải")]
        [Tooltip("Tổ hợp chiếm ít hơn tỉ lệ này trong số lượt thắng là hướng phụ.")]
        public float minRouteShare = 0.02f;
        [Tooltip("Xác suất người chơi Sensible đi vào goal / cửa phase khi đi được an toàn.")]
        public float exitChance = 0.5f;
        [Tooltip("Giới hạn relic của kịch bản relic khi chấm độ khó (level ≥2 phase).")]
        public int[] relicScenarioCaps = { 3, 4 };
        public int maxStepsPerPhase = 200;

        [Header("Đề xuất")]
        public int suggestIterations = 8;
        public float enemyRatioStep = 0.05f;
        public int prettifySignificantDigits = 2;
        [Tooltip("Làm đẹp số: số ≥ giá trị này luôn chia hết cho nó (vd 10 → 47 thành 50); số nhỏ hơn giữ nguyên. 1 = tắt.")]
        public int prettifyMultiple = 10;

        [Header("Target Power")]
        [Tooltip("Sai số cho phép giữa tổng Power của map và Target (0.1 = ±10%).")]
        public float targetTolerance = 0.1f;
        [Tooltip("Số vòng tối đa khi cân 1 phase theo Target.")]
        public int targetIterations = 20;
        [Tooltip("Biên dưới hệ số nhân tỉ lệ Buff khi kéo tổng về Target.")]
        public float targetBuffScaleMin;
        [Tooltip("Biên trên hệ số nhân tỉ lệ Buff khi kéo tổng về Target.")]
        public float targetBuffScaleMax = 5f;
        [Tooltip("Khi Buff đã chạm biên: enemy được lệch tối đa ± so với tỉ lệ của độ khó. Mặc định rộng (GD chốt 2026-10-19): Target được hạ enemy xuống ~5% Power lúc tới, chấp nhận level dễ hơn để đạt Target.")]
        public float targetEnemyRatioBand = 0.75f;

        [Header("Nhịp sức mạnh")]
        [Tooltip("Enemy nhỏ hơn tỉ lệ này × enemy liền trước trên cùng đường → tụt nhịp (spec 2026-10-20).")]
        public float paceDropRatio = 0.8f;
        [Tooltip("Enemy thường lớn hơn (enemyRatio + giá trị này) × Power lúc tới → tăng đột ngột.")]
        public float paceSpikeMargin = 0.2f;
        [Tooltip("Mức cao nhất được nâng Boss / enemy đích (× Power lúc tới) khi tạo tường cho hướng nhờ relic.")]
        public float relicWallRatioMax = 1.1f;

        [Header("RV")]
        public float rvArrivalBonus = 0.75f;
        public float rvNormalItemFactor = 3f;
        public float rvMaxEnemyRatio = 2f;
        public float rvMaxTrivialFraction = 0.75f;
        public int rvMaxNewRoutes = 3;
        [Range(0, 2)] public int rvOpBudget = 2;

        [Header("Relic")]
        public float relicLowGain = 0.1f;
        public float relicHighGain = 0.4f;
        [Tooltip("P90 kịch bản relic > hệ số × P90 baseline → Relic Too Strong. 0 = tắt.")]
        public float relicTooStrongFactor;
        [Tooltip("Relic mở thêm > số hướng này → Relic Too Strong. 0 = tắt.")]
        public int relicTooStrongRoutes;

        [Header("Cảnh báo")]
        public float dominantShare = 0.6f;
        public float dominantMargin = 0.25f;
        public int deadRouteMinSamples = 20;

        public DifficultyTargets Get(BalanceDifficulty difficulty) => difficulty switch
        {
            BalanceDifficulty.Easy => easy,
            BalanceDifficulty.Hard => hard,
            _ => normal
        };

        // Tỉ lệ đề xuất của 1 phase: độ khó riêng của phase, không đặt thì dùng độ khó chung của level.
        public DifficultyTargets ForPhase(BalancePhase phase, BalanceDifficulty levelDifficulty) =>
            Get(phase?.Difficulty ?? levelDifficulty);

        public static BalanceConfigSO CreateDefault() => CreateInstance<BalanceConfigSO>();
    }
}
