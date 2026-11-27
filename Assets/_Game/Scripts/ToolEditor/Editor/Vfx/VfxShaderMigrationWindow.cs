using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace HeroTower.ToolEditor.Vfx
{
    public sealed class VfxMigrationRow
    {
        public Material Material;
        public string Path;
        public VfxMigrationResult Plan;
        public float? MaxDiff;
        public float? FractionOver;

        public bool ParityOk => MaxDiff.HasValue && FractionOver <= VfxShaderMigrationWindow.MaxFractionOver && MaxDiff <= VfxShaderMigrationWindow.MaxOutlier;
    }

    public class VfxShaderMigrationWindow : EditorWindow
    {
        public const float Tolerance = 2f / 255f;
        public const float MaxFractionOver = 0.01f;
        public const float MaxOutlier = 16f / 255f;

        List<VfxMigrationRow> _rows = new List<VfxMigrationRow>();
        Vector2 _scroll;

        [MenuItem("HeroTower/VFX/Mobile Shader Migration")]
        static void Open() => GetWindow<VfxShaderMigrationWindow>("VFX Shader Migration");

        public static List<VfxMigrationRow> ScanProject()
        {
            var roots = new HashSet<string>();

            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings != null)
            {
                var entries = new List<AddressableAssetEntry>();
                foreach (var group in settings.groups.Where(g => g != null))
                    foreach (var entry in group.entries)
                        entry.GatherAllAssets(entries, true, true, false);
                foreach (var entry in entries)
                    roots.Add(entry.AssetPath);
            }

            foreach (var scene in EditorBuildSettings.scenes.Where(s => s.enabled))
                roots.Add(scene.path);

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab t:Scene t:ScriptableObject", new[] { "Assets/_Game" }))
                roots.Add(AssetDatabase.GUIDToAssetPath(guid));

            var rows = new List<VfxMigrationRow>();
            foreach (var path in AssetDatabase.GetDependencies(roots.Where(r => !string.IsNullOrEmpty(r)).ToArray(), true))
            {
                if (!path.EndsWith(".mat")) continue;
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                var plan = VfxMaterialMigrator.PlanFor(material);
                if (plan == null) continue;
                rows.Add(new VfxMigrationRow { Material = material, Path = path, Plan = plan });
            }
            return rows.OrderBy(r => r.Plan.TargetShaderName).ThenBy(r => r.Path).ToList();
        }

        public static void CheckParity(IEnumerable<VfxMigrationRow> rows)
        {
            var quad = VfxParityRenderer.CreateTestQuad();
            try
            {
                foreach (var row in rows)
                {
                    var migrated = VfxParityRenderer.CreateMigratedCopy(row.Material);
                    var (a, b) = VfxParityRenderer.RenderPair(row.Material, migrated, quad);
                    row.MaxDiff = VfxParityRenderer.MaxChannelDiff(a, b);
                    row.FractionOver = VfxParityRenderer.FractionOver(a, b, Tolerance);
                    DestroyImmediate(a);
                    DestroyImmediate(b);
                    DestroyImmediate(migrated);
                }
            }
            finally
            {
                DestroyImmediate(quad);
            }
        }

        public static int Apply(IEnumerable<VfxMigrationRow> rows)
        {
            var list = rows.ToList();
            Undo.RecordObjects(list.Select(r => (Object)r.Material).ToArray(), "VFX Shader Migration");
            foreach (var row in list)
            {
                VfxMaterialMigrator.Apply(row.Material, row.Plan);
                EditorUtility.SetDirty(row.Material);
            }
            AssetDatabase.SaveAssets();
            return list.Count;
        }

        public static string Report(IEnumerable<VfxMigrationRow> rows)
        {
            var sb = new StringBuilder();
            foreach (var row in rows)
            {
                sb.Append(row.Path).Append(" | ").Append(row.Plan.TargetShaderName)
                  .Append(" | ").Append(string.Join(",", row.Plan.Keywords));
                if (row.Plan.Warnings.Count > 0) sb.Append(" | WARN ").Append(string.Join(",", row.Plan.Warnings));
                if (row.MaxDiff.HasValue)
                    sb.Append($" | parity max {row.MaxDiff * 255f:0}/255 over {row.FractionOver:P2} {(row.ParityOk ? "OK" : "FAIL")}");
                sb.AppendLine();
            }
            return sb.ToString();
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Scan")) _rows = ScanProject();
                using (new EditorGUI.DisabledScope(_rows.Count == 0))
                {
                    if (GUILayout.Button("Parity Check")) CheckParity(_rows);
                    if (GUILayout.Button("Apply") && EditorUtility.DisplayDialog("VFX Shader Migration",
                            $"Đổi shader cho {_rows.Count} material?", "Apply", "Cancel"))
                    {
                        Apply(_rows);
                        _rows = ScanProject();
                    }
                }
            }

            int blend = _rows.Count(r => r.Plan.TargetShaderName == VfxShaderMigration.BlendShaderName);
            EditorGUILayout.LabelField($"Particle Blend: {blend}   Sword Slash: {_rows.Count - blend}   Warnings: {_rows.Count(r => r.Plan.Warnings.Count > 0)}");

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var row in _rows)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.ObjectField(row.Material, typeof(Material), false, GUILayout.Width(220));
                    GUILayout.Label(string.Join(" ", row.Plan.Keywords), GUILayout.Width(260));
                    if (row.Plan.Warnings.Count > 0)
                        GUILayout.Label("WARN " + string.Join(",", row.Plan.Warnings), EditorStyles.boldLabel);
                    if (row.MaxDiff.HasValue)
                    {
                        var color = GUI.color;
                        GUI.color = row.ParityOk ? Color.green : Color.red;
                        GUILayout.Label($"{row.MaxDiff * 255f:0}/255  {row.FractionOver:P2}");
                        GUI.color = color;
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
