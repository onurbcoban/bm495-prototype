using System;

namespace Evo.Core.Fitness
{
    public sealed class FitnessSettings
    {
        public double Duration = 15, Warmup = 2, FallenWeight = 0.5, AirborneWeight = 0.5;
        public double TorsoWeight, SlipWeight;     // 0: the walking score of SDD Eq. 5.4
        public double FallenAngle = Math.PI / 3;
        public bool EarlyStop = true;
        public double EarlyStopTime = 5, EarlyStopDistance = 0.1;
        public float InvalidFitness = -1e6f;
    }
}
