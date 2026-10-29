using System.Collections.Generic;
using System.Linq;
using HeroTower.Shared;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.LevelGenerator
{
    // Cửa sổ sinh level (spec §4, §5): nhập → Generate (xem trước, chưa tạo file) → chọn biến thể → Lưu.
    public sealed class LevelGeneratorWindow : EditorWindow
    {
        private static readonly string[] MechLabels = { "Tự động", "Tắt", "1", "2", "3" };
        private static readonly string[] ThemeLabels = { "Tự động", "Skeleton", "Goblin", "Demon" };

        private LevelGeneratorConfigSO _cfg;
        private readonly GenRequest _request = new() { LevelNumber = 81 };
        private List<GenVariant> _variants = new();
        private GenRequest _generatedWith;
        private int _tab;
        private Vector2 _scroll;

        [MenuItem("HeroTower/Level Generator")]
        public static void Open() => GetWindow<LevelGeneratorWindow>("Level Generator");

        private void OnEnable()
        {
            if (_cfg == null) _cfg = LevelGeneratorConfigSO.LoadDefault();
        }

        private void OnDisable() => SetVariants(new List<GenVariant>());

        // Gán bộ biến thể mới, huỷ SO trong bộ nhớ của bộ cũ (không đụng asset đã lưu).
        internal void SetVariants(List<GenVariant> variants)
        {
            LevelGenerator.Discard(_variants.Except(variants));
            _variants = variants ?? new List<GenVariant>();
            _tab = Mathf.Clamp(_tab, 0, Mathf.Max(0, _variants.Count - 1));
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawForm();
            EditorGUILayout.Space();
            DrawVariants();
            EditorGUILayout.EndScrollView();
        }

        private void DrawForm()
        {
            _cfg = (LevelGeneratorConfigSO)EditorGUILayout.ObjectField("Config", _cfg, typeof(LevelGeneratorConfigSO), false);
            _request.LevelNumber = EditorGUILayout.IntField("Số level", _request.LevelNumber);
            var conflicts = GenSaver.Conflicts(_request.LevelNumber);
            if (conflicts.Count > 0)
                EditorGUILayout.HelpBox("Đã có file (sẽ không cho Lưu):\n" + string.Join("\n", conflicts), MessageType.Warning);

            _request.Goal = (GenGoal)EditorGUILayout.EnumPopup("Loại đích", _request.Goal);
            _request.NodeCount = EditorGUILayout.IntSlider("Số node", _request.NodeCount, 7, 35);
            _request.Shape = (GenShape)EditorGUILayout.EnumPopup("Hình dạng", _request.Shape);
            _request.Difficulty = (GenDifficulty)EditorGUILayout.EnumPopup("Độ khó", _request.Difficulty);
            _request.StartPower = Mathf.Max(2, EditorGUILayout.IntField("Start Power (≥ 2)", _request.StartPower));
            int theme = EditorGUILayout.Popup("Enemy Theme", _request.Theme.HasValue ? (int)_request.Theme.Value + 1 : 0, ThemeLabels);
            _request.Theme = theme == 0 ? null : (EnemyTheme)(theme - 1);

            EditorGUILayout.LabelField("Cơ chế", EditorStyles.boldLabel);
            _request.Teleports = Mech("Teleport (cặp)", _request.Teleports);
            _request.Fogs = Mech("Sương mù + Cần gạt", _request.Fogs);
            _request.Doors = Mech("Cửa + Cần gạt", _request.Doors);
            _request.Ranges = Mech("Range Enemy", _request.Ranges);
            _request.Bombers = Mech("Bomber", _request.Bombers);
            _request.BombTraps = Mech("Bomb trap", _request.BombTraps);
            _request.RewardRooms = Mech("RewardRoom", _request.RewardRooms);
            _request.BuffRvs = Mech("BuffRV", _request.BuffRvs);

            using (new EditorGUILayout.HorizontalScope())
            {
                _request.Seed = EditorGUILayout.IntField("Seed", _request.Seed);
                if (GUILayout.Button("🎲", GUILayout.Width(30))) _request.Seed = Random.Range(1, 100000);
            }

            _request.Variants = EditorGUILayout.IntSlider("Số biến thể", _request.Variants, 1, 8);

            using (new EditorGUI.DisabledScope(_cfg == null))
            {
                if (GUILayout.Button("Generate", GUILayout.Height(28))) Generate();
            }
        }

        private static int Mech(string label, int value)
        {
            int index = value < 0 ? 0 : value == 0 ? 1 : Mathf.Min(value, 3) + 1;
            index = EditorGUILayout.Popup(label, index, MechLabels);
            return index == 0 ? -1 : index - 1;
        }

        private void Generate()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Level Generator", $"Đang sinh {_request.Variants} biến thể + mô phỏng…", 0.5f);
                _generatedWith = _request.Clone();
                SetVariants(LevelGenerator.Generate(_generatedWith, _cfg));
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void DrawVariants()
        {
            if (_variants.Count == 0) return;
            _tab = GUILayout.Toolbar(_tab, _variants.Select(v => $"#{v.Seed} {(v.Passed ? "ĐẠT" : "KHÔNG")}").ToArray());
            var variant = _variants[_tab];

            var s = variant.Score;
            EditorGUILayout.HelpBox(variant.Passed
                    ? $"ĐẠT — điểm {s.Score}, baseline thắng {s.WinSensible:P0}, bấm bừa thắng {s.WinRandom:P0}, Greedy {s.WinGreedy:P0}"
                    : "KHÔNG ĐẠT — " + string.Join("; ", variant.Reasons),
                variant.Passed ? MessageType.Info : MessageType.Error);
            if (variant.Knobs != null)
                EditorGUILayout.LabelField($"Núm sau chỉnh: cổng {variant.Knobs.gate:0.00}, độ dư {variant.Knobs.margin:0.000}, bậc thang {variant.Knobs.aboveEntryRatio:0.00}");

            if (variant.Map != null) DrawMap(variant);
            if (variant.Map != null && s != null) DrawTable(variant);

            using (new EditorGUI.DisabledScope(!variant.Passed || GenSaver.Conflicts(_generatedWith.LevelNumber).Count > 0))
            {
                if (GUILayout.Button($"Lưu Level_{_generatedWith.LevelNumber}", GUILayout.Height(28)))
                {
                    if (GenSaver.Save(variant, _generatedWith, _cfg, out string error))
                    {
                        EditorGUIUtility.PingObject(variant.Assets.Config);
                        EditorUtility.DisplayDialog("Level Generator", $"Đã lưu Level_{_generatedWith.LevelNumber}. Nhớ tự thêm vào LevelDatabase.", "OK");
                    }
                    else
                    {
                        EditorUtility.DisplayDialog("Level Generator", error, "OK");
                    }
                }
            }
        }

        private void DrawMap(GenVariant variant)
        {
            var rect = GUILayoutUtility.GetRect(position.width - 20, 320);
            EditorGUI.DrawRect(rect, new Color(0.13f, 0.13f, 0.15f));
            var cells = variant.Map.Nodes.Values.Select(n => n.Cell).ToList();
            float minX = cells.Min(c => c.x), maxX = cells.Max(c => c.x), minY = cells.Min(c => c.y), maxY = cells.Max(c => c.y);
            float scale = Mathf.Min((rect.width - 60) / Mathf.Max(1, maxX - minX), (rect.height - 40) / Mathf.Max(1, maxY - minY));
            Vector2 Pos(Vector2Int c) => new(rect.x + 30 + (c.x - minX) * scale, rect.yMax - 20 - (c.y - minY) * scale);

            Handles.color = new Color(0.8f, 0.75f, 0.6f);
            foreach (var node in variant.Map.Nodes.Values)
            {
                foreach (var other in node.Neighbors.Where(o => string.CompareOrdinal(node.Id, o) < 0))
                    Handles.DrawAAPolyLine(3f, Pos(node.Cell), Pos(variant.Map.Nodes[other].Cell));
            }

            var fogged = new HashSet<string>(variant.Map.Fogs.SelectMany(f => f.NodeIds));
            foreach (var node in variant.Map.Nodes.Values)
            {
                var p = Pos(node.Cell);
                var box = new Rect(p.x - 9, p.y - 9, 18, 18);
                if (fogged.Contains(node.Id)) EditorGUI.DrawRect(new Rect(p.x - 13, p.y - 13, 26, 26), new Color(0.5f, 0.5f, 0.6f, 0.6f));
                EditorGUI.DrawRect(box, KindColor(node));
                string label = node.Id == variant.Map.StartId ? "S" : node.Value > 0 ? Short(node.Value) : node.Kind.ToString()[0].ToString();
                GUI.Label(new Rect(p.x - 30, p.y + 8, 60, 16), label, EditorStyles.centeredGreyMiniLabel);
            }
        }

        private static void DrawTable(GenVariant variant)
        {
            EditorGUILayout.LabelField("Node", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (var h in new[] { "Id", "Loại", "Vai trò", "Số", "Tới min", "Tới trung vị" })
                    GUILayout.Label(h, EditorStyles.miniBoldLabel, GUILayout.Width(90));
            }

            foreach (var node in variant.Map.Nodes.Values.OrderBy(n => GenGraphBuilder.Number(n.Id)))
            {
                variant.Score.ArrivalMin.TryGetValue("0:" + node.Id, out int a);
                variant.Score.ArrivalMedian.TryGetValue("0:" + node.Id, out int m);
                using (new EditorGUILayout.HorizontalScope())
                {
                    foreach (var cell in new[] { node.Id, node.Kind.ToString(), node.Role == GenRole.None ? "" : node.Role.ToString(),
                                 node.Value > 0 ? node.Value.ToString("N0") : "", a > 0 ? a.ToString("N0") : "-", m > 0 ? m.ToString("N0") : "-" })
                        GUILayout.Label(cell, EditorStyles.miniLabel, GUILayout.Width(90));
                }
            }
        }

        private static Color KindColor(GenNode node) => node.Kind switch
        {
            GenEntityKind.None => new Color(0.9f, 0.9f, 0.9f),
            GenEntityKind.Boss => new Color(0.85f, 0.15f, 0.15f),
            GenEntityKind.Enemy or GenEntityKind.Range or GenEntityKind.Bomber => node.Role == GenRole.Bait ? new Color(0.95f, 0.6f, 0.5f) : new Color(0.85f, 0.35f, 0.3f),
            GenEntityKind.Buff or GenEntityKind.RewardRoom => new Color(0.35f, 0.75f, 0.35f),
            GenEntityKind.BuffRv => new Color(0.95f, 0.8f, 0.2f),
            GenEntityKind.BombTrap or GenEntityKind.Ambush => new Color(0.6f, 0.3f, 0.7f),
            GenEntityKind.Teleport => new Color(0.3f, 0.6f, 0.95f),
            GenEntityKind.Lever or GenEntityKind.Door => new Color(0.6f, 0.45f, 0.25f),
            _ => new Color(0.95f, 0.95f, 0.5f)
        };

        private static string Short(int v) => v >= 1_000_000 ? $"{v / 1_000_000f:0.#}M" : v >= 10_000 ? $"{v / 1000f:0.#}k" : v.ToString();
    }
}
