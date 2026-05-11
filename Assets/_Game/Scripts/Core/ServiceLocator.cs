using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Core
{
    /// <summary>
    /// Lightweight ServiceLocator. Systems register themselves on Awake,
    /// consumers resolve on Start (after all Awakes have run).
    ///
    /// Usage:
    ///   // Register (in Awake)
    ///   ServiceLocator.Register&lt;IPowerSystem&gt;(this);
    ///
    ///   // Resolve (in Start or later)
    ///   var power = ServiceLocator.Get&lt;IPowerSystem&gt;();
    /// </summary>
    public static class ServiceLocator
    {
        static readonly Dictionary<Type, object> _services = new();

        public static void Register<T>(T service) where T : class
        {
            var type = typeof(T);
            if (_services.ContainsKey(type))
            {
                Debug.LogWarning($"[ServiceLocator] Overwriting existing registration for {type.Name}");
            }
            _services[type] = service;
        }

        public static T Get<T>() where T : class
        {
            var type = typeof(T);
            if (_services.TryGetValue(type, out var service))
                return (T)service;

            Debug.LogError($"[ServiceLocator] Service not found: {type.Name}. Did you forget to Register?");
            return null;
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out var raw))
            {
                service = (T)raw;
                return true;
            }
            service = null;
            return false;
        }

        public static void Unregister<T>() where T : class
        {
            _services.Remove(typeof(T));
        }

        /// <summary>Call on Bootstrap scene unload or during testing teardown.</summary>
        public static void Clear() => _services.Clear();
    }
}
