using System.Collections.Generic;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Hero
{
    // Chọn anim idle / move theo đồ đang mặc: khớp cả áo + vũ khí > khớp 1 trong 2 > any/any; hoà → entry đứng trước.
    public sealed class HeroLocomotionTable
    {
        private readonly IReadOnlyList<HeroLocomotionEntry> _entries;

        public HeroLocomotionTable(IReadOnlyList<HeroLocomotionEntry> entries)
        {
            _entries = entries;
        }

        public bool TryResolve(ClothesType clothes, WeaponType weapon, out string idle, out IReadOnlyList<string> moves)
        {
            var best = Resolve(clothes, weapon);
            idle = best?.idle;
            moves = best?.moves;
            return best != null;
        }

        public AudioClip ResolveMoveLoopSfx(ClothesType clothes, WeaponType weapon, AudioClip fallback)
        {
            var clip = Resolve(clothes, weapon)?.moveLoopSfx;
            return clip != null ? clip : fallback;
        }

        private HeroLocomotionEntry Resolve(ClothesType clothes, WeaponType weapon)
        {
            if (_entries == null) return null;

            HeroLocomotionEntry best = null;
            int bestScore = -1;
            foreach (var entry in _entries)
            {
                if (entry == null) continue;
                if (!entry.anyClothes && entry.clothes != clothes) continue;
                if (!entry.anyWeapon && entry.weapon != weapon) continue;

                int score = (entry.anyClothes ? 0 : 1) + (entry.anyWeapon ? 0 : 1);
                if (score <= bestScore) continue;
                best = entry;
                bestScore = score;
            }

            return best;
        }
    }
}
