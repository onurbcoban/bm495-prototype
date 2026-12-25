namespace Evo.Core.Fitness
{
    public sealed class Measurement
    {
        public double Dx, Horizontal, FallenSeconds, AirborneSeconds;
        public int Steps;
        public bool Invalid, StoppedEarly;
    }
}
