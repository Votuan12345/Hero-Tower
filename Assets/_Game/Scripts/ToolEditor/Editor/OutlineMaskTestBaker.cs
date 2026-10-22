using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class OutlineMaskTestBaker
{
    const float Precision = 10000f;  // Đỉnh lệch nhau < 0.0001 coi như trùng vị trí
    const float MaskBottom = 1f;      // M ở điểm thấp nhất (giữ nguyên)
    const float MaskTop = 0.2f;    // M ở điểm cao nhất (giữ nguyên)
    const int UpAxis = 2;       // Trục z
    const float UpSign = -1f;     // Mesh này có "lên" là -z. Đổi thành 1 nếu lên là +z

    [MenuItem("Tools/Outline/Bake Test Mask (Height -> Vertex Color R)")]
    static void BakeSelected()
    {
        var go = Selection.activeGameObject;
        if (go == null) { Debug.LogWarning("Hãy chọn một GameObject."); return; }

        var smr = go.GetComponent<SkinnedMeshRenderer>();
        var mf = go.GetComponent<MeshFilter>();
        Mesh source = smr != null ? smr.sharedMesh : (mf != null ? mf.sharedMesh : null);
        if (source == null) { Debug.LogWarning("Không tìm thấy SkinnedMeshRenderer/MeshFilter có mesh."); return; }

        Mesh mesh = Object.Instantiate(source);
        mesh.name = source.name + "_TestMask";

        Vector3[] positions = mesh.vertices;   // Bind pose, Object Space

        // Bước 1: Tìm điểm thấp nhất và cao nhất theo trục "lên"
        float min = float.MaxValue, max = float.MinValue;
        foreach (var p in positions)
        {
            float height = p[UpAxis] * UpSign;
            min = Mathf.Min(min, height);
            max = Mathf.Max(max, height);
        }

        // Bước 2: Tính M cho từng đỉnh theo chiều cao
        var mask = new float[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            float h = Mathf.InverseLerp(min, max, positions[i][UpAxis] * UpSign);
            mask[i] = Mathf.Lerp(MaskBottom, MaskTop, h);
        }

        // Bước 3: Thống nhất M theo nhóm vị trí (lấy trung bình), tránh khe hở như Câu hỏi 2
        var sumByPos = new Dictionary<Vector3Int, Vector2>();   // x = tổng M, y = số đỉnh trong nhóm
        for (int i = 0; i < positions.Length; i++)
        {
            Vector3Int key = ToKey(positions[i]);
            sumByPos.TryGetValue(key, out Vector2 s);
            sumByPos[key] = s + new Vector2(mask[i], 1f);
        }

        // Bước 4: Ghi vào cột Color: R = M, G = B = 0, A = 1
        var colors = new Color[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            Vector2 s = sumByPos[ToKey(positions[i])];
            colors[i] = new Color(s.x / s.y, 0f, 0f, 1f);
        }
        mesh.colors = colors;   // Dòng này tạo ra kênh Color cho mesh

        string path = AssetDatabase.GenerateUniqueAssetPath("Assets/" + mesh.name + ".asset");
        AssetDatabase.CreateAsset(mesh, path);
        AssetDatabase.SaveAssets();

        if (smr != null) { Undo.RecordObject(smr, "Assign test mask mesh"); smr.sharedMesh = mesh; }
        else { Undo.RecordObject(mf, "Assign test mask mesh"); mf.sharedMesh = mesh; }

        Debug.Log($"Bake mask xong: {positions.Length} đỉnh, {sumByPos.Count} nhóm vị trí. Lưu tại {path}");
    }

    static Vector3Int ToKey(Vector3 p) => new Vector3Int(
        Mathf.RoundToInt(p.x * Precision),
        Mathf.RoundToInt(p.y * Precision),
        Mathf.RoundToInt(p.z * Precision));
}