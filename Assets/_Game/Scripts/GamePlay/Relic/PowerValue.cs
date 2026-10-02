namespace HeroTower.Relic
{
    /// <summary>Giá trị Power của một nguồn: cộng/trừ (Delta) hoặc nhân (Factor).</summary>
    public readonly struct PowerValue
    {
        public readonly bool IsMultiplier;
        public readonly int Delta;
        public readonly float Factor;

        private PowerValue(bool isMultiplier, int delta, float factor)
        {
            IsMultiplier = isMultiplier;
            Delta = delta;
            Factor = factor;
        }

        public static PowerValue Additive(int delta) => new(false, delta, 1f);
        public static PowerValue Multiplier(float factor) => new(true, 0, factor);

        public PowerValue Scale(float k)
        {
            return IsMultiplier
                ? new PowerValue(true, 0, Factor * k)
                : new PowerValue(false, RelicMath.Scale(Delta, k), 1f);
        }

        public int ApplyTo(int power)
        {
            return IsMultiplier ? RelicMath.RoundHalfUp(power * Factor) : power + Delta;
        }
    }
}
