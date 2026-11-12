// TẠM — tách Level 10 thành P1 riêng + dựng prefab Variant từ bản copy. Xoá sau khi dùng.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HeroTower.Level;
using HeroTower.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HeroTower.Editor.PowerBalancer
{
    public static class ZZ_Split
    {
        private const string Tmp = "Assets/ZZ_tmp";

        public static string Prepare()
        {
            var log = new StringBuilder();
            log.Append(AssetDatabase.CopyAsset("Assets/_Game/Prefabs/Maps/MapNormal/Map_Level10.prefab", Tmp + "/Map_Level10_GD.prefab") + " ");
            log.Append(AssetDatabase.CopyAsset("Assets/_Game/Prefabs/Maps/MultiPhase_Map/Map_Level_10_P2.prefab", Tmp + "/P2_copy.prefab") + " ");
            log.Append(AssetDatabase.CopyAsset("Assets/_Game/Prefabs/Maps/MultiPhase_Map/Map_Level_10_P3.prefab", Tmp + "/P3_copy.prefab") + " ");
            const string p1 = "Assets/_Game/Data/MultiPhase Map/Phase 1/Levels/Level_10_P1.asset";
            const string g1 = "Assets/_Game/Data/MultiPhase Map/Phase 1/MapGraphs/MapGraph_Layout_10_P1.asset";
            log.Append(AssetDatabase.CopyAsset("Assets/_Game/Data/Configs/Normal/Levels/Level_10.asset", p1) + " ");
            log.Append(AssetDatabase.CopyAsset("Assets/_Game/Data/Configs/Normal/MapGraphs/MapGraph_Layout_10.asset", g1) + " ");
            var cfg = AssetDatabase.LoadAssetAtPath<LevelConfigSO>(p1);
            var so = new SerializedObject(cfg);
            so.FindProperty("mapGraphSO").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>(g1);
            var next = so.FindProperty("nextPhases");
            next.arraySize = 2;
            next.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelConfigSO>("Assets/_Game/Data/MultiPhase Map/Phase 2/Theme 1/Levels/Level_10_P2.asset");
            next.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelConfigSO>("Assets/_Game/Data/MultiPhase Map/Phase 3/Theme 1/Levels/Level_10_P3.asset");
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        private static Dictionary<string, Transform> Paths(Transform root)
        {
            var map = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string p = t == root ? "" : AnimationUtility.CalculateTransformPath(t, root);
                string key = p;
                int n = 1;
                while (map.ContainsKey(key)) key = p + "#" + (++n);
                map[key] = t;
            }

            return map;
        }

        private static readonly HashSet<string> Skip = new() { "m_ObjectHideFlags", "m_CorrespondingSourceObject", "m_PrefabInstance", "m_PrefabAsset", "m_GameObject", "m_Script", "m_Father", "m_Children", "m_RootOrder" };

        // Chép giá trị khác nhau từ src sang dst; tham chiếu trỏ vào cây copy thì đổi sang object tương ứng trong instance.
        private static int CopyComponent(Object src, Object dst, Dictionary<Object, Object> remap)
        {
            var s = new SerializedObject(src);
            var d = new SerializedObject(dst);
            int changed = 0;
            var it = s.GetIterator();
            bool enter = true;
            while (it.Next(enter))
            {
                enter = true;
                if (it.depth == 0 && Skip.Contains(it.name)) { enter = false; continue; }
                var dp = d.FindProperty(it.propertyPath);
                if (dp == null) { enter = false; continue; }
                if (it.propertyType == SerializedPropertyType.ObjectReference)
                {
                    var v = it.objectReferenceValue;
                    if (v != null && remap.TryGetValue(v, out var mapped)) v = mapped;
                    if (dp.objectReferenceValue != v) { dp.objectReferenceValue = v; changed++; }
                    enter = false;
                    continue;
                }

                if (it.propertyType == SerializedPropertyType.Generic) continue;
                if (it.isArray && it.propertyType != SerializedPropertyType.String) continue;
                if (!SerializedProperty.DataEquals(it, dp)) { d.CopyFromSerializedProperty(it); changed++; }
            }

            d.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        public static string Build(string basePath, string copyPath, string outPath)
        {
            var log = new StringBuilder();
            var copyRoot = PrefabUtility.LoadPrefabContents(copyPath);
            var scene = EditorSceneManager.NewPreviewScene();
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(basePath), scene);
            inst.name = Path.GetFileNameWithoutExtension(outPath);

            var cp = Paths(copyRoot.transform);
            var ip = Paths(inst.transform);

            // 1. Bỏ object chỉ có ở base (nhánh cao nhất trước).
            foreach (var k in ip.Keys.Where(k => k != "" && !cp.ContainsKey(k)).OrderBy(k => k.Length).ToList())
            {
                var t = ip[k];
                if (t == null) continue;
                try
                {
                    Object.DestroyImmediate(t.gameObject);
                    log.Append("del " + k + "; ");
                }
                catch (System.Exception e)
                {
                    t.gameObject.SetActive(false);
                    log.Append("hide " + k + " (" + e.GetType().Name + "); ");
                }
            }

            // 2. Thêm object chỉ có ở copy (nhánh cao nhất), giữ thứ tự anh em.
            foreach (var k in cp.Keys.Where(k => k != "").OrderBy(k => k.Count(c => c == '/')).ToList())
            {
                ip = Paths(inst.transform);
                if (ip.ContainsKey(k)) continue;
                var src = cp[k];
                string parentKey = src.parent == copyRoot.transform ? "" : AnimationUtility.CalculateTransformPath(src.parent, copyRoot.transform);
                if (!ip.TryGetValue(parentKey, out var parent))
                {
                    log.Append("NO PARENT " + k + "; ");
                    continue;
                }

                var clone = Object.Instantiate(src.gameObject, parent, false);
                clone.name = src.name;
                foreach (var t in clone.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                clone.transform.SetSiblingIndex(Mathf.Min(src.GetSiblingIndex(), parent.childCount - 1));
                log.Append("add " + k + "; ");
            }

            // 3. Chép giá trị khác nhau (cả object vừa thêm) + đổi tham chiếu sang instance.
            ip = Paths(inst.transform);
            var remap = new Dictionary<Object, Object>();
            foreach (var kv in cp)
            {
                if (!ip.TryGetValue(kv.Key, out var dt)) continue;
                remap[kv.Value.gameObject] = dt.gameObject;
                var sc = kv.Value.GetComponents<Component>().Where(c => c != null).ToList();
                var dc = dt.GetComponents<Component>().Where(c => c != null).ToList();
                foreach (var c in sc)
                {
                    var same = dc.Where(x => x.GetType() == c.GetType()).ToList();
                    int idx = sc.Where(x => x.GetType() == c.GetType()).ToList().IndexOf(c);
                    if (idx < same.Count) remap[c] = same[idx];
                }
            }

            int total = 0;
            foreach (var kv in cp)
            {
                if (!ip.TryGetValue(kv.Key, out var dt)) continue;
                var sg = kv.Value.gameObject;
                var dg = dt.gameObject;
                if (kv.Key != "")
                {
                    if (dg.activeSelf != sg.activeSelf) { dg.SetActive(sg.activeSelf); total++; }
                    if (dg.layer != sg.layer) { dg.layer = sg.layer; total++; }
                    if (dt.localPosition != kv.Value.localPosition) { dt.localPosition = kv.Value.localPosition; total++; }
                    if (dt.localRotation != kv.Value.localRotation) { dt.localRotation = kv.Value.localRotation; total++; }
                    if (dt.localScale != kv.Value.localScale) { dt.localScale = kv.Value.localScale; total++; }
                }

                foreach (var c in kv.Value.GetComponents<Component>().Where(c => c != null && !(c is Transform)))
                {
                    if (remap.TryGetValue(c, out var target))
                    {
                        total += CopyComponent(c, target, remap);
                        continue;
                    }

                    var added = dg.AddComponent(c.GetType());
                    remap[c] = added;
                    total += CopyComponent(c, added, remap);
                    log.Append("addComp " + kv.Key + ":" + c.GetType().Name + "; ");
                }
            }

            log.Append("props " + total + "; ");
            PrefabUtility.SaveAsPrefabAsset(inst, outPath, out bool ok);
            log.Append("saved " + ok);
            EditorSceneManager.ClosePreviewScene(scene);
            PrefabUtility.UnloadPrefabContents(copyRoot);
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        // Gỡ MonoBehaviour rỗng (m_Script null) khỏi prefab — Unity không cho lưu Variant chứa chúng.
        public static string Clean(string path)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            int n = root.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject));
            if (n > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            return path + " removed " + n;
        }

        public static string Repoint(string graphPath, string prefabPath)
        {
            var graph = AssetDatabase.LoadAssetAtPath<ScriptableObject>(graphPath);
            var so = new SerializedObject(graph);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            so.FindProperty("mapPrefabEditor").objectReferenceValue = prefab.GetComponent<MapController>();
            so.FindProperty("mapPrefabReference.m_AssetGUID").stringValue = AssetDatabase.AssetPathToGUID(prefabPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return graphPath + " -> " + prefabPath + " isVariant=" + (PrefabUtility.GetPrefabAssetType(prefab) == PrefabAssetType.Variant);
        }

        // So sâu: mọi thuộc tính component; tham chiếu nội bộ so theo đường dẫn object.
        public static string Verify(string aPath, string bPath)
        {
            var a = PrefabUtility.LoadPrefabContents(aPath);
            var b = PrefabUtility.LoadPrefabContents(bPath);
            var pa = Paths(a.transform);
            var pb = Paths(b.transform);
            string Key(Object o, GameObject root)
            {
                if (o == null) return "null";
                var go = o is Component c ? c.gameObject : o as GameObject;
                if (go != null && go.transform.IsChildOf(root.transform))
                    return "#" + (go.transform == root.transform ? "" : AnimationUtility.CalculateTransformPath(go.transform, root.transform)) + ":" + o.GetType().Name;
                return AssetDatabase.GetAssetPath(o) + ":" + o.name;
            }

            var sb = new StringBuilder();
            int diffs = 0;
            foreach (var kv in pa)
            {
                if (!pb.TryGetValue(kv.Key, out var tb)) { sb.AppendLine("missing " + kv.Key); diffs++; continue; }
                var ca = kv.Value.GetComponents<Component>().Where(c => c != null && !(c is Transform)).ToList();
                var cb = tb.GetComponents<Component>().Where(c => c != null && !(c is Transform)).ToList();
                if (ca.Count != cb.Count) { sb.AppendLine("compcount " + kv.Key); diffs++; continue; }
                for (int i = 0; i < ca.Count; i++)
                {
                    var sa = new SerializedObject(ca[i]);
                    var sbo = new SerializedObject(cb[i]);
                    var it = sa.GetIterator();
                    bool enter = true;
                    while (it.Next(enter))
                    {
                        enter = true;
                        if (it.depth == 0 && Skip.Contains(it.name)) { enter = false; continue; }
                        var bp = sbo.FindProperty(it.propertyPath);
                        if (bp == null) { sb.AppendLine("noprop " + kv.Key + " " + it.propertyPath); diffs++; enter = false; continue; }
                        if (it.propertyType == SerializedPropertyType.ObjectReference)
                        {
                            if (Key(it.objectReferenceValue, a) != Key(bp.objectReferenceValue, b)) { sb.AppendLine("ref " + kv.Key + ":" + ca[i].GetType().Name + " " + it.propertyPath + " " + Key(it.objectReferenceValue, a) + " vs " + Key(bp.objectReferenceValue, b)); diffs++; }
                            enter = false;
                            continue;
                        }

                        if (it.propertyType == SerializedPropertyType.Generic) continue;
                        if (it.isArray && it.propertyType != SerializedPropertyType.String) continue;
                        if (!SerializedProperty.DataEquals(it, bp)) { sb.AppendLine("val " + kv.Key + ":" + ca[i].GetType().Name + " " + it.propertyPath); diffs++; }
                    }
                }
            }

            PrefabUtility.UnloadPrefabContents(a);
            PrefabUtility.UnloadPrefabContents(b);
            return "diffs=" + diffs + System.Environment.NewLine + sb;
        }
    }
}
