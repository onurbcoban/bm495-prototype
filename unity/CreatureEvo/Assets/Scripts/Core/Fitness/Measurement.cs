using Evo.Core.Genomes;

namespace Evo.Core.Fitness
{
    public sealed class Measurement
    {
        public double Dx, Horizontal, FallenSeconds, AirborneSeconds, TorsoSeconds, Slip;
        public int[] FootSteps = new int[QuadrupedTemplate.LegCount];   // per leg
        public int Steps;
        public bool Invalid, StoppedEarly;
    }
}
