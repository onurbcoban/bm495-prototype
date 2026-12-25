namespace Evo.Core.Config
{
    public sealed class SimSettings
    {
        public Placement Placement = Placement.Lanes;
        public int GroupSize = 100;
        // PhysX clamps anything above 255 without saying so.
        public int SolverIterations = 255;
        public double LaneSpacing = 0, Stiffness = 1000, Damping = 100, ForceLimit = 200, TimeStep = 0.02;
        // m/s; a faster part marks the creature unstable. Fixed, not read from JSON.
        public double MaxSpeed = 50;
        // m; how far the ground reaches past x = 0 and the outermost lane. Not read from JSON either.
        public double GroundMargin = 100;
    }
}
