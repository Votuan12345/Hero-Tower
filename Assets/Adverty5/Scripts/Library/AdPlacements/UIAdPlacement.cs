/// <summary>
/// Adjustments of this script is allowed while it meets AdPlacement requirements
/// </summary>

using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;
using Adverty5.Checks;

namespace Adverty5.AdPlacements
{
    [RequireComponent(typeof(RawImage))]
    public class UIAdPlacement : AdPlacement
    {
        private int[] cornerPointsOnScreen;
        private GCHandle cornerPointsHandle;

        private IntPtr cornerPoints;
        private int cornerPoinsCount;

        private RawImage rawImage;
        private RectTransform rectTransform;

        protected override void Awake()
        {
            base.Awake();
            rawImage = GetComponent<RawImage>();
            cornerPointsOnScreen = new int[8];
            cornerPoinsCount = cornerPointsOnScreen.Length / 2;
            cornerPointsHandle = GCHandle.Alloc(cornerPointsOnScreen, GCHandleType.Pinned);
            cornerPoints = cornerPointsHandle.AddrOfPinnedObject();
            rectTransform = GetComponent<RectTransform>();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            cornerPointsHandle.Free();
        }

        internal override Material material
        {
            get {
                return rawImage.material;
            }
        }

        internal override Texture2D texture
        {
            get {
                Texture2D imageTexture = rawImage.texture as Texture2D;
                if (imageTexture == null && material != null)
                {
                    imageTexture = material.mainTexture as Texture2D;
                }
                return imageTexture;
            }
        }

        internal override Vector2 placementSize
        {
            get {
                return new Vector2(rectTransform.rect.width, rectTransform.rect.height);
            }
        }

        protected override void ApplyPlacementTexture()
        {
            rawImage.texture = adPlacementTexture;
        }

        private void UpdateScreenPositions(Vector3[] worldCorners)
        {
            Canvas canvas = rawImage.canvas;

            if (canvas == null)
            {
                return;
            }

            Canvas rootCanvas = canvas.rootCanvas;

            if (rootCanvas == null)
            {
                return;
            }

            for (int i = 0; i < 4; i++)
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                {
                    Vector2 screenPosition =
                        RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, worldCorners[i]);
                    cornerPointsOnScreen[i * 2] = Mathf.FloorToInt(screenPosition.x);
                    cornerPointsOnScreen[i * 2 + 1] = Mathf.FloorToInt(screenPosition.y);
                }
                else
                {
                    cornerPointsOnScreen[i * 2] = Mathf.FloorToInt(worldCorners[i].x);
                    cornerPointsOnScreen[i * 2 + 1] = Mathf.FloorToInt(worldCorners[i].y);
                }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                // Android plugin uses top-left origin, Y down; Unity uses bottom-left, Y up. Flip Y.
                cornerPointsOnScreen[i * 2 + 1] = Screen.height - cornerPointsOnScreen[i * 2 + 1];
#endif
            }
        }

        protected override void ViewabilityCheck()
        {
            Vector3[] corners = new Vector3[4];
            GetComponent<RectTransform>().GetWorldCorners(corners);
            UpdateScreenPositions(corners);
            if (AdvertyPlacementViewabilityCheck.IsInitialized)
            {
                AdvertyPlacementViewabilityCheck.ViewabilityCheckScreenSpace(Id, cornerPoints, cornerPoinsCount,
                                                                             rawImage.enabled);
            }
            else
            {
                AdvertyViewabilityCheck.ViewabilityCheckScreenSpace(Id, cornerPoints, cornerPoinsCount,
                                                                    rawImage.enabled);
            }
        }
    }
}
