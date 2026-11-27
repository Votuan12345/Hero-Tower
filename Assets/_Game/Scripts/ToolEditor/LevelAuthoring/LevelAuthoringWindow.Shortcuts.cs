#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace HeroTower.Editor
{
    public partial class LevelAuthoringWindow
    {
        private const string ShortcutHint = "Phím tắt (con trỏ ở SceneView): Shift+1 None · Shift+2 Paint · Shift+3 Erase · Shift+4 Kéo dòng — đổi ở Edit > Shortcuts > HeroTower.";

        [Shortcut("HeroTower/Level Authoring/Terrain None", typeof(SceneView), KeyCode.Alpha1, ShortcutModifiers.Shift)]
        private static void ShortcutTerrainNone() => SetTerrainToolFromShortcut(TerrainTool.None);

        [Shortcut("HeroTower/Level Authoring/Terrain Paint", typeof(SceneView), KeyCode.Alpha2, ShortcutModifiers.Shift)]
        private static void ShortcutTerrainPaint() => SetTerrainToolFromShortcut(TerrainTool.Paint);

        [Shortcut("HeroTower/Level Authoring/Terrain Erase", typeof(SceneView), KeyCode.Alpha3, ShortcutModifiers.Shift)]
        private static void ShortcutTerrainErase() => SetTerrainToolFromShortcut(TerrainTool.Erase);

        [Shortcut("HeroTower/Level Authoring/Terrain Kéo dòng", typeof(SceneView), KeyCode.Alpha4, ShortcutModifiers.Shift)]
        private static void ShortcutTerrainLine() => SetTerrainToolFromShortcut(TerrainTool.Line);

        private static void SetTerrainToolFromShortcut(TerrainTool tool)
        {
            foreach (var w in _openWindows)
            {
                if (w == null || w._tab != AuthoringTab.Terrain) continue;
                w._terrainTool = tool;
                w.ClearLineDragIfLeft();
                w.Repaint();
            }
            SceneView.RepaintAll();
        }
    }
}
#endif
