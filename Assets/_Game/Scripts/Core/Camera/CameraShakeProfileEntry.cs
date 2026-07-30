using Cinemachine;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Camera
{
    [System.Serializable]
    public class CameraShakeProfile
    {
        public CinemachineImpulseDefinition.ImpulseShapes shape = CinemachineImpulseDefinition.ImpulseShapes.Bump;

        [Min(0f)]
        public float duration = 0.1f;

        [Tooltip("Velocity truyền trực tiếp cho impulse này, không phụ thuộc Default Velocity cấu hình sẵn trên Impulse Source.")]
        public Vector3 velocity = new(0.2f, -1f, 0f);
    }

    [System.Serializable]
    public class CameraShakeProfileEntry
    {
        public CameraShakeType type;
        public CameraShakeProfile profile = new();
    }
}