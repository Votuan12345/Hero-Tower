using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Pet
{
    [CreateAssetMenu(fileName = "Pet_MushroomBuddy", menuName = "HeroTower/Pet/Mushroom Buddy")]
    public class MushroomBuddyPetSO : PetDataSO
    {
        [Header("Guard")]
        [Tooltip("Khoảng cách từ player tới chỗ nấm đứng chắn (về phía quái).")]
        [Min(0f)] public float guardDistance = 1.8f;
        public float guardHopHeight = 1.2f;
        [Min(0.01f)] public float guardHopDuration = 0.25f;
        [Tooltip("Điểm đạn nhắm (mũ lúc phồng) so với chỗ đứng; x tính về phía quái.")]
        public Vector2 capAimOffset = new(0.3f, 1.6f);
        public string hatBone = "mushroom_hat";
        public Vector2 hatOffset;
        public GameObject landVfx;
        [Tooltip("Quầng sáng quanh mũ, chạy suốt lúc chắn.")]
        public GameObject guardAuraVfx;
        [Tooltip("Lúc đạn đập vào mũ; trục +X của prefab = hướng tia văng (ngược hướng đạn).")]
        public GameObject impactVfx;
        [Tooltip("Nảy khi trúng đạn: scale (x, y) đỉnh nảy.")]
        public Vector2 bounceScale = new(1.12f, 0.88f);
        [Min(0.01f)] public float bounceDuration = 0.12f;
        public float bounceKnockback = 0.15f;
        [Tooltip("Mix protect → idle: mũ xẹp dần.")]
        [Min(0f)] public float deflateDuration = 0.2f;

        public override PetTalent CreateTalent() => new MushroomBuddyTalent(this);
    }

    public static class MushroomGuardMath
    {
        // Phía (+1 phải / -1 trái) của quái gần nhất theo x; không có quái → fallbackSide.
        public static float GuardSide(float playerX, IReadOnlyList<float> attackerXs, float fallbackSide)
        {
            if (attackerXs == null || attackerXs.Count == 0) return fallbackSide;

            float nearest = attackerXs[0];
            foreach (var x in attackerXs)
                if (Mathf.Abs(x - playerX) < Mathf.Abs(nearest - playerX))
                    nearest = x;

            return nearest >= playerX ? 1f : -1f;
        }

        public static Vector3 GuardSpot(Vector3 player, float side, float distance)
            => player + new Vector3(side * distance, 0f, 0f);
    }

    // Phần hình ảnh lúc nấm chắn đạn, dùng chung cho PetController và scene preview.
    public sealed class MushroomGuardVfx
    {
        private readonly MushroomBuddyPetSO _data;
        private readonly Renderer _sortingReference;
        private readonly float _scale;
        private GameObject _aura;

        public MushroomGuardVfx(MushroomBuddyPetSO data, Renderer sortingReference, float scale = 1f)
        {
            _data = data;
            _sortingReference = sortingReference;
            _scale = scale;
        }

        public void Land(Vector3 at) => PetVfx.MatchSorting(PetVfx.Scale(PetVfx.Spawn(_data.landVfx, at), _scale), _sortingReference);

        public void StartAura(Func<Vector3> hat, CancellationToken ct)
        {
            if (_data.guardAuraVfx == null || _aura != null) return;

            _aura = PetVfx.Scale(UnityEngine.Object.Instantiate(_data.guardAuraVfx, hat(), Quaternion.identity), _scale);
            PetVfx.MatchSorting(_aura, _sortingReference);
            FollowAsync(_aura.transform, hat, ct).Forget();
        }

        private async UniTaskVoid FollowAsync(Transform aura, Func<Vector3> hat, CancellationToken ct)
        {
            while (aura != null && _aura != null && aura == _aura.transform)
            {
                aura.position = hat();
                if (await UniTask.Yield(PlayerLoopTiming.PreLateUpdate, ct).SuppressCancellationThrow()) return;
            }
        }

        public void StopAura()
        {
            if (_aura == null) return;

            foreach (var system in _aura.GetComponentsInChildren<ParticleSystem>())
                system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            UnityEngine.Object.Destroy(_aura, 1f);
            _aura = null;
        }

        public void Impact(Vector3 at, Vector3 bulletFrom)
        {
            var away = at - bulletFrom;
            float angle = Mathf.Atan2(away.y, away.x) * Mathf.Rad2Deg;
            PetVfx.MatchSorting(PetVfx.Scale(PetVfx.Spawn(_data.impactVfx, at, Quaternion.Euler(0f, 0f, angle)), _scale), _sortingReference);
        }
    }
}
