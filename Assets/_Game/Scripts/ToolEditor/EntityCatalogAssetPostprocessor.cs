#if UNITY_EDITOR
using UnityEditor;

namespace HeroTower.Editor
{
    public class EntityCatalogAssetPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets, string[] deletedAssets,
            string[] movedAssets, string[] movedFromAssetPaths)
        {
            bool relevant = false;
            foreach (var path in importedAssets)
                if (path.EndsWith(".asset")) { relevant = true; break; }
            if (!relevant)
                foreach (var path in deletedAssets)
                    if (path.EndsWith(".asset")) { relevant = true; break; }

            if (relevant)
                LevelAuthoringWindow.InvalidateAllOpenWindows();
        }
    }
}
#endif