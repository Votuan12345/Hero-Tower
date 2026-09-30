/// <summary>
/// Adjustments of this script is allowed while it meets AdPlacement requirements
/// </summary>
using System;
using System.Runtime.InteropServices;
using UnityEngine;
using Adverty5.Checks;

namespace Adverty5.AdPlacements
{
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(MeshFilter))]
    public class MeshAdPlacement : AdPlacement
    {
        private Vector3[] placementVertices;
        private Vector3[] placementNormals;
        private GCHandle verticesHandle;
        private GCHandle normalsHandle;
        private GCHandle modelMatrixHandle;
        protected float[] modelMatrixArray;

        private IntPtr vertices;
        private IntPtr normals;
        private int vertexCount;
        private IntPtr modelMatrix;

        protected override void Awake()
        {
            base.Awake();
            placementVertices = GetPlacementVerticies();
            placementNormals = GetPlacementNormals();
            vertexCount = placementVertices.Length;
            verticesHandle = GCHandle.Alloc(placementVertices, GCHandleType.Pinned);
            vertices = verticesHandle.AddrOfPinnedObject();
            normalsHandle = GCHandle.Alloc(placementNormals, GCHandleType.Pinned);
            normals = normalsHandle.AddrOfPinnedObject();
            modelMatrixArray = new float[16];
            modelMatrixHandle = GCHandle.Alloc(modelMatrixArray, GCHandleType.Pinned);
            modelMatrix = modelMatrixHandle.AddrOfPinnedObject();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            verticesHandle.Free();
            normalsHandle.Free();
            modelMatrixHandle.Free();
        }

        internal override Material material
        {
            get {
                return GetComponent<Renderer>().material;
            }
        }

        internal override Texture2D texture
        {
            get {
                return material.mainTexture as Texture2D;
            }
        }

        internal override Vector2 placementSize
        {
            get {
                return new Vector2(transform.lossyScale.x, transform.lossyScale.y);
            }
        }

        protected override void ApplyPlacementTexture()
        {
            GetComponent<MeshRenderer>().material.mainTexture = adPlacementTexture;
        }

        private Vector3[] GetPlacementVerticies()
        {
            return GetComponent<MeshFilter>().mesh.vertices;
        }

        private Vector3[] GetPlacementNormals()
        {
            return GetComponent<MeshFilter>().mesh.normals;
        }

        protected override void ViewabilityCheck()
        {
            if (AdvertyPlacementViewabilityCheck.IsInitialized)
            {
                AdvertyPlacementViewabilityCheck.MatrixToFloatArray(transform.localToWorldMatrix, modelMatrixArray);
                AdvertyPlacementViewabilityCheck.ViewabilityCheckMatrices(
                    Id, modelMatrix, vertices, normals, vertexCount,
                    IsActive ? GetComponent<MeshRenderer>().enabled && !GetComponent<MeshRenderer>().forceRenderingOff
                             : GetComponent<MeshRenderer>().enabled);
            }
            else
            {
                AdvertyViewabilityCheck.MatrixToFloatArray(transform.localToWorldMatrix, modelMatrixArray);
                AdvertyViewabilityCheck.ViewabilityCheckMatrices(
                    Id, modelMatrix, vertices, normals, vertexCount,
                    IsActive ? GetComponent<MeshRenderer>().enabled && !GetComponent<MeshRenderer>().forceRenderingOff
                             : GetComponent<MeshRenderer>().enabled);
            }
        }
    }
}
