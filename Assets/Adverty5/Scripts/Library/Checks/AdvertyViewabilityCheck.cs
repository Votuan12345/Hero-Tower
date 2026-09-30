
/// <summary>
/// Adjustments of this script is not allowed and could break SDK functionality!
/// </summary>
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Adverty5.Checks
{
    [RequireComponent(typeof(Camera))]
    public class AdvertyViewabilityCheck : MonoBehaviour
    {
        public static IntPtr ViewMatrix { get; private set; }
        public static IntPtr ProjectionMatrix { get; private set; }

        private float[] viewMatrixArray;
        private float[] projectionMatrixArray;
        private GCHandle viewMatrixHandle;
        private GCHandle projectionMatrixHandle;
        private Camera currentCamera;

        private void Start()
        {
            currentCamera = GetComponent<Camera>();
            viewMatrixArray = new float[16];
            viewMatrixHandle = GCHandle.Alloc(viewMatrixArray, GCHandleType.Pinned);
            projectionMatrixArray = new float[16];
            projectionMatrixHandle = GCHandle.Alloc(projectionMatrixArray, GCHandleType.Pinned);
            UpdateMatrices();
            SetMatrices();
        }

        private void Update()
        {
            UpdateMatrices();
        }

        private void OnEnable()
        {
            SetMatrices();
        }

        private void OnDisable()
        {
            ViewMatrix = IntPtr.Zero;
            ProjectionMatrix = IntPtr.Zero;
        }

        private void OnDestroy()
        {
            if (viewMatrixHandle.IsAllocated)
            {
                viewMatrixHandle.Free();
            }

            if (projectionMatrixHandle.IsAllocated)
            {
                projectionMatrixHandle.Free();
            }
        }

        private void SetMatrices()
        {
            if (viewMatrixHandle.IsAllocated)
            {
                ViewMatrix = viewMatrixHandle.AddrOfPinnedObject();
            }

            if (projectionMatrixHandle.IsAllocated)
            {
                ProjectionMatrix = projectionMatrixHandle.AddrOfPinnedObject();
            }
        }

        public void UpdateMatrices()
        {
            MatrixToFloatArray(currentCamera.worldToCameraMatrix, viewMatrixArray);
            MatrixToFloatArray(currentCamera.projectionMatrix, projectionMatrixArray);
        }

        public static void ViewabilityCheckMatrices(int placementId, IntPtr modelMatrix, IntPtr vertices,
                                                    IntPtr normals, int vertexCount, bool isRendererEnabled)
        {
            if (ViewMatrix == IntPtr.Zero || ProjectionMatrix == IntPtr.Zero)
            {
                Debug.LogWarning("ViewabilityCheck. Script is not set to camera");
                return;
            }

            ClipSpaceViewabilityData viewabilityData =
                new ClipSpaceViewabilityData { adPlacementId = placementId,
                                               vertices = vertices,
                                               normals = normals,
                                               vertexCount = vertexCount,
                                               modelMatrix = modelMatrix,
                                               viewMatrix = ViewMatrix,
                                               projectionMatrix = ProjectionMatrix,
                                               screenWidth = Screen.width,
                                               screenHeight = Screen.height,
                                               isRendererEnabled = isRendererEnabled ? 1 : 0 };

            Adverty.SendDataForViewabilityCheck(viewabilityData);
        }

        public static void ViewabilityCheckScreenSpace(int placementId, IntPtr checkPointsOnScreen, int pointsCount,
                                                       bool isRendererEnabled)
        {
            ScreenSpaceViewabilityData viewabilityData = new ScreenSpaceViewabilityData {
                adPlacementId = placementId,  placementPointsOnScreen = checkPointsOnScreen,
                pointsCount = pointsCount,    screenWidth = Screen.width,
                screenHeight = Screen.height, isRendererEnabled = isRendererEnabled ? 1 : 0
            };
            Adverty.SendDataForScreenSpaceViewabilityCheck(viewabilityData);
        }

        public static void MatrixToFloatArray(Matrix4x4 matrix, float[] matrixArray)
        {
            matrixArray[0] = matrix.m00;
            matrixArray[1] = matrix.m10;
            matrixArray[2] = matrix.m20;
            matrixArray[3] = matrix.m30;
            matrixArray[4] = matrix.m01;
            matrixArray[5] = matrix.m11;
            matrixArray[6] = matrix.m21;
            matrixArray[7] = matrix.m31;
            matrixArray[8] = matrix.m02;
            matrixArray[9] = matrix.m12;
            matrixArray[10] = matrix.m22;
            matrixArray[11] = matrix.m32;
            matrixArray[12] = matrix.m03;
            matrixArray[13] = matrix.m13;
            matrixArray[14] = matrix.m23;
            matrixArray[15] = matrix.m33;
        }
    }
}
