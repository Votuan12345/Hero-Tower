using System.Collections.Generic;
using Cinemachine;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Camera
{
    [CreateAssetMenu(fileName = "CameraShakeProfiles", menuName = "HeroTower/Combat/Camera Shake Profile Database")]
    public class CameraShakeProfileDatabaseSO : ScriptableObject
    {
        public List<CameraShakeProfileEntry> profiles = new();

        public CameraShakeProfile GetProfile(CameraShakeType type)
        {
            if (type == CameraShakeType.None)
                return null;

            if (profiles != null)
            {
                foreach (var entry in profiles)
                {
                    if (entry != null && entry.type == type)
                        return entry.profile;
                }
            }

            GameLogger.LogWarning($"[CameraShakeProfileDatabaseSO] Thiếu entry cho type '{type}' trong '{name}'.");
            return null;
        }
    }
}