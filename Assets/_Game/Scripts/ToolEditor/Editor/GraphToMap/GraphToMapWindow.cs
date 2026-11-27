using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.GraphToMap
{
    // Chỉ form + xem trước + nút; luật nằm ở Pipeline / Saver (spec §10).
    public class GraphToMapWindow : EditorWindow
    {
        private const string Prefix = "HeroTower.GraphToMap.";
        private static readonly Color[] FloorColors =
        {
            new(0.55f, 0.8f, 0.5f), new(0.95f, 0.85f, 0.4f), new(0.95f, 0.6f, 0.3f), new(0.9f, 0.4f, 0.4f),
        };

        private string _text = "";
        private int _level, _theme, _startPower, _floors, _seed = 1;
        private bool _fill = true, _zoneFences = true, _backWall = true;
        private TerrainKitSO _kit;
        private GraphToMapResult _result;
        private string _status;
        private string _builtKey;
        private Vector2 _scrollText, _scrollRight;

        [MenuItem("HeroTower/Map Từ Graph")]
        public static void Open() => GetWindow<GraphToMapWindow>("Map Từ Graph").minSize = new Vector2(900, 560);

        internal static string PreviewSummary(GraphToMapResult r)
        {
            if (r == null || !r.Ok) return "Chưa dựng được bố cục";
            var plan = r.Layout.Plan;
            int stairs = plan.Cells.Values.Count(c => c.Kind == PlanCellKind.Stair);
            string blocks = r.Blocks != null ? $" · {r.Blocks.Blocks.Count} khối" : "";
            return $"{r.Map.Nodes.Count} node · {r.Floors.FloorCount} tầng · {stairs} cầu thang · {plan.FenceEdges.Count} cạnh cần lan can{blocks}";
        }

        internal static string FormKey(string text, int level, int theme, int startPower, int floors, int seed, bool fill,
            string kit = "", bool zoneFences = true, bool backWall = true) =>
            $"{level}|{theme}|{startPower}|{floors}|{seed}|{fill}|{kit}|{zoneFences}|{backWall}|{text}";

        private string CurrentKey => FormKey(_text, _level, _theme, _startPower, _floors, _seed, _fill,
            _kit != null ? AssetDatabase.GetAssetPath(_kit) : "", _zoneFences, _backWall);

        internal static string ApplyForm(string text, int level, int theme, int startPower)
        {
            var extra = "";
            if (level > 0) extra += $"\nlevel {level}";
            if (theme > 0) extra += $"\ntheme {theme}";
            if (startPower > 0) extra += $"\nstart {startPower}";
            return text + extra;
        }

        private void OnEnable()
        {
            _text = EditorPrefs.GetString(Prefix + "Text", "");
            _level = EditorPrefs.GetInt(Prefix + "Level", 0);
            _theme = EditorPrefs.GetInt(Prefix + "Theme", 0);
            _startPower = EditorPrefs.GetInt(Prefix + "StartPower", 0);
            _floors = EditorPrefs.GetInt(Prefix + "Floors", 0);
            _seed = EditorPrefs.GetInt(Prefix + "Seed", 1);
            _fill = EditorPrefs.GetBool(Prefix + "Fill", true);
            _zoneFences = EditorPrefs.GetBool(Prefix + "ZoneFences", true);
            _backWall = EditorPrefs.GetBool(Prefix + "BackWall", true);
            string kitPath = EditorPrefs.GetString(Prefix + "Kit", TerrainKitSO.Level20Path);
            _kit = string.IsNullOrEmpty(kitPath) ? null : AssetDatabase.LoadAssetAtPath<TerrainKitSO>(kitPath);
        }

        private void OnDisable()
        {
            EditorPrefs.SetString(Prefix + "Text", _text);
            EditorPrefs.SetInt(Prefix + "Level", _level);
            EditorPrefs.SetInt(Prefix + "Theme", _theme);
            EditorPrefs.SetInt(Prefix + "StartPower", _startPower);
            EditorPrefs.SetInt(Prefix + "Floors", _floors);
            EditorPrefs.SetInt(Prefix + "Seed", _seed);
            EditorPrefs.SetBool(Prefix + "Fill", _fill);
            EditorPrefs.SetBool(Prefix + "ZoneFences", _zoneFences);
            EditorPrefs.SetBool(Prefix + "BackWall", _backWall);
            EditorPrefs.SetString(Prefix + "Kit", _kit != null ? AssetDatabase.GetAssetPath(_kit) : "");
        }

        private void OnGUI()
        {
            EditorGUILayout.BeginHorizontal();
            DrawForm();
            DrawResult();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawForm()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(330));
            if (GUILayout.Button("Chọn file .txt…"))
            {
                string path = EditorUtility.OpenFilePanel("Sơ đồ node", "", "txt");
                if (!string.IsNullOrEmpty(path)) _text = File.ReadAllText(path);
            }

            _scrollText = EditorGUILayout.BeginScrollView(_scrollText, GUILayout.Height(260));
            _text = EditorGUILayout.TextArea(_text, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();

            EditorGUILayout.LabelField("Ghi đè (0 = theo file)", EditorStyles.boldLabel);
            _level = EditorGUILayout.IntField("Level", _level);
            _theme = EditorGUILayout.IntSlider("Theme", _theme, 0, 3);
            _startPower = EditorGUILayout.IntField("Start Power", _startPower);
            _floors = EditorGUILayout.IntSlider("Số tầng", _floors, 0, 4);
            _seed = EditorGUILayout.IntField("Seed", _seed);
            _fill = EditorGUILayout.Toggle("Lấp sàn", _fill);
            _kit = (TerrainKitSO)EditorGUILayout.ObjectField(new GUIContent("Bộ khối", "Để trống = sàn tạm"), _kit, typeof(TerrainKitSO), false);
            using (new EditorGUI.DisabledScope(_kit == null))
            {
                _zoneFences = EditorGUILayout.Toggle("Lan can ngăn khu", _zoneFences);
                _backWall = EditorGUILayout.Toggle("Tường bao", _backWall);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Dựng thử", GUILayout.Height(28))) Build();
            if (GUILayout.Button("Dựng lại (seed khác)", GUILayout.Height(28)))
            {
                _seed++;
                Build();
            }

            EditorGUILayout.EndHorizontal();
            bool stale = _result != null && _builtKey != CurrentKey;
            if (stale) EditorGUILayout.HelpBox("Text / form đã đổi sau lần dựng: bấm Dựng thử lại trước khi Lưu.", MessageType.Warning);
            using (new EditorGUI.DisabledScope(_result == null || !_result.Ok || stale))
                if (GUILayout.Button("Lưu", GUILayout.Height(28))) Save();
            if (!string.IsNullOrEmpty(_status)) EditorGUILayout.HelpBox(_status, MessageType.Info);
            EditorGUILayout.EndVertical();
        }

        private void Build()
        {
            _status = null;
            var options = new GraphToMapOptions
            {
                Seed = _seed, FillFloors = _fill, Floors = _floors >= 2 ? _floors : null,
                Kit = _kit, ZoneFences = _zoneFences, BackWall = _backWall,
            };
            _result = GraphToMapPipeline.Run(ApplyForm(_text, _level, _theme, _startPower), options, GraphToMapConfigSO.LoadDefault());
            _builtKey = CurrentKey;
        }

        private void Save()
        {
            int level = _result.Request.LevelNumber;
            var conflicts = GraphToMapSaver.Conflicts(level);
            if (conflicts.Count > 0)
            {
                _status = "Đã có file, không ghi đè:\n" + string.Join("\n", conflicts);
                return;
            }

            if (GraphToMapSaver.Save(_result, GraphToMapConfigSO.LoadDefault(), out string error))
            {
                var (l, g, p) = LevelGenerator.GenSaver.Paths(level);
                _status = $"Đã lưu:\n{l}\n{g}\n{p}\nNhớ tự thêm level vào LevelDatabase.";
            }
            else _status = "Lưu lỗi: " + error;
        }

        private void DrawResult()
        {
            EditorGUILayout.BeginVertical();
            _scrollRight = EditorGUILayout.BeginScrollView(_scrollRight);
            EditorGUILayout.LabelField(PreviewSummary(_result), EditorStyles.boldLabel);
            if (_result?.Ok == true)
            {
                DrawPreview(_result.Layout.Plan);
                DrawTable();
            }

            if (_result != null)
                foreach (var line in _result.Report)
                    EditorGUILayout.HelpBox(line, line.StartsWith("Lỗi") ? MessageType.Error : MessageType.Warning);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawPreview(TerrainPlan plan)
        {
            const float w = 14f, h = 7f;
            var cells = plan.Cells.Keys.ToList();
            int minS = cells.Min(TerrainPlan.Side), maxS = cells.Max(TerrainPlan.Side);
            int minD = cells.Min(TerrainPlan.Depth), maxD = cells.Max(TerrainPlan.Depth);
            var rect = GUILayoutUtility.GetRect((maxS - minS + 2) * w, (maxD - minD + 2) * h + 4);
            EditorGUI.DrawRect(rect, new Color(0.16f, 0.16f, 0.18f));
            Vector2 Center(Vector2Int c) => new(rect.x + (TerrainPlan.Side(c) - minS + 1) * w, rect.y + (maxD - TerrainPlan.Depth(c) + 1) * h);

            foreach (var (c, cell) in plan.Cells.OrderBy(kv => -TerrainPlan.Depth(kv.Key)))
            {
                var p = Center(c);
                var color = FloorColors[Mathf.Clamp(cell.Floor, 0, FloorColors.Length - 1)];
                Handles.color = cell.Kind == PlanCellKind.Stair ? Color.Lerp(color, Color.white, 0.5f) : color;
                Handles.DrawAAConvexPolygon(new Vector3(p.x, p.y - h), new Vector3(p.x + w, p.y), new Vector3(p.x, p.y + h), new Vector3(p.x - w, p.y));
            }

            var small = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.black } };
            foreach (var (c, cell) in plan.Cells)
            {
                var p = Center(c);
                if (cell.Kind == PlanCellKind.Stair) GUI.Label(new Rect(p.x - 10, p.y - 8, 20, 16), cell.StairUp.x > 0 ? "↗" : "↖", small);
            }

            foreach (var (label, nodeCells) in plan.NodeCells)
            {
                var p = nodeCells.Aggregate(Vector2.zero, (s, c) => s + Center(c)) / nodeCells.Count;
                GUI.Label(new Rect(p.x - 30, p.y - 8, 60, 16), label, small);
            }

            Handles.color = Color.red;
            foreach (var (a, b) in plan.FenceEdges)
            {
                var p = Center(a);
                var top = new Vector3(p.x, p.y - h);
                var other = b - a == new Vector2Int(1, 0) ? new Vector3(p.x + w, p.y) : new Vector3(p.x - w, p.y);
                Handles.DrawAAPolyLine(3f, top, other);
            }
        }

        private void DrawTable()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Nhãn | Node | Loại | Số | Tầng", EditorStyles.boldLabel);
            var spec = _result.Parse.Spec;
            foreach (var (label, id) in _result.NodeIdByLabel.OrderBy(kv => LevelGenerator.GenGraphBuilder.Number(kv.Value)))
            {
                var node = spec.Node(label);
                string kind = node.IsStart ? "start" : node.Kind.ToString();
                EditorGUILayout.LabelField($"{label} | {id} | {kind} | {node.Value} | {_result.Floors.Floor[label]}");
            }
        }
    }
}
