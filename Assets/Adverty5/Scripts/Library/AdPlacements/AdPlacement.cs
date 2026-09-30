/// <summary>
/// Adjustments of this script is not allowed and could break SDK functionality!
/// However it is allowed to inherit AdPlacement class and provide custom functionality on top of it
/// which must meet AdPlacement requirements
/// </summary>
using System;
using UnityEngine;
using System.Runtime.InteropServices;
using AOT;

namespace Adverty5.AdPlacements
{
    /// <summary>
    /// The AdPlacement base class represents an ad texture view, with specific implementations for Mesh, Sprite, and UI
    /// components. It can be extended for custom implementations.
    /// </summary>
    public abstract class AdPlacement : MonoBehaviour
    {
        private GCHandle adPlacementHandle;
        private AdPlacementRegisterData nativeData;

        /// <summary>
        /// AdPlacementRegisteredEvent fired when placement got a successful registering callback from native plugin
        /// Use it for your own placement tracking or any other interaction things
        /// </summary>
        public event Action<AdPlacement> AdPlacementRegisteredEvent = delegate {};
        /// <summary>
        /// AdPlacementFailedToRegisterEvent fired when placement got a failed registering callback from native plugin
        /// Use it for your own placement tracking or any other interaction things
        /// </summary>
        public event Action<AdPlacement> AdPlacementFailedToRegisterEvent = delegate {};
        /// <summary>
        /// AdPlacementActivatedEvent fired when placement receive an ad and was notified about it by native plugin
        /// Use it for your own placement tracking or any other interaction things
        /// </summary>
        public event Action<AdPlacement> AdPlacementActivatedEvent = delegate {};

        protected Texture2D adPlacementTexture;

        /// <summary>
        /// Valid placement must have Id > 0.
        /// Placement which failed during registration must have Id = 0
        /// </summary>
        public int Id { get; private set; }

        /// <summary>
        /// Allow placement to request video. Video ads produces more revenue
        /// </summary>
        [HideInInspector]
        public bool AllowVideo = true;

        /// <summary>
        /// Placement marked as active after first ad receiving.
        /// </summary>
        public bool IsActive { get; private set; }

        /// <summary>
        /// Refer to placement's material.
        /// </summary>
        internal abstract Material material { get; }

        /// <summary>
        /// Refer to material's main texture.
        /// If object doesn't render using material, refer to target texture.
        /// </summary>
        internal abstract Texture2D texture { get; }

        /// <summary>
        /// Refer to placement's physical size. It might be in pixels or transform scale units.
        /// Must return correct aspect ratio, otherwise ad might have an artifacts or not assigned at all
        /// </summary>
        internal abstract Vector2 placementSize { get; }

        /// <summary>
        /// Override method to apply adPlacementTexture variable to placement's main texture
        /// </summary>
        protected abstract void ApplyPlacementTexture();

        /// <summary>
        /// Method must collect and push data to methods
        /// AdvertyViewabilityCheck.ViewabilityCheckMatrices or AdvertyViewabilityCheck.ViewabilityCheckScreenSpace
        /// </summary>
        protected abstract void ViewabilityCheck();

        protected virtual void Awake()
        {
            adPlacementHandle = GCHandle.Alloc(this, GCHandleType.Normal);
        }

        protected virtual void Start()
        {
            CollectDataAndRegister();
        }

        protected void CollectDataAndRegister()
        {
            AdPlacementDescription adPlacementDescription = GetDescription();
            AdPlacementCallbacks callbacks;
            callbacks.onRegisterSuccess = Callbacks.OnPlacementRegistered;
            callbacks.onRegisterFailure = Callbacks.OnPlacementRegistrationFailed;
            callbacks.onAdPlacementActivated = Callbacks.OnAdPlacementActivated;
            callbacks.onViewabilityCheck = Callbacks.OnViewabilityCheck;
            Register(adPlacementDescription, callbacks);
        }

