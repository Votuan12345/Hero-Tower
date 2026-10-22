using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class SmoothNormalTangentBaker
{
    const float Precision = 10000f;   // Đỉnh lệch nhau < 0.0001 coi như trùng vị trí

    [MenuItem("Tools/Outline/Bake Smooth Normals (Tangent)")]
    static void BakeSelected()
    {
        var go = Selection.activeGameObject;
        if (go == null) { Debug.LogWarning("Hãy chọn một GameObject."); return; }

        // Ưu tiên SkinnedMeshRenderer (có xương), nếu không có thì dùng MeshFilter (tĩnh)
        var smr = go.GetComponent<SkinnedMeshRenderer>();
        var mf = go.GetComponent<MeshFilter>();
        Mesh source = smr != null ? smr.sharedMesh : (mf != null ? mf.sharedMesh : null);
        if (source == null) { Debug.LogWarning("Không tìm thấy SkinnedMeshRenderer/MeshFilter có mesh."); return; }

        // Bản sao giữ nguyên bone weights và bind poses, nên vẫn chạy được animation
        Mesh mesh = Object.Instantiate(source);
        mesh.name = source.name + "_SmoothTangent";

        Vector3[] positions = mesh.vertices;   // Vị trí ở tư thế gốc (bind pose)
        Vector3[] normals = mesh.normals;

        // Gom nhóm theo vị trí, cộng dồn normal (giống Bài 6)
        var sumByPos = new Dictionary<Vector3Int, Vector3>();
        for (int i = 0; i < positions.Length; i++)
        {
            Vector3Int key = ToKey(positions[i]);
            sumByPos.TryGetValue(key, out Vector3 sum);
            sumByPos[key] = sum + normals[i];
        }

        // Ghi Smooth Normal vào kênh Tangent, và cất thêm một bản vào UV2 để so sánh
        var tangents = new Vector4[positions.Length];
        var smoothUV2 = new List<Vector3>(positions.Length);
        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 n = sumByPos[ToKey(positions[i])];
            Vector3 s = n.sqrMagnitude > 1e-8f ? n.normalized : normals[i];
            tangents[i] = new Vector4(s.x, s.y, s.z, 1f);   // w không dùng cho Outline
            smoothUV2.Add(s);
        }
        mesh.tangents = tangents;    // GHI ĐÈ Tangent gốc, Normal Map trên mesh này sẽ sai
        mesh.SetUVs(2, smoothUV2);   // Cùng dữ liệu trong UV2, chỉ để thí nghiệm so sánh

        string path = AssetDatabase.GenerateUniqueAssetPath("Assets/" + mesh.name + ".asset");
        AssetDatabase.CreateAsset(mesh, path);
        AssetDatabase.SaveAssets();

        if (smr != null) { Undo.RecordObject(smr, "Assign smooth tangent mesh"); smr.sharedMesh = mesh; }
        else { Undo.RecordObject(mf, "Assign smooth tangent mesh"); mf.sharedMesh = mesh; }

        Debug.Log($"Bake xong: {positions.Length} đỉnh, {sumByPos.Count} nhóm vị trí. Lưu tại {path}");
    }

    static Vector3Int ToKey(Vector3 p) => new Vector3Int(
        Mathf.RoundToInt(p.x * Precision),
        Mathf.RoundToInt(p.y * Precision),
        Mathf.RoundToInt(p.z * Precision));
}