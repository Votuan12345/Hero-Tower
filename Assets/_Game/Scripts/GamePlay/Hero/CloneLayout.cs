using UnityEngine;

namespace HeroTower.Hero
{
    public static class CloneLayout
    {
        public static Vector3 Position(Vector3 heroFeet, Vector3 target, float fraction) =>
            new(Mathf.LerpUnclamped(heroFeet.x, target.x, fraction), heroFeet.y, heroFeet.z);

        public static bool FacesRight(Vector3 clonePos, Vector3 target, bool fallback)
        {
            if (Mathf.Approximately(target.x, clonePos.x)) return fallback;
            return target.x > clonePos.x;
        }
    }
}