        protected virtual void OnDestroy()
        {
            if (Id > 0)
            {
                Adverty.UnregisterAdPlacement(Id);
                Debug.LogFormat("Unregister Ad Placement: {0}", gameObject.name);
                Id = 0;
            }

            adPlacementHandle.Free();
        }

        private void Register(AdPlacementDescription adPlacementDescription, AdPlacementCallbacks callbacks)
        {
            Id = Adverty.RegisterAdPlacement(adPlacementDescription, callbacks);
        }

        private void OnAdPlacementRegistered(AdPlacementRegisterData data)
        {
            nativeData = data;
            Debug.LogFormat(
                "AD Placement {0} was registered: ID = {1}; USDK texture descriptor: {2}. Texture size: {3}, {4}",
                gameObject.name, Id, nativeData.textureBuffer, data.width, data.height);

            AdPlacementRegisteredEvent(this);
        }

        private void OnAdPlacementActivated()
        {
            adPlacementTexture = Texture2D.CreateExternalTexture(
                nativeData.width, nativeData.height, TextureFormat.RGBA32, false, true, nativeData.textureBuffer);

            ApplyPlacementTexture();
            IsActive = true;
            Debug.LogFormat("AdPlacement {0} activated: {1}", gameObject.name, Id);
            AdPlacementActivatedEvent(this);
        }

        private void OnAdplacementRegistrationFailed()
        {
            Debug.LogFormat("AdPlacement {0} registration failed", gameObject.name);
            AdPlacementFailedToRegisterEvent(this);
        }

        private AdPlacementDescription GetDescription()
        {
            AdPlacementDescription adPlacementDescription;
            adPlacementDescription.senderObj = GCHandle.ToIntPtr(adPlacementHandle);
            adPlacementDescription.allowVideo = AllowVideo;
            adPlacementDescription.width = placementSize.x;
            adPlacementDescription.height = placementSize.y;
            adPlacementDescription.maxSize = AdvertySettings.AdPlacementTextureMaxSize;

            return adPlacementDescription;
        }

        private static class Callbacks
        {
            [MonoPInvokeCallback(typeof(RegisterAdPlacementCallback))]
            internal static void OnPlacementRegistered(AdPlacementRegisterData data)
            {
                if (data.senderObj == IntPtr.Zero)
                {
                    Debug.LogError("AdPlacementRegisterData: returned with empty sender object.");
                    return;
                }

                GCHandle handle = GCHandle.FromIntPtr(data.senderObj);
                ((AdPlacement)handle.Target).OnAdPlacementRegistered(data);
            }

            [MonoPInvokeCallback(typeof(RegisterFailureCallback))]
            internal static void OnPlacementRegistrationFailed(IntPtr senderObj)
            {
                if (senderObj == IntPtr.Zero)
                {
                    Debug.LogError("AdPlacementRegistrationFailed: returned with empty sender object.");
                    return;
                }
                GCHandle handle = GCHandle.FromIntPtr(senderObj);
                ((AdPlacement)handle.Target).OnAdplacementRegistrationFailed();
            }

            [MonoPInvokeCallback(typeof(AdPlacementActivatedCallback))]
            internal static void OnAdPlacementActivated(IntPtr senderObj)
            {
                if (senderObj == IntPtr.Zero)
                {
                    Debug.LogError("OnAdPlacementActivated: returned with empty sender object.");
                    return;
                }

                GCHandle handle = GCHandle.FromIntPtr(senderObj);
                ((AdPlacement)handle.Target).OnAdPlacementActivated();
            }

            [MonoPInvokeCallback(typeof(ViewabilityCheckCallback))]
            internal static void OnViewabilityCheck(IntPtr senderObj)
            {
                if (senderObj == IntPtr.Zero)
                {
                    Debug.LogError("OnViewabilityCheck: returned with empty sender object.");
                    return;
                }

                GCHandle handle = GCHandle.FromIntPtr(senderObj);
                ((AdPlacement)handle.Target).ViewabilityCheck();
            }
        }
    }
}
