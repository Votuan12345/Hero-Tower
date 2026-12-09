using UnityEngine;

namespace HeroTower.Player
{
    public static class WorldVfxTravel
    {
        public static Vector3 SpawnPosition(Vector3 anchor, Vector3 caster, Vector3 offset, bool travel) =>
            (travel ? caster : anchor) + offset;

        public static Vector3 Evaluate(Vector3 from, Vector3 to, float t) => Vector3.Lerp(from, to, Mathf.Clamp01(t));

        public static float HeadingDegrees(Vector3 from, Vector3 to) => Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;
    }
}
