/// <summary>
/// Adjustments of this script is allowed while it meets AdPlacement requirements
/// </summary>
using System;
using System.Runtime.InteropServices;
using Adverty5.Checks;
using UnityEngine;

namespace Adverty5.AdPlacements
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAdPlacement : AdPlacement
    {
        private Vector3[] placementVertices;
        private Vector3[] placementNormals;
        private GCHandle verticesHandle;
        private GCHandle normalsHandle;
        private GCHandle modelMatrixHandle;
        protected float[] modelMatrixArray;

        private IntPtr normals;
        private IntPtr vertices;
        private int vertexCount;
        private IntPtr modelMatrix;

        internal override Material material
        {
            get {
                return GetComponent<SpriteRenderer>().material;
            }
        }

        internal override Texture2D texture
        {
            get {
                return GetComponent<SpriteRenderer>().sprite.texture;
            }
        }

        internal override Vector2 placementSize
        {
            get {
                return new Vector2(transform.lossyScale.x, transform.lossyScale.y);
            }
        }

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

        protected override void ApplyPlacementTexture()
        {
            SpriteRenderer renderer = GetComponent<SpriteRenderer>();

            Sprite oldSprite = renderer.sprite;
            Sprite sprite =
                Sprite.Create(adPlacementTexture, new Rect(0, 0, adPlacementTexture.width, adPlacementTexture.height),
                              new Vector2(0.5f, 0.5f));

            // Apply new sprite and fix sprite scale to avoid sprite "jumping". USDK returns texture with size equals to
            // power of 2 and it affects rendered size of the sprite

            Vector2 oldSpriteSize = renderer.sprite.bounds.size;
            Vector3 oldLossyScale = transform.lossyScale;

            renderer.sprite = sprite;

            Vector2 newSpriteSize = renderer.sprite.bounds.size;
            Vector3 newLossyScale = transform.lossyScale;

            Vector3 newLocalScale = transform.localScale;

            newLocalScale.x *= (oldSpriteSize.x / newSpriteSize.x) * (oldLossyScale.x / newLossyScale.x);
            newLocalScale.y *= (oldSpriteSize.y / newSpriteSize.y) * (oldLossyScale.y / newLossyScale.y);

            transform.localScale = newLocalScale;
        }

        protected override void ViewabilityCheck()
        {
            if (AdvertyPlacementViewabilityCheck.IsInitialized)
            {
                AdvertyPlacementViewabilityCheck.MatrixToFloatArray(transform.localToWorldMatrix, modelMatrixArray);
                AdvertyPlacementViewabilityCheck.ViewabilityCheckMatrices(
                    Id, modelMatrix, vertices, normals, vertexCount,
                    IsActive
                        ? GetComponent<SpriteRenderer>().enabled && !GetComponent<SpriteRenderer>().forceRenderingOff
                        : GetComponent<SpriteRenderer>().enabled);
            }
            else
            {
                AdvertyViewabilityCheck.MatrixToFloatArray(transform.localToWorldMatrix, modelMatrixArray);
                AdvertyViewabilityCheck.ViewabilityCheckMatrices(
                    Id, modelMatrix, vertices, normals, vertexCount,
                    IsActive
                        ? GetComponent<SpriteRenderer>().enabled && !GetComponent<SpriteRenderer>().forceRenderingOff
                        : GetComponent<SpriteRenderer>().enabled);
            }
        }

        private Vector3[] GetPlacementVerticies()
        {
            Sprite sprite = GetComponent<SpriteRenderer>().sprite;
            Vector3[] vertices = new Vector3[sprite.vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = sprite.vertices[i];
            }

            return vertices;
        }

        private Vector3[] GetPlacementNormals()
        {
            Sprite sprite = GetComponent<SpriteRenderer>().sprite;
            Vector3[] normals = new Vector3[sprite.vertices.Length];
            for (int i = 0; i < normals.Length; i++)
            {
                normals[i] = new Vector3(0, 0, -1);
            }

            return normals;
        }
    }
}
