namespace Evo.Core.Fitness
{
    public static class WalkingFitness
    {
        public static float Of(Measurement m, FitnessSettings settings) =>
            m.Invalid
                ? settings.InvalidFitness
                : (float)(m.Dx - settings.FallenWeight * m.FallenSeconds - settings.AirborneWeight * m.AirborneSeconds);
    }
}
