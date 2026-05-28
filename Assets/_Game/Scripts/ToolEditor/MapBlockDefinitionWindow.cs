#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public class MapBlockDefinitionWindow : EditorWindow
{
    private enum DragHandle
    {
        None,
        Width,
        Depth,
        Height
    }

    private MapBlockDataSO _target;
    private Sprite _sprite;
    private MapBlockType _blockType;
    private EdgeType _edgeType;
    private float _blockWidth = 1f;
    private float _blockDepth = 1f;
    private float _blockHeight = 1f;
    private Vector2 _anchorOffset = new(0.5f, 0f);
    private Vector2 _visualOffset;
    private string _blockName = "MapBlock_New";
    private string _savePath = "Assets/_Game/Data/Configs/Create Map/Block/";

    private Rect _spriteRect;
    private Vector2 _rightScroll;

    private DragHandle _dragHandle;
    private Vector2 _dragStartMouse;
    private float _dragStartValue;
    private Vector2 _canvasOriginOffset = Vector2.zero;
    private Vector2 _dragStartOriginOffset;

    private const float PreviewSize = 300f;
    private const float IsoCanvasHeight = 220f;
    private const float MinSize = 0.1f;

    [MenuItem("HeroTower/Map Block Definition Tool")]
    public static void Open()
    {
        var w = GetWindow<MapBlockDefinitionWindow>("Block Definition Tool");
        w.minSize = new Vector2(760, 560);
    }

    private void OnGUI()
    {
        DrawHeader();

        EditorGUILayout.BeginHorizontal();
        DrawLeftPanel();

        var divider = GUILayoutUtility.GetRect(1, position.height);
        EditorGUI.DrawRect(divider, new Color(0.25f, 0.25f, 0.25f));

        DrawRightPanel();
        EditorGUILayout.EndHorizontal();
    }

    private void DrawHeader()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        GUILayout.Label("Map Block Definition Tool", EditorStyles.boldLabel);
        GUILayout.FlexibleSpace();

        var newTarget = (MapBlockDataSO)EditorGUILayout.ObjectField(
            _target, typeof(MapBlockDataSO), false, GUILayout.Width(260));
        if (newTarget != _target)
            LoadAsset(newTarget);

        EditorGUILayout.EndHorizontal();

        if (_target != null)
            EditorGUILayout.HelpBox($"Editing: {_target.name}", MessageType.Info);
        else
            EditorGUILayout.HelpBox("Drop a MapBlockDataSO to edit, or create a new one.", MessageType.None);
    }

    private void DrawLeftPanel()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(380));
        GUILayout.Space(8);

        GUILayout.Label("Sprite + Anchor", EditorStyles.boldLabel);
        var newSprite = (Sprite)EditorGUILayout.ObjectField("Sprite", _sprite, typeof(Sprite), false);
        if (newSprite != _sprite)
        {
            _sprite = newSprite;
            if (_sprite != null && _blockName == "MapBlock_New")
                _blockName = "MapBlock_" + _sprite.name;
        }

        var layoutRect = GUILayoutUtility.GetRect(PreviewSize, PreviewSize, GUILayout.Width(PreviewSize), GUILayout.Height(PreviewSize));
        if (Event.current.type == EventType.Repaint)
            DrawSpritePreview(layoutRect);
        HandleAnchorClick(layoutRect);

        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Anchor", GUILayout.Width(55));
        _anchorOffset = EditorGUILayout.Vector2Field(GUIContent.none, _anchorOffset);
        _anchorOffset.x = Mathf.Clamp01(_anchorOffset.x);
        _anchorOffset.y = Mathf.Clamp01(_anchorOffset.y);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Bot-Center", EditorStyles.miniButton)) SetAnchor(0.5f, 0f);
        if (GUILayout.Button("Bot-Left", EditorStyles.miniButton)) SetAnchor(0f, 0f);
        if (GUILayout.Button("Bot-Right", EditorStyles.miniButton)) SetAnchor(1f, 0f);
        if (GUILayout.Button("Center", EditorStyles.miniButton)) SetAnchor(0.5f, 0.5f);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.HelpBox(
            "Anchor is the sprite pivot for map placement. (0,0)=bottom-left, (1,1)=top-right.\n" +
            "Click on the sprite or type values directly.",
            MessageType.None);

        GUILayout.Space(8);
        GUILayout.Label("Dimension Canvas (Click/Drag)", EditorStyles.boldLabel);
        var isoRect = GUILayoutUtility.GetRect(340, IsoCanvasHeight, GUILayout.ExpandWidth(true));
        DrawIsoCanvas(isoRect);
        HandleIsoCanvasInput(isoRect);

        EditorGUILayout.HelpBox(
            "Drag red handle = Width, blue = Depth, green = Height.",
            MessageType.None);

        EditorGUILayout.EndVertical();
    }

    private void DrawRightPanel()
    {
        _rightScroll = EditorGUILayout.BeginScrollView(_rightScroll, GUILayout.Width(350));
        GUILayout.Space(8);

        DrawSectionHeader("Block Info");
        _blockName = EditorGUILayout.TextField("Name", _blockName);
        _blockType = (MapBlockType)EditorGUILayout.EnumPopup("Block Type", _blockType);
        _edgeType = (EdgeType)EditorGUILayout.EnumPopup("Edge Type", _edgeType);
        DrawEdgeTypeHint();

        GUILayout.Space(10);
        DrawSectionHeader("Block Size");
        _blockWidth = Mathf.Max(MinSize, EditorGUILayout.FloatField("Width", _blockWidth));
        _blockDepth = Mathf.Max(MinSize, EditorGUILayout.FloatField("Depth", _blockDepth));
        _blockHeight = Mathf.Max(MinSize, EditorGUILayout.FloatField("Height", _blockHeight));
        _canvasOriginOffset = EditorGUILayout.Vector2Field("Canvas Origin Offset", _canvasOriginOffset);
        if (GUILayout.Button("Reset Canvas Origin"))
            _canvasOriginOffset = Vector2.zero;
        DrawFootprintGrid();

        GUILayout.Space(10);
        DrawSectionHeader("Visual Offset");
        _visualOffset = EditorGUILayout.Vector2Field("Offset (units)", _visualOffset);
        if (GUILayout.Button("Auto Fit Visual Offset"))
            AutoFitVisualOffset();
        EditorGUILayout.HelpBox(
            "Visual Offset is world offset applied after anchor placement.\n" +
            "Use Auto Fit for a baseline, then fine-tune manually.",
            MessageType.None);

        GUILayout.Space(10);
        DrawSectionHeader("Save");
        _savePath = EditorGUILayout.TextField("Path", _savePath);

        var canSave = _sprite != null;
        EditorGUI.BeginDisabledGroup(!canSave);
        var btn = _target == null ? "Create Asset" : "Update Asset";
        if (GUILayout.Button(btn, GUILayout.Height(36)))
            SaveAsset();
        EditorGUI.EndDisabledGroup();

        if (!canSave)
            EditorGUILayout.HelpBox("Assign a sprite to save.", MessageType.Warning);

        if (_target != null && GUILayout.Button("New (Clear Fields)", EditorStyles.miniButton))
            ClearFields();

        GUILayout.Space(12);
        EditorGUILayout.EndScrollView();
    }

    private void DrawSpritePreview(Rect container)
    {
        EditorGUI.DrawRect(container, new Color(0.12f, 0.12f, 0.12f));
        if (_sprite == null)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.5f, 0.5f, 0.5f) }
            };
            GUI.Label(container, "Assign sprite", style);
            _spriteRect = container;
            return;
        }

        var tr = _sprite.textureRect;
        var aspect = tr.width / tr.height;
        var cAspect = container.width / container.height;
        var w = aspect > cAspect ? container.width : container.height * aspect;
        var h = aspect > cAspect ? container.width / aspect : container.height;

        _spriteRect = new Rect(
            container.x + (container.width - w) * 0.5f,
            container.y + (container.height - h) * 0.5f,
            w, h);

        var tex = _sprite.texture;
        var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
        GUI.DrawTextureWithTexCoords(_spriteRect, tex, uv);
        DrawOutline(_spriteRect, new Color(0.4f, 0.4f, 0.4f), 1f);

        var ax = _spriteRect.x + _anchorOffset.x * _spriteRect.width;
        var ay = _spriteRect.y + (1f - _anchorOffset.y) * _spriteRect.height;
        const float cs = 12f;
        EditorGUI.DrawRect(new Rect(ax - cs, ay - 1f, cs * 2f, 2f), Color.red);
        EditorGUI.DrawRect(new Rect(ax - 1f, ay - cs, 2f, cs * 2f), Color.red);
        EditorGUI.DrawRect(new Rect(ax - 3f, ay - 3f, 6f, 6f), Color.red);
        GUI.Label(new Rect(ax + 8f, ay - 12f, 120f, 18f), $"({_anchorOffset.x:F2}, {_anchorOffset.y:F2})", EditorStyles.miniLabel);
    }

    private void HandleAnchorClick(Rect container)
    {
        var e = Event.current;
        if (e.type != EventType.MouseDown || e.button != 0) return;
        if (!container.Contains(e.mousePosition)) return;
        if (_sprite == null) return;

        var nx = Mathf.Clamp01((e.mousePosition.x - _spriteRect.x) / _spriteRect.width);
        var ny = Mathf.Clamp01(1f - (e.mousePosition.y - _spriteRect.y) / _spriteRect.height);
        _anchorOffset = new Vector2(nx, ny);
        e.Use();
        Repaint();
    }

    private void DrawIsoCanvas(Rect rect)
    {
        EditorGUI.DrawRect(rect, new Color(0.13f, 0.13f, 0.13f));
        DrawOutline(rect, new Color(0.25f, 0.25f, 0.25f), 1f);

        var origin = rect.center + _canvasOriginOffset;
        var sx = 22f;
        var sy = 12f;
        var hz = 24f;

        Vector2 Iso(float x, float y, float z = 0f)
        {
            var px = (x - y) * sx;
            var py = (x + y) * sy - z * hz;
            return origin + new Vector2(px, -py);
        }

        var b0 = Iso(0, 0, 0);
        var b1 = Iso(_blockWidth, 0, 0);
        var b2 = Iso(_blockWidth, _blockDepth, 0);
        var b3 = Iso(0, _blockDepth, 0);
        var t0 = Iso(0, 0, _blockHeight);
        var t1 = Iso(_blockWidth, 0, _blockHeight);
        var t2 = Iso(_blockWidth, _blockDepth, _blockHeight);
        var t3 = Iso(0, _blockDepth, _blockHeight);

        Handles.DrawSolidRectangleWithOutline(ToV3(b0, b1, b2, b3), new Color(0.2f, 0.55f, 1f, 0.15f), new Color(0.2f, 0.55f, 1f, 0.8f));
        Handles.DrawSolidRectangleWithOutline(ToV3(b1, b2, t2, t1), new Color(0.3f, 0.8f, 0.4f, 0.2f), new Color(0.3f, 0.8f, 0.85f, 0.9f));
        Handles.DrawSolidRectangleWithOutline(ToV3(b3, b2, t2, t3), new Color(1f, 0.7f, 0.2f, 0.18f), new Color(1f, 0.7f, 0.2f, 0.9f));
        Handles.DrawAAPolyLine(2.5f, t0, t1, t2, t3, t0);

        DrawSpriteOverlayInIsoCanvas(rect);

        var widthHandle = Iso(_blockWidth, 0, 0);
        var depthHandle = Iso(0, _blockDepth, 0);
        var heightHandle = Iso(0, 0, _blockHeight);
        Handles.color = Color.white;
        Handles.DrawSolidDisc(origin, Vector3.forward, 3.5f);
        Handles.color = Color.red;
        Handles.DrawSolidDisc(widthHandle, Vector3.forward, 4f);
        Handles.color = new Color(0.35f, 0.65f, 1f);
        Handles.DrawSolidDisc(depthHandle, Vector3.forward, 4f);
        Handles.color = Color.green;
        Handles.DrawSolidDisc(heightHandle, Vector3.forward, 4f);

        GUI.Label(new Rect(rect.x + 8f, rect.y + 8f, 220f, 18f), $"W:{_blockWidth:F2}  D:{_blockDepth:F2}  H:{_blockHeight:F2}", EditorStyles.miniBoldLabel);
    }

    private void DrawSpriteOverlayInIsoCanvas(Rect canvasRect)
    {
        if (_sprite == null) return;

        var tr = _sprite.textureRect;
        if (tr.width <= 0f || tr.height <= 0f) return;

        // Keep sprite size stable (independent from W/D/H) so designer can fit handles to a fixed reference.
        var maxW = canvasRect.width * 0.55f;
        var maxH = canvasRect.height * 0.65f;
        var scale = Mathf.Min(maxW / tr.width, maxH / tr.height);
        var drawW = tr.width * scale;
        var drawH = tr.height * scale;

        // Keep reference sprite fixed at canvas center so user can move handles independently.
        var anchorCanvas = canvasRect.center;
        var drawRect = new Rect(
            anchorCanvas.x - _anchorOffset.x * drawW,
            anchorCanvas.y - (1f - _anchorOffset.y) * drawH,
            drawW,
            drawH);

        var uv = new Rect(
            tr.x / _sprite.texture.width,
            tr.y / _sprite.texture.height,
            tr.width / _sprite.texture.width,
            tr.height / _sprite.texture.height);

        var oldColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.55f);
        GUI.DrawTextureWithTexCoords(drawRect, _sprite.texture, uv);
        GUI.color = oldColor;

        // Anchor marker on top of sprite overlay
        Handles.color = new Color(1f, 0.35f, 0.35f, 1f);
        Handles.DrawSolidDisc(anchorCanvas, Vector3.forward, 3.5f);
        Handles.DrawAAPolyLine(2f,
            anchorCanvas + new Vector2(-8f, 0f),
            anchorCanvas + new Vector2(8f, 0f));
        Handles.DrawAAPolyLine(2f,
            anchorCanvas + new Vector2(0f, -8f),
            anchorCanvas + new Vector2(0f, 8f));
    }

    private void HandleIsoCanvasInput(Rect rect)
    {
        var e = Event.current;
        if (!rect.Contains(e.mousePosition) && _dragHandle == DragHandle.None) return;

        var origin = rect.center + _canvasOriginOffset;
        var sx = 22f;
        var sy = 12f;
        var hz = 24f;

        Vector2 Iso(float x, float y, float z = 0f)
        {
            var px = (x - y) * sx;
            var py = (x + y) * sy - z * hz;
            return origin + new Vector2(px, -py);
        }

        var widthHandle = Iso(_blockWidth, 0, 0);
        var depthHandle = Iso(0, _blockDepth, 0);
        var heightHandle = Iso(0, 0, _blockHeight);
        var originHandle = origin;
        const float pickRadius = 10f;

        if (e.type == EventType.MouseDown && e.button == 0)
        {
            if (Vector2.Distance(e.mousePosition, originHandle) <= pickRadius)
            {
                _dragHandle = DragHandle.None;
                _dragStartMouse = e.mousePosition;
                _dragStartOriginOffset = _canvasOriginOffset;
                e.Use();
            }
            else if (Vector2.Distance(e.mousePosition, widthHandle) <= pickRadius)
            {
                _dragHandle = DragHandle.Width;
                _dragStartMouse = e.mousePosition;
                _dragStartValue = _blockWidth;
                e.Use();
            }
            else if (Vector2.Distance(e.mousePosition, depthHandle) <= pickRadius)
            {
                _dragHandle = DragHandle.Depth;
                _dragStartMouse = e.mousePosition;
                _dragStartValue = _blockDepth;
                e.Use();
            }
            else if (Vector2.Distance(e.mousePosition, heightHandle) <= pickRadius)
            {
                _dragHandle = DragHandle.Height;
                _dragStartMouse = e.mousePosition;
                _dragStartValue = _blockHeight;
                e.Use();
            }
        }

        if (e.type == EventType.MouseDrag)
        {
            var delta = e.mousePosition - _dragStartMouse;
            if (_dragHandle == DragHandle.None && Vector2.Distance(_dragStartMouse, originHandle) <= pickRadius + 2f)
            {
                _canvasOriginOffset = _dragStartOriginOffset + delta;
                e.Use();
                Repaint();
                return;
            }

            if (_dragHandle != DragHandle.None)
            {
                switch (_dragHandle)
                {
                    case DragHandle.Width:
                        _blockWidth = Mathf.Max(MinSize, _dragStartValue + delta.x / 30f);
                        break;
                    case DragHandle.Depth:
                        _blockDepth = Mathf.Max(MinSize, _dragStartValue + delta.x / 30f);
                        break;
                    case DragHandle.Height:
                        _blockHeight = Mathf.Max(MinSize, _dragStartValue - delta.y / 40f);
                        break;
                }

                e.Use();
                Repaint();
            }
        }

        if (e.type == EventType.MouseUp && e.button == 0)
            _dragHandle = DragHandle.None;
    }

    private void DrawSectionHeader(string label)
    {
        var rect = GUILayoutUtility.GetRect(1, 22);
        EditorGUI.DrawRect(rect, new Color(0.2f, 0.2f, 0.2f));
        EditorGUI.LabelField(rect, "  " + label, EditorStyles.boldLabel);
        GUILayout.Space(4);
    }

    private void DrawFootprintGrid()
    {
        GUILayout.Space(4);
        const float cell = 16f;
        var previewW = Mathf.Max(1, Mathf.RoundToInt(_blockWidth));
        var previewD = Mathf.Max(1, Mathf.RoundToInt(_blockDepth));
        var totalW = previewW * cell;
        var totalH = previewD * cell;

        var rect = GUILayoutUtility.GetRect(totalW, totalH, GUILayout.MaxWidth(totalW), GUILayout.MaxHeight(totalH));
        for (var x = 0; x < previewW; x++)
        for (var y = 0; y < previewD; y++)
        {
            var c = new Rect(rect.x + x * cell, rect.y + y * cell, cell - 1f, cell - 1f);
            EditorGUI.DrawRect(c, new Color(0.25f, 0.55f, 1f, 0.45f));
            DrawOutline(c, new Color(0.2f, 0.4f, 0.9f), 0.5f);
        }
        GUILayout.Space(4);
    }

    private void AutoFitVisualOffset()
    {
        if (_sprite == null)
        {
            _visualOffset = Vector2.zero;
            return;
        }

        var size = _sprite.bounds.size;
        var reference = new Vector2(0.5f, 0f);
        var delta = (_anchorOffset - reference);
        _visualOffset = new Vector2(delta.x * size.x, delta.y * size.y);
    }

    private void DrawEdgeTypeHint()
    {
        var hint = _edgeType switch
        {
            EdgeType.LeftEdge => "Left edge wall. Suggested anchor: bottom-left",
            EdgeType.RightEdge => "Right edge wall. Suggested anchor: bottom-right",
            EdgeType.Corner => "Corner block. Suggested anchor: inner corner point",
            EdgeType.Center => "Center block. Suggested anchor: bottom-center",
            EdgeType.FreePlace => "Free placement block. Suggested anchor: bottom-center",
            _ => ""
        };
        EditorGUILayout.HelpBox(hint, MessageType.None);
    }

    private static void DrawOutline(Rect r, Color c, float t)
    {
        EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, t), c);
        EditorGUI.DrawRect(new Rect(r.x, r.yMax - t, r.width, t), c);
        EditorGUI.DrawRect(new Rect(r.x, r.y, t, r.height), c);
        EditorGUI.DrawRect(new Rect(r.xMax - t, r.y, t, r.height), c);
    }

    private static Vector3[] ToV3(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        return new[]
        {
            new Vector3(a.x, a.y, 0f),
            new Vector3(b.x, b.y, 0f),
            new Vector3(c.x, c.y, 0f),
            new Vector3(d.x, d.y, 0f)
        };
    }

    private void SetAnchor(float x, float y)
    {
        _anchorOffset = new Vector2(x, y);
        Repaint();
    }

    private void LoadAsset(MapBlockDataSO asset)
    {
        _target = asset;
        if (asset == null) return;

        _sprite = asset.sprite;
        _blockType = asset.blockType;
        _edgeType = asset.edgeType;
        _blockWidth = asset.blockWidth;
        _blockDepth = asset.blockDepth;
        _blockHeight = asset.blockHeight;
        _anchorOffset = asset.anchorOffset;
        _visualOffset = asset.visualOffset;
        _blockName = asset.name;

        var assetPath = AssetDatabase.GetAssetPath(asset);
        if (!string.IsNullOrEmpty(assetPath))
            _savePath = Path.GetDirectoryName(assetPath)?.Replace("\\", "/") + "/";

        Repaint();
    }

    private void ClearFields()
    {
        _target = null;
        _sprite = null;
        _blockType = default;
        _edgeType = default;
        _blockWidth = 1f;
        _blockDepth = 1f;
        _blockHeight = 1f;
        _anchorOffset = new Vector2(0.5f, 0f);
        _visualOffset = Vector2.zero;
        _blockName = "MapBlock_New";
        Repaint();
    }

    private void SaveAsset()
    {
        if (_sprite == null) return;
        if (!Directory.Exists(_savePath))
            Directory.CreateDirectory(_savePath);

        MapBlockDataSO asset;
        string path;

        if (_target != null)
        {
            asset = _target;
            path = AssetDatabase.GetAssetPath(_target);
        }
        else
        {
            path = $"{_savePath}{_blockName}.asset";
            if (File.Exists(path))
            {
                var overwrite = EditorUtility.DisplayDialog("File Exists", $"{_blockName}.asset already exists.\nOverwrite?", "Overwrite", "Cancel");
                if (!overwrite) return;
            }

            asset = CreateInstance<MapBlockDataSO>();
        }

        asset.sprite = _sprite;
        asset.blockType = _blockType;
        asset.edgeType = _edgeType;
        asset.blockWidth = _blockWidth;
        asset.blockDepth = _blockDepth;
        asset.blockHeight = _blockHeight;
        asset.anchorOffset = _anchorOffset;
        asset.visualOffset = _visualOffset;

        if (_target == null)
        {
            AssetDatabase.CreateAsset(asset, path);
            _target = asset;
        }
        else
        {
            EditorUtility.SetDirty(asset);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = asset;
        EditorUtility.DisplayDialog("Saved", $"Saved:\n{path}", "OK");
    }
}
#endif
