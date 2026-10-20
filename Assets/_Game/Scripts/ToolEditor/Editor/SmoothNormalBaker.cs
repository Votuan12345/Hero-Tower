using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class SmoothNormalBaker
{
    const int TargetChannel = 2;      // Kênh UV2 trong Shader Graph
    const float Precision = 10000f;   // Đỉnh lệch nhau < 0.0001 coi như trùng vị trí

    [MenuItem("Tools/Outline/Bake Smooth Normals (UV2)")]
    static void BakeSelected()
    {
        var go = Selection.activeGameObject;
        if (go == null) { Debug.LogWarning("Hãy chọn một GameObject có MeshFilter."); return; }

        var mf = go.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) { Debug.LogWarning("GameObject không có MeshFilter/mesh."); return; }

        // Bước 0: Nhân bản mesh (mesh Cube có sẵn của Unity không sửa trực tiếp được)
        Mesh mesh = Object.Instantiate(mf.sharedMesh);
        mesh.name = mf.sharedMesh.name + "_SmoothOutline";

        Vector3[] positions = mesh.vertices;
        Vector3[] normals = mesh.normals;

        // Bước 1 + 2: Duyệt từng đỉnh, gom nhóm theo vị trí, cộng dồn normal của nhóm
        var sumByPos = new Dictionary<Vector3Int, Vector3>();
        for (int i = 0; i < positions.Length; i++)
        {
            Vector3Int key = ToKey(positions[i]);
            sumByPos.TryGetValue(key, out Vector3 sum);   // Chưa có nhóm thì sum = (0,0,0)
            sumByPos[key] = sum + normals[i];
        }

        // Bước 3 + 4: Normalize tổng của nhóm, rồi ghi cho từng đỉnh trong nhóm
        var smooth = new List<Vector3>(positions.Length);
        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 n = sumByPos[ToKey(positions[i])];
            // Nếu tổng gần bằng 0 (các normal triệt tiêu nhau) thì giữ normal gốc
            smooth.Add(n.sqrMagnitude > 1e-8f ? n.normalized : normals[i]);
        }
        mesh.SetUVs(TargetChannel, smooth);

        // Lưu mesh mới thành asset rồi gán lại cho object
        string path = AssetDatabase.GenerateUniqueAssetPath("Assets/" + mesh.name + ".asset");
        AssetDatabase.CreateAsset(mesh, path);
        AssetDatabase.SaveAssets();
        Undo.RecordObject(mf, "Assign smooth outline mesh");
        mf.sharedMesh = mesh;

        Debug.Log($"Bake xong: {positions.Length} đỉnh, {sumByPos.Count} nhóm vị trí. Lưu tại {path}");
    }

    // Làm tròn vị trí thành số nguyên để so sánh "gần bằng"
    static Vector3Int ToKey(Vector3 p) => new Vector3Int(
        Mathf.RoundToInt(p.x * Precision),
        Mathf.RoundToInt(p.y * Precision),
        Mathf.RoundToInt(p.z * Precision));
}