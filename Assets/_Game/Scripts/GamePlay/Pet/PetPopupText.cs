namespace HeroTower.Pet
{
    public static class PetPopupText
    {
        public static string Gain(int amount) => "+" + amount;
        public static string Loss(int amount) => "-" + amount;

        public static float[] StaggerDelays(int count, float interval)
        {
            var delays = new float[count < 0 ? 0 : count];
            for (int i = 0; i < delays.Length; i++)
                delays[i] = i * interval;
            return delays;
        }
    }
}
