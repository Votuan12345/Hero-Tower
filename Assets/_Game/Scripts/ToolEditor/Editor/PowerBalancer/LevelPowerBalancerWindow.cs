using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Relic;
using HeroTower.Shared;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.PowerBalancer
{
    // Cửa sổ Power Balancer cho GD (spec §9). Mọi thay đổi nằm trong bản nháp tới khi Apply.
    public sealed class LevelPowerBalancerWindow : EditorWindow
    {
        private const string DefaultConfigFolder = "Assets/_Game/Data/Configs/PowerBalancer";

        [SerializeField] private LevelConfigSO root;
        [SerializeField] private RelicDatabaseSO database;
        [SerializeField] private BalanceConfigSO config;
        [SerializeField] private BalanceSettings settings = new();

        private BalanceLevel _draft;
        private BalanceIssues _issues;
        private string _fingerprint;
        private BalanceAnalysis _analysis;
        private List<BalanceWarning> _warnings = new();
        private List<BalanceCombo> _combos = new();
        private string _message;
        private Vector2 _scroll;
        private bool _stale;

        private bool _showSetup = true;
        private bool _showNodes = true;
        private bool _showOverview = true;
        private bool _showRoutes;
        private bool _showRelic;
        private bool _showRv;
        private bool _showWarnings = true;
        private bool _showTrace;
        // Node đang mở dòng ▸ chi tiết nhịp sức mạnh (spec 2026-10-20 §8).
        private readonly HashSet<string> _openNodes = new();

        [MenuItem("HeroTower/Power Balancer/Open Tool", false, 0)]
        public static void Open() => GetWindow<LevelPowerBalancerWindow>("Power Balancer");

        private void OnEnable()
        {
            minSize = new Vector2(720, 480);
            Undo.undoRedoPerformed += RefreshStale;
            EditorApplication.projectChanged += RefreshStale;
            if (database == null) database = FindFirst<RelicDatabaseSO>();
            if (config == null) config = FindFirst<BalanceConfigSO>();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= RefreshStale;
            EditorApplication.projectChanged -= RefreshStale;
        }

        private void OnFocus() => RefreshStale();

        // Undo / đổi asset ở nơi khác không xoá bản nháp — chỉ kiểm lại nguồn; lệch thì khoá Apply và nhắc Reload.
        private void RefreshStale()
        {
            _stale = _draft != null && _fingerprint != BalanceApply.Fingerprint(root, database);
            Repaint();
        }

        private void Invalidate()
        {
            _draft = null;
            _issues = null;
            _analysis = null;
            _warnings.Clear();
            _combos.Clear();
            Repaint();
        }

        private bool IsStale => _draft != null && _stale;

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            DrawSetup();
            if (!string.IsNullOrEmpty(_message))
                EditorGUILayout.HelpBox(_message, MessageType.Info);

            if (_draft != null && config != null)
            {
                if (IsStale)
                    EditorGUILayout.HelpBox(BalanceApply.SourceChangedMessage, MessageType.Warning);

                DrawNodes();
                DrawAnalysisButtons();
                DrawOverview();
                DrawRoutes();
                DrawRelic();
                DrawRv();
                DrawWarnings();
            }

            EditorGUILayout.EndScrollView();
        }

        // ─── 1. Thiết lập ────────────────────────────────────────────────────

        private void DrawSetup()
        {
            _showSetup = EditorGUILayout.Foldout(_showSetup, "Thiết lập", true, EditorStyles.foldoutHeader);
            if (!_showSetup) return;

            EditorGUI.BeginChangeCheck();
            root = (LevelConfigSO)EditorGUILayout.ObjectField("Root Level (phase 1)", root, typeof(LevelConfigSO), false);
            database = (RelicDatabaseSO)EditorGUILayout.ObjectField("Relic Database", database, typeof(RelicDatabaseSO), false);
            config = (BalanceConfigSO)EditorGUILayout.ObjectField("Balance Config", config, typeof(BalanceConfigSO), false);
            if (EditorGUI.EndChangeCheck())
                Invalidate();

            if (config == null && GUILayout.Button("Tạo Balance Config mặc định"))
                Guard(CreateDefaultConfig);

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.LabelField(new GUIContent("Độ khó chung của level",
                "Mục tiêu chấm Đạt / Chưa đạt (số hướng giải tính cho cả level). Phase để \"Theo độ khó chung\" cũng lấy tỉ lệ đề xuất theo ô này."));
            settings.difficulty = (BalanceDifficulty)GUILayout.Toolbar((int)settings.difficulty, new[] { "Easy", "Normal", "Hard" });
            settings.runs = EditorGUILayout.IntSlider("Số lượt / kịch bản", settings.runs, 100, 10000);
            settings.seed = EditorGUILayout.IntField("Seed", settings.seed);
            settings.policy = (BalancePolicy)EditorGUILayout.EnumPopup(new GUIContent("Policy (so sánh)", "Đếm hướng giải luôn dùng Sensible."), settings.policy);
            settings.traverseCleared = EditorGUILayout.Toggle("Đi xuyên node đã xử lý", settings.traverseCleared);
            settings.includeRelics = EditorGUILayout.Toggle("Tính relic (level ≥2 phase)", settings.includeRelics);
            if (settings.includeRelics)
            {
                settings.relicCap = EditorGUILayout.IntSlider("Giới hạn relic", settings.relicCap, 0, 5);
                settings.relicPick = (BalanceRelicPick)EditorGUILayout.EnumPopup("Cách chọn lá relic", settings.relicPick);
            }

            settings.claimRv = EditorGUILayout.Toggle("Nhận RV (so sánh)", settings.claimRv);
            settings.bomb = (BalanceBombScenario)EditorGUILayout.EnumPopup("Bomber", settings.bomb);
            if (EditorGUI.EndChangeCheck())
                ClearAnalysis();

            DrawPhases();

            if (GUILayout.Button("Validate / Reload", GUILayout.Height(24)))
                Guard(Reload);

            if (_issues == null) return;

            foreach (var error in _issues.Errors)
                EditorGUILayout.HelpBox(error, MessageType.Error);
            foreach (var warning in _issues.Warnings)
                EditorGUILayout.HelpBox(warning, MessageType.Warning);
        }

        private void Reload()
        {
            _issues = new BalanceIssues();
            _draft = BalanceLevelReader.Read(root, database, _issues, settings.includeRelics);
            ApplyPhaseDifficulties();
            _fingerprint = BalanceApply.Fingerprint(root, database);
            _stale = false;
            ClearAnalysis();
            _message = _issues.HasErrors ? "Sửa lỗi đỏ trước khi phân tích." : $"Đã đọc {_draft?.Phases.Count ?? 0} phase.";
        }

        // ─── Danh sách phase + độ khó riêng ──────────────────────────────────

        private const string PhaseDifficultyPrefPrefix = "HeroTower.PowerBalancer.PhaseDifficulty.";
        private static readonly string[] PhaseDifficultyOptions = { "Theo độ khó chung", "Easy", "Normal", "Hard" };

        // Root + nextPhases; mỗi phase chọn độ khó riêng để lấy tỉ lệ đề xuất (nhớ theo từng LevelConfig).
        private void DrawPhases()
        {
            if (root == null) return;

            var phases = new PhaseRunState(root).Phases;
            EditorGUILayout.LabelField($"Các phase của level ({phases.Count}) — độ khó dùng cho tỉ lệ đề xuất", EditorStyles.boldLabel);
            DrawTargetSetup(phases.Count);

            for (int i = 0; i < phases.Count; i++)
            {
                var phaseConfig = phases[i];
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Phase {i + 1}", GUILayout.Width(60));

                if (phaseConfig == null)
                {
                    EditorGUILayout.LabelField("(config trống trong nextPhases)");
                    EditorGUILayout.EndHorizontal();
                    continue;
                }

                // Chỉ để xem / ping; đổi phase thì sửa nextPhases trên root.
                EditorGUILayout.ObjectField(phaseConfig, typeof(LevelConfigSO), false);
                DrawPhaseTarget(i);

                var current = LoadPhaseDifficulty(phaseConfig);
                int picked = EditorGUILayout.Popup(current.HasValue ? (int)current.Value + 1 : 0, PhaseDifficultyOptions, GUILayout.Width(150));
                BalanceDifficulty? chosen = picked == 0 ? null : (BalanceDifficulty)(picked - 1);
                if (chosen != current)
                {
                    SavePhaseDifficulty(phaseConfig, chosen);
                    ApplyPhaseDifficulties();
                    ClearAnalysis();
                }

                EditorGUILayout.EndHorizontal();
            }
        }

        private void ApplyPhaseDifficulties()
        {
            if (_draft == null || root == null) return;

            var phases = new PhaseRunState(root).Phases;
            foreach (var phase in _draft.Phases)
                phase.Difficulty = phase.Index < phases.Count ? LoadPhaseDifficulty(phases[phase.Index]) : null;
        }

        private static BalanceDifficulty? LoadPhaseDifficulty(LevelConfigSO phaseConfig)
        {
            int value = EditorPrefs.GetInt(PhaseDifficultyPrefKey(phaseConfig), -1);
            return value < 0 ? null : (BalanceDifficulty)value;
        }

        private static void SavePhaseDifficulty(LevelConfigSO phaseConfig, BalanceDifficulty? difficulty)
        {
            string key = PhaseDifficultyPrefKey(phaseConfig);
            if (difficulty.HasValue)
                EditorPrefs.SetInt(key, (int)difficulty.Value);
            else
                EditorPrefs.DeleteKey(key);
        }

        private static string PhaseDifficultyPrefKey(LevelConfigSO phaseConfig) =>
            PhaseDifficultyPrefPrefix + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(phaseConfig));

        // ─── Target Power (spec 2026-10-19) ──────────────────────────────────

        private const string TargetPrefPrefix = "HeroTower.PowerBalancer.Target.";
        private static readonly GUIContent[] TargetModeOptions =
            { new("Không dùng"), new("Cả level"), new("Từng phase") };

        private BalanceTargetMode _targetMode;
        private long _levelTarget;
        private readonly List<long> _phaseTargets = new();
        private readonly List<double> _shares = new();
        private string _targetLoadedFor;
        private BalanceTargetResult _lastTarget;

        private void DrawTargetSetup(int phaseCount)
        {
            LoadTargets(phaseCount);

            EditorGUI.BeginChangeCheck();
            _targetMode = (BalanceTargetMode)EditorGUILayout.Popup(new GUIContent("Target Power",
                "Tổng Power của map = Enemy + Boss + Buff không RV + Ambush (DeBuff, Multiplier, RV không tính nhưng vẫn mô phỏng)."),
                (int)_targetMode, TargetModeOptions);

            if (_targetMode == BalanceTargetMode.Level)
            {
                EditorGUILayout.BeginHorizontal();
                _levelTarget = Math.Max(0, EditorGUILayout.LongField("Target cả level", _levelTarget));
                using (new EditorGUI.DisabledScope(_draft == null))
                {
                    if (GUILayout.Button("Lấy tỉ lệ hiện tại", GUILayout.Width(130)))
                        TakeCurrentShares(phaseCount);
                }

                EditorGUILayout.EndHorizontal();
                if (_draft != null)
                    EditorGUILayout.LabelField("Tổng hiện tại cả level", Format(_draft.Phases.Sum(BalanceTargetPower.MapTotal)));
            }

            if (EditorGUI.EndChangeCheck())
                TargetChanged();
        }

        // Cột Target trên dòng phase: tổng map hiện tại + ô Target (Từng phase) hoặc % chia (Cả level).
        private void DrawPhaseTarget(int index)
        {
            var phase = _draft?.Phases.Find(p => p.Index == index);
            EditorGUILayout.LabelField(phase != null ? "Tổng " + Format(BalanceTargetPower.MapTotal(phase)) : "", GUILayout.Width(120));

            EditorGUI.BeginChangeCheck();
            if (_targetMode == BalanceTargetMode.PerPhase)
                _phaseTargets[index] = Math.Max(0, EditorGUILayout.LongField(_phaseTargets[index], GUILayout.Width(90)));
            else if (_targetMode == BalanceTargetMode.Level)
            {
                _shares[index] = Math.Max(0, EditorGUILayout.DoubleField(_shares[index] * 100, GUILayout.Width(50)) / 100);
                EditorGUILayout.LabelField("%", GUILayout.Width(14));
            }

            if (EditorGUI.EndChangeCheck())
                TargetChanged();
        }

        private void TakeCurrentShares(int phaseCount)
        {
            var current = BalanceTargetPower.CurrentShares(_draft);
            for (int i = 0; i < phaseCount; i++)
            {
                var phaseIndex = _draft.Phases.FindIndex(p => p.Index == i);
                _shares[i] = phaseIndex >= 0 ? current[phaseIndex] : 0;
            }
        }

        private bool TargetReady =>
            _targetMode == BalanceTargetMode.Level && _levelTarget > 0
            || _targetMode == BalanceTargetMode.PerPhase && _draft != null && _draft.Phases.All(p => p.Index < _phaseTargets.Count && _phaseTargets[p.Index] > 0);

        // Thứ tự theo phase của bản nháp (reader bỏ phase config trống → Index có thể nhảy).
        private BalanceTargetInput BuildTargetInput() => new()
        {
            Mode = _targetMode,
            LevelTarget = _levelTarget,
            PhaseTargets = _draft.Phases.Select(p => _phaseTargets[p.Index]).ToList(),
            Shares = _draft.Phases.Select(p => _shares[p.Index]).ToList()
        };

        private void UseTarget(BalanceTargetResult result)
        {
            _draft = result.Level;
            ClearAnalysis();
            _lastTarget = result;
            _message = BalanceTargetPower.Describe(result);
        }

        private void TargetChanged()
        {
            SaveTargets();
            ClearAnalysis();
        }

        private string TargetPrefKey => TargetPrefPrefix + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(root));

        // Nhớ theo từng root LevelConfig (EditorPrefs của máy): mode | target level | target từng phase | % chia.
        private void LoadTargets(int phaseCount)
        {
            string key = TargetPrefKey;
            if (_targetLoadedFor != key)
            {
                _targetLoadedFor = key;
                var parts = EditorPrefs.GetString(key, "").Split('|');
                _targetMode = parts.Length > 0 && int.TryParse(parts[0], out int mode) ? (BalanceTargetMode)mode : BalanceTargetMode.None;
                _levelTarget = parts.Length > 1 && long.TryParse(parts[1], out long level) ? level : 0;
                _phaseTargets.Clear();
                _shares.Clear();
                if (parts.Length > 2)
                    _phaseTargets.AddRange(parts[2].Split(';').Select(s => long.TryParse(s, out long v) ? v : 0));
                if (parts.Length > 3)
                    _shares.AddRange(parts[3].Split(';').Select(s => double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v) ? v : 0));
            }

            while (_phaseTargets.Count < phaseCount) _phaseTargets.Add(0);
            while (_shares.Count < phaseCount) _shares.Add(1.0 / Math.Max(1, phaseCount));
        }

        private void SaveTargets()
        {
            var invariant = System.Globalization.CultureInfo.InvariantCulture;
            EditorPrefs.SetString(TargetPrefKey, string.Join("|",
                ((int)_targetMode).ToString(invariant),
                _levelTarget.ToString(invariant),
                string.Join(";", _phaseTargets.Select(v => v.ToString(invariant))),
                string.Join(";", _shares.Select(v => v.ToString("R", invariant)))));
        }

        private static string Format(long value) => value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        private void ClearAnalysis(bool keepTarget = false)
        {
            if (!keepTarget)
                _lastTarget = null;
            _analysis = null;
            _warnings.Clear();
            _combos.Clear();
        }

        // ─── 2. Node ─────────────────────────────────────────────────────────

        private void DrawNodes()
        {
            _showNodes = EditorGUILayout.Foldout(_showNodes, "Node — Current / Suggested", true, EditorStyles.foldoutHeader);
            if (!_showNodes) return;

            bool blocked = IsStale || _issues.HasErrors;
            EditorGUILayout.HelpBox("Thứ tự gợi ý: Suggest Item → Suggest Enemy + Boss → Suggest RV → Làm đẹp số → Analyze → Apply.\n"
                + "Dùng Target: Suggest theo Target → Suggest RV → Analyze → Apply.", MessageType.None);

            using (new EditorGUI.DisabledScope(blocked))
            {
                EditorGUILayout.BeginHorizontal();
                // Bật Target: 2 nút này không khống chế tổng map → khoá, GD chỉ dùng Suggest theo Target (GD chốt 2026-10-19).
                using (new EditorGUI.DisabledScope(_targetMode != BalanceTargetMode.None))
                {
                    const string lockedTip = "Đang bật Target Power — dùng \"Suggest theo Target\". Chọn \"Không dùng\" để mở lại nút này.";
                    bool targetOn = _targetMode != BalanceTargetMode.None;
                    if (GUILayout.Button(new GUIContent("Suggest Item thường", targetOn ? lockedTip : "")))
                        Guard(() => UseSuggestion(BalanceSuggester.SuggestItems(_draft, settings, config, Cancel)));
                    if (GUILayout.Button(new GUIContent("Suggest Enemy + Boss", targetOn ? lockedTip : "")))
                        Guard(() => UseSuggestion(BalanceSuggester.SuggestEnemies(_draft, settings, config, Cancel)));
                }

                if (GUILayout.Button("Suggest RV")) Guard(() => UseSuggestion(BalanceSuggester.SuggestRv(_draft, settings, config, Cancel), keepTarget: true));
                if (GUILayout.Button("Làm đẹp số")) Guard(Prettify);
                EditorGUILayout.EndHorizontal();

                using (new EditorGUI.DisabledScope(!TargetReady))
                {
                    if (GUILayout.Button(new GUIContent("Suggest theo Target",
                            "Cân lần lượt phase 1 → n để tổng Power của map gần Target (chọn chế độ ở khối Các phase của level).")))
                        Guard(() => UseTarget(BalanceTargetPower.Suggest(_draft, BuildTargetInput(), settings, config, Cancel)));
                }
            }

            EditorGUILayout.LabelField("Lock   Phase / Node / Loại                                   Current    Suggested"
                + (_analysis?.Insights != null ? "                       Power lúc tới (min · TV · max)    Tỉ lệ   Trạng thái" : ""), EditorStyles.boldLabel);
            foreach (var phase in _draft.Phases)
            {
                foreach (var node in phase.Nodes.Values.OrderBy(n => n.Id, StringComparer.Ordinal))
                {
                    var numeric = node.Entities.Where(e => e.IsNumeric).ToList();
                    if (numeric.Count == 0) continue;

                    for (int i = 0; i < numeric.Count; i++)
                        DrawEntityRow(phase, node, numeric[i], i, blocked);
                }
            }

            if (!IsAnalyzed)
                EditorGUILayout.HelpBox("Bản nháp hiện tại chưa Analyze — số chưa được kiểm. Bấm Analyze trước khi Apply.", MessageType.Warning);

            using (new EditorGUI.DisabledScope(blocked))
            {
                if (GUILayout.Button("Apply All", GUILayout.Height(24)))
                    Guard(() => ApplyValues(null));
            }
        }

        private void DrawEntityRow(BalancePhase phase, BalanceNode node, BalanceEntity entity, int index, bool blocked)
        {
            EditorGUILayout.BeginHorizontal();
            entity.Locked = EditorGUILayout.Toggle(entity.Locked, GUILayout.Width(18));

            string label = index == 0 ? $"P{phase.Index + 1} / {node.Id} / {Describe(entity)}" : $"      + {Describe(entity)}";
            if (GUILayout.Button(label, EditorStyles.label, GUILayout.Width(330)))
                PingNode(phase, node);

            EditorGUILayout.LabelField(entity.Current.ToString(), GUILayout.Width(70));

            EditorGUI.BeginChangeCheck();
            using (new EditorGUI.DisabledScope(entity.Locked))
                entity.Value = EditorGUILayout.IntField(entity.Value, GUILayout.Width(80));
            if (EditorGUI.EndChangeCheck())
                ClearAnalysis();

            if (entity.IsRv && entity.ItemType is ItemType.Buff or ItemType.Multiplier)
                entity.RvAllowOp = EditorGUILayout.ToggleLeft("RV OP", entity.RvAllowOp, GUILayout.Width(60));

            using (new EditorGUI.DisabledScope(blocked || entity.Locked || entity.Value == entity.Current))
            {
                if (index == 0 && GUILayout.Button("Apply", GUILayout.Width(55)))
                    Guard(() => ApplyValues(node.Key));
            }

            BalanceNodeInsight insight = null;
            if (index == 0 && _analysis?.Insights != null && _analysis.Insights.TryGetValue(node.Key, out insight))
                DrawInsightCells(phase, node, insight);

            EditorGUILayout.EndHorizontal();

            if (insight != null && _openNodes.Contains(node.Key))
                DrawInsightDetails(insight);
        }

        // Cột báo cáo theo node: Power lúc tới, tỉ lệ, trạng thái; nút ▸ mở chi tiết.
        private void DrawInsightCells(BalancePhase phase, BalanceNode node, BalanceNodeInsight insight)
        {
            GUILayout.Space(8);

            bool open = _openNodes.Contains(node.Key);
            if (GUILayout.Button(open ? "▾" : "▸", EditorStyles.label, GUILayout.Width(14)))
            {
                if (open) _openNodes.Remove(node.Key);
                else _openNodes.Add(node.Key);
            }

            string arrival = insight.ArrivalMedian.HasValue
                ? $"{Format(insight.ArrivalMin.Value)} · {Format(insight.ArrivalMedian.Value)} · {Format(insight.ArrivalMax.Value)}"
                : "— chưa lượt nào tới —";
            EditorGUILayout.LabelField(arrival, GUILayout.Width(200));
            EditorGUILayout.LabelField(insight.ArrivalMedian.HasValue ? $"{insight.Ratio:P0}" : "", GUILayout.Width(45));
            EditorGUILayout.LabelField(StatusLabel(phase, insight) + (insight.Warnings.Count > 0 ? " ⚠" : ""), GUILayout.Width(150));
        }

        private static void DrawInsightDetails(BalanceNodeInsight insight)
        {
            EditorGUI.indentLevel += 2;
            foreach (var reason in insight.Reasons)
                EditorGUILayout.LabelField(reason, EditorStyles.wordWrappedMiniLabel);
            foreach (var line in insight.Scenarios)
                EditorGUILayout.LabelField("Power lúc tới — " + line, EditorStyles.wordWrappedMiniLabel);
            foreach (var warning in insight.Warnings)
                EditorGUILayout.LabelField("⚠ " + warning.Message, EditorStyles.wordWrappedMiniLabel);
            EditorGUI.indentLevel -= 2;
        }

        private static string StatusLabel(BalancePhase phase, BalanceNodeInsight insight) => insight.Status switch
        {
            BalanceNodeStatus.Anchor => $"Mốc cuối P{phase.Index + 1}",
            BalanceNodeStatus.Ceiling => $"Trần P{phase.Index + 1}",
            BalanceNodeStatus.RelicWall => "Tường relic",
            BalanceNodeStatus.Raised => "↑ Tăng",
            BalanceNodeStatus.Lowered => "↓ Giảm",
            BalanceNodeStatus.Unverified => "Chưa kiểm chứng",
            _ => "= Giữ"
        };

        private static string Describe(BalanceEntity entity)
        {
            string name = entity.Data != null ? entity.Data.name : entity.Kind.ToString();
            string type = entity.Kind == BalanceEntityKind.Item ? entity.ItemType.ToString() : entity.Kind.ToString();
            return entity.IsRv ? $"{type} RV ({name})" : $"{type} ({name})";
        }

        // Làm tròn có thể đổi kết quả → tự Analyze lại ngay trên bản đã làm đẹp.
        private void Prettify()
        {
            _draft = BalanceSuggester.Prettify(_draft, config);
            ClearAnalysis();
            Analyze();
            _message = "Đã làm đẹp số và Analyze lại. " + _message;
        }

        // RV không cộng vào tổng map → Suggest RV giữ kết quả Target cho Export.
        private void UseSuggestion(BalanceSuggestResult result, bool keepTarget = false)
        {
            _draft = result.Level;
            ClearAnalysis(keepTarget);
            _message = (result.ReachedTarget ? "Đã đạt mục tiêu. " : "") + result.Note;
        }

        private void ApplyValues(string onlyNodeKey)
        {
            string warning = IsAnalyzed ? "" : "CẢNH BÁO: bản nháp hiện tại chưa Analyze — số chưa được kiểm.\n\n";
            if (!EditorUtility.DisplayDialog("Apply giá trị nháp?",
                    warning + "Chỉ ghi override trong LevelConfig. Asset entity dùng chung và layout không đổi. Có thể Undo.", "Apply", "Huỷ"))
                return;

            int written = BalanceApply.Apply(_draft, _fingerprint, onlyNodeKey);
            _fingerprint = BalanceApply.Fingerprint(root, database);
            _stale = false;
            _message = $"Đã ghi {written} override. Nhớ chơi thử trong game.";
        }

        // ─── 3. Phân tích ────────────────────────────────────────────────────

        private void DrawAnalysisButtons()
        {
            using (new EditorGUI.DisabledScope(_issues.HasErrors))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Analyze", GUILayout.Height(26))) Guard(Analyze);
                if (GUILayout.Button("Compare 0/2/3/4/5")) Guard(() => EnsureAnalysis().CapReports = RunAll(BalanceScenarioRunner.CompareCaps(_draft, settings)));
                if (GUILayout.Button("Compare RV")) Guard(() => EnsureAnalysis().RvReports = RunAll(BalanceScenarioRunner.CompareRv(_draft, settings)));
                if (GUILayout.Button("Compare Bomber")) Guard(() => EnsureAnalysis().BombReports = RunAll(BalanceScenarioRunner.CompareBomber(settings)));
                if (GUILayout.Button("Export JSON")) Guard(ExportJson);
                EditorGUILayout.EndHorizontal();
            }
        }

        private void Analyze()
        {
            var analysis = new BalanceAnalysis
            {
                Baseline = BalanceScenarioRunner.Run(_draft, BalanceScenarioRunner.Baseline(settings), config, Cancel)
            };

            if (settings.includeRelics)
                analysis.RelicReports = RunAll(BalanceScenarioRunner.RelicScenarios(_draft, settings, config));

            analysis.Score = BalanceDifficultyEvaluator.Evaluate(settings.difficulty, config, analysis.Baseline, analysis.RelicReports, _draft.IsMultiPhase, settings.includeRelics,
                _draft.Phases.Select(p => p.Difficulty).ToList());

            if (analysis.RelicReports.Count > 0)
            {
                var widest = analysis.RelicReports.Last();
                analysis.RelicImpacts = BalanceRelicAnalyzer.Analyze(_draft, widest, config, Cancel);
                _combos = BalanceRelicAnalyzer.TopCombos(widest, 5);
            }

            if (_draft.AllNodes.Any(n => n.Entities.Exists(e => e.IsRv)))
                analysis.RvReports = RunAll(BalanceScenarioRunner.CompareRv(_draft, settings));

            analysis.Insights = BalanceNodeInsights.Build(_draft, analysis, settings, config);
            _analysis = analysis;
            _warnings = BalanceWarnings.Build(_draft, analysis, settings, config);
            _message = analysis.Score.Passed ? "Đạt mục tiêu độ khó." : "Chưa đạt mục tiêu độ khó — xem Tổng quan.";
        }

        // Analyze đầy đủ (có Score) trên bản nháp hiện tại; sửa số / Suggest đều xoá analysis.
        private bool IsAnalyzed => _analysis?.Score != null;

        private BalanceAnalysis EnsureAnalysis() =>
            _analysis ??= new BalanceAnalysis { Baseline = BalanceScenarioRunner.Run(_draft, BalanceScenarioRunner.Baseline(settings), config, Cancel) };

        private List<BalanceScenarioReport> RunAll(List<BalanceScenario> scenarios) =>
            scenarios.Select(s => BalanceScenarioRunner.Run(_draft, s, config, Cancel)).ToList();

        private void ExportJson()
        {
            var path = EditorUtility.SaveFilePanel("Xuất báo cáo Power Balancer", "", "PowerBalance_" + (root != null ? root.name : "Level"), "json");
            if (string.IsNullOrEmpty(path)) return;

            File.WriteAllText(path, BalanceExport.ToJson(settings, _draft, _analysis, _warnings, _issues, _lastTarget));
            _message = "Đã xuất " + path;
        }

        // ─── 4–8. Báo cáo ────────────────────────────────────────────────────

        private void DrawOverview()
        {
            if (_analysis?.Baseline == null) return;

            _showOverview = EditorGUILayout.Foldout(_showOverview, "Tổng quan", true, EditorStyles.foldoutHeader);
            if (!_showOverview) return;

            var score = _analysis.Score;
            if (score != null)
            {
                EditorGUILayout.HelpBox((score.Passed ? "ĐẠT — " : "CHƯA ĐẠT — ") + string.Join("  ", score.Notes),
                    score.Passed ? MessageType.Info : MessageType.Warning);
            }

            DrawReport(_analysis.Baseline);
            foreach (var report in _analysis.RelicReports)
                DrawReport(report);
            foreach (var report in _analysis.CapReports)
                DrawReport(report);
            foreach (var report in _analysis.BombReports)
                DrawReport(report);
        }

        private static void DrawReport(BalanceScenarioReport report)
        {
            EditorGUILayout.LabelField(report.Label, EditorStyles.boldLabel);
            string routes = string.Join(" / ", report.PhaseMainRoutes.Select(r => r.Count));
            EditorGUILayout.LabelField($"Thắng {report.Wins}/{report.Attempts} ({report.WinRate:P0}) · Hướng chính {(report.PhaseMainRoutes.Count > 1 ? "theo phase " : "")}{routes}");
            EditorGUILayout.LabelField($"Power cuối (lượt thắng): P10 {report.P10} · trung vị {report.P50} · P90 {report.P90}");
            for (int p = 0; p < report.PhaseEndPowerMean.Count; p++)
                EditorGUILayout.LabelField($"   Phase {p + 1} kết thúc: {report.PhaseCompletions[p]} lượt, Power TB {report.PhaseEndPowerMean[p]:F0}");
            if (report.Wins == 0)
                EditorGUILayout.HelpBox("Không có lượt thắng trong mẫu — chưa chứng minh level không thể thắng.", MessageType.Warning);
            foreach (var limit in report.Limits)
                EditorGUILayout.LabelField("   ⚠ " + limit, EditorStyles.wordWrappedMiniLabel);
            foreach (var reason in report.LoseReasons.OrderByDescending(r => r.Value).Take(3))
                EditorGUILayout.LabelField($"   Thua: {reason.Key} ×{reason.Value}", EditorStyles.miniLabel);
        }

        private void DrawRoutes()
        {
            if (_analysis?.Baseline == null) return;

            _showRoutes = EditorGUILayout.Foldout(_showRoutes, "Hướng giải", true, EditorStyles.foldoutHeader);
            if (!_showRoutes) return;

            // Hướng = đường tới đích của từng phase (lần ngược từ node cuối về Start).
            var baseline = _analysis.Baseline;
            for (int p = 0; p < baseline.PhaseMainRoutes.Count; p++)
            {
                if (baseline.PhaseMainRoutes.Count > 1)
                    EditorGUILayout.LabelField($"Phase {p + 1}", EditorStyles.boldLabel);
                foreach (var route in baseline.PhaseMainRoutes[p])
                    EditorGUILayout.LabelField($"{route.Share:P0} · Power TB {route.MeanFinalPower:F0} · {route.Key}", EditorStyles.wordWrappedLabel);
                int minor = p < baseline.PhaseMinorRoutes.Count ? baseline.PhaseMinorRoutes[p].Count : 0;
                if (minor > 0)
                    EditorGUILayout.LabelField($"+ {minor} hướng phụ (< {config.minRouteShare:P0} lượt thắng)", EditorStyles.miniLabel);
            }

            _showTrace = EditorGUILayout.Foldout(_showTrace, "Trace mẫu", true);
            if (!_showTrace) return;

            foreach (var example in _analysis.Baseline.Examples.Take(8))
            {
                EditorGUILayout.LabelField((example.Won ? "THẮNG " : "THUA ") + example.Reason, EditorStyles.boldLabel);
                foreach (var step in example.Trace)
                    EditorGUILayout.LabelField($"   {step.NodeKey}: {step.Before} → {step.After} {step.Effects}", EditorStyles.wordWrappedMiniLabel);
            }
        }

        private void DrawRelic()
        {
            if (_draft == null) return;

            _showRelic = EditorGUILayout.Foldout(_showRelic, "Relic", true, EditorStyles.foldoutHeader);
            if (!_showRelic) return;

            if (!_draft.IsMultiPhase)
                EditorGUILayout.HelpBox("Level 1 phase: relic không bật trong game.", MessageType.None);

            if (_analysis != null)
            {
                foreach (var impact in _analysis.RelicImpacts)
                    EditorGUILayout.LabelField($"{impact.RelicId}: {impact.Tier} · tăng trung vị {impact.MedianGain:P0} · {impact.Samples} mẫu · chỉ thắng nhờ relic {impact.WinsOnlyWithRelic} · hướng mới {impact.NewRoutes}");
                foreach (var combo in _combos)
                    EditorGUILayout.LabelField($"Combo {combo.Relics}: {combo.Wins} lượt thắng, Power TB {combo.MeanFinalPower:F0}", EditorStyles.miniLabel);
            }

            EditorGUILayout.LabelField($"Pool nháp ({_draft.Pool.Count})", EditorStyles.boldLabel);
            for (int i = 0; i < _draft.Pool.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                _draft.Pool[i] = (RelicDataSO)EditorGUILayout.ObjectField(_draft.Pool[i], typeof(RelicDataSO), false);
                if (GUILayout.Button("-", GUILayout.Width(24)))
                {
                    _draft.Pool.RemoveAt(i--);
                    ClearAnalysis();
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Thêm relic")) _draft.Pool.Add(null);
            if (GUILayout.Button("Lọc relic vô dụng")) Guard(FilterUselessRelics);
            using (new EditorGUI.DisabledScope(IsStale))
            {
                if (GUILayout.Button("Save As Level-Specific Pool")) Guard(SavePool);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void FilterUselessRelics()
        {
            var available = RelicMechanic.None;
            foreach (var node in _draft.AllNodes)
                available |= BalanceRunSimulator.Mechanics(node);

            var removed = _draft.Pool.Where(r => r == null || (r.requiredMechanic & ~available) != 0).ToList();
            _draft.Pool = _draft.Pool.Except(removed).Distinct().ToList();
            ClearAnalysis();
            _message = "Bỏ khỏi pool nháp: " + (removed.Count == 0 ? "(không có)" : string.Join(", ", removed.Select(r => r == null ? "null" : r.relicId)));
        }

        private void SavePool()
        {
            var path = EditorUtility.SaveFilePanelInProject("Pool relic riêng cho level", "RelicPool_" + root.name, "asset", "Tạo pool mới và gán cho root level.");
            if (string.IsNullOrEmpty(path)) return;

            BalanceApply.SavePool(_draft, _fingerprint, path);
            _fingerprint = BalanceApply.Fingerprint(root, database);
            _stale = false;
            _message = "Đã tạo pool và gán relicPoolOverride. Undo chỉ bỏ gán — file pool vẫn còn, xoá tay nếu không dùng.";
        }

        private void DrawRv()
        {
            if (_analysis == null || _analysis.RvReports.Count == 0) return;

            _showRv = EditorGUILayout.Foldout(_showRv, "RV", true, EditorStyles.foldoutHeader);
            if (!_showRv) return;

            var baseline = BalanceSuggester.PhaseRouteKeys(_analysis.RvReports[0]);
            foreach (var report in _analysis.RvReports)
            {
                string extra = "";
                if (report.Options.OnlyRvKey != null)
                {
                    int fresh = BalanceSuggester.NewRoutes(report, baseline);
                    extra = $" · hướng mới {fresh}";
                    if (report.Rv.TryGetValue(report.Options.OnlyRvKey, out var stats))
                        extra += $" · Power {stats.MeanBefore:F0} → {stats.MeanAfter:F0} · /enemy mạnh nhất {stats.MaxEnemyRatio:F2} · nghiền {stats.MaxTrivialFraction:P0}";
                }

                EditorGUILayout.LabelField($"{report.Label}: thắng {report.WinRate:P0}, P50 Power (lượt thắng) {report.P50}{extra}", EditorStyles.wordWrappedLabel);
            }
        }

        private void DrawWarnings()
        {
            _showWarnings = EditorGUILayout.Foldout(_showWarnings, "Cảnh báo + giới hạn mô phỏng", true, EditorStyles.foldoutHeader);
            if (!_showWarnings) return;

            foreach (var warning in _warnings)
                EditorGUILayout.HelpBox($"{warning.Type}: {warning.Message}", MessageType.Warning);
            foreach (var limit in _issues.Limits)
                EditorGUILayout.HelpBox(limit, MessageType.None);
        }

        // ─── Tiện ích ────────────────────────────────────────────────────────

        private void Guard(Action action)
        {
            try
            {
                _message = null;
                action();
            }
            catch (OperationCanceledException e)
            {
                _message = e.Message;
            }
            catch (Exception e)
            {
                _message = e.Message;
                Debug.LogException(e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static bool Cancel(float progress) =>
            EditorUtility.DisplayCancelableProgressBar("Power Balancer", "Đang mô phỏng — dữ liệu level không đổi", progress);

        private static void PingNode(BalancePhase phase, BalanceNode node)
        {
            var map = phase.Config != null && phase.Config.mapGraphSO != null ? phase.Config.mapGraphSO.MapPrefabEditor : null;
            if (map == null) return;

            var target = map.GetComponentsInChildren<MapNode>(true).FirstOrDefault(n => n.NodeId == node.Id);
            if (target != null)
                EditorGUIUtility.PingObject(target);
        }

        private void CreateDefaultConfig()
        {
            if (!AssetDatabase.IsValidFolder(DefaultConfigFolder))
                AssetDatabase.CreateFolder("Assets/_Game/Data/Configs", "PowerBalancer");

            var asset = BalanceConfigSO.CreateDefault();
            AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath(DefaultConfigFolder + "/BalanceConfig.asset"));
            AssetDatabase.SaveAssets();
            config = asset;
            _message = "Đã tạo Balance Config mặc định (giá trị bản thử — GD chỉnh).";
        }

        private static T FindFirst<T>() where T : UnityEngine.Object
        {
            var guid = AssetDatabase.FindAssets("t:" + typeof(T).Name).FirstOrDefault();
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        }
    }
}
