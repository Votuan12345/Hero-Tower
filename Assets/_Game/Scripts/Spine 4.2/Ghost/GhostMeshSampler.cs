using System.Collections.Generic;
using UnityEngine;

namespace GhostTrail
{
    public static class GhostMeshSampler
    {
        // Shared buffers reused across ALL calls to avoid allocating new Lists every time a ghost
        private static readonly List<Vector3> VertexBuffer = new List<Vector3>(256);
        private static readonly List<Vector2> UvBuffer = new List<Vector2>(256);
        private static readonly List<Color32> ColorBuffer = new List<Color32>(256);
        private static readonly List<int> TriangleBuffer = new List<int>(512);
        
        public static void CopyTo(Mesh source, Mesh destination)
        {
            if (source == null || destination == null) return;
            
            destination.Clear();

            source.GetVertices(VertexBuffer);
            source.GetUVs(0, UvBuffer);
            source.GetColors(ColorBuffer);
            
            destination.SetVertices(VertexBuffer);
            destination.SetUVs(0, UvBuffer);
            destination.SetColors(ColorBuffer);

            int subMeshCount = source.subMeshCount;
            destination.subMeshCount = subMeshCount;

            for (int i = 0; i < subMeshCount; i++)
            {
                source.GetTriangles(TriangleBuffer, i);
                destination.SetTriangles(TriangleBuffer, i);
            }
            
            destination.RecalculateBounds();
        }
    }
}