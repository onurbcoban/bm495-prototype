namespace Evo.Core.Config
{
    public sealed class SimSettings
    {
        public Placement Placement = Placement.Lanes;
        public int GroupSize = 100;
        public double LaneSpacing = 20, Stiffness = 1000, Damping = 100, ForceLimit = 200, TimeStep = 0.02;
        // m/s; a faster part marks the creature unstable. Fixed, not read from JSON.
        public double MaxSpeed = 50;
    }
}
