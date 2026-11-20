using System.Collections.Generic;
using System.Text;
using HeroTower.Hero;
using HeroTower.Player;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace HeroTower.EditorTools.Hero
{
    // Tách skeleton của hero mặc định khỏi object Model của Player thành prefab lồng Hero_Default.
    // Model ở lại làm khung (motion root, flip, SlotVFX, Shadow).
    public static class HeroModelExtractor
    {
        public const string PlayerPrefabPath = "Assets/_Game/Prefabs/Character/Player.prefab";
        public const string HeroPrefabPath = "Assets/_Game/Prefabs/Character/Heroes/Hero_Default.prefab";

        private static readonly string[] MovedChildren = { "BowVfxAnchor", "ArrowWeaponIdle", "ArrowWeaponFly" };

        [MenuItem("HeroTower/Hero/Extract Default Hero Model")]
        private static void ExtractMenu()
        {
            Debug.Log(Extract(PlayerPrefabPath, HeroPrefabPath));
        }

        public static string Extract(string playerPrefabPath, string heroPrefabPath)
        {
            var log = new StringBuilder();
            var root = PrefabUtility.LoadPrefabContents(playerPrefabPath);
            try
            {
                var model = root.transform.Find("Model");
                if (model == null) return "Không tìm thấy Model";
                if (model.Find("Hero_Default") != null) return "Đã tách rồi (có Hero_Default)";

                var before = CollectNonNullReferences(root);

                var hero = new GameObject("Hero_Default");
                hero.layer = model.gameObject.layer;
                hero.transform.SetParent(model, false);

                var remap = new Dictionary<Object, Object>();
                var modelComponents = new List<Component>();
                foreach (var c in model.GetComponents<Component>())
                    if (!(c is Transform)) modelComponents.Add(c);

                foreach (var c in modelComponents)
                    remap[c] = CopyTo(c, hero);

                var appearance = root.GetComponentInChildren<PlayerAppearanceController>(true);
                var appearanceGo = appearance.gameObject;
                remap[appearance] = CopyTo(appearance, hero);

                int remapped = Remap(root, remap, log);
                log.AppendLine("Đã remap " + remapped + " tham chiếu");

                for (int i = modelComponents.Count - 1; i >= 0; i--)
                    Object.DestroyImmediate(modelComponents[i]);
                Object.DestroyImmediate(appearance);

                foreach (var childName in MovedChildren)
                {
                    var child = model.Find(childName);
                    if (child == null) { log.AppendLine("Thiếu con: " + childName); continue; }
                    child.SetParent(hero.transform, true);
                }

                if (!IsReferenced(root, appearanceGo))
                    Object.DestroyImmediate(appearanceGo);
                else
                    log.AppendLine("Giữ object PlayerAppearanceController vì còn bị tham chiếu");

                var after = CollectNonNullReferences(root);
                foreach (var pair in before)
                {
                    after.TryGetValue(pair.Key, out var countAfter);
                    if (countAfter < pair.Value) log.AppendLine("MẤT tham chiếu: " + pair.Key + " " + pair.Value + " → " + countAfter);
                }

                var folder = System.IO.Path.GetDirectoryName(heroPrefabPath).Replace('\\', '/');
                EnsureFolder(folder);
                PrefabUtility.SaveAsPrefabAssetAndConnect(hero, heroPrefabPath, InteractionMode.AutomatedAction);
                PrefabUtility.SaveAsPrefabAsset(root, playerPrefabPath);
                log.AppendLine("Đã lưu " + heroPrefabPath + " + " + playerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return log.ToString();
        }

        private static Component CopyTo(Component source, GameObject target)
        {
            var existing = target.GetComponent(source.GetType());
            if (existing != null && (source is MeshFilter || source is MeshRenderer))
            {
                EditorUtility.CopySerialized(source, existing);
                return existing;
            }

            ComponentUtility.CopyComponent(source);
            ComponentUtility.PasteComponentAsNew(target);
            var components = target.GetComponents(source.GetType());
            return components[components.Length - 1];
        }

        private static int Remap(GameObject root, Dictionary<Object, Object> remap, StringBuilder log)
        {
            int count = 0;
            foreach (var comp in root.GetComponentsInChildren<Component>(true))
            {
                if (comp == null) continue;
                var so = new SerializedObject(comp);
                var it = so.GetIterator();
                bool changed = false;
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                    if (!remap.TryGetValue(it.objectReferenceValue, out var replacement)) continue;
                    it.objectReferenceValue = replacement;
                    changed = true;
                    count++;
                    log.AppendLine("  " + comp.gameObject.name + "/" + comp.GetType().Name + "." + it.propertyPath);
                }
                if (changed) so.ApplyModifiedPropertiesWithoutUndo();
            }
            return count;
        }

        private static bool IsReferenced(GameObject root, GameObject target)
        {
            foreach (var comp in root.GetComponentsInChildren<Component>(true))
            {
                if (comp == null || comp.gameObject == target) continue;
                var it = new SerializedObject(comp).GetIterator();
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (it.propertyPath.StartsWith("m_Children") || it.propertyPath == "m_Father") continue;
                    var value = it.objectReferenceValue;
                    if (value == target || value == target.transform) return true;
                }
            }
            return false;
        }

        // Đếm tham chiếu khác null theo "kiểu.thuộc tính" để so trước / sau khi tách (component đổi object nên không khoá theo tên object).
        private static Dictionary<string, int> CollectNonNullReferences(GameObject root)
        {
            var result = new Dictionary<string, int>();
            foreach (var comp in root.GetComponentsInChildren<Component>(true))
            {
                if (comp == null) continue;
                var it = new SerializedObject(comp).GetIterator();
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                    if (it.propertyPath == "m_GameObject" || it.propertyPath == "m_Script" || it.propertyPath.StartsWith("m_Children")
                        || it.propertyPath == "m_Father" || it.propertyPath.StartsWith("m_Component")) continue;
                    var key = comp.GetType().Name + "." + it.propertyPath;
                    result.TryGetValue(key, out var count);
                    result[key] = count + 1;
                }
            }
            return result;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }
    }
}
