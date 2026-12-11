using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.LevelValidation
{
    public class LevelValidatorWindow : EditorWindow
    {
        [SerializeField] private LevelValidatorSettings settings = new();
        [SerializeField] private bool showWarnings = true;
        [SerializeField] private bool showOk;

        private List<LevelCheckEntry> _entries;
        private Vector2 _scroll;
        private string _status;

        [MenuItem("Tools/Level/Level Validator (kiểm tra lỗi level)")]
        public static void Open() => GetWindow<LevelValidatorWindow>("Level Validator").Show();

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Quét mọi level trong LevelDatabase Normal + TapJoy (chỉ đọc, không sửa asset):\n" +
                "• Đích theo levelType: chỉ EndRoom = Normal, Boss + Công chúa = SaveTheGirl, chỉ Boss = Boss (từng phase).\n" +
                "• enemyTheme ↔ mapType (Goblin–Map1, Demon–Map2, Skeleton–Map3, Nam–Map4), quái lạc theme.\n" +
                "• Entity trống / Missing.\n" +
                "• Có thắng được không: mô phỏng không RV, không Booster (dùng bộ mô phỏng PowerBalancer).",
                MessageType.Info);

            settings.simulate = EditorGUILayout.Toggle("Kiểm tra thắng (mô phỏng)", settings.simulate);
            using (new EditorGUI.DisabledScope(!settings.simulate))
            {
                settings.runs = EditorGUILayout.IntSlider("Số lượt / kịch bản", settings.runs, 50, 2000);
                settings.seed = EditorGUILayout.IntField("Seed", settings.seed);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Quét tất cả level", GUILayout.Height(28)))
                    Scan();

                using (new EditorGUI.DisabledScope(_entries == null))
                {
                    if (GUILayout.Button("Copy báo cáo", GUILayout.Height(28), GUILayout.Width(110)))
                    {
                        EditorGUIUtility.systemCopyBuffer = LevelValidator.ToMarkdown(_entries, settings);
                        ShowNotification(new GUIContent("Đã copy báo cáo"));
                    }
                }
            }

            if (!string.IsNullOrEmpty(_status))
                EditorGUILayout.HelpBox(_status, _entries != null && _entries.Any(e => e.Errors > 0) ? MessageType.Error : MessageType.Info);

            if (_entries == null) return;

            using (new EditorGUILayout.HorizontalScope())
            {
                showWarnings = GUILayout.Toggle(showWarnings, "Hiện level chỉ có cảnh báo", GUILayout.Width(200));
                showOk = GUILayout.Toggle(showOk, "Hiện level OK");
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var group in _entries.GroupBy(e => e.Database))
            {
                EditorGUILayout.LabelField($"Bộ {group.Key}", EditorStyles.boldLabel);
                foreach (var entry in group)
                {
                    bool visible = entry.Errors > 0 || (entry.Warnings > 0 && showWarnings) || showOk;
                    if (visible) DrawEntry(entry);
                }

                EditorGUILayout.Space();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawEntry(LevelCheckEntry entry)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    string icon = entry.Errors > 0 ? "⛔" : entry.Warnings > 0 ? "⚠️" : "✅";
                    string name = entry.Root != null ? entry.Root.name : "slot trống";
                    string phases = entry.PhaseCount > 1 ? $" — {entry.PhaseCount} phase" : "";
                    GUILayout.Label($"{icon} Level {entry.Slot + 1}  ({name}){phases}{LevelValidator.WinText(entry)}", EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();
                    using (new EditorGUI.DisabledScope(entry.Root == null))
                    {
                        if (GUILayout.Button("Chọn", GUILayout.Width(50)))
                            Select(entry.Root);
                    }
                }

                foreach (var issue in entry.Issues.OrderBy(i => i.Severity))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        var style = new GUIStyle(EditorStyles.wordWrappedLabel);
                        style.normal.textColor = issue.Severity == IssueSeverity.Error ? new Color(1f, 0.45f, 0.4f) : new Color(1f, 0.8f, 0.3f);
                        GUILayout.Label((issue.Severity == IssueSeverity.Error ? "⛔ " : "⚠️ ") + issue.Message, style);
                        if (issue.Target != null && issue.Target != entry.Root && GUILayout.Button(issue.Target.name, GUILayout.MaxWidth(140)))
                            Select(issue.Target);
                    }
                }
            }
        }

        private static void Select(UnityEngine.Object target)
        {
            Selection.activeObject = target;
            EditorGUIUtility.PingObject(target);
        }

        private void Scan()
        {
            try
            {
                _entries = LevelValidator.Run(settings, (label, progress) =>
                    EditorUtility.DisplayCancelableProgressBar("Level Validator", label, progress));

                var parts = _entries.GroupBy(e => e.Database).Select(g =>
                    $"{g.Key}: {g.Count()} level — LỖI {g.Count(e => e.Errors > 0)}, chỉ cảnh báo {g.Count(e => e.Errors == 0 && e.Warnings > 0)}");
                _status = string.Join("\n", parts);
            }
            catch (OperationCanceledException ex)
            {
                _status = ex.Message;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }
    }
}
