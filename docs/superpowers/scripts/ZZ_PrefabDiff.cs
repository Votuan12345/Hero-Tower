// TẠM — so cây object (đường dẫn + vị trí + sprite) giữa 2 prefab, xoá sau khi dùng.
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.PowerBalancer
{
    public static class ZZ_PrefabDiff
    {
        private static System.Collections.Generic.Dictionary<string, string> Tree(string path)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            var map = new System.Collections.Generic.Dictionary<string, string>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string p = t == root.transform ? "" : AnimationUtility.CalculateTransformPath(t, root.transform);
                var sr = t.GetComponent<SpriteRenderer>();
                string comps = string.Join(",", t.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name).OrderBy(x => x));
                string v = $"pos={t.localPosition.x:F2},{t.localPosition.y:F2} rot={t.localEulerAngles.z:F0} sc={t.localScale.x:F2},{t.localScale.y:F2} act={t.gameObject.activeSelf} sp={(sr && sr.sprite ? sr.sprite.name : "-")} [{comps}]";
                string key = p; int n = 1; while (map.ContainsKey(key)) key = p + "#" + (++n);
                map[key] = v;
            }
            PrefabUtility.UnloadPrefabContents(root);
            return map;
        }

        public static string Diff(string a, string b, string outPath)
        {
            var ta = Tree(a); var tb = Tree(b);
            var sb = new StringBuilder();
            sb.AppendLine($"A={a} ({ta.Count})  B={b} ({tb.Count})");
            foreach (var k in ta.Keys.Except(tb.Keys).OrderBy(x => x)) sb.AppendLine("ONLY A: " + k + " " + ta[k]);
            foreach (var k in tb.Keys.Except(ta.Keys).OrderBy(x => x)) sb.AppendLine("ONLY B: " + k + " " + tb[k]);
            foreach (var k in ta.Keys.Intersect(tb.Keys).OrderBy(x => x)) if (ta[k] != tb[k]) sb.AppendLine("DIFF: " + k + "\n   A " + ta[k] + "\n   B " + tb[k]);
            File.WriteAllText(outPath, sb.ToString());
            return "ok";
        }
    }
}
