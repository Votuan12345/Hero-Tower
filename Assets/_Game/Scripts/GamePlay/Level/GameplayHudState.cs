using System;

namespace HeroTower.Level
{
    public readonly struct GameplayHudState : IEquatable<GameplayHudState>
    {
        public bool HudInputEnabled { get; }
        public bool RelicTabInteractable { get; }
        public bool BoosterBarEnabled { get; }
        public bool SwordAvailable { get; }
        public bool GodBlessingAvailable { get; }

        public GameplayHudState(
            bool hudInputEnabled,
            bool relicTabInteractable,
            bool boosterBarEnabled,
            bool swordAvailable,
            bool godBlessingAvailable)
        {
            HudInputEnabled = hudInputEnabled;
            RelicTabInteractable = relicTabInteractable;
            BoosterBarEnabled = boosterBarEnabled;
            SwordAvailable = swordAvailable;
            GodBlessingAvailable = godBlessingAvailable;
        }

        public static GameplayHudState AllOpen => new(true, true, true, true, true);

        public bool Equals(GameplayHudState other) =>
            HudInputEnabled == other.HudInputEnabled
            && RelicTabInteractable == other.RelicTabInteractable
            && BoosterBarEnabled == other.BoosterBarEnabled
            && SwordAvailable == other.SwordAvailable
            && GodBlessingAvailable == other.GodBlessingAvailable;

        public override bool Equals(object obj) => obj is GameplayHudState other && Equals(other);

        public override int GetHashCode() =>
            (HudInputEnabled ? 1 : 0)
            | (RelicTabInteractable ? 2 : 0)
            | (BoosterBarEnabled ? 4 : 0)
            | (SwordAvailable ? 8 : 0)
            | (GodBlessingAvailable ? 16 : 0);
    }
}
