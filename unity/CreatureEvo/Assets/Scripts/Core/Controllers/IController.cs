namespace Evo.Core.Controllers
{
    public interface IController
    {
        // time in seconds; sensors holds QuadrupedTemplate.SensorCount values; targets are joint angles in radians.
        void ComputeTargets(double time, float[] sensors, float[] targets);
    }
}
